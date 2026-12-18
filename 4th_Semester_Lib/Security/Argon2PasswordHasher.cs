using Isopoh.Cryptography.Argon2;

namespace _4th_Semester_Lib.Security;

/// <summary>
/// Argon2 hashing using Isopoh.Cryptography.Argon2 with the library defaults.
/// Argon2.Hash generates a random salt itself and returns one encoded string
/// containing the type, version, cost parameters, salt and hash, so no
/// separate salt column is needed. (The encoded string is roughly 100 characters,
/// well within PasswordHash NVARCHAR(255).)
///
/// If you want to tune the cost (memory, iterations, parallelism), the library
/// has Hash overloads for it. Change it here and nowhere else.
/// </summary>
public class Argon2PasswordHasher : IPasswordHasher
{
    // Computed once, on first use, and only ever used by SimulateVerify.
    private static readonly Lazy<string> DummyHash =
        new(() => Argon2.Hash("dummy-password-used-only-for-timing"));

    public string Hash(string password)
    {
        if (string.IsNullOrEmpty(password))
            throw new ArgumentException("Password is required.", nameof(password));

        return Argon2.Hash(password);
    }

    public bool Verify(string passwordHash, string password)
    {
        if (string.IsNullOrEmpty(passwordHash) || password is null)
            return false;

        return Argon2.Verify(passwordHash, password);
    }

    public void SimulateVerify(string password)
    {
        _ = Argon2.Verify(DummyHash.Value, password ?? string.Empty);
    }
}