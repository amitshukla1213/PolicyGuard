namespace PolicyGuard.Application.Abstractions;

/// <summary>
/// Extracts searchable text from an uploaded document.
/// </summary>
public interface ITextExtractor
{
    /// <summary>
    /// Extracts text from a supported document stream.
    /// </summary>
    Task<string> ExtractAsync(string fileName, string contentType, Stream content, CancellationToken cancellationToken = default);
}
