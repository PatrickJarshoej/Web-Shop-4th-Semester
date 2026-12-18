namespace _4_Semester_Web_Shop.Security;

/// <summary>Policy names in one place, so pages and Program.cs never use loose strings.</summary>
public static class AuthorizationPolicies
{
    public const string AdminOnly = "AdminOnly";
}
