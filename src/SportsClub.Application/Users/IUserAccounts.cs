using SportsClub.Domain.Common;

namespace SportsClub.Application.Users;

public sealed record UserAccount(
    string Id,
    string UserName,
    string DisplayName,
    string Role,
    bool IsActive,
    IReadOnlyDictionary<string, bool> Overrides);

public sealed record NewUserAccount(string Id, string TemporaryPassword);

/// <summary>Changes user accounts. Every change is saved at once.</summary>
public interface IUserAccounts
{
    /// <summary>
    /// Runs the work in one transaction, and only one such work at a time, so that a rule checked inside it still holds
    /// when the change is saved. A failed result undoes the changes.
    /// </summary>
    Task<TResult> ExclusiveAsync<TResult>(Func<Task<TResult>> work, CancellationToken cancellationToken)
        where TResult : Result;

    Task<UserAccount?> FindAsync(string id, CancellationToken cancellationToken);

    Task<int> CountActiveGeneralManagersAsync(CancellationToken cancellationToken);

    /// <summary>Creates an active account with a temporary password, which the result holds.</summary>
    Task<Result<NewUserAccount>> CreateAsync(string userName, string displayName, string role);

    Task SetActiveAsync(string id, bool active);

    Task UnlockAsync(string id);

    /// <summary>Replaces the password with a temporary one, returns it, and unlocks the account.</summary>
    Task<Result<string>> ResetPasswordAsync(string id);

    Task SetRoleAsync(string id, string role);

    Task SetOverridesAsync(
        string id, IReadOnlyDictionary<string, bool> overrides, CancellationToken cancellationToken);

    /// <summary>Changes the signed-in user's own password and renews their cookie.</summary>
    Task<Result> ChangePasswordAsync(string id, string currentPassword, string newPassword);
}
