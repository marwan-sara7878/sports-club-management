using SportsClub.Application.Common.Messaging;
using SportsClub.Application.Common.Security;

namespace SportsClub.Application.Status;

/// <summary>
/// Whether the parts the system needs are working. It has no business meaning, and <c>/health</c> already tells anyone.
/// </summary>
[AnonymousRequest]
public sealed record GetSystemStatusQuery : IQuery<SystemStatus>;

public sealed record SystemStatus(bool DatabaseReachable);
