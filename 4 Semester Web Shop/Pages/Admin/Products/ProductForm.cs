using System.ComponentModel.DataAnnotations;

namespace _4_Semester_Web_Shop.Pages.Admin.Products;

/// <summary>
/// Form fields shared by the Create and Edit pages. The attributes give quick
/// feedback; the real validation is repeated in ProductAdminService.
/// </summary>
public class ProductForm
{
    [Required]
    [StringLength(100)]
    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    [Range(0, 99999999.99)]
    [Display(Name = "Price")]
    public decimal Price { get; set; }

    [Range(0, 1000000)]
    [Display(Name = "Stock quantity")]
    public int StockQuantity { get; set; }
}
