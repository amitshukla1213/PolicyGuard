namespace PolicyGuard.Application.Abstractions;

/// <summary>
/// Provides the identity of the current request subject.
/// </summary>
public interface ICurrentUser
{
    /// <summary>
    /// Gets the authenticated subject without relying on a synchronous HTTP context.
    /// </summary>
    Task<CurrentUserSnapshot> GetAsync(CancellationToken cancellationToken = default);

}
