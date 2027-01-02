using SportsClub.Application.Common.Messaging;
using SportsClub.Application.Common.Security;
using SportsClub.Domain.Common;

namespace SportsClub.Application.Account;

[AnonymousRequest]
public sealed record SignInCommand(string UserName, string Password) : ICommand<SignedIn>;

internal sealed class SignInCommandHandler(ISignInService signIn) : ICommandHandler<SignInCommand, SignedIn>
{
    /// <summary>The same for every failure, so it does not reveal which accounts exist or are locked.</summary>
    private static readonly Error Failed = Error.Failure(
        "auth.sign_in_failed", "تعذر تسجيل الدخول. تحقق من اسم المستخدم وكلمة المرور.");

    public async Task<Result<SignedIn>> Handle(SignInCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.UserName) || string.IsNullOrEmpty(command.Password))
        {
            return Failed;
        }

        var signedIn = await signIn.SignInAsync(command.UserName.Trim(), command.Password);
        return signedIn is null ? Failed : signedIn;
    }
}
