namespace PolicyGuard.Web.Contracts;

/// <summary>
/// API request for an internal document question.
/// </summary>
public sealed class AskRequest
{
    /// <summary>
    /// Gets or sets the user question.
    /// </summary>
    public required string Question { get; set; }
}
