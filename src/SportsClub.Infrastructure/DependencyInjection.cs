using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SportsClub.Application;
using SportsClub.Application.Common.Persistence;
using SportsClub.Infrastructure.Identity;
using SportsClub.Infrastructure.Persistence;

namespace SportsClub.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "Database";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Connection string '{ConnectionStringName}' is not set. See 'Run it locally' in README.md.");
        }

        // A Blazor Server page stays open for a long time, so a context lives for one operation only. The factory also
        // registers AppDbContext as scoped, and ISender gives each command or query its own scope.
        services.AddDbContextFactory<AppDbContext>(options => options.UseSqlServer(
            connectionString,
            sqlServer => sqlServer.MigrationsHistoryTable("__ef_migrations_history", AppDbContext.Schema)));

        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<AppDbContext>());
        services.AddHandlersAndValidators(typeof(DependencyInjection).Assembly);
        services.AddClubIdentity(configuration);

        services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");

        return services;
    }
}
