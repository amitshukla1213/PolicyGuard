namespace PolicyGuard.Application.Abstractions;

/// <summary>
/// Generates grounded answers from a question and retrieved context.
/// </summary>
public interface IChatCompletionService
{
    /// <summary>
    /// Generates an answer using only the supplied context where possible.
    /// </summary>
    Task<string> CompleteAsync(string question, IReadOnlyList<Models.SearchResult> context, CancellationToken cancellationToken = default);
}
