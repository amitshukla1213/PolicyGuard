using Microsoft.AspNetCore.Http;
using PolicyGuard.Application.Abstractions;

namespace PolicyGuard.Infrastructure.Identity;

/// <summary>
/// Provides the authenticated ASP.NET Core identity to application services.
/// </summary>
public sealed class AuthenticatedCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Task<CurrentUserSnapshot> GetAsync(CancellationToken cancellationToken = default)
    {
        var principal = httpContextAccessor.HttpContext?.User ?? new System.Security.Claims.ClaimsPrincipal();
        var subjectId = principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrWhiteSpace(subjectId))
        {
            throw new InvalidOperationException("An authenticated user is required.");
        }

        var roles = principal.FindAll(System.Security.Claims.ClaimTypes.Role)
            .Select(claim => claim.Value)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var displayName = principal.Identity?.Name
            ?? principal.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value
            ?? subjectId;

        return Task.FromResult(new CurrentUserSnapshot(
            subjectId,
            displayName,
            roles.FirstOrDefault() ?? "AuthenticatedUser",
            roles));
    }
}
