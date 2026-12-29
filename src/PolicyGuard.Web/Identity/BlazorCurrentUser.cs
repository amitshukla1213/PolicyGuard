using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http;
using PolicyGuard.Application.Abstractions;

namespace PolicyGuard.Web.Identity;

/// <summary>
/// Resolves the authenticated subject for both Interactive Server circuits and HTTP requests.
/// </summary>
public sealed class BlazorCurrentUser(
    AuthenticationStateProvider authenticationStateProvider,
    IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public async Task<CurrentUserSnapshot> GetAsync(CancellationToken cancellationToken = default)
    {
        var authenticationState = await authenticationStateProvider.GetAuthenticationStateAsync();
        var principal = authenticationState.User;

        if (principal.Identity?.IsAuthenticated != true)
        {
            principal = httpContextAccessor.HttpContext?.User ?? new ClaimsPrincipal();
        }

        var subjectId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(subjectId))
        {
            throw new InvalidOperationException("An authenticated user is required.");
        }

        var roles = principal.FindAll(ClaimTypes.Role)
            .Select(claim => claim.Value)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var displayName = principal.Identity?.Name
            ?? principal.FindFirstValue(ClaimTypes.Email)
            ?? subjectId;

        return new CurrentUserSnapshot(
            subjectId,
            displayName,
            roles.FirstOrDefault() ?? "AuthenticatedUser",
            roles);
    }
}
