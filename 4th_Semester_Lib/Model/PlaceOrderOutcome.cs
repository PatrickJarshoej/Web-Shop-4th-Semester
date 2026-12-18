namespace _4th_Semester_Lib.Model;

public enum PlaceOrderStatus
{
    Placed,
    CartEmpty,
    StockProblem
}

/// <summary>A cart line that cannot be bought right now.</summary>
public record StockProblem(int ProductId, string ProductName, int Available);

/// <summary>What happened inside the checkout transaction.</summary>
public class PlaceOrderOutcome
{
    public PlaceOrderStatus Status { get; }
    public int? OrderId { get; }
    public IReadOnlyList<StockProblem> Problems { get; }

    private PlaceOrderOutcome(PlaceOrderStatus status, int? orderId, IReadOnlyList<StockProblem> problems)
    {
        Status = status;
        OrderId = orderId;
        Problems = problems;
    }

    public static PlaceOrderOutcome Placed(int orderId) =>
        new(PlaceOrderStatus.Placed, orderId, Array.Empty<StockProblem>());

    public static PlaceOrderOutcome CartEmpty() =>
        new(PlaceOrderStatus.CartEmpty, null, Array.Empty<StockProblem>());

    public static PlaceOrderOutcome StockProblems(IReadOnlyList<StockProblem> problems) =>
        new(PlaceOrderStatus.StockProblem, null, problems);
}
