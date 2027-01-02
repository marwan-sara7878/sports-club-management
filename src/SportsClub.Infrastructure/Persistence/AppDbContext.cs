using Microsoft.EntityFrameworkCore;
using SportsClub.Application.Common.Persistence;

namespace SportsClub.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IUnitOfWork
{
    public const string Schema = "club";

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        // Each module adds its own IEntityTypeConfiguration classes, so a new module needs no change here.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
