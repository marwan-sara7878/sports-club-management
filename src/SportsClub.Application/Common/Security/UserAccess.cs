namespace SportsClub.Application.Common.Security;

/// <summary>What the database says about a user at this moment.</summary>
public sealed record UserAccess(
    string Id,
    string DisplayName,
    string Role,
    bool IsActive,
    bool MustChangePassword,
    string SecurityStamp,
    IReadOnlyDictionary<string, bool> Overrides);

public interface IUserAccessReader
{
    Task<UserAccess?> FindAsync(string userId, CancellationToken cancellationToken);
}

internal sealed class NoUserAccessReader : IUserAccessReader
{
    public Task<UserAccess?> FindAsync(string userId, CancellationToken cancellationToken) =>
        Task.FromResult<UserAccess?>(null);
}
