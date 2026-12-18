using _4th_Semester_Lib.Model;
using System.Data;
using _4th_Semester_Lib.Repositories.Interfaces;
using _4th_Semester_Lib.Exceptions;
using Microsoft.Data.SqlClient;



namespace _4th_Semester_Lib.Repositories
{
    /// <summary>
    /// Plain ADO.NET implementation. Rules followed in this class:
    ///  1. All SQL text is a compile-time constant. No user input is ever
    ///     concatenated or interpolated into a query.
    ///  2. Every value is passed as a typed SqlParameter.
    ///  3. A new connection per operation (ADO.NET pools them), always disposed.
    /// </summary>
    public class UserRepository : IUserRepository
    {
        // ---- SQL (constants only) ------------------------------------------

        private const string SelectBase =
            "SELECT Id, Username, Email, PasswordHash, FailedLoginCount, " +
            "LockoutEnd, PasswordChangedAt, CreatedAt, Role FROM Users";

        private const string SelectById = SelectBase + " WHERE Id = @Id;";
        private const string SelectByUsername = SelectBase + " WHERE Username = @Username;";
        private const string SelectByEmail = SelectBase + " WHERE Email = @Email;";

        private const string InsertUser =
            "INSERT INTO Users (Username, Email, PasswordHash) " +
            "VALUES (@Username, @Email, @PasswordHash); " +
            "SELECT CAST(SCOPE_IDENTITY() AS int);";

        private const string UpdatePasswordHash =
            "UPDATE Users " +
            "SET PasswordHash = @PasswordHash, PasswordChangedAt = SYSUTCDATETIME() " +
            "WHERE Id = @Id;";

        // In an UPDATE, every right-hand side sees the ROW'S OLD VALUES, so both
        // CASE expressions below use the same FailedLoginCount. Doing it in one
        // statement avoids a read-then-write race between concurrent attempts.
        private const string RegisterFailedLogin =
            "UPDATE Users SET " +
            "  LockoutEnd = CASE WHEN FailedLoginCount + 1 >= @MaxAttempts " +
            "                    THEN @LockoutEnd ELSE LockoutEnd END, " +
            "  FailedLoginCount = CASE WHEN FailedLoginCount + 1 >= @MaxAttempts " +
            "                          THEN 0 ELSE FailedLoginCount + 1 END " +
            "WHERE Id = @Id;";

        private const string ResetFailedLogins =
            "UPDATE Users SET FailedLoginCount = 0, LockoutEnd = NULL " +
            "WHERE Id = @Id AND (FailedLoginCount <> 0 OR LockoutEnd IS NOT NULL);";

        // SQL Server error numbers for UNIQUE constraint / unique index violations.
        private const int UniqueIndexViolation = 2601;
        private const int UniqueConstraintViolation = 2627;

        // Must match the column sizes in the Users table.
        private const int UsernameLength = 50;
        private const int EmailLength = 254;
        private const int PasswordHashLength = 255;

        private readonly string _connectionString;

        public UserRepository(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("Connection string is required.", nameof(connectionString));

            _connectionString = connectionString;
        }

        // ---- Reads ----------------------------------------------------------

        public Task<User?> GetByIdAsync(int id) =>
            GetSingleAsync(SelectById, p =>
                p.Add("@Id", SqlDbType.Int).Value = id);

        public Task<User?> GetByUsernameAsync(string username) =>
            GetSingleAsync(SelectByUsername, p =>
                p.Add("@Username", SqlDbType.NVarChar, UsernameLength).Value = username);

        public Task<User?> GetByEmailAsync(string email) =>
            GetSingleAsync(SelectByEmail, p =>
                p.Add("@Email", SqlDbType.NVarChar, EmailLength).Value = email);

        // ---- Writes ---------------------------------------------------------

        public async Task<int> CreateAsync(string username, string email, string passwordHash)
        {
            try
            {
                await using var connection = new SqlConnection(_connectionString);
                await using var command = new SqlCommand(InsertUser, connection);

                command.Parameters.Add("@Username", SqlDbType.NVarChar, UsernameLength).Value = username;
                command.Parameters.Add("@Email", SqlDbType.NVarChar, EmailLength).Value = email;
                command.Parameters.Add("@PasswordHash", SqlDbType.NVarChar, PasswordHashLength).Value = passwordHash;

                await connection.OpenAsync();
                var newId = await command.ExecuteScalarAsync();
                return Convert.ToInt32(newId);
            }
            catch (SqlException ex) when (ex.Number is UniqueIndexViolation or UniqueConstraintViolation)
            {
                throw new DuplicateUserException();
            }
        }

        public async Task<bool> UpdatePasswordHashAsync(int userId, string newPasswordHash)
        {
            var rows = await ExecuteNonQueryAsync(UpdatePasswordHash, p =>
            {
                p.Add("@Id", SqlDbType.Int).Value = userId;
                p.Add("@PasswordHash", SqlDbType.NVarChar, PasswordHashLength).Value = newPasswordHash;
            });

            return rows > 0;
        }

        public async Task RegisterFailedLoginAsync(int userId, int maxAttempts, DateTime lockoutEndUtc)
        {
            await ExecuteNonQueryAsync(RegisterFailedLogin, p =>
            {
                p.Add("@Id", SqlDbType.Int).Value = userId;
                p.Add("@MaxAttempts", SqlDbType.Int).Value = maxAttempts;
                p.Add("@LockoutEnd", SqlDbType.DateTime2).Value = lockoutEndUtc;
            });
        }

        public async Task ResetFailedLoginsAsync(int userId)
        {
            await ExecuteNonQueryAsync(ResetFailedLogins, p =>
                p.Add("@Id", SqlDbType.Int).Value = userId);
        }

        // ---- Helpers --------------------------------------------------------

        private async Task<User?> GetSingleAsync(string sql, Action<SqlParameterCollection> addParameters)
        {
            await using var connection = new SqlConnection(_connectionString);
            await using var command = new SqlCommand(sql, connection);
            addParameters(command.Parameters);

            await connection.OpenAsync();
            await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow);

            return await reader.ReadAsync() ? MapUser(reader) : null;
        }

        private async Task<int> ExecuteNonQueryAsync(string sql, Action<SqlParameterCollection> addParameters)
        {
            await using var connection = new SqlConnection(_connectionString);
            await using var command = new SqlCommand(sql, connection);
            addParameters(command.Parameters);

            await connection.OpenAsync();
            return await command.ExecuteNonQueryAsync();
        }

        private static User MapUser(SqlDataReader reader)
        {
            var lockoutOrdinal = reader.GetOrdinal("LockoutEnd");

            return new User
            {
                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                Username = reader.GetString(reader.GetOrdinal("Username")),
                Email = reader.GetString(reader.GetOrdinal("Email")),
                PasswordHash = reader.GetString(reader.GetOrdinal("PasswordHash")),
                FailedLoginCount = reader.GetInt32(reader.GetOrdinal("FailedLoginCount")),
                LockoutEnd = reader.IsDBNull(lockoutOrdinal) ? null : AsUtc(reader.GetDateTime(lockoutOrdinal)),
                PasswordChangedAt = AsUtc(reader.GetDateTime(reader.GetOrdinal("PasswordChangedAt"))),
                CreatedAt = AsUtc(reader.GetDateTime(reader.GetOrdinal("CreatedAt"))),
                Role = reader.GetString(reader.GetOrdinal("Role"))
            };
        }

        // DATETIME2 comes back with Kind = Unspecified. We always store UTC,
        // so mark it as UTC to keep comparisons with DateTime.UtcNow correct.
        private static DateTime AsUtc(DateTime value) =>
            DateTime.SpecifyKind(value, DateTimeKind.Utc);
    }

}
