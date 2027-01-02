namespace SportsClub.Application.Common.Security;

/// <summary>Who the sign-in cookie says is calling. It is checked against the database on every request.</summary>
public sealed record AuthenticatedUser(string Id, string SecurityStamp);

/// <summary>Reads the signed-in user of the current HTTP request or Blazor circuit.</summary>
public interface IAuthenticatedUserSource
{
    ValueTask<AuthenticatedUser?> GetAsync();
}

/// <summary>Carries the user into the DI scope that <c>ISender</c> creates for a request.</summary>
public sealed class RequestUser
{
    public AuthenticatedUser? User { get; set; }
}

internal sealed class NoAuthenticatedUser : IAuthenticatedUserSource
{
    public ValueTask<AuthenticatedUser?> GetAsync() => ValueTask.FromResult<AuthenticatedUser?>(null);
}
