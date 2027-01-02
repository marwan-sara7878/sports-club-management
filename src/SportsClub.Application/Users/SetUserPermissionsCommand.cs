using SportsClub.Application.Common.Messaging;
using SportsClub.Application.Common.Security;
using SportsClub.Application.Common.Validation;
using SportsClub.Domain.Common;

namespace SportsClub.Application.Users;

/// <summary>
/// Replaces the user's own permission settings: <c>true</c> turns a permission on, <c>false</c> turns it off, and a
/// permission that is not listed follows the role.
/// </summary>
[RequiresPermission(Permissions.ManageUsers)]
public sealed record SetUserPermissionsCommand(string UserId, IReadOnlyDictionary<string, bool> Overrides) : ICommand;

internal sealed class SetUserPermissionsValidator : IValidator<SetUserPermissionsCommand>
{
    public IEnumerable<string> Validate(SetUserPermissionsCommand command) =>
        command.Overrides.Keys.All(Permissions.Exists) ? [] : ["صلاحية غير معروفة."];
}

internal sealed class SetUserPermissionsHandler(IUserAccounts accounts, ICurrentUser actor)
    : ICommandHandler<SetUserPermissionsCommand>
{
    private static readonly Error GeneralManagerHasAll = Error.Conflict(
        "users.general_manager_has_all", "المدير العام لديه كل الصلاحيات ولا يمكن تغييرها.");

    public Task<Result> Handle(SetUserPermissionsCommand command, CancellationToken cancellationToken) =>
        accounts.ExclusiveAsync<Result>(
            async () =>
            {
                if (!actor.IsGeneralManager)
                {
                    return UserRules.GeneralManagerOnly;
                }

                var target = await accounts.FindAsync(command.UserId, cancellationToken);
                if (target is null)
                {
                    return UserRules.NotFound;
                }

                if (target.Role == Roles.GeneralManager)
                {
                    return GeneralManagerHasAll;
                }

                await accounts.SetOverridesAsync(target.Id, command.Overrides, cancellationToken);
                return Result.Success();
            },
            cancellationToken);
}
