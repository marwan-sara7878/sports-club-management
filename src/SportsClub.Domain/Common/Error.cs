namespace SportsClub.Domain.Common;

public enum ErrorType
{
    Failure,
    Validation,
    NotFound,
    Conflict,
    Forbidden
}

/// <summary>An expected failure.</summary>
/// <param name="Code">Stable English identifier, safe to log. It never contains data from the request.</param>
/// <param name="Message">Arabic text that can be shown to the user.</param>
/// <param name="Type">What kind of failure it is.</param>
public sealed record Error(string Code, string Message, ErrorType Type)
{
    public static Error Failure(string code, string message) => new(code, message, ErrorType.Failure);

    public static Error Validation(string code, string message) => new(code, message, ErrorType.Validation);

    public static Error NotFound(string code, string message) => new(code, message, ErrorType.NotFound);

    public static Error Conflict(string code, string message) => new(code, message, ErrorType.Conflict);

    public static Error Forbidden(string code, string message) => new(code, message, ErrorType.Forbidden);
}
