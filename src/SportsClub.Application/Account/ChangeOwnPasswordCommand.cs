using SportsClub.Application.Common.Messaging;
using SportsClub.Application.Common.Security;
using SportsClub.Application.Common.Validation;
using SportsClub.Application.Users;
using SportsClub.Domain.Common;

namespace SportsClub.Application.Account;

[AnySignedInUser(DuringPasswordChange = true)]
public sealed record ChangeOwnPasswordCommand(string CurrentPassword, string NewPassword) : ICommand;

internal sealed class ChangeOwnPasswordValidator : IValidator<ChangeOwnPasswordCommand>
{
    public IEnumerable<string> Validate(ChangeOwnPasswordCommand command)
    {
        if (string.IsNullOrEmpty(command.CurrentPassword))
        {
            yield return "كلمة المرور الحالية مطلوبة.";
        }

        if (string.IsNullOrEmpty(command.NewPassword))
        {
            yield return "كلمة المرور الجديدة مطلوبة.";
        }
        else if (command.NewPassword == command.CurrentPassword)
        {
            yield return "كلمة المرور الجديدة يجب أن تختلف عن الحالية.";
        }
    }
}

internal sealed class ChangeOwnPasswordHandler(IUserAccounts accounts, ICurrentUser currentUser)
    : ICommandHandler<ChangeOwnPasswordCommand>
{
    public Task<Result> Handle(ChangeOwnPasswordCommand command, CancellationToken cancellationToken) =>
        accounts.ChangePasswordAsync(currentUser.Id, command.CurrentPassword, command.NewPassword);
}
