using SportsClub.Application.Common.Messaging;

namespace SportsClub.Application.Status;

/// <summary>Whether the parts the system needs are working. It has no business meaning.</summary>
public sealed record GetSystemStatusQuery : IQuery<SystemStatus>;

public sealed record SystemStatus(bool DatabaseReachable);
