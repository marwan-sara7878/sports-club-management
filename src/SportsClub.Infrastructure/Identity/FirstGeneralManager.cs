using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SportsClub.Application.Common.Security;
using SportsClub.Application.Users;
using SportsClub.Domain.Common;

namespace SportsClub.Infrastructure.Identity;

/// <summary>
/// Creates the first general manager from the <c>FirstGeneralManager</c> configuration section, only while there are no
/// users at all. The configured password must be changed at first sign-in.
/// </summary>
public sealed partial class FirstGeneralManager(
    IServiceScopeFactory scopeFactory, IConfiguration configuration, ILogger<FirstGeneralManager> logger)
    : IHostedService
{
    public const string Section = "FirstGeneralManager";

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            await CreateIfNoUsersAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not (ConfigurationException or OperationCanceledException))
        {
            // The database may be down or not migrated yet. The application still starts and /health reports it.
            LogSkipped(logger, exception.GetType().Name);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Returns whether an account was created.</summary>
    public async Task<bool> CreateIfNoUsersAsync(CancellationToken cancellationToken = default)
    {
        var userName = configuration[$"{Section}:UserName"]?.Trim();
        var password = configuration[$"{Section}:Password"];
        if (string.IsNullOrEmpty(userName) || string.IsNullOrEmpty(password))
        {
            return false;
        }

        var displayName = configuration[$"{Section}:DisplayName"]?.Trim();

        await using var scope = scopeFactory.CreateAsyncScope();
        var accounts = scope.ServiceProvider.GetRequiredService<IUserAccounts>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        var created = false;
        await accounts.ExclusiveAsync<Result>(
            async () =>
            {
                if (await users.Users.AnyAsync(cancellationToken))
                {
                    return Result.Success();
                }

                var result = await users.CreateAsync(
                    new AppUser
                    {
                        UserName = userName,
                        DisplayName = string.IsNullOrEmpty(displayName) ? "المدير العام" : displayName,
                        Role = Roles.GeneralManager,
                        MustChangePassword = true
                    },
                    password);

                if (!result.Succeeded)
                {
                    throw new ConfigurationException(
                        $"The first general manager cannot be created. Check the '{Section}' settings: "
                        + string.Join(", ", result.Errors.Select(error => error.Code)));
                }

                created = true;
                return Result.Success();
            },
            cancellationToken);

        if (created)
        {
            LogCreated(logger);
        }

        return created;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Created the first general manager account")]
    private static partial void LogCreated(ILogger logger);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Could not check for the first general manager ({ErrorType}). It is tried again at the next start")]
    private static partial void LogSkipped(ILogger logger, string errorType);

    private sealed class ConfigurationException(string message) : Exception(message);
}
