using SportsClub.Application.Common.Messaging;
using SportsClub.Application.Common.Security;
using SportsClub.Domain.Common;

namespace SportsClub.Application.Account;

/// <summary>Anonymous on purpose: a session that is no longer valid must still be able to end itself.</summary>
[AnonymousRequest]
public sealed record SignOutCommand : ICommand;

internal sealed class SignOutCommandHandler(ISignInService signIn) : ICommandHandler<SignOutCommand>
{
    public async Task<Result> Handle(SignOutCommand command, CancellationToken cancellationToken)
    {
        await signIn.SignOutAsync();
        return Result.Success();
    }
}
