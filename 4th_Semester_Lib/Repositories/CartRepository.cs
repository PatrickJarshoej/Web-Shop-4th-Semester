using System.Data;
using _4th_Semester_Lib.Model;
using _4th_Semester_Lib.Repositories.Interfaces;
using Microsoft.Data.SqlClient;

namespace _4th_Semester_Lib.Repositories;

public class CartRepository : ICartRepository
{
    private const string SelectCartId = "SELECT Id FROM Carts WHERE UserId = @UserId;";

    private const string InsertCart =
        "INSERT INTO Carts (UserId) OUTPUT INSERTED.Id VALUES (@UserId);";

    private const string SelectLines =
        "SELECT ci.ProductId, p.Name, p.Price, p.StockQuantity, p.IsActive, ci.Quantity " +
        "FROM Carts c " +
        "INNER JOIN CartItems ci ON ci.CartId = c.Id " +
        "INNER JOIN Products p ON p.Id = ci.ProductId " +
        "WHERE c.UserId = @UserId " +
        "ORDER BY ci.AddedAt, ci.Id;";

    private const string SelectItemCount =
        "SELECT COALESCE(SUM(ci.Quantity), 0) " +
        "FROM Carts c INNER JOIN CartItems ci ON ci.CartId = c.Id " +
        "WHERE c.UserId = @UserId;";

    private const string UpsertItem =
        "UPDATE CartItems SET Quantity = @Quantity " +
        "WHERE CartId = @CartId AND ProductId = @ProductId; " +
        "IF @@ROWCOUNT = 0 " +
        "    INSERT INTO CartItems (CartId, ProductId, Quantity) " +
        "    VALUES (@CartId, @ProductId, @Quantity); " +
        "UPDATE Carts SET UpdatedAt = SYSUTCDATETIME() WHERE Id = @CartId;";

    // Ownership is enforced in the SQL itself: the line is only deleted if the cart belongs to @UserId.
    private const string DeleteItem =
        "DELETE ci FROM CartItems ci " +
        "INNER JOIN Carts c ON c.Id = ci.CartId " +
        "WHERE c.UserId = @UserId AND ci.ProductId = @ProductId;";

    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;

    private readonly string _connectionString;

    public CartRepository(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("Connection string is required.", nameof(connectionString));

        _connectionString = connectionString;
    }

    public async Task<int> GetOrCreateCartIdAsync(int userId)
    {
        var existing = await ExecuteScalarAsync(SelectCartId, p =>
            p.Add("@UserId", SqlDbType.Int).Value = userId);

        if (existing is not null)
            return Convert.ToInt32(existing);

        try
        {
            var created = await ExecuteScalarAsync(InsertCart, p =>
                p.Add("@UserId", SqlDbType.Int).Value = userId);

            return Convert.ToInt32(created);
        }
        catch (SqlException ex) when (IsUniqueViolation(ex))
        {
            // Two requests created the cart at the same moment; the other one won. Use theirs.
            var winner = await ExecuteScalarAsync(SelectCartId, p =>
                p.Add("@UserId", SqlDbType.Int).Value = userId);

            return Convert.ToInt32(winner);
        }
    }

    public async Task<IReadOnlyList<CartLine>> GetLinesAsync(int userId)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(SelectLines, connection);
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;

        await connection.OpenAsync();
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

    public async Task<int> GetItemCountAsync(int userId)
    {
        var result = await ExecuteScalarAsync(SelectItemCount, p =>
            p.Add("@UserId", SqlDbType.Int).Value = userId);

        return result is null ? 0 : Convert.ToInt32(result);
    }

    public async Task SetItemQuantityAsync(int userId, int productId, int quantity)
    {
        var cartId = await GetOrCreateCartIdAsync(userId);

        for (var attempt = 0; ; attempt++)
        {
            try
            {
                await ExecuteNonQueryAsync(UpsertItem, p =>
                {
                    p.Add("@CartId", SqlDbType.Int).Value = cartId;
                    p.Add("@ProductId", SqlDbType.Int).Value = productId;
                    p.Add("@Quantity", SqlDbType.Int).Value = quantity;
                });

                return;
            }
            catch (SqlException ex) when (attempt == 0 && IsUniqueViolation(ex))
            {
                // Two requests inserted the same line at once. Retry once: now it updates.
            }
        }
    }

    public async Task<bool> RemoveItemAsync(int userId, int productId)
    {
        var rows = await ExecuteNonQueryAsync(DeleteItem, p =>
        {
            p.Add("@UserId", SqlDbType.Int).Value = userId;
            p.Add("@ProductId", SqlDbType.Int).Value = productId;
        });

        return rows > 0;
    }

    // ---- Helpers --------------------------------------------------------

    private static bool IsUniqueViolation(SqlException ex) =>
        ex.Number == UniqueIndexViolation || ex.Number == UniqueConstraintViolation;

    private async Task<object?> ExecuteScalarAsync(string sql, Action<SqlParameterCollection> addParameters)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        addParameters(command.Parameters);

        await connection.OpenAsync();
        return await command.ExecuteScalarAsync();
    }

    private async Task<int> ExecuteNonQueryAsync(string sql, Action<SqlParameterCollection> addParameters)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        addParameters(command.Parameters);

        await connection.OpenAsync();
        return await command.ExecuteNonQueryAsync();
    }
}
