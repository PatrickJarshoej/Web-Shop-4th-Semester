namespace _4th_Semester_Lib.Repositories.Interfaces;

/// <summary>
/// Append-only audit trail. The interface has no update or delete on purpose,
/// and the app's SQL login should not have those permissions on AuditLog either.
/// </summary>
public interface IAuditRepository
{
    /// <param name="userId">Who did it, or null if unknown.</param>
    /// <param name="action">Short action name, e.g. "ProductCreated".</param>
    /// <param name="details">Ids and numbers only. Never passwords, hashes or free text from users.</param>
    Task LogAsync(int? userId, string action, string? details);
}
