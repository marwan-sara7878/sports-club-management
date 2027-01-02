using SportsClub.Application.Common.Messaging;
using SportsClub.Application.Common.Security;

namespace SportsClub.Application.Account;

/// <summary>The signed-in user's name and permissions, to decide what the menu shows.</summary>
[AnySignedInUser(DuringPasswordChange = true)]
public sealed record GetMyProfileQuery : IQuery<MyProfile>;

public sealed record MyProfile(
    string DisplayName, string RoleLabel, bool IsGeneralManager, IReadOnlySet<string> Permissions);
