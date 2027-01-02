using System.Reflection;
using SportsClub.Application.Common.Messaging;
using SportsClub.Application.Common.Security;
using SportsClub.Application.Common.Validation;

namespace SportsClub.UnitTests;

/// <summary>The CQRS convention described in README.md.</summary>
public class ConventionTests
{
    private static readonly Assembly Application = typeof(SportsClub.Application.AssemblyMarker).Assembly;
    private static readonly Assembly Infrastructure = typeof(SportsClub.Infrastructure.DependencyInjection).Assembly;

    private static readonly Type[] Requests =
        [.. ConcreteTypes(Application, Infrastructure).Where(type => Implements(type, typeof(IRequest<>)))];

    [Fact]
    public void Every_command_and_query_has_exactly_one_handler()
    {
        var handled = ConcreteTypes(Application, Infrastructure)
            .SelectMany(type => Contracts(type, typeof(IRequestHandler<,>)))
            .Select(contract => contract.GetGenericArguments()[0])
            .ToList();

        Assert.NotEmpty(Requests);
        Assert.All(Requests, request => Assert.True(
            handled.Count(type => type == request) == 1, $"{request.Name} needs exactly one handler."));
    }

    [Fact]
    public void Commands_and_queries_live_in_application() =>
        Assert.All(Requests, request => Assert.Equal(Application, request.Assembly));

    [Fact]
    public void Every_request_is_either_a_command_or_a_query() =>
        Assert.All(Requests, request => Assert.True(
            IsCommand(request) ^ Implements(request, typeof(IQuery<>)),
            $"{request.Name} must be a command or a query."));

    [Fact]
    public void Command_handlers_live_in_application_and_query_handlers_in_infrastructure()
    {
        var handlers =
            from type in ConcreteTypes(Application, Infrastructure)
            from contract in Contracts(type, typeof(IRequestHandler<,>))
            select (Handler: type, Request: contract.GetGenericArguments()[0]);

        Assert.All(handlers, pair => Assert.Equal(
            IsCommand(pair.Request) ? Application : Infrastructure, pair.Handler.Assembly));
    }

    [Fact]
    public void Every_command_and_query_declares_who_may_run_it()
    {
        Assert.All(Requests, request => Assert.True(
            request.GetCustomAttributes<RequestAccessAttribute>(inherit: false).Count() == 1,
            $"{request.Name} needs exactly one of [RequiresPermission], [AnySignedInUser] or [AnonymousRequest]."));

        var required = Requests.SelectMany(request => request.GetCustomAttributes<RequiresPermissionAttribute>());
        Assert.All(required, attribute => Assert.True(
            Permissions.Exists(attribute.Permission), $"{attribute.Permission} is not in Permissions.All."));
    }

    [Fact]
    public void Validators_live_in_application() =>
        Assert.DoesNotContain(ConcreteTypes(Infrastructure), type => Implements(type, typeof(IValidator<>)));

    private static bool IsCommand(Type type) =>
        typeof(ICommand).IsAssignableFrom(type) || Implements(type, typeof(ICommand<>));

    private static IEnumerable<Type> ConcreteTypes(params Assembly[] assemblies) =>
        assemblies.SelectMany(assembly => assembly.GetTypes())
            .Where(type => type is { IsAbstract: false, IsInterface: false });

    private static IEnumerable<Type> Contracts(Type type, Type openInterface) =>
        type.GetInterfaces().Where(contract =>
            contract.IsGenericType && contract.GetGenericTypeDefinition() == openInterface);

    private static bool Implements(Type type, Type openInterface) => Contracts(type, openInterface).Any();
}
