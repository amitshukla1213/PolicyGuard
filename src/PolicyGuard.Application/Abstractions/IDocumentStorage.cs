namespace PolicyGuard.Application.Abstractions;

/// <summary>
/// Stores original document bytes outside the database.
/// </summary>
public interface IDocumentStorage
{
    /// <summary>
    /// Saves a document and returns its storage-relative path.
    /// </summary>
    Task<string> SaveAsync(string fileName, Stream content, CancellationToken cancellationToken = default);
}
