using _4_Semester_Web_Shop.Extensions;
using _4th_Semester_Lib.Model;
using _4th_Semester_Lib.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace _4_Semester_Web_Shop.Pages;

[Authorize]
public class CheckoutModel : PageModel
{
    private readonly ICartService _cart;
    private readonly IOrderService _orders;

    public CheckoutModel(ICartService cart, IOrderService orders)
    {
        _cart = cart;
        _orders = orders;
    }

    public CartSummary Cart { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        var userId = User.GetUserId();
        if (userId is null) return Challenge();

        Cart = await _cart.GetCartAsync(userId.Value);

        if (Cart.Lines.Count == 0)
            return RedirectToPage("/Cart");

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var userId = User.GetUserId();
        if (userId is null) return Challenge();

        // Nothing from the form is used: the items and prices come from the
        // user's cart and the products table, on the server.
        var result = await _orders.CheckoutAsync(userId.Value);

        if (!result.Succeeded)
        {
            // Cart page already shows TempData["ErrorMessage"].
            TempData["ErrorMessage"] = string.Join(" ", result.Errors);
            return RedirectToPage("/Cart");
        }

        return RedirectToPage("/Orders/Receipt", new { id = result.OrderId });
    }
}
