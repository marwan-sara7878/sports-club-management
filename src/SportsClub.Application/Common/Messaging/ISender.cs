using SportsClub.Domain.Common;

namespace SportsClub.Application.Common.Messaging;

/// <summary>Sends a command or query to its handler, through the pipeline behaviors.</summary>
public interface ISender
{
    Task<TResult> Send<TResult>(IRequest<TResult> request, CancellationToken cancellationToken = default)
        where TResult : Result, IFailable<TResult>;
}
