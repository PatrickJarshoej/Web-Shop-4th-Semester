namespace _4th_Semester_Lib.Model;

/// <summary>
/// One line in a cart, joined with the CURRENT product data. The price always
/// comes from the Products table, never from the browser.
/// </summary>
public class CartLine
{
    public int ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int StockQuantity { get; set; }
    public bool IsActive { get; set; }
    public int Quantity { get; set; }

    public decimal LineTotal => UnitPrice * Quantity;
}

/// <summary>A user's whole cart with calculated totals.</summary>
public class CartSummary
{
    public IReadOnlyList<CartLine> Lines { get; init; } = Array.Empty<CartLine>();

    public int TotalQuantity => Lines.Sum(l => l.Quantity);
    public decimal TotalPrice => Lines.Sum(l => l.LineTotal);
}
