using Microsoft.EntityFrameworkCore;
using SportsClub.Application.Account;
using SportsClub.Application.Common.Messaging;
using SportsClub.Application.Common.Security;
using SportsClub.Application.Users;
using SportsClub.Domain.Common;
using SportsClub.Infrastructure.Persistence;

namespace SportsClub.Infrastructure.Identity;

internal sealed class GetUsersQueryHandler(AppDbContext db) : IQueryHandler<GetUsersQuery, UserRow[]>
{
    public async Task<Result<UserRow[]>> Handle(GetUsersQuery query, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        return await db.Users
            .AsNoTracking()
            .OrderBy(user => user.DisplayName)
            .Select(user => new UserRow(
                user.Id, user.UserName!, user.DisplayName, user.Role, user.IsActive,
                user.LockoutEnd != null && user.LockoutEnd > now))
            .ToArrayAsync(cancellationToken);
    }
}

internal sealed class GetUserQueryHandler(AppDbContext db) : IQueryHandler<GetUserQuery, UserDetails>
{
    public async Task<Result<UserDetails>> Handle(GetUserQuery query, CancellationToken cancellationToken)
    {
        var user = await db.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(user => user.Id == query.UserId, cancellationToken);
        if (user is null)
        {
            return Error.NotFound("users.not_found", "المستخدم غير موجود.");
        }

        var overrides = await db.Set<UserPermission>()
            .AsNoTracking()
            .Where(permission => permission.UserId == user.Id)
            .ToDictionaryAsync(permission => permission.Permission, permission => permission.IsAllowed,
                cancellationToken);

        var defaults = Roles.Find(user.Role)?.DefaultPermissions ?? new HashSet<string>();
        var effective = Roles.EffectivePermissions(user.Role, overrides);

        return new UserDetails(
            user.Id, user.UserName!, user.DisplayName, user.Role, user.IsActive,
            user.LockoutEnd > DateTimeOffset.UtcNow, user.MustChangePassword,
            [.. Permissions.All.Select(permission => new UserPermissionState(
                permission.Name,
                permission.Label,
                defaults.Contains(permission.Name),
                overrides.TryGetValue(permission.Name, out var allowed) ? allowed : null,
                effective.Contains(permission.Name)))]);
    }
}

internal sealed class GetMyProfileQueryHandler(ICurrentUser user) : IQueryHandler<GetMyProfileQuery, MyProfile>
{
    public Task<Result<MyProfile>> Handle(GetMyProfileQuery query, CancellationToken cancellationToken) =>
        Task.FromResult<Result<MyProfile>>(
            new MyProfile(
                user.DisplayName, Roles.Find(user.Role)?.Label ?? "", user.IsGeneralManager, user.Permissions));
}
