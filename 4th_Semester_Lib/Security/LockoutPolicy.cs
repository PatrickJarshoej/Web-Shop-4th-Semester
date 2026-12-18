namespace _4th_Semester_Lib.Security;

/// <summary>
/// Brute-force protection settings. Values are read from appsettings.json
/// (section "Lockout") by the web project. The defaults below are the
/// fallback if the section is missing, so the app is never left unprotected.
/// </summary>
public class LockoutPolicy
{
    /// <summary>Failed attempts in a row before the account is locked.</summary>
    public int MaxFailedAttempts { get; set; } = 5;

    /// <summary>How long a lockout lasts, in minutes.</summary>
    public int LockoutMinutes { get; set; } = 15;

    public TimeSpan LockoutDuration => TimeSpan.FromMinutes(LockoutMinutes);
}