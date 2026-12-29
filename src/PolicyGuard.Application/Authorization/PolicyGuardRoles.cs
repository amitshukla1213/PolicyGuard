namespace PolicyGuard.Application.Authorization;

/// <summary>
/// Roles supported by document access control.
/// </summary>
public static class PolicyGuardRoles
{
    /// <summary>
    /// Gets the supported application roles.
    /// </summary>
    public static IReadOnlyList<string> All { get; } = ["HR", "Sales", "Finance", "IT"];

    /// <summary>
    /// Determines whether the supplied role is supported by PolicyGuard.
    /// </summary>
    public static bool IsSupported(string role) => All.Contains(role, StringComparer.OrdinalIgnoreCase);
}