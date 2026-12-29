namespace PolicyGuard.Application.Abstractions;

/// <summary>
/// Represents the authenticated subject used by application services.
/// </summary>
public sealed record CurrentUserSnapshot(
    string SubjectId,
    string DisplayName,
    string Role,
    IReadOnlyCollection<string> Roles);
