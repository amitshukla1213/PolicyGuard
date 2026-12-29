using PolicyGuard.Application.Models;

namespace PolicyGuard.Application.Abstractions;

/// <summary>
/// Answers questions using retrieved internal documents.
/// </summary>
public interface IAssistantService
{
    /// <summary>
    /// Answers a question and returns supporting source citations.
    /// </summary>
    Task<AssistantResponse> AskAsync(string question, CancellationToken cancellationToken = default);
}
