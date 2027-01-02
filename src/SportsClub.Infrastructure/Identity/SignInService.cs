using Microsoft.AspNetCore.Identity;
using SportsClub.Application.Account;

namespace SportsClub.Infrastructure.Identity;

internal sealed class SignInService(SignInManager<AppUser> signInManager) : ISignInService
{
    public async Task<SignedIn?> SignInAsync(string userName, string password)
    {
        var user = await signInManager.UserManager.FindByNameAsync(userName);
        if (user is null)
        {
            return null;
        }

        var result = await signInManager.PasswordSignInAsync(
            user, password, isPersistent: false, lockoutOnFailure: true);

        return result.Succeeded ? new SignedIn(user.MustChangePassword) : null;
    }

    public Task SignOutAsync() => signInManager.SignOutAsync();
}
