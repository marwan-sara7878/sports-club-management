namespace SportsClub.Application.Common.Security;

/// <summary>
/// Says who may run a command or query. Every request has exactly one of the derived attributes; a request without one
/// is denied.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public abstract class RequestAccessAttribute : Attribute
{
    /// <summary>Whether a user who still has a temporary password may run it.</summary>
    public bool DuringPasswordChange { get; init; }
}

/// <summary>Only users who have the permission.</summary>
public sealed class RequiresPermissionAttribute(string permission) : RequestAccessAttribute
{
    public string Permission { get; } = permission;
}

/// <summary>Any signed-in, active user.</summary>
public sealed class AnySignedInUserAttribute : RequestAccessAttribute;

/// <summary>Anyone, signed in or not.</summary>
public sealed class AnonymousRequestAttribute : RequestAccessAttribute;
