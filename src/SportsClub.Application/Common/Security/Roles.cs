namespace SportsClub.Application.Common.Security;

/// <summary>A role, its Arabic name and the permissions it has unless a user's own settings say otherwise.</summary>
public sealed record Role(string Name, string Label, IReadOnlySet<string> DefaultPermissions);

/// <summary>The six roles agreed with the client. Each user has exactly one.</summary>
public static class Roles
{
    public const string GeneralManager = "general-manager";
    public const string BranchManager = "branch-manager";
    public const string SportsActivityManager = "sports-activity-manager";
    public const string Accountant = "accountant";
    public const string AdminEmployee = "admin-employee";
    public const string Coach = "coach";

    public static IReadOnlyList<Role> All { get; } =
    [
        Create(GeneralManager, "المدير العام", [.. Permissions.All.Select(permission => permission.Name)]),
        Create(BranchManager, "مدير الفرع", Permissions.ViewSensitiveData),
        Create(SportsActivityManager, "مدير النشاط الرياضي", Permissions.ApproveRefunds),
        Create(Accountant, "المحاسب", Permissions.ApproveRefunds),
        Create(AdminEmployee, "الموظف الإداري", Permissions.ViewSensitiveData),
        Create(Coach, "المدرب")
    ];

    public static Role? Find(string name) => All.FirstOrDefault(role => role.Name == name);

    /// <summary>
    /// The role's defaults, plus the permissions turned on for the user, minus those turned off. The general manager
    /// always has every permission.
    /// </summary>
    public static IReadOnlySet<string> EffectivePermissions(
        string roleName, IReadOnlyDictionary<string, bool> overrides)
    {
        var role = Find(roleName);
        if (role is null)
        {
            return new HashSet<string>();
        }

        var permissions = new HashSet<string>(role.DefaultPermissions);
        if (role.Name != GeneralManager)
        {
            permissions.UnionWith(overrides.Where(pair => pair.Value && Permissions.Exists(pair.Key)).Select(p => p.Key));
            permissions.ExceptWith(overrides.Where(pair => !pair.Value).Select(pair => pair.Key));
        }

        return permissions;
    }

    private static Role Create(string name, string label, params string[] permissions) =>
        new(name, label, new HashSet<string>(permissions));
}
