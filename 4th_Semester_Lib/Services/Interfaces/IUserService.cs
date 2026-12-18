using _4th_Semester_Lib.Model;
using _4th_Semester_Lib.Services.Results;

namespace _4th_Semester_Lib.Services.Interfaces;

/// <summary>
/// Business logic for user accounts (stories 1, 2 and 6).
/// The UI layer talks to this interface, never to the repository.
/// </summary>
public interface IUserService
{
    Task<RegisterResult> RegisterAsync(string username, string email, string password);

    /// <param name="usernameOrEmail">Either the username or the email address.</param>
    Task<LoginResult> LoginAsync(string usernameOrEmail, string password);

    Task<ChangePasswordResult> ChangePasswordAsync(int userId, string currentPassword, string newPassword);

    /// <summary>Account info that is safe to display (no hash). Null if the user does not exist.</summary>
    Task<UserProfile?> GetProfileAsync(int userId);
}
