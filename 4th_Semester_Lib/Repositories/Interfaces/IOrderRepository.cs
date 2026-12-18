using _4th_Semester_Lib.Model;

namespace _4th_Semester_Lib.Repositories.Interfaces;

public interface IOrderRepository
{
    /// <summary>
    /// Turns the user's cart into an order in ONE database transaction:
    /// lock and re-read prices and stock, create the order and items, decrease
    /// stock, empty the cart and write an audit entry. Either everything
    /// happens or nothing does.
    /// </summary>
    Task<PlaceOrderOutcome> PlaceOrderFromCartAsync(int userId);

    /// <summary>
    /// Returns the order with its items, but only if it belongs to the given user.
    /// Someone else's order id returns null, same as an id that does not exist.
    /// </summary>
    Task<Order?> GetOrderAsync(int userId, int orderId);

    /// <summary>The user's orders, newest first. One summary row per order (no items).</summary>
    Task<IReadOnlyList<OrderSummary>> GetOrdersForUserAsync(int userId);
}
