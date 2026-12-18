using System.Net.Mail;
using System.Text.RegularExpressions;
using _4th_Semester_Lib.Exceptions;
using _4th_Semester_Lib.Model;
using _4th_Semester_Lib.Repositories.Interfaces;
using _4th_Semester_Lib.Security;
using _4th_Semester_Lib.Services.Interfaces;
using _4th_Semester_Lib.Services.Results;

namespace _4th_Semester_Lib.Services;

/// <summary>
/// Business layer for users: input validation, hashing, lockout policy and
/// the decisions about what the UI is told. The repository only does SQL.
///
/// TODO (story 10): write audit log entries for registrations, failed logins,
/// lockouts and password changes. Never log passwords or hashes.
/// </summary>
public class UserService : IUserService
{
    private const int UsernameMinLength = 3;
    private const int UsernameMaxLength = 50;     // must match Users.Username
    private const int EmailMaxLength = 254;       // must match Users.Email

    private const string GenericRegistrationError =
        "The account could not be created. Please try different details.";

    private static readonly Regex UsernamePattern =
        new("^[A-Za-z0-9_.-]+$", RegexOptions.Compiled, TimeSpan.FromMilliseconds(100));

    private readonly IUserRepository _users;
    private readonly IPasswordHasher _hasher;
    private readonly PasswordValidator _passwordValidator;
    private readonly LockoutPolicy _lockout;

    public UserService(
        IUserRepository users,
        IPasswordHasher hasher,
        PasswordValidator passwordValidator,
        LockoutPolicy lockout)
    {
        _users = users;
        _hasher = hasher;
        _passwordValidator = passwordValidator;
        _lockout = lockout;
    }

    // ---- Story 1: registration -----------------------------------------

    public async Task<RegisterResult> RegisterAsync(string username, string email, string password)
    {
        username = (username ?? string.Empty).Trim();
        email = (email ?? string.Empty).Trim().ToLowerInvariant();
        password ??= string.Empty;

        var errors = new List<string>();
        errors.AddRange(ValidateUsername(username));
        errors.AddRange(ValidateEmail(email));
        errors.AddRange(_passwordValidator.Validate(password, username));

        if (errors.Count > 0)
            return RegisterResult.Failed(errors);

        var hash = _hasher.Hash(password);

        try
        {
            // Role is not passed in: the database default ('User') applies.
            var id = await _users.CreateAsync(username, email, hash);
            return RegisterResult.Success(id);
        }
        catch (DuplicateUserException)
        {
            // Same message regardless of which field was taken (no enumeration).
            return RegisterResult.Failed(new[] { GenericRegistrationError });
        }
    }

    // ---- Story 2: login ------------------------------------------------

    public async Task<LoginResult> LoginAsync(string usernameOrEmail, string password)
    {
        var identifier = (usernameOrEmail ?? string.Empty).Trim();
        password ??= string.Empty;

        // Usernames cannot contain '@', so this cleanly separates the two.
        var isEmail = identifier.Contains('@');
        var maxIdentifierLength = isEmail ? EmailMaxLength : UsernameMaxLength;

        // Input that can never be valid is rejected up front. This also protects
        // against huge passwords (expensive to hash) and against values longer
        // than the SQL parameter size (which would be silently truncated).
        if (identifier.Length == 0 ||
            identifier.Length > maxIdentifierLength ||
            password.Length == 0 ||
            password.Length > _passwordValidator.MaxLength)
        {
            return LoginResult.Invalid();
        }

        var user = isEmail
            ? await _users.GetByEmailAsync(identifier.ToLowerInvariant())
            : await _users.GetByUsernameAsync(identifier);

        if (user is null)
        {
            _hasher.SimulateVerify(password);   // same timing as a real failure
            return LoginResult.Invalid();
        }

        if (IsLockedOut(user.LockoutEnd))
        {
            _hasher.SimulateVerify(password);
            return LoginResult.LockedOut();
        }

        if (!_hasher.Verify(user.PasswordHash, password))
        {
            await RegisterFailureAsync(user.Id);
            return LoginResult.Invalid();
        }

        // Also clears an expired lockout.
        if (user.FailedLoginCount > 0 || user.LockoutEnd.HasValue)
            await _users.ResetFailedLoginsAsync(user.Id);

        return LoginResult.Success(new AuthenticatedUser(user.Id, user.Username, user.Role));
    }

    // ---- Story 6: change password --------------------------------------

    public async Task<ChangePasswordResult> ChangePasswordAsync(
        int userId, string currentPassword, string newPassword)
    {
        currentPassword ??= string.Empty;
        newPassword ??= string.Empty;

        var user = await _users.GetByIdAsync(userId);
        if (user is null)
            return ChangePasswordResult.Failed(new[] { "The password could not be changed." });

        if (IsLockedOut(user.LockoutEnd))
            return ChangePasswordResult.Failed(new[] { "Too many failed attempts. Please try again later." });

        // The current password is required. Wrong guesses count towards lockout,
        // so a hijacked session cannot be used to brute-force the password.
        if (currentPassword.Length == 0 ||
            currentPassword.Length > _passwordValidator.MaxLength ||
            !_hasher.Verify(user.PasswordHash, currentPassword))
        {
            await RegisterFailureAsync(user.Id);
            return ChangePasswordResult.Failed(new[] { "The current password is incorrect." });
        }

        var errors = _passwordValidator.Validate(newPassword, user.Username).ToList();
        if (newPassword == currentPassword)
            errors.Add("The new password must be different from the current one.");

        if (errors.Count > 0)
            return ChangePasswordResult.Failed(errors);

        var newHash = _hasher.Hash(newPassword);
        var updated = await _users.UpdatePasswordHashAsync(user.Id, newHash);
        if (!updated)
            return ChangePasswordResult.Failed(new[] { "The password could not be changed." });

        await _users.ResetFailedLoginsAsync(user.Id);

        // TODO (story 6): invalidate other sessions (SecurityStamp) and notify the user.
        return ChangePasswordResult.Success();
    }

    // ---- Profile -------------------------------------------------------

    public async Task<UserProfile?> GetProfileAsync(int userId)
    {
        var user = await _users.GetByIdAsync(userId);
        return user is null
            ? null
            : new UserProfile(user.Username, user.Email, user.CreatedAt, user.Role);
    }

    // ---- Helpers -------------------------------------------------------

    private Task RegisterFailureAsync(int userId) =>
        _users.RegisterFailedLoginAsync(
            userId,
            _lockout.MaxFailedAttempts,
            DateTime.UtcNow.Add(_lockout.LockoutDuration));

    private static bool IsLockedOut(DateTime? lockoutEndUtc) =>
        lockoutEndUtc.HasValue && lockoutEndUtc.Value > DateTime.UtcNow;

    private static IEnumerable<string> ValidateUsername(string username)
    {
        if (username.Length < UsernameMinLength || username.Length > UsernameMaxLength)
        {
            yield return $"Username must be between {UsernameMinLength} and {UsernameMaxLength} characters.";
            yield break;
        }

        if (!UsernamePattern.IsMatch(username))
            yield return "Username may only contain letters, digits, '.', '_' and '-'.";
    }

    private static IEnumerable<string> ValidateEmail(string email)
    {
        if (email.Length == 0)
        {
            yield return "Email is required.";
            yield break;
        }

        if (email.Length > EmailMaxLength || !IsValidEmail(email))
            yield return "Email address is not valid.";
    }

    private static bool IsValidEmail(string email)
    {
        try
        {
            // The Address comparison rejects forms like "Name <a@b.com>".
            return new MailAddress(email).Address == email;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
