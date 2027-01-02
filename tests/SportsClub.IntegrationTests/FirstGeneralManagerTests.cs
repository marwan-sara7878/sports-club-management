using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SportsClub.Application.Common.Security;
using SportsClub.Infrastructure.Identity;

namespace SportsClub.IntegrationTests;

public class FirstGeneralManagerTests : FreshApplication
{
    private readonly string password = Accounts.NewPassword();

    public override Task InitializeAsync()
    {
        App.Settings["FirstGeneralManager:UserName"] = "first.manager";
        App.Settings["FirstGeneralManager:Password"] = password;
        return base.InitializeAsync();
    }

    [Fact]
    public async Task Is_created_once_and_must_change_the_password()
    {
        var seeder = App.Services.GetRequiredService<FirstGeneralManager>();

        Assert.True(await seeder.CreateIfNoUsersAsync());
        Assert.False(await seeder.CreateIfNoUsersAsync());

        await using var db = App.CreateDbContext();
        var user = await db.Users.SingleAsync();
        Assert.Equal(("first.manager", Roles.GeneralManager, true), (user.UserName, user.Role, user.MustChangePassword));
        var signIn = await App.Browser().SignInAsync("first.manager", password);
        Assert.Equal("/account/password", signIn.Target());
        Assert.DoesNotContain(App.Logs.Lines, line => line.Contains(password) || line.Contains("first.manager"));
    }

    [Fact]
    public async Task Is_created_when_the_application_starts()
    {
        await using var restarted = App.WithWebHostBuilder(_ => { });
        restarted.CreateClient();

        await using var db = App.CreateDbContext();
        Assert.Equal(1, await db.Users.CountAsync());
    }

    [Fact]
    public async Task Is_not_created_when_any_user_exists()
    {
        await App.CreateUserAsync(Roles.Coach);

        Assert.False(await App.Services.GetRequiredService<FirstGeneralManager>().CreateIfNoUsersAsync());
    }

    [Fact]
    public async Task A_password_that_breaks_the_rules_stops_the_start()
    {
        await using var restarted = App.WithWebHostBuilder(
            builder => builder.UseSetting("FirstGeneralManager:Password", "short"));

        var exception = Assert.ThrowsAny<Exception>(() => restarted.CreateClient());

        Assert.Contains("FirstGeneralManager", exception.ToString());
    }
}
