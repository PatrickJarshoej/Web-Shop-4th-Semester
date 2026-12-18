using _4th_Semester_Lib.Model;
using _4th_Semester_Lib.Repositories.Interfaces;
using _4th_Semester_Lib.Services.Interfaces;
using _4th_Semester_Lib.Services.Results;

namespace _4th_Semester_Lib.Services;

/// <summary>
/// Checkout (story 5). Payment is SIMULATED: no card details are requested,
/// sent or stored. The user id always comes from the login claims.
/// </summary>
public class OrderService : IOrderService
{
    private readonly IOrderRepository _orders;

    public OrderService(IOrderRepository orders)
    {
        _orders = orders;
    }

    public async Task<CheckoutResult> CheckoutAsync(int userId)
    {
        var outcome = await _orders.PlaceOrderFromCartAsync(userId);

        switch (outcome.Status)
        {
            case PlaceOrderStatus.Placed:
                return CheckoutResult.Success(outcome.OrderId!.Value);

            case PlaceOrderStatus.CartEmpty:
                return CheckoutResult.Failed(new[] { "Your cart is empty." });

            default:
                var messages = outcome.Problems.Select(p => p.Available > 0
                    ? $"{p.ProductName}: only {p.Available} left in stock. Please lower the quantity."
                    : $"{p.ProductName} is no longer available. Please remove it from your cart.");

                return CheckoutResult.Failed(messages);
        }
    }

    public Task<Order?> GetOrderAsync(int userId, int orderId) =>
        orderId < 1 ? Task.FromResult<Order?>(null) : _orders.GetOrderAsync(userId, orderId);

    public Task<IReadOnlyList<OrderSummary>> GetOrdersAsync(int userId) =>
        _orders.GetOrdersForUserAsync(userId);
}
