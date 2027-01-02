using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SportsClub.Application;
using SportsClub.Application.Common.Messaging;
using SportsClub.Application.Common.Security;
using SportsClub.Application.Common.Validation;
using SportsClub.Domain.Common;

namespace SportsClub.UnitTests;

public class MessagingTests
{
    private readonly Journal journal = new();

    [Fact]
    public async Task Sends_a_command_to_its_handler()
    {
        await using var services = Build();

        var result = await Send(services, new Rename("new"));

        Assert.True(result.IsSuccess);
        Assert.Equal(["handler"], journal.Steps);
    }

    [Fact]
    public async Task Sends_a_command_that_returns_a_value()
    {
        await using var services = Build();

        var result = await Send(services, new Double(21));

        Assert.Equal(42, result.Value);
    }

    [Fact]
    public async Task Sends_a_query_to_its_handler()
    {
        await using var services = Build();

        var result = await Send(services, new GetScopeMarker());

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Invalid_command_returns_every_message_without_running_the_handler()
    {
        await using var services = Build();

        var result = await Send(services, new Rename(""));

        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal("validation.failed", result.Error.Code);
        Assert.Equal("الاسم مطلوب.\nالاسم قصير.", result.Error.Message);
        Assert.Empty(journal.Steps);
    }

    [Fact]
    public async Task Validation_failure_keeps_the_result_type_of_the_request()
    {
        await using var services = Build();

        var result = await Send(services, new Double(-1));

        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public async Task Behaviors_run_in_registration_order_around_the_handler()
    {
        await using var services = Build(collection => collection
            .AddTransient(typeof(IPipelineBehavior<,>), typeof(FirstBehavior<,>))
            .AddTransient(typeof(IPipelineBehavior<,>), typeof(SecondBehavior<,>)));

        await Send(services, new Rename("new"));

        Assert.Equal(["first in", "second in", "handler", "second out", "first out"], journal.Steps);
    }

    [Fact]
    public async Task Each_request_runs_in_a_new_scope_that_is_disposed_afterwards()
    {
        await using var services = Build();
        await using var circuit = services.CreateAsyncScope();
        var sender = circuit.ServiceProvider.GetRequiredService<ISender>();

        var first = (await sender.Send(new GetScopeMarker())).Value;
        var second = (await sender.Send(new GetScopeMarker())).Value;

        Assert.NotSame(first, second);
        Assert.NotSame(first, circuit.ServiceProvider.GetRequiredService<ScopeMarker>());
        Assert.True(first.Disposed);
        Assert.True(second.Disposed);
    }

    [Fact]
    public async Task Request_without_a_handler_throws_and_names_the_request()
    {
        await using var services = Build();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => Send(services, new Orphan()));

        Assert.Contains(nameof(Orphan), exception.Message);
    }

    [Fact]
    public async Task Log_has_the_name_outcome_and_error_code_but_no_request_contents()
    {
        await using var services = Build();

        await Send(services, new Rename("secret-value"));
        await Send(services, new Rename("x"));

        Assert.Collection(
            journal.Logs,
            line => Assert.StartsWith("Request Rename finished: Success", line),
            line => Assert.StartsWith("Request Rename finished: Failure validation.failed", line));
        Assert.DoesNotContain(journal.Logs, line => line.Contains("secret-value") || line.Contains("الاسم"));
    }

    [Fact]
    public async Task Exception_is_logged_without_its_message_and_passed_on()
    {
        await using var services = Build();

        await Assert.ThrowsAsync<NotSupportedException>(() => Send(services, new Explode()));

        var line = Assert.Single(journal.Logs);
        Assert.StartsWith("Request Explode finished: Exception", line);
        Assert.DoesNotContain("secret-value", line);
    }

    private ServiceProvider Build(Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton(journal);
        services.AddSingleton(typeof(ILogger<>), typeof(JournalLogger<>));
        services.AddScoped<ScopeMarker>();
        services.AddApplication();
        services.AddHandlersAndValidators(typeof(MessagingTests).Assembly);
        configure?.Invoke(services);
        return services.BuildServiceProvider(validateScopes: true);
    }

    private static async Task<TResult> Send<TResult>(ServiceProvider services, IRequest<TResult> request)
        where TResult : Result, IFailable<TResult>
    {
        await using var scope = services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(request);
    }

    private sealed class Journal
    {
        public List<string> Steps { get; } = [];

        public List<string> Logs { get; } = [];
    }

    private sealed class JournalLogger<T>(Journal journal) : ILogger<T>
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            journal.Logs.Add(formatter(state, exception) + exception);
    }

    private sealed class ScopeMarker : IDisposable
    {
        public bool Disposed { get; private set; }

        public void Dispose() => Disposed = true;
    }

    [AnonymousRequest]
    private sealed record Rename(string Name) : ICommand;

    private sealed class RenameHandler(Journal journal) : ICommandHandler<Rename>
    {
        public Task<Result> Handle(Rename request, CancellationToken cancellationToken)
        {
            journal.Steps.Add("handler");
            return Task.FromResult(Result.Success());
        }
    }

    private sealed class RenameRequiredValidator : IValidator<Rename>
    {
        public IEnumerable<string> Validate(Rename request) => request.Name.Length == 0 ? ["الاسم مطلوب."] : [];
    }

    private sealed class RenameLengthValidator : IValidator<Rename>
    {
        public IEnumerable<string> Validate(Rename request) => request.Name.Length < 2 ? ["الاسم قصير."] : [];
    }

    [AnonymousRequest]
    private sealed record Double(int Number) : ICommand<int>;

    private sealed class DoubleHandler : ICommandHandler<Double, int>
    {
        public Task<Result<int>> Handle(Double request, CancellationToken cancellationToken) =>
            Task.FromResult<Result<int>>(request.Number * 2);
    }

    private sealed class DoubleValidator : IValidator<Double>
    {
        public IEnumerable<string> Validate(Double request) => request.Number < 0 ? ["الرقم سالب."] : [];
    }

    [AnonymousRequest]
    private sealed record GetScopeMarker : IQuery<ScopeMarker>;

    private sealed class GetScopeMarkerHandler(ScopeMarker marker) : IQueryHandler<GetScopeMarker, ScopeMarker>
    {
        public Task<Result<ScopeMarker>> Handle(GetScopeMarker request, CancellationToken cancellationToken) =>
            Task.FromResult<Result<ScopeMarker>>(marker);
    }

    [AnonymousRequest]
    private sealed record Orphan : ICommand;

    [AnonymousRequest]
    private sealed record Explode : ICommand;

    private sealed class ExplodeHandler : ICommandHandler<Explode>
    {
        public Task<Result> Handle(Explode request, CancellationToken cancellationToken) =>
            throw new NotSupportedException("secret-value");
    }

    private abstract class JournalBehavior<TRequest, TResult>(Journal journal, string name)
        : IPipelineBehavior<TRequest, TResult>
        where TRequest : IRequest<TResult>
        where TResult : Result, IFailable<TResult>
    {
        public async Task<TResult> Handle(
            TRequest request, RequestHandlerDelegate<TResult> next, CancellationToken cancellationToken)
        {
            journal.Steps.Add($"{name} in");
            var result = await next();
            journal.Steps.Add($"{name} out");
            return result;
        }
    }

    private sealed class FirstBehavior<TRequest, TResult>(Journal journal)
        : JournalBehavior<TRequest, TResult>(journal, "first")
        where TRequest : IRequest<TResult>
        where TResult : Result, IFailable<TResult>;

    private sealed class SecondBehavior<TRequest, TResult>(Journal journal)
        : JournalBehavior<TRequest, TResult>(journal, "second")
        where TRequest : IRequest<TResult>
        where TResult : Result, IFailable<TResult>;
}
