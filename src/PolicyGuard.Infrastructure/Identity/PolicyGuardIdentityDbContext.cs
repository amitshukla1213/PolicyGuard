using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace PolicyGuard.Infrastructure.Identity;

/// <summary>
/// EF Core store for ASP.NET Core Identity.
/// </summary>
public sealed class PolicyGuardIdentityDbContext(DbContextOptions<PolicyGuardIdentityDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
}
