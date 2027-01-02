using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using SportsClub.Application.Common.Security;

namespace SportsClub.Web.Security;

/// <summary>The signed-in user of the current circuit, or of the current HTTP request outside Blazor.</summary>
internal sealed class AuthenticatedUserSource(
    AuthenticationStateProvider states,
    IHttpContextAccessor contextAccessor,
    IOptions<IdentityOptions> identity) : IAuthenticatedUserSource
{
    public async ValueTask<AuthenticatedUser?> GetAsync()
    {
        ClaimsPrincipal? principal;
        try
        {
            // BL0013 warns about keeping an old state. Nothing is kept here: the provider is asked every time.
#pragma warning disable BL0013
            principal = (await states.GetAuthenticationStateAsync()).User;
#pragma warning restore BL0013
        }
        catch (InvalidOperationException)
        {
            // Blazor has not been given a user: this is a plain HTTP request.
            principal = contextAccessor.HttpContext?.User;
        }

        var id = principal?.FindFirstValue(identity.Value.ClaimsIdentity.UserIdClaimType);
        var stamp = principal?.FindFirstValue(identity.Value.ClaimsIdentity.SecurityStampClaimType);

        return id is null || stamp is null ? null : new AuthenticatedUser(id, stamp);
    }
}
