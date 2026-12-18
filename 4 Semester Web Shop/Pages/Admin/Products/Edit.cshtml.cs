using _4_Semester_Web_Shop.Extensions;
using _4_Semester_Web_Shop.Security;
using _4th_Semester_Lib.Model;
using _4th_Semester_Lib.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace _4_Semester_Web_Shop.Pages.Admin.Products;

[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public class EditModel : PageModel
{
    private readonly IProductAdminService _admin;

    public EditModel(IProductAdminService admin)
    {
        _admin = admin;
    }

    public int ProductId { get; private set; }
    public bool IsActive { get; private set; }

    [BindProperty]
    public ProductForm Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var product = await _admin.GetAsync(id);
        if (product is null) return NotFound();

        ProductId = product.Id;
        IsActive = product.IsActive;
        Input = new ProductForm
        {
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            StockQuantity = product.StockQuantity
        };

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        ProductId = id;

        if (!ModelState.IsValid)
            return Page();

        var adminId = User.GetUserId();
        if (adminId is null) return Challenge();

        var result = await _admin.UpdateAsync(adminId.Value, id,
            new ProductInput(Input.Name, Input.Description, Input.Price, Input.StockQuantity));

        if (result.Forbidden) return Forbid();

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error);

            return Page();
        }

        TempData["StatusMessage"] = "Product updated.";
        return RedirectToPage("Index");
    }
}
