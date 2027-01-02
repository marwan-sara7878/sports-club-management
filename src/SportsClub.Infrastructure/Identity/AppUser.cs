using Microsoft.AspNetCore.Identity;

namespace SportsClub.Infrastructure.Identity;

public sealed class AppUser : IdentityUser
{
    public string DisplayName { get; set; } = "";

    /// <summary>One of the names in <c>Roles</c>.</summary>
    public string Role { get; set; } = "";

    public bool IsActive { get; set; } = true;

    public bool MustChangePassword { get; set; }
}

/// <summary>A permission turned on or off for one user, whatever their role says.</summary>
public sealed class UserPermission
{
    public string UserId { get; set; } = "";

    public string Permission { get; set; } = "";

    public bool IsAllowed { get; set; }
}
