namespace _4th_Semester_Lib.Services.Results;

public class ProductAdminResult
{
    public bool Succeeded { get; }

    /// <summary>True if the caller is not an admin (checked against the database, not the cookie).</summary>
    public bool Forbidden { get; }

    public int? ProductId { get; }
    public IReadOnlyList<string> Errors { get; }

    private ProductAdminResult(bool succeeded, bool forbidden, int? productId, IReadOnlyList<string> errors)
    {
        Succeeded = succeeded;
        Forbidden = forbidden;
        ProductId = productId;
        Errors = errors;
    }

    public static ProductAdminResult Success(int productId) =>
        new(true, false, productId, Array.Empty<string>());

    public static ProductAdminResult Invalid(IEnumerable<string> errors) =>
        new(false, false, null, errors.ToList());

    public static ProductAdminResult Denied() =>
        new(false, true, null, new[] { "You do not have permission to do this." });
}
