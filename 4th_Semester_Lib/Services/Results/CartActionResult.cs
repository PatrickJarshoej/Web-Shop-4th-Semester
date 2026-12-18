namespace _4th_Semester_Lib.Services.Results;

/// <summary>Outcome of a cart action. Expected failures (out of stock etc.) are returned, not thrown.</summary>
public class CartActionResult
{
    public bool Succeeded { get; }
    public string? Error { get; }

    private CartActionResult(bool succeeded, string? error)
    {
        Succeeded = succeeded;
        Error = error;
    }

    public static CartActionResult Success() => new(true, null);
    public static CartActionResult Failed(string error) => new(false, error);
}
