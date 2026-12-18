using _4_Semester_Web_Shop.Extensions;
using _4th_Semester_Lib.Model;
using _4th_Semester_Lib.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace _4_Semester_Web_Shop.Pages;

// Anonymous visitors are sent to the login page and back here afterwards.
[Authorize]
public class CartModel : PageModel
{
    private readonly ICartService _cart;

    public CartModel(ICartService cart)
    {
        _cart = cart;
    }

    public CartSummary Cart { get; private set; } = new();

    [TempData]
    public string? StatusMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var userId = User.GetUserId();
        if (userId is null) return Challenge();

        Cart = await _cart.GetCartAsync(userId.Value);
        return Page();
    }

    public async Task<IActionResult> OnPostUpdateAsync(int productId, int quantity)
    {
        var userId = User.GetUserId();
        if (userId is null) return Challenge();

        var result = await _cart.UpdateQuantityAsync(userId.Value, productId, quantity);

        if (result.Succeeded)
            StatusMessage = "Cart updated.";
        else
            ErrorMessage = result.Error;

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRemoveAsync(int productId)
    {
        var userId = User.GetUserId();
        if (userId is null) return Challenge();

        await _cart.RemoveItemAsync(userId.Value, productId);
        StatusMessage = "Item removed.";

        return RedirectToPage();
    }
}
