using SportsClub.Application.Common.Messaging;
using SportsClub.Application.Common.Security;
using SportsClub.Application.Common.Validation;
using SportsClub.Domain.Common;

namespace SportsClub.Application.Users;

[RequiresPermission(Permissions.ManageUsers)]
public sealed record SetUserRoleCommand(string UserId, string Role) : ICommand;

internal sealed class SetUserRoleValidator : IValidator<SetUserRoleCommand>
{
    public IEnumerable<string> Validate(SetUserRoleCommand command) =>
        Roles.Find(command.Role) is null ? ["اختر الدور."] : [];
}

internal sealed class SetUserRoleHandler(IUserAccounts accounts, ICurrentUser actor)
    : ICommandHandler<SetUserRoleCommand>
{
    public Task<Result> Handle(SetUserRoleCommand command, CancellationToken cancellationToken) =>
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

                if (command.Role != Roles.GeneralManager
                    && await UserRules.IsLastActiveGeneralManager(accounts, target, cancellationToken))
                {
                    return UserRules.LastGeneralManager;
                }

                await accounts.SetRoleAsync(target.Id, command.Role);

                // The general manager has everything; settings left over would come back after a later role change.
                if (command.Role == Roles.GeneralManager)
                {
                    await accounts.SetOverridesAsync(target.Id, new Dictionary<string, bool>(), cancellationToken);
                }

                return Result.Success();
            },
            cancellationToken);
}
