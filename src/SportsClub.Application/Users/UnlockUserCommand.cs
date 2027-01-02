using SportsClub.Application.Common.Messaging;
using SportsClub.Application.Common.Security;
using SportsClub.Domain.Common;

namespace SportsClub.Application.Users;

/// <summary>Ends the lock that repeated failed sign-ins put on an account.</summary>
[RequiresPermission(Permissions.ManageUsers)]
public sealed record UnlockUserCommand(string UserId) : ICommand;

internal sealed class UnlockUserHandler(IUserAccounts accounts, ICurrentUser actor)
    : ICommandHandler<UnlockUserCommand>
{
    public Task<Result> Handle(UnlockUserCommand command, CancellationToken cancellationToken) =>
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

                await accounts.UnlockAsync(target.Id);
                return Result.Success();
            },
            cancellationToken);
}
