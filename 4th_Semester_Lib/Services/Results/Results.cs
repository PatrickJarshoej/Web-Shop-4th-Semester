namespace _4th_Semester_Lib.Services.Results;

// Expected failures (wrong password, weak password, locked account) are
// returned as result objects, not thrown as exceptions. Exceptions are kept
// for genuinely unexpected problems.

public enum LoginStatus
{
    Success,
    InvalidCredentials,
    LockedOut
}

/// <summary>
/// What the UI is allowed to know about a logged-in user.
/// Deliberately has no password hash. Use these values to build the auth cookie claims.
/// </summary>
public record AuthenticatedUser(int Id, string Username, string Role);

public class LoginResult
{
    public LoginStatus Status { get; }
    public AuthenticatedUser? User { get; }
    public bool Succeeded => Status == LoginStatus.Success;

    private LoginResult(LoginStatus status, AuthenticatedUser? user)
    {
        Status = status;
        User = user;
    }

    public static LoginResult Success(AuthenticatedUser user) => new(LoginStatus.Success, user);
    public static LoginResult Invalid() => new(LoginStatus.InvalidCredentials, null);
    public static LoginResult LockedOut() => new(LoginStatus.LockedOut, null);
}

public class RegisterResult
{
    public bool Succeeded { get; }
    public int? UserId { get; }
    public IReadOnlyList<string> Errors { get; }

    private RegisterResult(bool succeeded, int? userId, IReadOnlyList<string> errors)
    {
        Succeeded = succeeded;
        UserId = userId;
        Errors = errors;
    }

    public static RegisterResult Success(int userId) => new(true, userId, Array.Empty<string>());
    public static RegisterResult Failed(IEnumerable<string> errors) => new(false, null, errors.ToList());
}

public class ChangePasswordResult
{
    public bool Succeeded { get; }
    public IReadOnlyList<string> Errors { get; }

    private ChangePasswordResult(bool succeeded, IReadOnlyList<string> errors)
    {
        Succeeded = succeeded;
        Errors = errors;
    }

    public static ChangePasswordResult Success() => new(true, Array.Empty<string>());
    public static ChangePasswordResult Failed(IEnumerable<string> errors) => new(false, errors.ToList());
}