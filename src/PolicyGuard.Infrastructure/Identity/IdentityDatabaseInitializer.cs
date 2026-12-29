using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using PolicyGuard.Application.Authorization;

namespace PolicyGuard.Infrastructure.Identity;

/// <summary>
/// Creates the Identity schema and ensures application roles exist.
/// </summary>
public sealed class IdentityDatabaseInitializer(
    PolicyGuardIdentityDbContext dbContext,
    RoleManager<IdentityRole> roleManager,
    ILogger<IdentityDatabaseInitializer> logger)
{
    /// <summary>
    /// Initializes Identity persistence and the supported application roles.
    /// </summary>
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.Database.EnsureCreatedAsync(cancellationToken);

        foreach (var role in PolicyGuardRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(role));
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Unable to create Identity role '{role}': {string.Join(';', result.Errors.Select(error => error.Description))}");
                }
            }
        }

        logger.LogInformation("PolicyGuard Identity schema and roles are ready.");
    }
}
