using _4th_Semester_Lib.Model;

namespace _4th_Semester_Lib.Repositories.Interfaces;

/// <summary>
/// Cart data access. Every method takes the USER id and finds the cart through it,
/// so a caller can never touch another user's cart by passing a different cart id.
/// </summary>
public interface ICartRepository
{
    /// <summary>Returns the user's cart id, creating the cart on first use.</summary>
    Task<int> GetOrCreateCartIdAsync(int userId);

    /// <summary>The user's cart lines joined with current product data.</summary>
    Task<IReadOnlyList<CartLine>> GetLinesAsync(int userId);

    /// <summary>Total number of items (sum of quantities) in the user's cart.</summary>
    Task<int> GetItemCountAsync(int userId);

    /// <summary>Sets the quantity of a product in the cart to an absolute value (inserts the line if missing).</summary>
    Task SetItemQuantityAsync(int userId, int productId, int quantity);

    /// <summary>Removes a product from the user's cart. Returns false if it was not there.</summary>
    Task<bool> RemoveItemAsync(int userId, int productId);
}
