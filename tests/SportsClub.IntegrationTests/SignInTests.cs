using System.Net;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using SportsClub.Application.Account;
using SportsClub.Application.Common.Security;
using SportsClub.Application.Users;

namespace SportsClub.IntegrationTests;

public class SignInTests : FreshApplication
{
    private const string Failed = "تعذر تسجيل الدخول";

    public override Task InitializeAsync()
    {
        App.Settings["Security:MaxFailedSignIns"] = "3";
        App.Settings["Security:CircuitRevalidationSeconds"] = "1";
        return base.InitializeAsync();
    }

    [Fact]
    public async Task Signing_in_opens_the_application()
    {
        var user = await App.CreateUserAsync(Roles.Coach);
        var browser = App.Browser();

        var response = await browser.SignInAsync(user.UserName, user.Password);

        Assert.Equal("/", response.Target());
        var home = await browser.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, home.StatusCode);
        Assert.Contains("تسجيل الخروج", await home.TextAsync());
    }

    [Fact]
    public async Task Every_failed_sign_in_shows_the_same_message_and_signs_nobody_in()
    {
        var user = await App.CreateUserAsync(Roles.Coach);
        var disabled = await App.CreateUserAsync(Roles.Coach);
        var manager = await App.CreateUserAsync(Roles.GeneralManager);
        Assert.True((await App.SendAsAsync(manager, new SetUserActiveCommand(disabled.Id, false))).IsSuccess);

        foreach (var (name, password) in new[]
        {
            (user.UserName, Accounts.NewPassword()),
            ("nobody", user.Password),
            (disabled.UserName, disabled.Password),
            ("", "")
        })
        {
            var browser = App.Browser();
            var response = await browser.SignInAsync(name, password);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var html = await response.TextAsync();
            Assert.Contains(Failed, html);
            Assert.True(password.Length == 0 || !html.Contains(password), "The password was sent back.");
            Assert.StartsWith("/login", Path(await browser.GetAsync("/")));
        }
    }

    [Fact]
    public async Task Repeated_failures_lock_the_account_until_an_admin_unlocks_it()
    {
        var user = await App.CreateUserAsync(Roles.Coach);
        var manager = await App.CreateUserAsync(Roles.GeneralManager);
        for (var attempt = 0; attempt < 3; attempt++)
        {
            await App.Browser().SignInAsync(user.UserName, Accounts.NewPassword());
        }

        var locked = await App.Browser().SignInAsync(user.UserName, user.Password);

        Assert.Contains(Failed, await locked.TextAsync());
        var details = await App.SendAsAsync(manager, new GetUserQuery(user.Id));
        Assert.True(details.Value.IsLockedOut);

        Assert.True((await App.SendAsAsync(manager, new UnlockUserCommand(user.Id))).IsSuccess);
        Assert.Equal("/", (await App.Browser().SignInAsync(user.UserName, user.Password)).Target());
    }

    [Fact]
    public async Task Signing_out_ends_the_session()
    {
        var user = await App.CreateUserAsync(Roles.Coach);
        var browser = await App.SignedInBrowserAsync(user);

        // The same form the menu posts.
        var response = await browser.PostFormAsync("/logout", "logout");

        Assert.Equal("/login", response.Target());
        Assert.StartsWith("/login", Path(await browser.GetAsync("/")));
    }

    [Fact]
    public async Task Forms_without_an_antiforgery_token_are_rejected()
    {
        var user = await App.CreateUserAsync(Roles.Coach);
        var browser = await App.SignedInBrowserAsync(user);

        var signIn = await App.Browser().PostAsync("/login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["_handler"] = "login",
            ["Input.UserName"] = user.UserName,
            ["Input.Password"] = user.Password
        }));
        var signOut = await browser.PostAsync("/logout", new FormUrlEncodedContent(
            new Dictionary<string, string> { ["_handler"] = "logout" }));

        Assert.Equal(HttpStatusCode.BadRequest, signIn.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, signOut.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/")).StatusCode);
    }

    [Theory]
    [InlineData("/account/password", "/account/password")]
    [InlineData("https://example.com/", "/")]
    [InlineData("//example.com", "/")]
    [InlineData("/\\example.com", "/")]
    [InlineData("example.com", "/")]
    public async Task Only_a_local_return_address_is_followed(string returnUrl, string expected)
    {
        var user = await App.CreateUserAsync(Roles.Coach);

        var response = await App.Browser().SignInAsync(
            user.UserName, user.Password, $"/login?ReturnUrl={Uri.EscapeDataString(returnUrl)}");

        Assert.Equal(expected, response.Target());
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/users")]
    [InlineData("/users/some-id")]
    [InlineData("/account/password")]
    public async Task Anonymous_visitor_is_sent_to_sign_in(string page)
    {
        var target = (await App.Browser().GetAsync(page)).Target();

        Assert.StartsWith("/login?ReturnUrl=", target);
        Assert.Contains(Uri.EscapeDataString(page), target);
    }

    [Theory]
    [InlineData("/login", HttpStatusCode.OK)]
    [InlineData("/Error", HttpStatusCode.OK)]
    [InlineData("/not-found", HttpStatusCode.OK)]
    [InlineData("/health", HttpStatusCode.OK)]
    [InlineData("/app.css", HttpStatusCode.OK)]
    [InlineData("/_framework/blazor.web.js", HttpStatusCode.OK)]
    [InlineData("/no-such-page", HttpStatusCode.NotFound)]
    [InlineData("/register", HttpStatusCode.NotFound)]
    public async Task Anonymous_visitor_reaches_only_what_is_public(string path, HttpStatusCode expected) =>
        Assert.Equal(expected, (await App.Browser().GetAsync(path)).StatusCode);

    [Fact]
    public async Task Disabling_a_user_ends_their_open_session()
    {
        var user = await App.CreateUserAsync(Roles.GeneralManager);
        var manager = await App.CreateUserAsync(Roles.GeneralManager);
        var browser = await App.SignedInBrowserAsync(user);
        var circuit = await App.SessionAsync(user);
        Assert.True((await App.SendAsync(circuit, new GetUsersQuery())).IsSuccess);

        Assert.True((await App.SendAsAsync(manager, new SetUserActiveCommand(user.Id, false))).IsSuccess);

        Assert.StartsWith("/login", Path(await browser.GetAsync("/")));
        Assert.Equal("auth.not_signed_in", (await App.SendAsync(circuit, new GetUsersQuery())).Error.Code);

        // Enabling does not bring the old session back, but the user can sign in again.
        Assert.True((await App.SendAsAsync(manager, new SetUserActiveCommand(user.Id, true))).IsSuccess);
        Assert.True((await App.SendAsync(circuit, new GetUsersQuery())).IsFailure);
        Assert.Equal("/", (await App.Browser().SignInAsync(user.UserName, user.Password)).Target());
    }

    [Fact]
    public async Task An_open_page_is_signed_out_after_the_security_stamp_changes()
    {
        var user = await App.CreateUserAsync(Roles.Coach);
        var manager = await App.CreateUserAsync(Roles.GeneralManager);
        var session = await App.SessionAsync(user);
        await using var circuit = App.Services.CreateAsyncScope();
        var provider = circuit.ServiceProvider.GetRequiredService<AuthenticationStateProvider>();
        var signedOut = new TaskCompletionSource();
        provider.AuthenticationStateChanged += async task =>
        {
            if ((await task).User.Identity?.IsAuthenticated != true)
            {
                signedOut.TrySetResult();
            }
        };
        ((Microsoft.AspNetCore.Components.Authorization.IHostEnvironmentAuthenticationStateProvider)provider)
            .SetAuthenticationState(Task.FromResult(new AuthenticationState(session)));

        Assert.True((await App.SendAsAsync(manager, new ResetUserPasswordCommand(user.Id))).IsSuccess);

        await signedOut.Task.WaitAsync(TimeSpan.FromSeconds(15));
    }

    [Fact]
    public async Task A_temporary_password_must_be_changed_before_anything_else()
    {
        var user = await App.CreateUserAsync(Roles.GeneralManager, mustChangePassword: true);
        var browser = App.Browser();

        Assert.Equal("/account/password", (await browser.SignInAsync(user.UserName, user.Password)).Target());
        Assert.Equal("/account/password", (await browser.GetAsync("/")).Target());
        Assert.Equal("/account/password", (await browser.GetAsync("/users")).Target());
        var denied = await App.SendAsAsync(user, new GetUsersQuery());
        Assert.Equal("auth.password_change_required", denied.Error.Code);

        var chosen = Accounts.NewPassword();
        var changed = await ChangePassword(browser, user.Password, chosen);

        Assert.Equal("/", changed.Target());
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/users")).StatusCode);
        Assert.Contains(Failed, await (await App.Browser().SignInAsync(user.UserName, user.Password)).TextAsync());
        Assert.Equal("/", (await App.Browser().SignInAsync(user.UserName, chosen)).Target());
    }

    [Fact]
    public async Task Users_change_their_own_password_and_stay_signed_in()
    {
        var user = await App.CreateUserAsync(Roles.Coach);
        var browser = await App.SignedInBrowserAsync(user);
        var other = await App.SignedInBrowserAsync(user);

        var wrong = await ChangePassword(browser, Accounts.NewPassword(), Accounts.NewPassword());
        Assert.Contains("كلمة المرور الحالية غير صحيحة", await wrong.TextAsync());
        var weak = await ChangePassword(browser, user.Password, "short");
        Assert.Contains("كلمة المرور قصيرة", await weak.TextAsync());

        var changed = await ChangePassword(browser, user.Password, Accounts.NewPassword());

        Assert.Equal("/account/password?Changed=true", changed.Target());
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/")).StatusCode);
        Assert.StartsWith("/login", Path(await other.GetAsync("/")));
    }

    [Fact]
    public async Task Guessing_the_current_password_locks_the_account()
    {
        var user = await App.CreateUserAsync(Roles.Coach);
        for (var attempt = 0; attempt < 3; attempt++)
        {
            await App.SendAsAsync(user, new ChangeOwnPasswordCommand(Accounts.NewPassword(), Accounts.NewPassword()));
        }

        var result = await App.SendAsAsync(user, new ChangeOwnPasswordCommand(user.Password, Accounts.NewPassword()));

        Assert.Equal("account.wrong_password", result.Error.Code);
    }

    [Fact]
    public async Task Logs_hold_no_user_names_or_passwords()
    {
        var user = await App.CreateUserAsync(Roles.Coach);
        var wrong = Accounts.NewPassword();
        await App.Browser().SignInAsync(user.UserName, wrong);
        await App.SignedInBrowserAsync(user);

        Assert.NotEmpty(App.Logs.Lines);
        Assert.DoesNotContain(App.Logs.Lines, line =>
            line.Contains(user.UserName, StringComparison.OrdinalIgnoreCase)
            || line.Contains(user.Password) || line.Contains(wrong));
    }

    private static Task<HttpResponseMessage> ChangePassword(HttpClient browser, string current, string chosen) =>
        browser.PostFormAsync("/account/password", "change-password", new()
        {
            ["Input.Current"] = current,
            ["Input.New"] = chosen,
            ["Input.Confirm"] = chosen
        });

    private static string Path(HttpResponseMessage response) => response.Target();
}
