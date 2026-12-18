using _4th_Semester_Lib.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace _4th_Semester_Lib.Repositories.Interfaces
{
    /// <summary>
    /// Data access for the Users table. Contains NO business rules
    /// (no hashing, no lockout policy, no validation): those live in the
    /// business layer, which calls this interface.
    /// </summary>
    public interface IUserRepository
    {
        Task<User?> GetByIdAsync(int id);
        Task<User?> GetByUsernameAsync(string username);
        Task<User?> GetByEmailAsync(string email);

        /// <summary>
        /// Inserts a new user and returns the new Id. Role, counters and
        /// timestamps are set by the database defaults.
        /// </summary>
        /// <exception cref="DuplicateUserException">Username or email already exists.</exception>  
        Task<int> CreateAsync(string username, string email, string passwordHash);

        /// <summary>Stores a new password hash and sets PasswordChangedAt. Returns false if the user was not found.</summary>
        Task<bool> UpdatePasswordHashAsync(int userId, string newPasswordHash);

        /// <summary>
        /// Atomically increments the failed-login counter. When the counter reaches
        /// <paramref name="maxAttempts"/>, LockoutEnd is set and the counter resets to 0.
        /// The policy values are decided by the business layer.
        /// </summary>
        Task RegisterFailedLoginAsync(int userId, int maxAttempts, DateTime lockoutEndUtc);

        /// <summary>Clears the failed-login counter and any lockout (after a successful login).</summary>
        Task ResetFailedLoginsAsync(int userId);
    }

}
