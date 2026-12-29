using Microsoft.AspNetCore.Identity;

namespace PolicyGuard.Infrastructure.Identity;

/// <summary>
/// PolicyGuard application user stored in SQL Server Identity tables.
/// </summary>
public sealed class ApplicationUser : IdentityUser
{
    /// <summary>
    /// Gets or sets the display name shown in the application.
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;
}
