using System.Security.Claims;

namespace _4_Semester_Web_Shop.Extensions;

public static class UserClaimsExtensions
{
    /// <summary>
    /// The logged-in user's id from the auth cookie claims (set in Login),
    /// or null if nobody is logged in. Always use this on the server;
    /// never accept a user id from a form or query string.
    /// </summary>
    public static int? GetUserId(this ClaimsPrincipal user)
    {
        var value = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(value, out var id) ? id : null;
    }
}
