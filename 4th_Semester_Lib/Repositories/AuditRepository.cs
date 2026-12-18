using System.Data;
using _4th_Semester_Lib.Repositories.Interfaces;
using Microsoft.Data.SqlClient;

namespace _4th_Semester_Lib.Repositories;

public class AuditRepository : IAuditRepository
{
    private const string InsertAudit =
        "INSERT INTO AuditLog (UserId, Action, Details) VALUES (@UserId, @Action, @Details);";

    private const int ActionLength = 50;
    private const int DetailsLength = 500;

    private readonly string _connectionString;

    public AuditRepository(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("Connection string is required.", nameof(connectionString));

        _connectionString = connectionString;
    }

    public async Task LogAsync(int? userId, string action, string? details)
    {
        if (details is { Length: > DetailsLength })
            details = details[..DetailsLength];

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(InsertAudit, connection);

        command.Parameters.Add("@UserId", SqlDbType.Int).Value = (object?)userId ?? DBNull.Value;
        command.Parameters.Add("@Action", SqlDbType.NVarChar, ActionLength).Value = action;
        command.Parameters.Add("@Details", SqlDbType.NVarChar, DetailsLength).Value = (object?)details ?? DBNull.Value;

        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
    }
}
