using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using PolicyGuard.Application.Abstractions;
using PolicyGuard.Infrastructure.Configuration;

namespace PolicyGuard.Infrastructure.Gemini;

/// <summary>
/// Creates embeddings using the Google Gemini Developer API.
/// </summary>
public sealed class GeminiEmbeddingService(
    HttpClient httpClient,
    IOptions<GeminiOptions> options,
    IOptions<SqlServerOptions> sqlServerOptions,
    IPiiMaskingService piiMaskingService) : IEmbeddingService
{
    public async Task<IReadOnlyList<float>> EmbedAsync(string text, CancellationToken cancellationToken = default)
    {
        var configuredOptions = options.Value;
        var safeText = piiMaskingService.Mask(text).Text;
        using var response = await httpClient.PostAsJsonAsync(
            $"v1beta/models/{configuredOptions.EmbeddingModel}:embedContent",
            new
            {
                model = $"models/{configuredOptions.EmbeddingModel}",
                content = new
                {
                    parts = new[] { new { text = safeText } }
                },
                outputDimensionality = configuredOptions.EmbeddingDimensions
            },
            cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException(
                $"Gemini embedding request to model '{configuredOptions.EmbeddingModel}' failed with HTTP {(int)response.StatusCode} ({response.StatusCode}): {errorBody}");
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var values = document.RootElement
            .GetProperty("embedding")
            .GetProperty("values")
            .EnumerateArray()
            .Select(value => value.GetSingle())
            .ToArray();

        var expectedDimensions = sqlServerOptions.Value.EmbeddingDimensions;
        if (values.Length != expectedDimensions)
        {
            throw new InvalidOperationException(
                $"Gemini returned {values.Length} embedding dimensions, but SQL Server is configured for {expectedDimensions}.");
        }

        return values;
    }
}
