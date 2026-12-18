namespace _4th_Semester_Lib.Model;

/// <summary>
/// The account information that is safe to show on the profile page.
/// Deliberately has no password hash, lockout data or security fields.
/// </summary>
public record UserProfile(string Username, string Email, DateTime CreatedAt, string Role);
