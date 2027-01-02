namespace SportsClub.Domain.Common;

/// <summary>The outcome of an operation that has no value to return.</summary>
public class Result : IFailable<Result>
{
    private readonly Error? error;

    protected Result(Error? error) => this.error = error;

    public bool IsSuccess => error is null;

    public bool IsFailure => !IsSuccess;

    public Error Error => error ?? throw new InvalidOperationException("A successful result has no error.");

    public static Result Success() => new((Error?)null);

    public static Result Failure(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new Result(error);
    }

    public static implicit operator Result(Error error) => Failure(error);
}
