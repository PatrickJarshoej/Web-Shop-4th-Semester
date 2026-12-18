using _4_Semester_Web_Shop.Extensions;
using _4_Semester_Web_Shop.Security;
using _4th_Semester_Lib.Model;
using _4th_Semester_Lib.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace _4_Semester_Web_Shop.Pages.Admin.Products;

// Protected twice: by this attribute and by the folder convention in Program.cs.
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public class IndexModel : PageModel
{
    private readonly IProductAdminService _admin;

    public IndexModel(IProductAdminService admin)
    {
        _admin = admin;
    }

    public IReadOnlyList<Product> Products { get; private set; } = Array.Empty<Product>();

    [TempData]
    public string? StatusMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync()
    {
        Products = await _admin.GetAllAsync();
    }

    public Task<IActionResult> OnPostDeactivateAsync(int id) => SetActiveAsync(id, false);

    public Task<IActionResult> OnPostReactivateAsync(int id) => SetActiveAsync(id, true);

    private async Task<IActionResult> SetActiveAsync(int id, bool isActive)
    {
        var adminId = User.GetUserId();
        if (adminId is null) return Challenge();

        var result = await _admin.SetActiveAsync(adminId.Value, id, isActive);

        // Role re-checked in the database by the service; the cookie alone is not trusted.
        if (result.Forbidden) return Forbid();

        if (result.Succeeded)
            StatusMessage = isActive ? "Product reactivated." : "Product deactivated.";
        else
            ErrorMessage = string.Join(" ", result.Errors);

        return RedirectToPage();
    }
}
