using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SportsClub.Application.Common.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using SportsClub.Application.Common.Messaging;
using SportsClub.Application.Common.Persistence;
using SportsClub.Application.Status;
using SportsClub.Infrastructure.Persistence;

namespace SportsClub.IntegrationTests;

public class SystemStatusTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task Status_query_reaches_the_database()
    {
        await using var scope = app.Services.CreateAsyncScope();

        var result = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new GetSystemStatusQuery());

        Assert.True(result.Value.DatabaseReachable);
    }

    [Fact]
    public async Task Start_page_shows_that_the_database_is_connected()
    {
        var browser = await app.SignedInBrowserAsync(await app.CreateUserAsync(Roles.Coach));

        var html = await browser.GetStringAsync("/");

        Assert.Contains("قاعدة البيانات متصلة", WebUtility.HtmlDecode(html));
    }

    [Fact]
    public async Task Start_page_shows_that_the_database_cannot_be_reached()
    {
        // Nothing listens on port 1.
        // Checking a real sign-in needs the database, so this page request is signed in without it.
        await using var broken = app.WithWebHostBuilder(builder =>
        {
            builder.UseSetting(
                "ConnectionStrings:Database", "Server=tcp:localhost,1;Database=none;User ID=none;Connect Timeout=2");
            builder.ConfigureTestServices(services => services
                .AddAuthentication(options => options.DefaultAuthenticateScheme = SignedInWithoutDatabase.Scheme)
                .AddScheme<AuthenticationSchemeOptions, SignedInWithoutDatabase>(SignedInWithoutDatabase.Scheme, null));
        });

        var html = await broken.CreateClient().GetStringAsync("/");

        Assert.Contains("تعذر الاتصال بقاعدة البيانات", WebUtility.HtmlDecode(html));
    }

    [Fact]
    public async Task Unit_of_work_is_the_context_of_the_current_scope()
    {
        await using var first = app.Services.CreateAsyncScope();
        await using var second = app.Services.CreateAsyncScope();
        var context = first.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.Same(context, first.ServiceProvider.GetRequiredService<IUnitOfWork>());
        Assert.NotSame(context, second.ServiceProvider.GetRequiredService<IUnitOfWork>());
    }

    private sealed class SignedInWithoutDatabase(
        IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        public new const string Scheme = "SignedInWithoutDatabase";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "test")], Scheme));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(user, Scheme)));
        }
    }
}
