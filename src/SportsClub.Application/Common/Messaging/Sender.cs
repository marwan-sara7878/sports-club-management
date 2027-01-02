using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using SportsClub.Application.Common.Security;
using SportsClub.Domain.Common;

namespace SportsClub.Application.Common.Messaging;

/// <summary>
/// Handles each request in its own DI scope. A Blazor Server circuit keeps one scope for as long as the page is
/// open, which is too long for a DbContext. Services that belong to the circuit are therefore not visible to handlers, so
/// the signed-in user is copied into the new scope here.
/// </summary>
internal sealed class Sender(
    IServiceScopeFactory scopeFactory, IAuthenticatedUserSource userSource, RequestUser callingUser) : ISender
{
    // One invoker per request type. The runtime request type is only known here, the handler needs it as a generic.
    private static readonly ConcurrentDictionary<(Type Request, Type Result), object> Invokers = new();

    public async Task<TResult> Send<TResult>(IRequest<TResult> request, CancellationToken cancellationToken = default)
        where TResult : Result, IFailable<TResult>
    {
        ArgumentNullException.ThrowIfNull(request);

        var invoker = (Invoker<TResult>)Invokers.GetOrAdd(
            (request.GetType(), typeof(TResult)),
            static key => Activator.CreateInstance(typeof(Invoker<,>).MakeGenericType(key.Request, key.Result))!);

        // A handler that sends another request is already in a scope that knows the user.
        var user = callingUser.User ?? await userSource.GetAsync();

        await using var scope = scopeFactory.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<RequestUser>().User = user;
        return await invoker.Invoke(request, scope.ServiceProvider, cancellationToken);
    }

    private abstract class Invoker<TResult>
        where TResult : Result, IFailable<TResult>
    {
        public abstract Task<TResult> Invoke(
            IRequest<TResult> request, IServiceProvider services, CancellationToken cancellationToken);
    }

    private sealed class Invoker<TRequest, TResult> : Invoker<TResult>
        where TRequest : IRequest<TResult>
        where TResult : Result, IFailable<TResult>
    {
        public override Task<TResult> Invoke(
            IRequest<TResult> request, IServiceProvider services, CancellationToken cancellationToken)
        {
            var typed = (TRequest)request;
            var handler = services.GetService<IRequestHandler<TRequest, TResult>>()
                ?? throw new InvalidOperationException($"No handler is registered for {typeof(TRequest).FullName}.");

            RequestHandlerDelegate<TResult> next = () => handler.Handle(typed, cancellationToken);

            foreach (var behavior in services.GetServices<IPipelineBehavior<TRequest, TResult>>().Reverse())
            {
                var inner = next;
                next = () => behavior.Handle(typed, inner, cancellationToken);
            }

            return next();
        }
    }
}
