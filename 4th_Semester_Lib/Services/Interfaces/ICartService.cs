using _4th_Semester_Lib.Model;
using _4th_Semester_Lib.Services.Results;

namespace _4th_Semester_Lib.Services.Interfaces;

/// <summary>
/// Cart rules (story 4). The user id always comes from the logged-in user's
/// claims on the server, never from a form field.
/// </summary>
public interface ICartService
{
    Task<int> GetItemCountAsync(int userId);
    Task<CartSummary> GetCartAsync(int userId);

    /// <summary>Adds <paramref name="quantity"/> to what is already in the cart.</summary>
    Task<CartActionResult> AddItemAsync(int userId, int productId, int quantity);

    /// <summary>Sets the quantity of a product that is in the cart.</summary>
    Task<CartActionResult> UpdateQuantityAsync(int userId, int productId, int quantity);

    Task<CartActionResult> RemoveItemAsync(int userId, int productId);
}
