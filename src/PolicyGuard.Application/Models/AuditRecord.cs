namespace PolicyGuard.Application.Models;

/// <summary>
/// Compliance record for one assistant request.
/// </summary>
public sealed class AuditRecord
{
    /// <summary>
    /// Gets or sets the audit record identifier.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the current subject identifier.
    /// </summary>
    public required string SubjectId { get; set; }

    /// <summary>
    /// Gets or sets the current subject role.
    /// </summary>
    public required string Role { get; set; }

    /// <summary>
    /// Gets or sets the masked question sent to the model workflow.
    /// </summary>
    public required string Question { get; set; }

    /// <summary>
    /// Gets or sets whether any PII was masked.
    /// </summary>
    public bool PiiMasked { get; set; }

    /// <summary>
    /// Gets or sets the masked answer or deterministic fallback.
    /// </summary>
    public required string Answer { get; set; }

    /// <summary>
    /// Gets or sets the source chunks used for the request.
    /// </summary>
    public required IReadOnlyList<AuditSource> Sources { get; set; }

    /// <summary>
    /// Gets or sets the request duration in milliseconds.
    /// </summary>
    public long ResponseTimeMilliseconds { get; set; }

    /// <summary>
    /// Gets or sets the UTC creation timestamp.
    /// </summary>
    public DateTimeOffset CreatedAtUtc { get; set; }
}
