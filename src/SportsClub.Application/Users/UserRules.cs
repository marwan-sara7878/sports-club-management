using SportsClub.Application.Common.Security;
using SportsClub.Domain.Common;

namespace SportsClub.Application.Users;

/// <summary>
/// Stops a user from gaining access through account management. The general manager may do anything. Anyone else who
/// manages users may not change roles or permissions, and may only create or act on accounts that cannot do more than
/// they can themselves.
/// </summary>
internal static class UserRules
{
    public static readonly Error NotFound = Error.NotFound("users.not_found", "المستخدم غير موجود.");

    public static readonly Error GeneralManagerOnly = Error.Forbidden(
        "users.general_manager_only", "هذا الإجراء للمدير العام فقط.");

    public static readonly Error MorePowerful = Error.Forbidden(
        "users.more_access_than_you", "لا يمكنك التحكم في حساب لديه صلاحيات ليست لديك.");

    public static readonly Error OwnAccount = Error.Conflict(
        "users.own_account", "لا يمكنك تنفيذ هذا الإجراء على حسابك.");

    public static readonly Error LastGeneralManager = Error.Conflict(
        "users.last_general_manager", "لا يمكن إيقاف آخر مدير عام نشط أو تغيير دوره.");

    public static Error? CanCreate(ICurrentUser actor, string role)
    {
        if (actor.IsGeneralManager)
        {
            return null;
        }

        return role == Roles.GeneralManager
            ? GeneralManagerOnly
            : Covers(actor, role, new Dictionary<string, bool>()) ? null : MorePowerful;
    }

    public static Error? CanActOn(ICurrentUser actor, UserAccount target)
    {
        if (actor.IsGeneralManager)
        {
            return null;
        }

        return target.Role == Roles.GeneralManager
            ? GeneralManagerOnly
            : Covers(actor, target.Role, target.Overrides) ? null : MorePowerful;
    }

    public static async Task<bool> IsLastActiveGeneralManager(
        IUserAccounts accounts, UserAccount target, CancellationToken cancellationToken) =>
        target is { IsActive: true, Role: Roles.GeneralManager }
        && await accounts.CountActiveGeneralManagersAsync(cancellationToken) <= 1;

    private static bool Covers(ICurrentUser actor, string role, IReadOnlyDictionary<string, bool> overrides) =>
        Roles.EffectivePermissions(role, overrides).All(actor.Permissions.Contains);
}
