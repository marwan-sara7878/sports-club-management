using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using SportsClub.Application.Common.Security;
using SportsClub.Infrastructure.Identity;

namespace SportsClub.Web.Security;

internal static class WebSecurity
{
    private const string ChangePasswordPath = "/account/password";

    public static IServiceCollection AddWebSecurity(this IServiceCollection services, IHostEnvironment environment)
    {
        services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();

        services.AddOptions<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme)
            .Configure<IOptions<SecuritySettings>>((cookie, security) =>
            {
                cookie.LoginPath = "/login";
                cookie.LogoutPath = "/logout";
                cookie.AccessDeniedPath = "/login";
                cookie.ExpireTimeSpan = TimeSpan.FromHours(security.Value.SessionHours);
                cookie.SlidingExpiration = true;
                cookie.Cookie.SecurePolicy = environment.IsDevelopment()
                    ? CookieSecurePolicy.SameAsRequest
                    : CookieSecurePolicy.Always;
            });

        // Check the security stamp on every HTTP request, so that a disabled or reset user is signed out at once.
        services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);

        // Everything needs a signed-in user unless it says [AllowAnonymous].
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        services.AddHttpContextAccessor();
        services.AddCascadingAuthenticationState();
        services.AddScoped<AuthenticationStateProvider, RevalidatingUserStateProvider>();
        services.AddScoped<IAuthenticatedUserSource, AuthenticatedUserSource>();

        return services;
    }

    /// <summary>
    /// Sends a user with a temporary password to the page that changes it. Pages open to everyone stay reachable.
    /// </summary>
    public static IApplicationBuilder UseRequiredPasswordChange(this IApplicationBuilder app) =>
        app.Use((context, next) =>
        {
            if (!context.User.HasClaim(claim => claim.Type == SecurityClaims.MustChangePassword)
                || context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null
                || context.Request.Path.StartsWithSegments(ChangePasswordPath))
            {
                return next(context);
            }

            if (HttpMethods.IsGet(context.Request.Method))
            {
                context.Response.Redirect(context.Request.PathBase + ChangePasswordPath);
            }
            else
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
            }

            return Task.CompletedTask;
        });
}
