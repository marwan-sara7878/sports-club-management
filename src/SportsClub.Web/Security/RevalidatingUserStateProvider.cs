using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using SportsClub.Application.Common.Security;
using SportsClub.Infrastructure.Identity;

namespace SportsClub.Web.Security;

/// <summary>
/// Signs an open page out when its user was disabled or their security stamp changed. Commands and queries check this
/// on every request; this also takes the page away from a user who is only looking at it.
/// </summary>
internal sealed class RevalidatingUserStateProvider(
    ILoggerFactory loggerFactory,
    IServiceScopeFactory scopeFactory,
    IOptions<SecuritySettings> settings,
    IOptions<IdentityOptions> identity)
    : RevalidatingServerAuthenticationStateProvider(loggerFactory)
{
    protected override TimeSpan RevalidationInterval =>
        TimeSpan.FromSeconds(settings.Value.CircuitRevalidationSeconds);

    protected override async Task<bool> ValidateAuthenticationStateAsync(
        AuthenticationState authenticationState, CancellationToken cancellationToken)
    {
        var principal = authenticationState.User;
        var id = principal.FindFirstValue(identity.Value.ClaimsIdentity.UserIdClaimType);
        if (id is null)
        {
            return false;
        }

        await using var scope = scopeFactory.CreateAsyncScope();
        var access = await scope.ServiceProvider.GetRequiredService<IUserAccessReader>()
            .FindAsync(id, cancellationToken);

        return access is { IsActive: true }
            && access.SecurityStamp == principal.FindFirstValue(identity.Value.ClaimsIdentity.SecurityStampClaimType);
    }
}
