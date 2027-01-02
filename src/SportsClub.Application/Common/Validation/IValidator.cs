namespace SportsClub.Application.Common.Validation;

/// <summary>Checks a request before its handler runs. Rules that need stored data belong in the handler.</summary>
public interface IValidator<in TRequest>
{
    /// <summary>Returns one Arabic message for each problem, or nothing when the request is valid.</summary>
    IEnumerable<string> Validate(TRequest request);
}
