namespace _4th_Semester_Lib.Model;

/// <summary>One row in the order history: the order without its items.</summary>
public class OrderSummary
{
    public int Id { get; set; }
    public DateTime OrderDate { get; set; }      // UTC
    public string Status { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public int ItemCount { get; set; }           // sum of quantities
}
