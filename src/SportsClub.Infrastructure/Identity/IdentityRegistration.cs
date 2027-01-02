using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SportsClub.Application.Account;
using SportsClub.Application.Common.Security;
using SportsClub.Application.Users;
using SportsClub.Infrastructure.Persistence;

namespace SportsClub.Infrastructure.Identity;

internal static class IdentityRegistration
{
    /// <summary>Accounts, passwords and lockout. The web project adds the cookie.</summary>
    public static IServiceCollection AddClubIdentity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<SecuritySettings>()
            .Bind(configuration.GetSection(SecuritySettings.Section))
            .Validate(settings => settings.IsValid(), "A value in the 'Security' configuration section is too low.")
            .ValidateOnStart();

        services.AddIdentityCore<AppUser>()
            .AddSignInManager<AppSignInManager>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddClaimsPrincipalFactory<AppClaimsPrincipalFactory>();

        services.AddOptions<IdentityOptions>().Configure<IOptions<SecuritySettings>>((options, security) =>
        {
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = security.Value.MaxFailedSignIns;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(security.Value.LockoutMinutes);

            // Length matters more than a mix of character kinds, and the Latin-only rules would reject Arabic.
            options.Password.RequiredLength = security.Value.PasswordMinLength;
            options.Password.RequiredUniqueChars = 4;
            options.Password.RequireDigit = false;
            options.Password.RequireLowercase = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;
        });

        services.AddScoped<ISecurityStampValidator, SecurityStampValidator<AppUser>>();
        services.AddScoped<ISignInService, SignInService>();
        services.AddScoped<IUserAccounts, UserAccounts>();
        services.AddScoped<IUserAccessReader, UserAccessReader>();

        services.AddSingleton<FirstGeneralManager>();
        services.AddSingleton<IHostedService>(provider => provider.GetRequiredService<FirstGeneralManager>());

        return services;
    }
}
