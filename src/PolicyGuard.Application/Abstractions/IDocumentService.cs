using PolicyGuard.Application.Models;

namespace PolicyGuard.Application.Abstractions;

/// <summary>
/// Handles document ingestion and indexing.
/// </summary>
public interface IDocumentService
{
    /// <summary>
    /// Stores, extracts, chunks, embeds, and indexes one document for the current user.
    /// </summary>
    Task<DocumentUploadResult> IngestAsync(
        string fileName,
        string contentType,
        Stream content,
        CancellationToken cancellationToken = default,
        IReadOnlyCollection<string>? accessRoles = null);
}
