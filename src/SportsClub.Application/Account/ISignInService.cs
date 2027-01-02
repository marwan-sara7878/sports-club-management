namespace SportsClub.Application.Account;

/// <summary>Writes and removes the sign-in cookie. It works only during a plain HTTP request.</summary>
public interface ISignInService
{
    /// <summary>
    /// Returns nothing when sign-in fails, for whatever reason. A wrong password counts toward locking the account.
    /// </summary>
    Task<SignedIn?> SignInAsync(string userName, string password);

    Task SignOutAsync();
}

public sealed record SignedIn(bool MustChangePassword);
