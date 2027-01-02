using Microsoft.Extensions.DependencyInjection;
using SportsClub.Application;
using SportsClub.Application.Common.Messaging;
using SportsClub.Application.Common.Security;
using SportsClub.Domain.Common;

namespace SportsClub.UnitTests;

public class AuthorizationTests
{
    private readonly Caller caller = new();

    [Theory]
    [InlineData(Roles.GeneralManager, true)]
    [InlineData(Roles.Accountant, true)]
    [InlineData(Roles.SportsActivityManager, true)]
    [InlineData(Roles.BranchManager, false)]
    [InlineData(Roles.AdminEmployee, false)]
    [InlineData(Roles.Coach, false)]
    public async Task Permission_follows_the_role(string role, bool allowed)
    {
        caller.SignIn(role);

        var result = await Send(new Approve());

        Assert.Equal(allowed, result.IsSuccess);
        Assert.Equal(allowed ? 1 : 0, caller.Handled);
    }

    [Fact]
    public async Task Denied_request_returns_forbidden_without_running_the_handler()
    {
        caller.SignIn(Roles.Coach);

        var result = await Send(new Approve());

        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
        Assert.Equal("auth.forbidden", result.Error.Code);
        Assert.Equal(0, caller.Handled);
    }

    [Fact]
    public async Task A_users_own_setting_can_turn_a_permission_on_or_off()
    {
        caller.SignIn(Roles.Coach, new() { [Permissions.ApproveRefunds] = true });
        Assert.True((await Send(new Approve())).IsSuccess);

        caller.SignIn(Roles.Accountant, new() { [Permissions.ApproveRefunds] = false });
        Assert.True((await Send(new Approve())).IsFailure);
    }

    [Fact]
    public async Task General_manager_has_every_permission_whatever_the_settings_say()
    {
        caller.SignIn(Roles.GeneralManager, new() { [Permissions.ApproveRefunds] = false });

        Assert.True((await Send(new Approve())).IsSuccess);
    }

    [Fact]
    public async Task A_permission_removed_during_a_session_stops_the_next_request()
    {
        caller.SignIn(Roles.Accountant);
        await using var services = Build();
        Assert.True((await Send(services, new Approve())).IsSuccess);

        caller.Access = caller.Access! with { Overrides = new Dictionary<string, bool> { [Permissions.ApproveRefunds] = false } };

        Assert.True((await Send(services, new Approve())).IsFailure);
    }

    [Fact]
    public async Task Undeclared_request_is_denied_even_to_the_general_manager()
    {
        caller.SignIn(Roles.GeneralManager);

        var result = await Send(new Undeclared());

        Assert.Equal("auth.forbidden", result.Error.Code);
        Assert.Equal(0, caller.Handled);
    }

    [Fact]
    public async Task Anonymous_caller_may_only_run_anonymous_requests()
    {
        Assert.Equal("auth.not_signed_in", (await Send(new Approve())).Error.Code);
        Assert.Equal("auth.not_signed_in", (await Send(new Look())).Error.Code);
        Assert.True((await Send(new Open())).IsSuccess);
        Assert.Equal(1, caller.Handled);
    }

    [Fact]
    public async Task Disabled_user_and_outdated_security_stamp_are_refused()
    {
        caller.SignIn(Roles.GeneralManager);
        caller.Access = caller.Access! with { IsActive = false };
        Assert.Equal("auth.not_signed_in", (await Send(new Look())).Error.Code);

        caller.SignIn(Roles.GeneralManager);
        caller.Access = caller.Access! with { SecurityStamp = "changed" };
        Assert.Equal("auth.not_signed_in", (await Send(new Look())).Error.Code);
        Assert.Equal(0, caller.Handled);
    }

    [Fact]
    public async Task Temporary_password_allows_only_what_says_so()
    {
        caller.SignIn(Roles.GeneralManager);
        caller.Access = caller.Access! with { MustChangePassword = true };

        Assert.Equal("auth.password_change_required", (await Send(new Look())).Error.Code);
        Assert.True((await Send(new ChangeIt())).IsSuccess);
    }

    [Fact]
    public async Task A_request_sent_by_a_handler_runs_as_the_same_user()
    {
        caller.SignIn(Roles.Accountant);

        var result = await Send(new Outer());

        Assert.True(result.IsSuccess);
        Assert.Equal(1, caller.Handled);
    }

    [Fact]
    public void Only_the_agreed_permissions_and_roles_exist()
    {
        Assert.Equal(4, Permissions.All.Count);
        Assert.Equal(6, Roles.All.Count);
        Assert.Empty(Roles.Find(Roles.Coach)!.DefaultPermissions);
        Assert.Empty(Roles.EffectivePermissions("unknown", new Dictionary<string, bool>()));
    }

    private async Task<Result> Send(IRequest<Result> request)
    {
        await using var services = Build();
        return await Send(services, request);
    }

    private static async Task<Result> Send(ServiceProvider services, IRequest<Result> request)
    {
        await using var scope = services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(request);
    }

    private ServiceProvider Build()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication();
        services.AddHandlersAndValidators(typeof(AuthorizationTests).Assembly);
        services.AddSingleton(caller);
        services.AddSingleton<IAuthenticatedUserSource>(caller);
        services.AddSingleton<IUserAccessReader>(caller);
        return services.BuildServiceProvider(validateScopes: true);
    }

    private sealed class Caller : IAuthenticatedUserSource, IUserAccessReader
    {
        public UserAccess? Access { get; set; }

        public int Handled { get; set; }

        public void SignIn(string role, Dictionary<string, bool>? overrides = null) =>
            Access = new UserAccess("1", "مستخدم", role, true, false, "stamp", overrides ?? []);

        public ValueTask<AuthenticatedUser?> GetAsync() =>
            ValueTask.FromResult(Access is null ? null : new AuthenticatedUser("1", "stamp"));

        public Task<UserAccess?> FindAsync(string userId, CancellationToken cancellationToken) =>
            Task.FromResult(Access);
    }

    [RequiresPermission(Permissions.ApproveRefunds)]
    private sealed record Approve : ICommand;

    [AnySignedInUser]
    private sealed record Look : ICommand;

    [AnonymousRequest]
    private sealed record Open : ICommand;

    [AnySignedInUser(DuringPasswordChange = true)]
    private sealed record ChangeIt : ICommand;

    private sealed record Undeclared : ICommand;

    [AnySignedInUser]
    private sealed record Outer : ICommand;

    private sealed class Counting(Caller caller)
        : ICommandHandler<Approve>, ICommandHandler<Look>, ICommandHandler<Open>, ICommandHandler<ChangeIt>,
            ICommandHandler<Undeclared>
    {
        public Task<Result> Handle(Approve request, CancellationToken cancellationToken) => Count();

        public Task<Result> Handle(Look request, CancellationToken cancellationToken) => Count();

        public Task<Result> Handle(Open request, CancellationToken cancellationToken) => Count();

        public Task<Result> Handle(ChangeIt request, CancellationToken cancellationToken) => Count();

        public Task<Result> Handle(Undeclared request, CancellationToken cancellationToken) => Count();

        private Task<Result> Count()
        {
            caller.Handled++;
            return Task.FromResult(Result.Success());
        }
    }

    private sealed class OuterHandler(ISender sender) : ICommandHandler<Outer>
    {
        public Task<Result> Handle(Outer request, CancellationToken cancellationToken) =>
            sender.Send(new Approve(), cancellationToken);
    }
}
