using SportsClub.Domain.Common;

namespace SportsClub.Application.Common.Messaging;

/// <summary>Runs the rest of the pipeline and then the handler.</summary>
public delegate Task<TResult> RequestHandlerDelegate<TResult>();

/// <summary>
/// A step around every handler. Behaviors run in the order they are registered in <c>AddApplication</c>:
/// the first one registered is the outermost.
/// </summary>
public interface IPipelineBehavior<in TRequest, TResult>
    where TRequest : IRequest<TResult>
    where TResult : Result, IFailable<TResult>
{
    Task<TResult> Handle(TRequest request, RequestHandlerDelegate<TResult> next, CancellationToken cancellationToken);
}
