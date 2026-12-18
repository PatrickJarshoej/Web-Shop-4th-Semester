namespace _4th_Semester_Lib.Security;

/// <summary>
/// Password rules. Values are read from appsettings.json (section "PasswordPolicy")
/// by the web project; the defaults are the fallback.
///
/// MaxLength matters for security too: hashing is deliberately expensive,
/// so accepting multi-megabyte "passwords" would let an attacker burn CPU and memory.
///
/// Note for the report: current NIST guidance (SP 800-63B) favours length and
/// breached-password checks over forced character composition. The Require* flags
/// let you choose; set them to false to follow that approach.
/// </summary>
public class PasswordPolicy
{
    public int MinLength { get; set; } = 12;
    public int MaxLength { get; set; } = 128;

    public bool RequireUppercase { get; set; } = true;
    public bool RequireLowercase { get; set; } = true;
    public bool RequireDigit { get; set; } = true;
    public bool RequireSpecialCharacter { get; set; } = true;
}