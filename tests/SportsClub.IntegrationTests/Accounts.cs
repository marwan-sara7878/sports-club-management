using System.Net;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SportsClub.Application.Common.Messaging;
using SportsClub.Domain.Common;
using SportsClub.Infrastructure.Identity;

namespace SportsClub.IntegrationTests;

/// <summary>Made-up users and the ways to act as them.</summary>
internal static partial class Accounts
{
    public static string NewPassword() => $"pw-{Guid.NewGuid():N}";

    public static async Task<TestUser> CreateUserAsync(
        this AppFixture app, string role, bool mustChangePassword = false)
    {
        var password = NewPassword();
        var user = new AppUser
        {
            UserName = $"user{Guid.NewGuid():N}"[..20],
            DisplayName = "مستخدم تجريبي",
            Role = role,
            MustChangePassword = mustChangePassword
        };

        await using var scope = app.Services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>()
            .CreateAsync(user, password);
        Assert.True(result.Succeeded);

        return new TestUser(user.Id, user.UserName, password);
    }

    public static async Task<AppUser> FindUserAsync(this AppFixture app, string id)
    {
        await using var scope = app.Services.CreateAsyncScope();
        return (await scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>().FindByIdAsync(id))!;
    }

    /// <summary>What the cookie of a sign-in made now would hold. Keep it to act as a session that is already open.</summary>
    public static async Task<ClaimsPrincipal> SessionAsync(this AppFixture app, TestUser user)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var signIn = scope.ServiceProvider.GetRequiredService<SignInManager<AppUser>>();
        return await signIn.CreateUserPrincipalAsync((await signIn.UserManager.FindByIdAsync(user.Id))!);
    }

    /// <summary>Sends the request the way a page in an open circuit does.</summary>
    public static async Task<TResult> SendAsync<TResult>(
        this AppFixture app, ClaimsPrincipal session, IRequest<TResult> request)
        where TResult : Result, IFailable<TResult>
    {
        await using var circuit = app.Services.CreateAsyncScope();
        var state = circuit.ServiceProvider.GetRequiredService<AuthenticationStateProvider>();
        ((Microsoft.AspNetCore.Components.Authorization.IHostEnvironmentAuthenticationStateProvider)state)
            .SetAuthenticationState(Task.FromResult(new AuthenticationState(session)));

        return await circuit.ServiceProvider.GetRequiredService<ISender>().Send(request);
    }

    public static async Task<TResult> SendAsAsync<TResult>(
        this AppFixture app, TestUser user, IRequest<TResult> request)
        where TResult : Result, IFailable<TResult> =>
        await app.SendAsync(await app.SessionAsync(user), request);

    public static HttpClient Browser(this AppFixture app) => app.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        BaseAddress = new Uri("https://localhost")
    });

    /// <summary>Opens the page, then posts its form with the antiforgery token, as a browser would.</summary>
    public static async Task<HttpResponseMessage> PostFormAsync(
        this HttpClient browser, string path, string handler, Dictionary<string, string>? fields = null)
    {
        var page = await browser.GetAsync(path);
        var token = AntiforgeryToken().Match(await page.Content.ReadAsStringAsync());
        Assert.True(token.Success, $"No antiforgery token on {path} ({page.StatusCode}).");

        var form = new Dictionary<string, string>(fields ?? [])
        {
            ["_handler"] = handler,
            ["__RequestVerificationToken"] = WebUtility.HtmlDecode(token.Groups[1].Value)
        };

        return await browser.PostAsync(path, new FormUrlEncodedContent(form));
    }

    public static Task<HttpResponseMessage> SignInAsync(
        this HttpClient browser, string userName, string password, string path = "/login") =>
        browser.PostFormAsync(path, "login", new() { ["Input.UserName"] = userName, ["Input.Password"] = password });

    public static async Task<HttpClient> SignedInBrowserAsync(this AppFixture app, TestUser user)
    {
        var browser = app.Browser();
        var response = await browser.SignInAsync(user.UserName, user.Password);
        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        return browser;
    }

    public static async Task<string> TextAsync(this HttpResponseMessage response) =>
        WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

    /// <summary>The path a redirect points at.</summary>
    public static string Target(this HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        var location = response.Headers.Location!;
        return location.IsAbsoluteUri ? location.PathAndQuery : location.OriginalString;
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" value=\"([^\"]+)\"")]
    private static partial Regex AntiforgeryToken();
}

internal sealed record TestUser(string Id, string UserName, string Password);

/// <summary>Gives each test its own application and database.</summary>
public abstract class FreshApplication : IAsyncLifetime
{
    protected AppFixture App { get; } = new();

    public virtual Task InitializeAsync() => App.InitializeAsync();

    public Task DisposeAsync() => ((IAsyncLifetime)App).DisposeAsync();
}
