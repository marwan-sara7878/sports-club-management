namespace SportsClub.Infrastructure.Identity;

/// <summary>
/// Read from the <c>Security</c> configuration section. These move to the admin-editable settings once those exist.
/// </summary>
public sealed class SecuritySettings
{
    public const string Section = "Security";

    public int MaxFailedSignIns { get; set; } = 5;

    public int LockoutMinutes { get; set; } = 15;

    public int PasswordMinLength { get; set; } = 10;

    /// <summary>A sign-in ends after this many hours without use.</summary>
    public int SessionHours { get; set; } = 8;

    /// <summary>How often an open page checks that its user is still signed in.</summary>
    public int CircuitRevalidationSeconds { get; set; } = 60;

    public bool IsValid() =>
        MaxFailedSignIns >= 1 && LockoutMinutes >= 1 && PasswordMinLength >= 8
        && SessionHours >= 1 && CircuitRevalidationSeconds >= 1;
}
