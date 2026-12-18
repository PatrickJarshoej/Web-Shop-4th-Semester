using _4_Semester_Web_Shop.Extensions;
using _4th_Semester_Lib.Model;
using _4th_Semester_Lib.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace _4_Semester_Web_Shop.Pages;

public class IndexModel : PageModel
{
    private readonly IProductService _products;
    private readonly ICartService _cart;

    public IndexModel(IProductService products, ICartService cart)
    {
        _products = products;
        _cart = cart;
    }

    public IReadOnlyList<Product> Products { get; private set; } = Array.Empty<Product>();

    [TempData]
    public string? StatusMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync()
    {
        Products = await _products.GetProductsAsync();
    }

    // Quick "add one" from the grid.
    public async Task<IActionResult> OnPostAddToCartAsync(int productId)
    {
        var userId = User.GetUserId();
        if (userId is null)
            return RedirectToPage("/Account/Login", new { ReturnUrl = Url.Page("/Index") });

        var result = await _cart.AddItemAsync(userId.Value, productId, 1);

        if (result.Succeeded)
            StatusMessage = "Added to your cart.";
        else
            ErrorMessage = result.Error;

        return RedirectToPage();
    }
}
