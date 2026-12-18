using _4_Semester_Web_Shop.Extensions;
using _4th_Semester_Lib.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace _4_Semester_Web_Shop.ViewComponents;

/// <summary>
/// The cart link with the item count, shown in the navbar on every page.
/// Anonymous visitors have no cart, so they see 0.
/// </summary>
public class CartBadgeViewComponent : ViewComponent
{
    private readonly ICartService _cart;

    public CartBadgeViewComponent(ICartService cart)
    {
        _cart = cart;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var userId = UserClaimsPrincipal.GetUserId();
        var count = userId is null ? 0 : await _cart.GetItemCountAsync(userId.Value);

        return View(count);
    }
}
