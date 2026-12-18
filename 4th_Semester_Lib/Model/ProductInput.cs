namespace _4th_Semester_Lib.Model;

/// <summary>The fields an admin can set when creating or editing a product.</summary>
public record ProductInput(string Name, string? Description, decimal Price, int StockQuantity);
