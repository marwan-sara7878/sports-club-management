using SportsClub.Application.Common.Messaging;
using SportsClub.Application.Common.Security;

namespace SportsClub.Application.Users;

[RequiresPermission(Permissions.ManageUsers)]
public sealed record GetUsersQuery : IQuery<UserRow[]>;

public sealed record UserRow(
    string Id, string UserName, string DisplayName, string Role, bool IsActive, bool IsLockedOut);

[RequiresPermission(Permissions.ManageUsers)]
public sealed record GetUserQuery(string UserId) : IQuery<UserDetails>;

/// <param name="Permissions">Each permission of the system and how it applies to this user.</param>
public sealed record UserDetails(
    string Id,
    string UserName,
    string DisplayName,
    string Role,
    bool IsActive,
    bool IsLockedOut,
    bool MustChangePassword,
    UserPermissionState[] Permissions);

/// <param name="Override">The user's own setting, or nothing when the role decides.</param>
public sealed record UserPermissionState(
    string Name, string Label, bool RoleDefault, bool? Override, bool Effective);
