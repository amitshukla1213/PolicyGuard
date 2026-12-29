namespace PolicyGuard.Domain.Entities;

/// <summary>
/// Represents a searchable segment of a document.
/// </summary>
public sealed class DocumentChunk
{
    private DocumentChunk(Guid id, Guid documentId, int chunkIndex, string content)
    {
        Id = id;
        DocumentId = documentId;
        ChunkIndex = chunkIndex;
        Content = content;
    }

    /// <summary>
    /// Gets or sets the chunk identifier.
    /// </summary>
    public Guid Id { get; private set; }

    /// <summary>
    /// Gets or sets the document identifier.
    /// </summary>
    public Guid DocumentId { get; private set; }

    /// <summary>
    /// Gets or sets the zero-based position in the source document.
    /// </summary>
    public int ChunkIndex { get; private set; }

    /// <summary>
    /// Gets or sets the extracted text.
    /// </summary>
    public string Content { get; private set; }

    /// <summary>
    /// Creates a document chunk with a valid position and searchable content.
    /// </summary>
    public static DocumentChunk Create(Guid documentId, int chunkIndex, string content)
    {
        if (documentId == Guid.Empty)
        {
            throw new ArgumentException("A document identifier is required.", nameof(documentId));
        }

        if (chunkIndex < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(chunkIndex));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(content);
        return new DocumentChunk(Guid.NewGuid(), documentId, chunkIndex, content);
    }

    /// <summary>
    /// Reconstitutes a chunk from persistence.
    /// </summary>
    public static DocumentChunk Reconstitute(Guid id, Guid documentId, int chunkIndex, string content) =>
        new(id, documentId, chunkIndex, content);
}
