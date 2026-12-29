namespace PolicyGuard.Infrastructure.Configuration;

/// <summary>
/// Configuration for the Google Gemini Developer API.
/// </summary>
public sealed class GeminiOptions
{
    /// <summary>
    /// Gets or sets the Gemini API key. Store this in user secrets or an environment variable.
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the Gemini chat model.
    /// </summary>
    public string ChatModel { get; set; } = "gemini-3.5-flash-lite";

    /// <summary>
    /// Gets or sets the Gemini embedding model.
    /// </summary>
    public string EmbeddingModel { get; set; } = "gemini-embedding-001";

    /// <summary>
    /// Gets or sets the vector dimension requested from Gemini embeddings.
    /// </summary>
    public int EmbeddingDimensions { get; set; } = 768;
}
