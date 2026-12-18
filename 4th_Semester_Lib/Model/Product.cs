namespace _4th_Semester_Lib.Model;

/// <summary>Maps 1:1 to the Products table.</summary>
public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }      // UTC
    public DateTime? UpdatedAt { get; set; }     // UTC
}
