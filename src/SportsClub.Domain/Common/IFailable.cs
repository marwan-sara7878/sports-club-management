namespace SportsClub.Domain.Common;

/// <summary>Lets generic code, such as validation, build a failed result of the exact type a handler returns.</summary>
public interface IFailable<TSelf>
    where TSelf : IFailable<TSelf>
{
    static abstract TSelf Failure(Error error);
}
