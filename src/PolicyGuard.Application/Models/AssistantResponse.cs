namespace PolicyGuard.Application.Models;

/// <summary>
/// Contains an assistant answer and the sources used to produce it.
/// </summary>
public sealed class AssistantResponse
{
    /// <summary>
    /// Gets or sets the generated answer.
    /// </summary>
    public required string Answer { get; set; }

    /// <summary>
    /// Gets or sets the supporting citations.
    /// </summary>
    public required IReadOnlyList<SourceCitation> Sources { get; set; }
}
