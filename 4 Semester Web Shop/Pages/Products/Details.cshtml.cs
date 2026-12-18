using _4_Semester_Web_Shop.Extensions;
using _4th_Semester_Lib.Model;
using _4th_Semester_Lib.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace _4_Semester_Web_Shop.Pages.Products;

public class DetailsModel : PageModel
{
    private readonly IProductService _products;
    private readonly ICartService _cart;

    public DetailsModel(IProductService products, ICartService cart)
    {
        _products = products;
        _cart = cart;
    }

    public Product? Product { get; private set; }

    [TempData]
    public string? StatusMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        Product = await _products.GetProductAsync(id);
        return Product is null ? NotFound() : Page();
    }

    // Add one or more of this product. The quantity is validated again in CartService.
    public async Task<IActionResult> OnPostAddToCartAsync(int id, int quantity)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return RedirectToPage("/Account/Login",
                new { ReturnUrl = Url.Page("/Products/Details", new { id }) });
        }

        var result = await _cart.AddItemAsync(userId.Value, id, quantity);

        if (result.Succeeded)
            StatusMessage = quantity == 1 ? "Added to your cart." : $"Added {quantity} to your cart.";
        else
            ErrorMessage = result.Error;

        return RedirectToPage(new { id });
    }
}
