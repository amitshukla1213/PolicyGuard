using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using PolicyGuard.Application.Abstractions;
using PolicyGuard.Application.Models;
using PolicyGuard.Infrastructure.Configuration;

namespace PolicyGuard.Infrastructure.Gemini;

/// <summary>
/// Generates grounded answers using the Google Gemini Developer API.
/// </summary>
public sealed class GeminiChatCompletionService(
    HttpClient httpClient,
    IOptions<GeminiOptions> options,
    IPiiMaskingService piiMaskingService) : IChatCompletionService
{
    public async Task<string> CompleteAsync(
        string question,
        IReadOnlyList<SearchResult> context,
        CancellationToken cancellationToken = default)
    {
        var configuredOptions = options.Value;
        var safeQuestion = piiMaskingService.Mask(question).Text;
        var contextText = context.Count == 0
            ? "No matching internal documents were found."
            : string.Join("\n\n", context.Select(match =>
            {
                var safeFileName = piiMaskingService.Mask(match.Document.FileName).Text;
                var safeContent = piiMaskingService.Mask(match.Chunk.Content).Text;
                return $"[Source: {safeFileName}, chunk {match.Chunk.ChunkIndex}]\n{safeContent}";
            }));

        using var response = await httpClient.PostAsJsonAsync(
            $"v1beta/models/{configuredOptions.ChatModel}:generateContent",
            new
            {
                systemInstruction = new
                {
                    parts = new[]
                    {
                        new
                        {
                            text = "You are PolicyGuard, an internal company document assistant. Answer only from the supplied context. If the context is insufficient, say so clearly. Do not invent policies, legal conclusions, or citations."
                        }
                    }
                },
                contents = new[]
                {
                    new
                    {
                        role = "user",
                        parts = new[]
                        {
                            new { text = $"Question:\n{safeQuestion}\n\nContext:\n{contextText}" }
                        }
                    }
                },
                generationConfig = new
                {
                    temperature = 0.1
                }
            },
            cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException(
                $"Gemini chat request to model '{configuredOptions.ChatModel}' failed with HTTP {(int)response.StatusCode} ({response.StatusCode}): {errorBody}");
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var answer = document.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString();

        return piiMaskingService.Mask(
            string.IsNullOrWhiteSpace(answer) ? "The model returned an empty answer." : answer).Text;
    }
}
