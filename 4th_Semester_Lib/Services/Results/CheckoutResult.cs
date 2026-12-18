namespace _4th_Semester_Lib.Services.Results;

public class CheckoutResult
{
    public bool Succeeded { get; }
    public int? OrderId { get; }
    public IReadOnlyList<string> Errors { get; }

    private CheckoutResult(bool succeeded, int? orderId, IReadOnlyList<string> errors)
    {
        Succeeded = succeeded;
        OrderId = orderId;
        Errors = errors;
    }

    public static CheckoutResult Success(int orderId) => new(true, orderId, Array.Empty<string>());
    public static CheckoutResult Failed(IEnumerable<string> errors) => new(false, null, errors.ToList());
}
