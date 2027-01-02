using System.Net;
using Microsoft.EntityFrameworkCore;
using SportsClub.Application.Common.Security;
using SportsClub.Application.Users;

namespace SportsClub.IntegrationTests;

public class UserManagementTests : FreshApplication
{
    [Fact]
    public async Task Admin_creates_resets_and_disables_accounts()
    {
        var manager = await App.CreateUserAsync(Roles.GeneralManager);

        var created = await App.SendAsAsync(manager, new CreateUserCommand("new.user", "محمد التجريبي", Roles.Coach));

        var id = created.Value.Id;
        var account = await App.FindUserAsync(id);
        Assert.Equal("محمد التجريبي", account.DisplayName);
        Assert.True(account.MustChangePassword);
        var signIn = await App.Browser().SignInAsync("new.user", created.Value.TemporaryPassword);
        Assert.Equal("/account/password", signIn.Target());

        var reset = await App.SendAsAsync(manager, new ResetUserPasswordCommand(id));

        Assert.NotEqual(created.Value.TemporaryPassword, reset.Value);
        var old = await App.Browser().SignInAsync("new.user", created.Value.TemporaryPassword);
        Assert.Equal(HttpStatusCode.OK, old.StatusCode);
        Assert.Equal("/account/password", (await App.Browser().SignInAsync("new.user", reset.Value)).Target());

        Assert.True((await App.SendAsAsync(manager, new SetUserActiveCommand(id, false))).IsSuccess);
        Assert.Equal(HttpStatusCode.OK, (await App.Browser().SignInAsync("new.user", reset.Value)).StatusCode);

        var listed = (await App.SendAsAsync(manager, new GetUsersQuery())).Value.Single(user => user.Id == id);
        Assert.False(listed.IsActive);
    }

    [Fact]
    public async Task Account_input_is_checked()
    {
        var manager = await App.CreateUserAsync(Roles.GeneralManager);
        await App.SendAsAsync(manager, new CreateUserCommand("taken", "اسم", Roles.Coach));

        var duplicate = await App.SendAsAsync(manager, new CreateUserCommand("TAKEN", "اسم", Roles.Coach));
        var badName = await App.SendAsAsync(manager, new CreateUserCommand("has space", "اسم", Roles.Coach));
        var badRole = await App.SendAsAsync(manager, new CreateUserCommand("another", "اسم", "player"));

        Assert.Equal("users.duplicate_user_name", duplicate.Error.Code);
        Assert.Equal("users.invalid_user_name", badName.Error.Code);
        Assert.Equal("validation.failed", badRole.Error.Code);
    }

    [Fact]
    public async Task Users_without_the_permission_are_denied_on_the_server()
    {
        var coach = await App.CreateUserAsync(Roles.Coach);
        var manager = await App.CreateUserAsync(Roles.GeneralManager);

        var results = new[]
        {
            (await App.SendAsAsync(coach, new GetUsersQuery())).Error.Code,
            (await App.SendAsAsync(coach, new GetUserQuery(manager.Id))).Error.Code,
            (await App.SendAsAsync(coach, new CreateUserCommand("sneaky", "اسم", Roles.Coach))).Error.Code,
            (await App.SendAsAsync(coach, new SetUserActiveCommand(manager.Id, false))).Error.Code,
            (await App.SendAsAsync(coach, new UnlockUserCommand(manager.Id))).Error.Code,
            (await App.SendAsAsync(coach, new ResetUserPasswordCommand(manager.Id))).Error.Code,
            (await App.SendAsAsync(coach, new SetUserRoleCommand(coach.Id, Roles.GeneralManager))).Error.Code,
            (await App.SendAsAsync(coach, new SetUserPermissionsCommand(
                coach.Id, new Dictionary<string, bool> { [Permissions.ManageUsers] = true }))).Error.Code
        };

        Assert.All(results, code => Assert.Equal("auth.forbidden", code));

        var browser = await App.SignedInBrowserAsync(coach);
        var html = await (await browser.GetAsync("/users")).TextAsync();
        Assert.Contains("ليست لديك صلاحية", html);
        Assert.DoesNotContain("href=\"/users\"", html);
        Assert.DoesNotContain("مستخدم تجريبي</a>", html);
    }

    [Fact]
    public async Task User_screens_work_for_the_general_manager()
    {
        var manager = await App.CreateUserAsync(Roles.GeneralManager);
        var coach = await App.CreateUserAsync(Roles.Coach);
        var browser = await App.SignedInBrowserAsync(manager);

        var list = await (await browser.GetAsync("/users")).TextAsync();
        var edit = await (await browser.GetAsync($"/users/{coach.Id}")).TextAsync();

        Assert.Contains("href=\"/users\"", list);
        Assert.Contains(coach.UserName, list);
        Assert.Contains("حفظ الصلاحيات", edit);
        Assert.Contains("حفظ الدور", edit);
    }

    [Fact]
    public async Task General_manager_turns_permissions_on_and_off_during_a_session()
    {
        var manager = await App.CreateUserAsync(Roles.GeneralManager);
        var employee = await App.CreateUserAsync(Roles.AdminEmployee);
        var session = await App.SessionAsync(employee);
        Assert.True((await App.SendAsync(session, new GetUsersQuery())).IsFailure);

        await Set(manager, employee, true);
        Assert.True((await App.SendAsync(session, new GetUsersQuery())).IsSuccess);

        await Set(manager, employee, false);
        Assert.True((await App.SendAsync(session, new GetUsersQuery())).IsFailure);

        var details = await App.SendAsAsync(manager, new GetUserQuery(employee.Id));
        var state = details.Value.Permissions.Single(permission => permission.Name == Permissions.ManageUsers);
        Assert.Equal((false, false, false), (state.RoleDefault, state.Override, state.Effective));
    }

    [Fact]
    public async Task Role_change_takes_effect_at_once()
    {
        var manager = await App.CreateUserAsync(Roles.GeneralManager);
        var other = await App.CreateUserAsync(Roles.Coach);
        var session = await App.SessionAsync(other);

        Assert.True((await App.SendAsAsync(manager, new SetUserRoleCommand(other.Id, Roles.GeneralManager))).IsSuccess);

        Assert.True((await App.SendAsync(session, new GetUsersQuery())).IsSuccess);
    }

    [Fact]
    public async Task Managing_users_does_not_let_anyone_gain_access()
    {
        var manager = await App.CreateUserAsync(Roles.GeneralManager);
        var clerk = await App.CreateUserAsync(Roles.AdminEmployee);
        var accountant = await App.CreateUserAsync(Roles.Accountant);
        var coach = await App.CreateUserAsync(Roles.Coach);
        await Set(manager, clerk, true);

        // Roles and permissions are for the general manager only, including one's own.
        await Refused("users.general_manager_only", new SetUserRoleCommand(clerk.Id, Roles.GeneralManager));
        await Refused("users.general_manager_only", new SetUserRoleCommand(coach.Id, Roles.Accountant));
        await Refused("users.general_manager_only", new SetUserPermissionsCommand(
            clerk.Id, new Dictionary<string, bool> { [Permissions.ApproveRefunds] = true }));

        // Nor can the general manager's account be touched.
        await Refused("users.general_manager_only", new SetUserActiveCommand(manager.Id, false));
        await Refused("users.general_manager_only", new UnlockUserCommand(manager.Id));
        var reset = await App.SendAsAsync(clerk, new ResetUserPasswordCommand(manager.Id));
        Assert.Equal("users.general_manager_only", reset.Error.Code);
        var newManager = await App.SendAsAsync(clerk, new CreateUserCommand("boss", "اسم", Roles.GeneralManager));
        Assert.Equal("users.general_manager_only", newManager.Error.Code);

        // An account that can do more than the clerk would be a way to do it.
        var stronger = await App.SendAsAsync(clerk, new ResetUserPasswordCommand(accountant.Id));
        Assert.Equal("users.more_access_than_you", stronger.Error.Code);
        var newStronger = await App.SendAsAsync(clerk, new CreateUserCommand("money", "اسم", Roles.Accountant));
        Assert.Equal("users.more_access_than_you", newStronger.Error.Code);
        await Refused("users.more_access_than_you", new SetUserActiveCommand(accountant.Id, false));

        // Ordinary work is allowed.
        Assert.True((await App.SendAsAsync(clerk, new CreateUserCommand("trainer", "اسم", Roles.Coach))).IsSuccess);
        Assert.True((await App.SendAsAsync(clerk, new ResetUserPasswordCommand(coach.Id))).IsSuccess);
        Assert.Equal("users.own_account",
            (await App.SendAsAsync(clerk, new ResetUserPasswordCommand(clerk.Id))).Error.Code);

        async Task Refused(string code, Application.Common.Messaging.ICommand command) =>
            Assert.Equal(code, (await App.SendAsAsync(clerk, command)).Error.Code);
    }

    [Fact]
    public async Task The_last_active_general_manager_cannot_be_disabled_or_demoted()
    {
        var manager = await App.CreateUserAsync(Roles.GeneralManager);
        var second = await App.CreateUserAsync(Roles.GeneralManager);
        Assert.True((await App.SendAsAsync(manager, new SetUserActiveCommand(second.Id, false))).IsSuccess);

        var disable = await App.SendAsAsync(manager, new SetUserActiveCommand(manager.Id, false));
        var demote = await App.SendAsAsync(manager, new SetUserRoleCommand(manager.Id, Roles.Coach));

        Assert.Equal("users.last_general_manager", disable.Error.Code);
        Assert.Equal("users.last_general_manager", demote.Error.Code);
        var account = await App.FindUserAsync(manager.Id);
        Assert.Equal((true, Roles.GeneralManager), (account.IsActive, account.Role));

        // With another active one, a general manager may step down.
        Assert.True((await App.SendAsAsync(manager, new SetUserActiveCommand(second.Id, true))).IsSuccess);
        Assert.True((await App.SendAsAsync(manager, new SetUserRoleCommand(manager.Id, Roles.Coach))).IsSuccess);
    }

    [Fact]
    public async Task Two_general_managers_disabling_each_other_leave_one()
    {
        var first = await App.CreateUserAsync(Roles.GeneralManager);
        var second = await App.CreateUserAsync(Roles.GeneralManager);
        var firstSession = await App.SessionAsync(first);
        var secondSession = await App.SessionAsync(second);

        var results = await Task.WhenAll(
            App.SendAsync(firstSession, new SetUserActiveCommand(second.Id, false)),
            App.SendAsync(secondSession, new SetUserActiveCommand(first.Id, false)));

        Assert.Single(results, result => result.IsSuccess);
        await using var db = App.CreateDbContext();
        Assert.Equal(1, await db.Users.CountAsync(user => user.IsActive && user.Role == Roles.GeneralManager));
    }

    private async Task Set(TestUser manager, TestUser user, bool allowed) =>
        Assert.True((await App.SendAsAsync(manager, new SetUserPermissionsCommand(
            user.Id, new Dictionary<string, bool> { [Permissions.ManageUsers] = allowed }))).IsSuccess);
}
