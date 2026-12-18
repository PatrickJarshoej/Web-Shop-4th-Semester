using _4th_Semester_Lib.Model;
using _4th_Semester_Lib.Repositories.Interfaces;
using _4th_Semester_Lib.Services.Interfaces;
using _4th_Semester_Lib.Services.Results;

namespace _4th_Semester_Lib.Services;

/// <summary>
/// Validates everything the browser sends (product id, quantity) and takes
/// price and stock from the database. Checkout will re-check stock again,
/// because stock can change between adding to the cart and paying.
/// </summary>
public class CartService : ICartService
{
    private const int MaxQuantityPerLine = 99;   // must match CK_CartItems_Quantity

    private readonly ICartRepository _carts;
    private readonly IProductRepository _products;

    public CartService(ICartRepository carts, IProductRepository products)
    {
        _carts = carts;
        _products = products;
    }

    public Task<int> GetItemCountAsync(int userId) =>
        _carts.GetItemCountAsync(userId);

    public async Task<CartSummary> GetCartAsync(int userId) =>
        new CartSummary { Lines = await _carts.GetLinesAsync(userId) };

    public async Task<CartActionResult> AddItemAsync(int userId, int productId, int quantity)
    {
        if (quantity < 1 || quantity > MaxQuantityPerLine)
            return CartActionResult.Failed($"Quantity must be between 1 and {MaxQuantityPerLine}.");

        var product = await _products.GetActiveByIdAsync(productId);
        if (product is null)
            return CartActionResult.Failed("This product is not available.");

        if (product.StockQuantity < 1)
            return CartActionResult.Failed($"{product.Name} is out of stock.");

        var lines = await _carts.GetLinesAsync(userId);
        var alreadyInCart = lines.FirstOrDefault(l => l.ProductId == productId)?.Quantity ?? 0;

        var newQuantity = alreadyInCart + quantity;
        var limit = Math.Min(product.StockQuantity, MaxQuantityPerLine);

        if (newQuantity > limit)
        {
            return CartActionResult.Failed(alreadyInCart > 0
                ? $"You already have {alreadyInCart} in your cart. You can have at most {limit} of {product.Name}."
                : $"You can have at most {limit} of {product.Name}.");
        }

        await _carts.SetItemQuantityAsync(userId, productId, newQuantity);
        return CartActionResult.Success();
    }

    public async Task<CartActionResult> UpdateQuantityAsync(int userId, int productId, int quantity)
    {
        if (quantity < 1 || quantity > MaxQuantityPerLine)
            return CartActionResult.Failed($"Quantity must be between 1 and {MaxQuantityPerLine}.");

        var product = await _products.GetActiveByIdAsync(productId);
        if (product is null)
            return CartActionResult.Failed("This product is no longer available. You can remove it from your cart.");

        var limit = Math.Min(product.StockQuantity, MaxQuantityPerLine);
        if (quantity > limit)
            return CartActionResult.Failed($"You can have at most {limit} of {product.Name}.");

        await _carts.SetItemQuantityAsync(userId, productId, quantity);
        return CartActionResult.Success();
    }

    public async Task<CartActionResult> RemoveItemAsync(int userId, int productId)
    {
        await _carts.RemoveItemAsync(userId, productId);
        return CartActionResult.Success();
    }
}
