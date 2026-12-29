namespace PolicyGuard.Application.Abstractions;

/// <summary>
/// Creates vector embeddings for text.
/// </summary>
public interface IEmbeddingService
{
    /// <summary>
    /// Creates an embedding for the supplied text.
    /// </summary>
    Task<IReadOnlyList<float>> EmbedAsync(string text, CancellationToken cancellationToken = default);
}
