using SportsClub.Application.Common.Messaging;
using SportsClub.Application.Common.Validation;
using SportsClub.Domain.Common;

namespace SportsClub.Application.Common.Behaviors;

/// <summary>Runs every validator of the request. Any problem stops the request before its handler.</summary>
internal sealed class ValidationBehavior<TRequest, TResult>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResult>
    where TRequest : IRequest<TResult>
    where TResult : Result, IFailable<TResult>
{
    public const string ErrorCode = "validation.failed";

    public Task<TResult> Handle(
        TRequest request, RequestHandlerDelegate<TResult> next, CancellationToken cancellationToken)
    {
        string[] problems = [.. validators.SelectMany(validator => validator.Validate(request))];

        return problems.Length == 0
            ? next()
            : Task.FromResult(TResult.Failure(Error.Validation(ErrorCode, string.Join('\n', problems))));
    }
}
