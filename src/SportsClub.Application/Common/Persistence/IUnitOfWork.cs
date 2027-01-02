namespace SportsClub.Application.Common.Persistence;

/// <summary>Saves, in one transaction, everything a command changed through the persistence interfaces.</summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
