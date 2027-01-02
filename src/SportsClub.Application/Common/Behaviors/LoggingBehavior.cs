using System.Diagnostics;
using Microsoft.Extensions.Logging;
using SportsClub.Application.Common.Messaging;
using SportsClub.Domain.Common;

namespace SportsClub.Application.Common.Behaviors;

/// <summary>
/// Logs the request name, duration, outcome and error code. Requests can hold personal data, so never log
/// their contents, error messages or exception messages here.
/// </summary>
internal sealed partial class LoggingBehavior<TRequest, TResult>(ILogger<LoggingBehavior<TRequest, TResult>> logger)
    : IPipelineBehavior<TRequest, TResult>
    where TRequest : IRequest<TResult>
    where TResult : Result, IFailable<TResult>
{
    public async Task<TResult> Handle(
        TRequest request, RequestHandlerDelegate<TResult> next, CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        var outcome = "Exception";
        var errorCode = "-";

        try
        {
            var result = await next();
            outcome = result.IsSuccess ? "Success" : "Failure";
            errorCode = result.IsSuccess ? "-" : result.Error.Code;
            return result;
        }
        catch (OperationCanceledException)
        {
            outcome = "Cancelled";
            throw;
        }
        finally
        {
            var elapsed = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            LogRequest(logger, typeof(TRequest).Name, outcome, errorCode, elapsed);
        }
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Request {RequestName} finished: {Outcome} {ErrorCode} in {ElapsedMilliseconds:0.0} ms")]
    private static partial void LogRequest(
        ILogger logger, string requestName, string outcome, string errorCode, double elapsedMilliseconds);
}
