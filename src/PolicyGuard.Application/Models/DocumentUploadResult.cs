using PolicyGuard.Domain.Entities;

namespace PolicyGuard.Application.Models;

/// <summary>
/// Describes the result of indexing an uploaded document.
/// </summary>
public sealed class DocumentUploadResult
{
    /// <summary>
    /// Gets or sets the indexed document.
    /// </summary>
    public required Document Document { get; set; }

    /// <summary>
    /// Gets or sets the number of generated embeddings.
    /// </summary>
    public int IndexedChunks { get; set; }
}
