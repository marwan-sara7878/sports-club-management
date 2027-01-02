using SportsClub.Application.Common.Messaging;
using SportsClub.Application.Common.Security;
using SportsClub.Domain.Common;

namespace SportsClub.Application.Users;

/// <summary>Disables or enables an account. A disabled user is stopped at their next request.</summary>
[RequiresPermission(Permissions.ManageUsers)]
public sealed record SetUserActiveCommand(string UserId, bool Active) : ICommand;

internal sealed class SetUserActiveHandler(IUserAccounts accounts, ICurrentUser actor)
    : ICommandHandler<SetUserActiveCommand>
{
    public Task<Result> Handle(SetUserActiveCommand command, CancellationToken cancellationToken) =>
        accounts.ExclusiveAsync<Result>(
            async () =>
            {
                var target = await accounts.FindAsync(command.UserId, cancellationToken);
                if (target is null)
                {
                    return UserRules.NotFound;
                }

                if (UserRules.CanActOn(actor, target) is { } denied)
                {
                    return denied;
                }

                if (!command.Active
                    && await UserRules.IsLastActiveGeneralManager(accounts, target, cancellationToken))
                {
                    return UserRules.LastGeneralManager;
                }

                if (target.Id == actor.Id)
                {
                    return UserRules.OwnAccount;
                }

                await accounts.SetActiveAsync(target.Id, command.Active);
                return Result.Success();
            },
            cancellationToken);
}
