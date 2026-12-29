using PolicyGuard.Application.Models;

namespace PolicyGuard.Application.Abstractions;

/// <summary>
/// Persists compliance audit records for assistant requests.
/// </summary>
public interface IAuditLogWriter
{
    /// <summary>
    /// Persists an assistant request audit record.
    /// </summary>
    Task WriteAsync(AuditRecord record, CancellationToken cancellationToken = default);
}
