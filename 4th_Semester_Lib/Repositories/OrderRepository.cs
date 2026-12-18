using System.Data;
using System.Globalization;
using _4th_Semester_Lib.Model;
using _4th_Semester_Lib.Repositories.Interfaces;
using Microsoft.Data.SqlClient;

namespace _4th_Semester_Lib.Repositories;

/// <summary>
/// Checkout and receipts. The rules that must be atomic (stock check, stock
/// decrease, order creation, cart clearing) live in one SQL transaction here.
/// The service decides how the result is worded for the user.
/// </summary>
public class OrderRepository : IOrderRepository
{
    // UPDLOCK keeps other checkouts from changing these products until we commit,
    // so the prices and stock we read are the ones we use. ORDER BY gives every
    // checkout the same lock order, which avoids deadlocks.
    private const string SelectLockedCartLines =
        "SELECT ci.ProductId, p.Name, p.Price, p.StockQuantity, p.IsActive, ci.Quantity " +
        "FROM Carts c " +
        "INNER JOIN CartItems ci ON ci.CartId = c.Id " +
        "INNER JOIN Products p WITH (UPDLOCK, ROWLOCK) ON p.Id = ci.ProductId " +
        "WHERE c.UserId = @UserId " +
        "ORDER BY p.Id;";

    private const string InsertOrder =
        "INSERT INTO Orders (UserId, Status, TotalAmount) " +
        "OUTPUT INSERTED.Id " +
        "VALUES (@UserId, @Status, @TotalAmount);";

    private const string InsertOrderItem =
        "INSERT INTO OrderItems (OrderId, ProductId, ProductName, UnitPrice, Quantity) " +
        "VALUES (@OrderId, @ProductId, @ProductName, @UnitPrice, @Quantity);";

    private const string DecreaseStock =
        "UPDATE Products " +
        "SET StockQuantity = StockQuantity - @Quantity, UpdatedAt = SYSUTCDATETIME() " +
        "WHERE Id = @ProductId AND IsActive = 1 AND StockQuantity >= @Quantity;";

    private const string ClearCart =
        "DELETE ci FROM CartItems ci " +
        "INNER JOIN Carts c ON c.Id = ci.CartId " +
        "WHERE c.UserId = @UserId;";

    private const string InsertAudit =
        "INSERT INTO AuditLog (UserId, Action, Details) VALUES (@UserId, @Action, @Details);";

    // The UserId filter is the ownership check for receipts.
    private const string SelectOrder =
        "SELECT Id, UserId, OrderDate, Status, TotalAmount FROM Orders " +
        "WHERE Id = @OrderId AND UserId = @UserId;";

    private const string SelectOrderItems =
        "SELECT Id, OrderId, ProductId, ProductName, UnitPrice, Quantity FROM OrderItems " +
        "WHERE OrderId = @OrderId ORDER BY Id;";

    // The WHERE on UserId means a user can only ever list their own orders.
    private const string SelectOrdersForUser =
        "SELECT o.Id, o.OrderDate, o.Status, o.TotalAmount, COALESCE(SUM(oi.Quantity), 0) AS ItemCount " +
        "FROM Orders o " +
        "LEFT JOIN OrderItems oi ON oi.OrderId = o.Id " +
        "WHERE o.UserId = @UserId " +
        "GROUP BY o.Id, o.OrderDate, o.Status, o.TotalAmount " +
        "ORDER BY o.OrderDate DESC, o.Id DESC;";

    private readonly string _connectionString;

    public OrderRepository(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("Connection string is required.", nameof(connectionString));

        _connectionString = connectionString;
    }

    public async Task<PlaceOrderOutcome> PlaceOrderFromCartAsync(int userId)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        // Not committed = rolled back. Early returns and exceptions below both
        // dispose the transaction, which rolls it back and releases the locks.
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();

        var lines = await ReadLockedCartLinesAsync(connection, transaction, userId);

        if (lines.Count == 0)
            return PlaceOrderOutcome.CartEmpty();

        var problems = lines
            .Where(l => !l.IsActive || l.StockQuantity < l.Quantity)
            .Select(l => new StockProblem(l.ProductId, l.Name, l.IsActive ? l.StockQuantity : 0))
            .ToList();

        if (problems.Count > 0)
            return PlaceOrderOutcome.StockProblems(problems);

        var total = lines.Sum(l => l.LineTotal);

        var orderIdObject = await ExecuteScalarAsync(connection, transaction, InsertOrder, p =>
        {
            p.Add("@UserId", SqlDbType.Int).Value = userId;
            // Payment is simulated, so a successful checkout is stored as paid.
            p.Add("@Status", SqlDbType.NVarChar, 20).Value = OrderStatus.Paid;
            AddMoney(p, "@TotalAmount", total);
        });
        var orderId = Convert.ToInt32(orderIdObject);

        foreach (var line in lines)
        {
            await ExecuteNonQueryAsync(connection, transaction, InsertOrderItem, p =>
            {
                p.Add("@OrderId", SqlDbType.Int).Value = orderId;
                p.Add("@ProductId", SqlDbType.Int).Value = line.ProductId;
                p.Add("@ProductName", SqlDbType.NVarChar, 100).Value = line.Name;
                AddMoney(p, "@UnitPrice", line.UnitPrice);
                p.Add("@Quantity", SqlDbType.Int).Value = line.Quantity;
            });

            var updated = await ExecuteNonQueryAsync(connection, transaction, DecreaseStock, p =>
            {
                p.Add("@ProductId", SqlDbType.Int).Value = line.ProductId;
                p.Add("@Quantity", SqlDbType.Int).Value = line.Quantity;
            });

            // The conditional UPDATE is the safety net behind the check above.
            // Should never happen while the rows are locked; if it does, abort everything.
            if (updated != 1)
                throw new InvalidOperationException("Stock changed during checkout.");
        }

        await ExecuteNonQueryAsync(connection, transaction, ClearCart, p =>
            p.Add("@UserId", SqlDbType.Int).Value = userId);

        var details = string.Create(CultureInfo.InvariantCulture,
            $"OrderId={orderId}; Items={lines.Count}; Total={total:F2}");

        await ExecuteNonQueryAsync(connection, transaction, InsertAudit, p =>
        {
            p.Add("@UserId", SqlDbType.Int).Value = userId;
            p.Add("@Action", SqlDbType.NVarChar, 50).Value = "OrderPlaced";
            p.Add("@Details", SqlDbType.NVarChar, 500).Value = details;
        });

        await transaction.CommitAsync();
        return PlaceOrderOutcome.Placed(orderId);
    }

    public async Task<Order?> GetOrderAsync(int userId, int orderId)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        Order order;

        await using (var command = new SqlCommand(SelectOrder, connection))
        {
            command.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
            command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;

            await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow);
            if (!await reader.ReadAsync())
                return null;

            order = new Order
            {
                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
                OrderDate = DateTime.SpecifyKind(reader.GetDateTime(reader.GetOrdinal("OrderDate")), DateTimeKind.Utc),
                Status = reader.GetString(reader.GetOrdinal("Status")),
                TotalAmount = reader.GetDecimal(reader.GetOrdinal("TotalAmount"))
            };
        }

        await using (var command = new SqlCommand(SelectOrderItems, connection))
        {
            command.Parameters.Add("@OrderId", SqlDbType.Int).Value = order.Id;

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                order.Items.Add(new OrderItem
                {
                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                    OrderId = reader.GetInt32(reader.GetOrdinal("OrderId")),
                    ProductId = reader.GetInt32(reader.GetOrdinal("ProductId")),
                    ProductName = reader.GetString(reader.GetOrdinal("ProductName")),
                    UnitPrice = reader.GetDecimal(reader.GetOrdinal("UnitPrice")),
                    Quantity = reader.GetInt32(reader.GetOrdinal("Quantity"))
                });
            }
        }

        return order;
    }

    public async Task<IReadOnlyList<OrderSummary>> GetOrdersForUserAsync(int userId)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(SelectOrdersForUser, connection);
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();

        var orders = new List<OrderSummary>();
        while (await reader.ReadAsync())
        {
            orders.Add(new OrderSummary
            {
                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                OrderDate = DateTime.SpecifyKind(reader.GetDateTime(reader.GetOrdinal("OrderDate")), DateTimeKind.Utc),
                Status = reader.GetString(reader.GetOrdinal("Status")),
                TotalAmount = reader.GetDecimal(reader.GetOrdinal("TotalAmount")),
                ItemCount = reader.GetInt32(reader.GetOrdinal("ItemCount"))
            });
        }

        return orders;
    }

    // ---- Helpers --------------------------------------------------------

    private static async Task<List<CartLine>> ReadLockedCartLinesAsync(
        SqlConnection connection, SqlTransaction transaction, int userId)
    {
        await using var command = new SqlCommand(SelectLockedCartLines, connection, transaction);
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;

        await using var reader = await command.ExecuteReaderAsync();

        var lines = new List<CartLine>();
        while (await reader.ReadAsync())
        {
            lines.Add(new CartLine
            {
                ProductId = reader.GetInt32(reader.GetOrdinal("ProductId")),
                Name = reader.GetString(reader.GetOrdinal("Name")),
                UnitPrice = reader.GetDecimal(reader.GetOrdinal("Price")),
                StockQuantity = reader.GetInt32(reader.GetOrdinal("StockQuantity")),
                IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                Quantity = reader.GetInt32(reader.GetOrdinal("Quantity"))
            });
        }

        return lines;
    }

    private static async Task<object?> ExecuteScalarAsync(
        SqlConnection connection, SqlTransaction transaction, string sql,
        Action<SqlParameterCollection> addParameters)
    {
        await using var command = new SqlCommand(sql, connection, transaction);
        addParameters(command.Parameters);
        return await command.ExecuteScalarAsync();
    }

    private static async Task<int> ExecuteNonQueryAsync(
        SqlConnection connection, SqlTransaction transaction, string sql,
        Action<SqlParameterCollection> addParameters)
    {
        await using var command = new SqlCommand(sql, connection, transaction);
        addParameters(command.Parameters);
        return await command.ExecuteNonQueryAsync();
    }

    // DECIMAL(10,2) in the database; set precision and scale so nothing is rounded silently.
    private static void AddMoney(SqlParameterCollection parameters, string name, decimal value)
    {
        var parameter = parameters.Add(name, SqlDbType.Decimal);
        parameter.Precision = 10;
        parameter.Scale = 2;
        parameter.Value = value;
    }
}
