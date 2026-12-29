using PolicyGuard.Domain.Entities;

namespace PolicyGuard.Application.Models;

/// <summary>
/// Represents a document chunk matched by semantic search.
/// </summary>
public sealed class SearchResult
{
    /// <summary>
    /// Gets or sets the matching document.
    /// </summary>
    public required Document Document { get; set; }

    /// <summary>
    /// Gets or sets the matching chunk.
    /// </summary>
    public required DocumentChunk Chunk { get; set; }

    /// <summary>
    /// Gets or sets the similarity score.
    /// </summary>
    public double Score { get; set; }
}
