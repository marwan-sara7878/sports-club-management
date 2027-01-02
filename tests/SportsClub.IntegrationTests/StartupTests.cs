using System.Net;
using Microsoft.EntityFrameworkCore;
using SportsClub.Application.Common.Security;

namespace SportsClub.IntegrationTests;

public class StartupTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task All_migrations_are_applied_and_match_the_model()
    {
        await using var db = app.CreateDbContext();

        Assert.NotEmpty(await db.Database.GetAppliedMigrationsAsync());
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.False(db.Database.HasPendingModelChanges(), "The model changed without a new migration.");
    }

    [Fact]
    public async Task Health_check_reaches_the_database()
    {
        var response = await app.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Start_page_is_arabic_and_right_to_left()
    {
        var browser = await app.SignedInBrowserAsync(await app.CreateUserAsync(Roles.Coach));

        var html = await browser.GetStringAsync("/");

        Assert.Contains("<html lang=\"ar\" dir=\"rtl\">", html);
        Assert.Contains("أكاديمية عين مصر الرياضية", WebUtility.HtmlDecode(html));
    }

    [Fact]
    public async Task Sign_in_page_is_arabic_and_right_to_left()
    {
        var html = await app.CreateClient().GetStringAsync("/login");

        Assert.Contains("<html lang=\"ar\" dir=\"rtl\">", html);
        Assert.Contains("تسجيل الدخول", WebUtility.HtmlDecode(html));
    }

    [Fact]
    public async Task Unknown_page_returns_404()
    {
        var response = await app.CreateClient().GetAsync("/no-such-page");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
