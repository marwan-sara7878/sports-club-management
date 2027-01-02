namespace SportsClub.Application.Common.Security;

/// <summary>A permission and the Arabic name shown for it.</summary>
public sealed record Permission(string Name, string Label);

/// <summary>
/// Every permission of the system. A new module adds its constant here, lists it in <see cref="All"/> and, if a role
/// should have it without being asked, adds it to that role in <see cref="Roles"/>.
/// </summary>
public static class Permissions
{
    public const string ManageUsers = "users.manage";
    public const string ApproveRefunds = "refunds.approve";
    public const string EditSettings = "settings.edit";

    /// <summary>Health details, national IDs and documents.</summary>
    public const string ViewSensitiveData = "sensitive-data.view";

    public static IReadOnlyList<Permission> All { get; } =
    [
        new(ManageUsers, "إدارة المستخدمين"),
        new(ApproveRefunds, "اعتماد الاسترداد"),
        new(EditSettings, "تعديل الإعدادات"),
        new(ViewSensitiveData, "عرض البيانات الصحية والأرقام القومية والمستندات")
    ];

    public static bool Exists(string name) => All.Any(permission => permission.Name == name);
}
