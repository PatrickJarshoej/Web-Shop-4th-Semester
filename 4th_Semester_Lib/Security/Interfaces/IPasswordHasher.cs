namespace _4th_Semester_Lib.Security;

/// <summary>
/// Abstraction over the hashing algorithm, so the business layer does not
/// depend on a specific package and the algorithm can be swapped in one place.
/// </summary>
public interface IPasswordHasher
{
    /// <summary>
    /// Hashes a password. The returned string contains the algorithm,
    /// its parameters, the random salt and the hash, so it can be stored
    /// in a single column and verified later.
    /// </summary>
    string Hash(string password);

    /// <summary>Verifies a password against a stored hash string.</summary>
    bool Verify(string passwordHash, string password);

    /// <summary>
    /// Performs a verification against a fixed dummy hash and discards the result.
    /// Used when the account does not exist (or is locked), so the response time
    /// looks the same as a real failed login and cannot be used to find valid accounts.
    /// </summary>
    void SimulateVerify(string password);
}