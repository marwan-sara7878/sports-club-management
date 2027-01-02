using Microsoft.EntityFrameworkCore;
using SportsClub.Application.Common.Security;
using SportsClub.Infrastructure.Persistence;

namespace SportsClub.Infrastructure.Identity;

internal sealed class UserAccessReader(AppDbContext db) : IUserAccessReader
{
    public async Task<UserAccess?> FindAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Id == userId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var overrides = await db.Set<UserPermission>()
            .AsNoTracking()
            .Where(permission => permission.UserId == userId)
            .ToDictionaryAsync(permission => permission.Permission, permission => permission.IsAllowed,
                cancellationToken);

        return new UserAccess(
            user.Id, user.DisplayName, user.Role, user.IsActive, user.MustChangePassword,
            user.SecurityStamp ?? "", overrides);
    }
}
