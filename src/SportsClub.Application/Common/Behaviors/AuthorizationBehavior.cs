using System.Collections.Concurrent;
using System.Reflection;
using SportsClub.Application.Common.Messaging;
using SportsClub.Application.Common.Security;
using SportsClub.Domain.Common;

namespace SportsClub.Application.Common.Behaviors;

/// <summary>
/// Stops a request the caller may not run, before validation and the handler. The user's active state, security stamp
/// and permissions are read from the database every time, so a change takes effect on the next request.
/// </summary>
internal sealed class AuthorizationBehavior<TRequest, TResult>(
    RequestUser requestUser, IUserAccessReader users, CurrentUser currentUser)
    : IPipelineBehavior<TRequest, TResult>
    where TRequest : IRequest<TResult>
    where TResult : Result, IFailable<TResult>
{
    private static readonly ConcurrentDictionary<Type, RequestAccessAttribute?> Declarations = new();

    public async Task<TResult> Handle(
        TRequest request, RequestHandlerDelegate<TResult> next, CancellationToken cancellationToken)
    {
        var declared = Declarations.GetOrAdd(typeof(TRequest), static type =>
            type.GetCustomAttributes<RequestAccessAttribute>(inherit: false).ToArray() is [var only] ? only : null);

        if (declared is AnonymousRequestAttribute)
        {
            return await next();
        }

        if (declared is null)
        {
            return TResult.Failure(AuthorizationErrors.Forbidden);
        }

        var caller = requestUser.User;
        var access = caller is null ? null : await users.FindAsync(caller.Id, cancellationToken);
        if (access is null || !access.IsActive || access.SecurityStamp != caller!.SecurityStamp)
        {
            return TResult.Failure(AuthorizationErrors.NotSignedIn);
        }

        currentUser.Set(access);

        if (access.MustChangePassword && !declared.DuringPasswordChange)
        {
            return TResult.Failure(AuthorizationErrors.PasswordChangeRequired);
        }

        if (declared is RequiresPermissionAttribute required
            && !((ICurrentUser)currentUser).Permissions.Contains(required.Permission))
        {
            return TResult.Failure(AuthorizationErrors.Forbidden);
        }

        return await next();
    }
}

public static class AuthorizationErrors
{
    public static readonly Error Forbidden =
        Error.Forbidden("auth.forbidden", "ليست لديك صلاحية لتنفيذ هذا الإجراء.");

    public static readonly Error NotSignedIn =
        Error.Forbidden("auth.not_signed_in", "انتهت جلستك. سجّل الدخول مرة أخرى.");

    public static readonly Error PasswordChangeRequired =
        Error.Forbidden("auth.password_change_required", "يجب تغيير كلمة المرور المؤقتة أولًا.");
}
