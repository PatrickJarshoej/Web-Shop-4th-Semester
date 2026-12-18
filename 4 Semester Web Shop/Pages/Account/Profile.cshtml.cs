using System.ComponentModel.DataAnnotations;
using _4_Semester_Web_Shop.Extensions;
using _4th_Semester_Lib.Model;
using _4th_Semester_Lib.Services.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace _4_Semester_Web_Shop.Pages.Account;

[Authorize]
public class ProfileModel : PageModel
{
    private readonly IUserService _users;
    private readonly IOrderService _orders;

    public ProfileModel(IUserService users, IOrderService orders)
    {
        _users = users;
        _orders = orders;
    }

    public UserProfile? Profile { get; private set; }

    public IReadOnlyList<OrderSummary> Orders { get; private set; } = Array.Empty<OrderSummary>();

    [BindProperty]
    public PasswordInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        var userId = User.GetUserId();
        if (userId is null) return Challenge();

        return await LoadAsync(userId.Value);
    }

    public async Task<IActionResult> OnPostChangePasswordAsync()
    {
        var userId = User.GetUserId();
        if (userId is null) return Challenge();

        if (!ModelState.IsValid)
            return await LoadAsync(userId.Value);

        // The user id comes from the login cookie, so only your own password can be changed.
        // The service requires the current password and applies the password policy.
        var result = await _users.ChangePasswordAsync(userId.Value, Input.CurrentPassword, Input.NewPassword);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error);

            return await LoadAsync(userId.Value);
        }

        // Log out and ask for the new password. (Other sessions stay valid until
        // a SecurityStamp is added: see the TODO in UserService.ChangePasswordAsync.)
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["StatusMessage"] = "Your password has been changed. Please log in again.";

        return RedirectToPage("/Account/Login");
    }

    // Loads the account info and the order history. Both are filtered by the
    // logged-in user's id on the server (and in the SQL).
    private async Task<IActionResult> LoadAsync(int userId)
    {
        Profile = await _users.GetProfileAsync(userId);

        if (Profile is null)
            return Challenge();

        Orders = await _orders.GetOrdersAsync(userId);
        return Page();
    }

    public class PasswordInput
    {
        [Required]
        [StringLength(256)]
        [DataType(DataType.Password)]
        [Display(Name = "Current password")]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required]
        [StringLength(256)]   // coarse guard only; the policy is enforced in UserService
        [DataType(DataType.Password)]
        [Display(Name = "New password")]
        public string NewPassword { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [Compare(nameof(NewPassword), ErrorMessage = "The passwords do not match.")]
        [Display(Name = "Confirm new password")]
        public string ConfirmNewPassword { get; set; } = string.Empty;
    }
}
