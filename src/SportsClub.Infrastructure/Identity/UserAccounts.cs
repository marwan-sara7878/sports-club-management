using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SportsClub.Application.Common.Security;
using SportsClub.Application.Users;
using SportsClub.Domain.Common;
using SportsClub.Infrastructure.Persistence;

namespace SportsClub.Infrastructure.Identity;

internal sealed class UserAccounts(
    AppDbContext db, SignInManager<AppUser> signInManager, IOptions<SecuritySettings> settings) : IUserAccounts
{
    // Without characters that are easily confused when a password is read out or copied by hand.
    private const string PasswordCharacters = "abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private UserManager<AppUser> Users => signInManager.UserManager;

    public async Task<TResult> ExclusiveAsync<TResult>(
        Func<Task<TResult>> work, CancellationToken cancellationToken)
        where TResult : Result
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Held until the transaction ends. A second change to accounts waits here, then sees the first one's result.
        await db.Database.ExecuteSqlAsync(
            $"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = N'club.user-accounts', @LockMode = N'Exclusive',
                @LockOwner = N'Transaction', @LockTimeout = 10000;
            IF @result < 0 THROW 50000, N'Could not lock user accounts.', 1;
            """,
            cancellationToken);

        var result = await work();
        if (result.IsSuccess)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return result;
    }

    public async Task<UserAccount?> FindAsync(string id, CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Id == id, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var overrides = await db.Set<UserPermission>()
            .AsNoTracking()
            .Where(permission => permission.UserId == id)
            .ToDictionaryAsync(permission => permission.Permission, permission => permission.IsAllowed,
                cancellationToken);

        return new UserAccount(
            user.Id, user.UserName!, user.DisplayName, user.Role, user.IsActive, overrides);
    }

    public Task<int> CountActiveGeneralManagersAsync(CancellationToken cancellationToken) =>
        db.Users.CountAsync(user => user.IsActive && user.Role == Roles.GeneralManager, cancellationToken);

    public async Task<Result<NewUserAccount>> CreateAsync(string userName, string displayName, string role)
    {
        var password = GeneratePassword();
        var user = new AppUser
        {
            UserName = userName,
            DisplayName = displayName,
            Role = role,
            MustChangePassword = true
        };

        var result = await Users.CreateAsync(user, password);
        return result.Succeeded ? new NewUserAccount(user.Id, password) : IdentityErrors.From(result);
    }

    public async Task SetActiveAsync(string id, bool active)
    {
        var user = await Require(id);
        user.IsActive = active;

        // A new stamp ends every session of the user. It also saves the change above.
        Ensure(await Users.UpdateSecurityStampAsync(user));
    }

    public async Task UnlockAsync(string id)
    {
        var user = await Require(id);
        Ensure(await Users.SetLockoutEndDateAsync(user, null));
        Ensure(await Users.ResetAccessFailedCountAsync(user));
    }

    public async Task<Result<string>> ResetPasswordAsync(string id)
    {
        var user = await Require(id);
        var password = GeneratePassword();

        user.MustChangePassword = true;
        Ensure(await Users.RemovePasswordAsync(user));
        var result = await Users.AddPasswordAsync(user, password);
        if (!result.Succeeded)
        {
            return IdentityErrors.From(result);
        }

        await UnlockAsync(id);
        return password;
    }

    public async Task SetRoleAsync(string id, string role)
    {
        var user = await Require(id);
        user.Role = role;
        Ensure(await Users.UpdateAsync(user));
    }

    public async Task SetOverridesAsync(
        string id, IReadOnlyDictionary<string, bool> overrides, CancellationToken cancellationToken)
    {
        var permissions = db.Set<UserPermission>();
        await permissions.Where(permission => permission.UserId == id).ExecuteDeleteAsync(cancellationToken);

        permissions.AddRange(overrides.Select(pair =>
            new UserPermission { UserId = id, Permission = pair.Key, IsAllowed = pair.Value }));
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<Result> ChangePasswordAsync(string id, string currentPassword, string newPassword)
    {
        var user = await Require(id);

        // Guessing the current password from an unattended session locks the account like guessing it at sign-in.
        if (await Users.IsLockedOutAsync(user))
        {
            return IdentityErrors.WrongPassword;
        }

        if (!await Users.CheckPasswordAsync(user, currentPassword))
        {
            Ensure(await Users.AccessFailedAsync(user));
            return IdentityErrors.WrongPassword;
        }

        var mustChange = user.MustChangePassword;
        user.MustChangePassword = false;
        var result = await Users.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!result.Succeeded)
        {
            user.MustChangePassword = mustChange;
            return IdentityErrors.From(result);
        }

        Ensure(await Users.ResetAccessFailedCountAsync(user));
        await signInManager.RefreshSignInAsync(user);
        return Result.Success();
    }

    private string GeneratePassword() =>
        RandomNumberGenerator.GetString(PasswordCharacters, Math.Max(16, settings.Value.PasswordMinLength));

    private async Task<AppUser> Require(string id) =>
        await Users.FindByIdAsync(id) ?? throw new InvalidOperationException("The user does not exist.");

    // The message holds Identity's error codes only, never a name or a password.
    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Identity failed: {string.Join(", ", result.Errors.Select(error => error.Code))}");
        }
    }
}
