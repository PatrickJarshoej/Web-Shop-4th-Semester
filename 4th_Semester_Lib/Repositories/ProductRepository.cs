using System.Data;
using _4th_Semester_Lib.Model;
using _4th_Semester_Lib.Repositories.Interfaces;
using Microsoft.Data.SqlClient;

namespace _4th_Semester_Lib.Repositories;

/// <summary>
/// Read access to Products. Same rules as UserRepository: constant SQL text,
/// typed parameters, a connection per operation.
/// </summary>
public class ProductRepository : IProductRepository
{
    private const string SelectBase =
        "SELECT Id, Name, Description, Price, StockQuantity, IsActive, CreatedAt, UpdatedAt " +
        "FROM Products";

    private const string SelectActive = SelectBase + " WHERE IsActive = 1 ORDER BY Name;";
    private const string SelectActiveById = SelectBase + " WHERE Id = @Id AND IsActive = 1;";

    // Admin queries
    private const string SelectAll = SelectBase + " ORDER BY IsActive DESC, Name;";
    private const string SelectById = SelectBase + " WHERE Id = @Id;";

    private const string InsertProduct =
        "INSERT INTO Products (Name, Description, Price, StockQuantity) " +
        "OUTPUT INSERTED.Id " +
        "VALUES (@Name, @Description, @Price, @StockQuantity);";

    private const string UpdateProduct =
        "UPDATE Products SET Name = @Name, Description = @Description, Price = @Price, " +
        "StockQuantity = @StockQuantity, UpdatedAt = SYSUTCDATETIME() " +
        "WHERE Id = @Id;";

    private const string UpdateActive =
        "UPDATE Products SET IsActive = @IsActive, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;";

    private readonly string _connectionString;

    public ProductRepository(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("Connection string is required.", nameof(connectionString));

        _connectionString = connectionString;
    }

    public async Task<IReadOnlyList<Product>> GetActiveAsync()
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(SelectActive, connection);

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();

        var products = new List<Product>();
        while (await reader.ReadAsync())
            products.Add(MapProduct(reader));

        return products;
    }

    public async Task<Product?> GetActiveByIdAsync(int id)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(SelectActiveById, connection);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow);

        return await reader.ReadAsync() ? MapProduct(reader) : null;
    }

    // ---- Admin ----------------------------------------------------------

    public async Task<IReadOnlyList<Product>> GetAllAsync()
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(SelectAll, connection);

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();

        var products = new List<Product>();
        while (await reader.ReadAsync())
            products.Add(MapProduct(reader));

        return products;
    }

    public async Task<Product?> GetByIdAsync(int id)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(SelectById, connection);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow);

        return await reader.ReadAsync() ? MapProduct(reader) : null;
    }

    public async Task<int> CreateAsync(Product product)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(InsertProduct, connection);
        AddProductParameters(command.Parameters, product);

        await connection.OpenAsync();
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    public async Task<bool> UpdateAsync(Product product)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(UpdateProduct, connection);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = product.Id;
        AddProductParameters(command.Parameters, product);

        await connection.OpenAsync();
        return await command.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> SetActiveAsync(int id, bool isActive)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(UpdateActive, connection);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = isActive;

        await connection.OpenAsync();
        return await command.ExecuteNonQueryAsync() > 0;
    }

    // Sizes must match the Products table: NVARCHAR(100), NVARCHAR(1000), DECIMAL(10,2).
    private static void AddProductParameters(SqlParameterCollection parameters, Product product)
    {
        parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = product.Name;
        parameters.Add("@Description", SqlDbType.NVarChar, 1000).Value = (object?)product.Description ?? DBNull.Value;

        var price = parameters.Add("@Price", SqlDbType.Decimal);
        price.Precision = 10;
        price.Scale = 2;
        price.Value = product.Price;

        parameters.Add("@StockQuantity", SqlDbType.Int).Value = product.StockQuantity;
    }

    private static Product MapProduct(SqlDataReader reader)
    {
        var descriptionOrdinal = reader.GetOrdinal("Description");
        var updatedOrdinal = reader.GetOrdinal("UpdatedAt");

        return new Product
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            Name = reader.GetString(reader.GetOrdinal("Name")),
            Description = reader.IsDBNull(descriptionOrdinal) ? null : reader.GetString(descriptionOrdinal),
            Price = reader.GetDecimal(reader.GetOrdinal("Price")),
            StockQuantity = reader.GetInt32(reader.GetOrdinal("StockQuantity")),
            IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
            CreatedAt = AsUtc(reader.GetDateTime(reader.GetOrdinal("CreatedAt"))),
            UpdatedAt = reader.IsDBNull(updatedOrdinal) ? null : AsUtc(reader.GetDateTime(updatedOrdinal))
        };
    }

    private static DateTime AsUtc(DateTime value) =>
        DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
