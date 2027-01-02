namespace SportsClub.Domain.Common;

/// <summary>The outcome of an operation that returns a value when it succeeds.</summary>
public sealed class Result<T> : Result, IFailable<Result<T>>
{
    private readonly T? value;

    private Result(T? value, Error? error)
        : base(error) => this.value = value;

    public T Value => IsSuccess ? value! : throw new InvalidOperationException("A failed result has no value.");

    public static Result<T> Success(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new Result<T>(value, null);
    }

    public static new Result<T> Failure(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new Result<T>(default, error);
    }

    public static implicit operator Result<T>(T value) => Success(value);

    public static implicit operator Result<T>(Error error) => Failure(error);
}
