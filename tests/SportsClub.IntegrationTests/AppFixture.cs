using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SportsClub.Infrastructure.Persistence;

namespace SportsClub.IntegrationTests;

/// <summary>Starts the application on a new database, runs every migration, and drops the database at the end.</summary>
public sealed class AppFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string ServerVariable = "SPORTSCLUB_TEST_DB";

    private readonly string connectionString = new SqlConnectionStringBuilder(
        Environment.GetEnvironmentVariable(ServerVariable)
            ?? throw new InvalidOperationException($"Set {ServerVariable}. See 'Run the tests' in README.md."))
    {
        InitialCatalog = $"sportsclub_test_{Guid.NewGuid():N}"
    }.ConnectionString;

    /// <summary>Extra configuration, to be filled before the application starts.</summary>
    public Dictionary<string, string> Settings { get; } = [];

    /// <summary>Everything the application logged.</summary>
    public LogCapture Logs { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Database", connectionString);
        foreach (var (key, value) in Settings)
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureLogging(logging => logging.AddProvider(Logs));
    }

    public AppDbContext CreateDbContext() =>
        Services.GetRequiredService<IDbContextFactory<AppDbContext>>().CreateDbContext();

    public async Task InitializeAsync()
    {
        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await using (var db = CreateDbContext())
        {
            await db.Database.EnsureDeletedAsync();
        }

        await base.DisposeAsync();
    }
}
