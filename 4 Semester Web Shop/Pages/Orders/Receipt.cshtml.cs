using _4_Semester_Web_Shop.Extensions;
using _4th_Semester_Lib.Model;
using _4th_Semester_Lib.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace _4_Semester_Web_Shop.Pages.Orders;

[Authorize]
public class ReceiptModel : PageModel
{
    private readonly IOrderService _orders;

    public ReceiptModel(IOrderService orders)
    {
        _orders = orders;
    }

    public Order? Order { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var userId = User.GetUserId();
        if (userId is null) return Challenge();

        // The user id comes from the cookie, so someone else's order id
        // simply finds nothing. Same 404 as for an id that does not exist.
        Order = await _orders.GetOrderAsync(userId.Value, id);

        return Order is null ? NotFound() : Page();
    }
}
