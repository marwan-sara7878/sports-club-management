using SportsClub.Application.Common.Messaging;
using SportsClub.Application.Common.Security;
using SportsClub.Domain.Common;

namespace SportsClub.Application.Users;

/// <summary>Returns a temporary password, which is not stored and cannot be shown again.</summary>
[RequiresPermission(Permissions.ManageUsers)]
public sealed record ResetUserPasswordCommand(string UserId) : ICommand<string>;

internal sealed class ResetUserPasswordHandler(IUserAccounts accounts, ICurrentUser actor)
    : ICommandHandler<ResetUserPasswordCommand, string>
{
    public Task<Result<string>> Handle(ResetUserPasswordCommand command, CancellationToken cancellationToken) =>
        accounts.ExclusiveAsync<Result<string>>(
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

                // One's own password is changed with the current one, not reset.
                return target.Id == actor.Id ? UserRules.OwnAccount : await accounts.ResetPasswordAsync(target.Id);
            },
            cancellationToken);
}
