namespace SportsClub.Application.Common.Security;

public static class SecurityClaims
{
    /// <summary>Present in the sign-in cookie while the user has a temporary password.</summary>
    public const string MustChangePassword = "club:must-change-password";
}
