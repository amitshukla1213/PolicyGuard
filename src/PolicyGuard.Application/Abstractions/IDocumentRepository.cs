using PolicyGuard.Application.Models;
using PolicyGuard.Domain.Entities;

namespace PolicyGuard.Application.Abstractions;

/// <summary>
/// Persists documents and supports access-controlled semantic search.
/// </summary>
public interface IDocumentRepository
{
    /// <summary>
    /// Persists a document record.
    /// </summary>
    Task AddDocumentAsync(Document document, CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists an indexed chunk and its vector embedding.
    /// </summary>
    Task AddChunkAsync(DocumentChunk chunk, IReadOnlyList<float> embedding, CancellationToken cancellationToken = default);

    /// <summary>
    /// Assigns document visibility to the supplied application roles.
    /// </summary>
    Task AddRoleAssignmentsAsync(Guid documentId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds the most similar chunks visible to the specified subject or one of its roles.
    /// </summary>
    Task<IReadOnlyList<SearchResult>> SearchAsync(string subjectId, IReadOnlyCollection<string> roles, IReadOnlyList<float> embedding, int limit, CancellationToken cancellationToken = default);
}
