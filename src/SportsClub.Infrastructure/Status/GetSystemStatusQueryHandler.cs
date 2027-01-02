using SportsClub.Application.Common.Messaging;
using SportsClub.Application.Status;
using SportsClub.Domain.Common;
using SportsClub.Infrastructure.Persistence;

namespace SportsClub.Infrastructure.Status;

internal sealed class GetSystemStatusQueryHandler(AppDbContext db)
    : IQueryHandler<GetSystemStatusQuery, SystemStatus>
{
    public async Task<Result<SystemStatus>> Handle(
        GetSystemStatusQuery request, CancellationToken cancellationToken) =>
        new SystemStatus(await db.Database.CanConnectAsync(cancellationToken));
}
