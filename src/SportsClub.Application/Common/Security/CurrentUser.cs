namespace SportsClub.Application.Common.Security;

/// <summary>
/// The user running the current command or query, as loaded for it. Handlers of anonymous requests must not use it.
/// </summary>
public interface ICurrentUser
{
    string Id { get; }

    string DisplayName { get; }

    string Role { get; }

    bool MustChangePassword { get; }

    IReadOnlySet<string> Permissions { get; }

    bool IsGeneralManager => Role == Roles.GeneralManager;
}

internal sealed class CurrentUser : ICurrentUser
{
    private UserAccess? access;
    private IReadOnlySet<string>? permissions;

    public string Id => Access.Id;

    public string DisplayName => Access.DisplayName;

    public string Role => Access.Role;

    public bool MustChangePassword => Access.MustChangePassword;

    public IReadOnlySet<string> Permissions => permissions ??= Roles.EffectivePermissions(Role, Access.Overrides);

    private UserAccess Access => access ?? throw new InvalidOperationException("No user is signed in.");

    public void Set(UserAccess user)
    {
        access = user;
        permissions = null;
    }
}
