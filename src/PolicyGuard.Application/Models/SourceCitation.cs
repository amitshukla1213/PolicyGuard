namespace PolicyGuard.Application.Models;

/// <summary>
/// Identifies a source used to generate an assistant answer.
/// </summary>
public sealed class SourceCitation
{
    /// <summary>
    /// Gets or sets the document identifier.
    /// </summary>
    public Guid DocumentId { get; set; }

    /// <summary>
    /// Gets or sets the source file name.
    /// </summary>
    public required string FileName { get; set; }

    /// <summary>
    /// Gets or sets the indexed chunk number.
    /// </summary>
    public int ChunkIndex { get; set; }

    /// <summary>
    /// Gets or sets the similarity score.
    /// </summary>
    public double Score { get; set; }

    /// <summary>
    /// Gets or sets the excerpt shown to the user.
    /// </summary>
    public required string Excerpt { get; set; }
}
