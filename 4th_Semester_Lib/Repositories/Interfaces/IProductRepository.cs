using _4th_Semester_Lib.Model;

namespace _4th_Semester_Lib.Repositories.Interfaces;

public interface IProductRepository
{
    /// <summary>All products that are active (IsActive = 1), sorted by name.</summary>
    Task<IReadOnlyList<Product>> GetActiveAsync();

    /// <summary>One active product, or null if it does not exist or is deactivated.</summary>
    Task<Product?> GetActiveByIdAsync(int id);

    // ---- Admin (story 9). Only call these from the admin service. ----

    /// <summary>All products including deactivated ones.</summary>
    Task<IReadOnlyList<Product>> GetAllAsync();

    /// <summary>One product regardless of IsActive.</summary>
    Task<Product?> GetByIdAsync(int id);

    /// <summary>Inserts a product (active by default) and returns its new Id.</summary>
    Task<int> CreateAsync(Product product);

    /// <summary>Updates name, description, price and stock. Returns false if the product does not exist.</summary>
    Task<bool> UpdateAsync(Product product);

    /// <summary>Deactivates or reactivates a product. Returns false if it does not exist.</summary>
    Task<bool> SetActiveAsync(int id, bool isActive);
}
