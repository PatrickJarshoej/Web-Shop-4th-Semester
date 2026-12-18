using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using _4th_Semester_Lib.Services.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace _4_Semester_Web_Shop.Pages.Account;

public class LoginModel : PageModel
{
    // One message for every failure (unknown user, wrong password, locked account),
    // so the page never reveals which accounts exist.
    private const string GenericLoginError =
        "Invalid login attempt, or the account is temporarily locked.";

    private readonly IUserService _userService;

    public LoginModel(IUserService userService)
    {
        _userService = userService;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    [TempData]
    public string? StatusMessage { get; set; }

    public IActionResult OnGet()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToPage("/Index");

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
            return Page();

        var result = await _userService.LoginAsync(Input.UsernameOrEmail, Input.Password);

        if (!result.Succeeded || result.User is null)
        {
            // TODO (story 10): log the failed attempt (identifier + IP, never the password).
            ModelState.AddModelError(string.Empty, GenericLoginError);
            return Page();
        }

        var user = result.User;

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Role, user.Role)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        // Session cookie (not persistent): it disappears when the browser closes.
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties { IsPersistent = false });

        // Open-redirect protection: only follow return URLs that point to this site.
        if (!string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl))
            return LocalRedirect(ReturnUrl);

        return RedirectToPage("/Index");
    }

    public class InputModel
    {
        [Required]
        [StringLength(254)]
        [Display(Name = "Username or email")]
        public string UsernameOrEmail { get; set; } = string.Empty;

        [Required]
        [StringLength(256)]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;
    }
}