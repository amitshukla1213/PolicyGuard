namespace PolicyGuard.Domain.Entities;

/// <summary>
/// Represents an indexed company document.
/// </summary>
public sealed class Document
{
    private Document(Guid id, string fileName, string contentType, string storagePath, string ownerId, DateTimeOffset createdAtUtc)
    {
        Id = id;
        FileName = fileName;
        ContentType = contentType;
        StoragePath = storagePath;
        OwnerId = ownerId;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>
    /// Gets or sets the document identifier.
    /// </summary>
    public Guid Id { get; private set; }

    /// <summary>
    /// Gets or sets the original file name.
    /// </summary>
    public string FileName { get; private set; }

    /// <summary>
    /// Gets or sets the media type supplied by the uploader.
    /// </summary>
    public string ContentType { get; private set; }

    /// <summary>
    /// Gets or sets the path of the encrypted-at-rest file in local storage.
    /// </summary>
    public string StoragePath { get; private set; }

    /// <summary>
    /// Gets or sets the user who uploaded the document.
    /// </summary>
    public string OwnerId { get; private set; }

    /// <summary>
    /// Gets or sets the UTC creation timestamp.
    /// </summary>
    public DateTimeOffset CreatedAtUtc { get; private set; }

    /// <summary>
    /// Gets or sets the number of indexed chunks.
    /// </summary>
    public int ChunkCount { get; private set; }

    /// <summary>
    /// Creates a new document aggregate after validating its required identity and storage data.
    /// </summary>
    public static Document Create(string fileName, string contentType, string storagePath, string ownerId, DateTimeOffset createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(fileName) || Path.GetFileName(fileName) != fileName)
        {
            throw new ArgumentException("A safe file name is required.", nameof(fileName));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);
        ArgumentException.ThrowIfNullOrWhiteSpace(storagePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerId);
        return new Document(Guid.NewGuid(), fileName, contentType, storagePath, ownerId, createdAtUtc);
    }

    /// <summary>
    /// Sets the number of indexed chunks for this document.
    /// </summary>
    public void SetChunkCount(int chunkCount)
    {
        if (chunkCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(chunkCount), "A searchable document must contain at least one chunk.");
        }

        ChunkCount = chunkCount;
    }

    /// <summary>
    /// Reconstitutes a document from persistence.
    /// </summary>
    public static Document Reconstitute(Guid id, string fileName, string contentType, string storagePath, string ownerId, DateTimeOffset createdAtUtc, int chunkCount)
    {
        var document = new Document(id, fileName, contentType, storagePath, ownerId, createdAtUtc);
        document.SetChunkCount(chunkCount);
        return document;
    }
}
