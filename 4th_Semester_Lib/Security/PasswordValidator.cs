namespace _4th_Semester_Lib.Security;

/// <summary>
/// Checks a password against the PasswordPolicy and returns a list of
/// human-readable problems (empty list = password is acceptable).
/// Reuse this for the password helper (story 11) so the rules live in one place.
/// The server is always the authority; any client-side hints must mirror this.
/// </summary>
public class PasswordValidator
{
    private readonly PasswordPolicy _policy;

    public PasswordValidator(PasswordPolicy policy)
    {
        _policy = policy;
    }

    public int MaxLength => _policy.MaxLength;

    public IReadOnlyList<string> Validate(string? password, string? username = null)
    {
        var errors = new List<string>();

        if (string.IsNullOrEmpty(password))
        {
            errors.Add("Password is required.");
            return errors;
        }

        if (password.Length < _policy.MinLength)
            errors.Add($"Password must be at least {_policy.MinLength} characters long.");

        if (password.Length > _policy.MaxLength)
            errors.Add($"Password must be at most {_policy.MaxLength} characters long.");

        if (_policy.RequireUppercase && !password.Any(char.IsUpper))
            errors.Add("Password must contain an uppercase letter.");

        if (_policy.RequireLowercase && !password.Any(char.IsLower))
            errors.Add("Password must contain a lowercase letter.");

        if (_policy.RequireDigit && !password.Any(char.IsDigit))
            errors.Add("Password must contain a digit.");

        if (_policy.RequireSpecialCharacter && !password.Any(c => !char.IsLetterOrDigit(c)))
            errors.Add("Password must contain a special character.");

        if (!string.IsNullOrWhiteSpace(username) &&
            password.Contains(username, StringComparison.OrdinalIgnoreCase))
            errors.Add("Password must not contain your username.");

        return errors;
    }
}