using _4th_Semester_Lib.Model;
using _4th_Semester_Lib.Services.Results;

namespace _4th_Semester_Lib.Services.Interfaces;

public interface IOrderService
{
    /// <summary>Buys everything in the user's cart (simulated payment).</summary>
    Task<CheckoutResult> CheckoutAsync(int userId);

    /// <summary>The receipt for one of the user's own orders, or null.</summary>
    Task<Order?> GetOrderAsync(int userId, int orderId);

    /// <summary>The user's own order history, newest first.</summary>
    Task<IReadOnlyList<OrderSummary>> GetOrdersAsync(int userId);
}
