using _4th_Semester_Lib.Model;
using _4th_Semester_Lib.Services.Results;

namespace _4th_Semester_Lib.Services.Interfaces;

/// <summary>
/// Product management for administrators (story 9). Every WRITE re-checks the
/// caller's role in the database, so the rule does not depend on the page
/// being protected correctly or on the role claim in the cookie being current.
/// </summary>
public interface IProductAdminService
{
    Task<IReadOnlyList<Product>> GetAllAsync();
    Task<Product?> GetAsync(int id);

    Task<ProductAdminResult> CreateAsync(int adminUserId, ProductInput input);
    Task<ProductAdminResult> UpdateAsync(int adminUserId, int productId, ProductInput input);

    /// <summary>"Delete" = deactivate (or reactivate). Rows are kept because old orders refer to them.</summary>
    Task<ProductAdminResult> SetActiveAsync(int adminUserId, int productId, bool isActive);
}
