namespace PolicyGuard.Application.Models;

/// <summary>
/// Identifies a source chunk used for an assistant request.
/// </summary>
public sealed class AuditSource
{
    /// <summary>
    /// Gets or sets the source document identifier.
    /// </summary>
    public Guid DocumentId { get; set; }

    /// <summary>
    /// Gets or sets the source chunk index.
    /// </summary>
    public int ChunkIndex { get; set; }

    /// <summary>
    /// Gets or sets the retrieval similarity score.
    /// </summary>
    public double Score { get; set; }
}
