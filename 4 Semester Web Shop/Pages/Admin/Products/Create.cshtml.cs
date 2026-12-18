using _4_Semester_Web_Shop.Extensions;
using _4_Semester_Web_Shop.Security;
using _4th_Semester_Lib.Model;
using _4th_Semester_Lib.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace _4_Semester_Web_Shop.Pages.Admin.Products;

[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public class CreateModel : PageModel
{
    private readonly IProductAdminService _admin;

    public CreateModel(IProductAdminService admin)
    {
        _admin = admin;
    }

    [BindProperty]
    public ProductForm Input { get; set; } = new();

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
            return Page();

        var adminId = User.GetUserId();
        if (adminId is null) return Challenge();

        var result = await _admin.CreateAsync(adminId.Value,
            new ProductInput(Input.Name, Input.Description, Input.Price, Input.StockQuantity));

        if (result.Forbidden) return Forbid();

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error);

            return Page();
        }

        TempData["StatusMessage"] = "Product created.";
        return RedirectToPage("Index");
    }
}
