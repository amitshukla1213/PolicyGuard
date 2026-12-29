using System.Diagnostics;
using PolicyGuard.Application.Abstractions;
using PolicyGuard.Application.Models;

namespace PolicyGuard.Application.Services;

/// <summary>
/// Implements retrieval-augmented question answering.
/// </summary>
public sealed class AssistantService(
    IEmbeddingService embeddingService,
    IDocumentRepository repository,
    IChatCompletionService chatCompletionService,
    IPiiMaskingService piiMaskingService,
    IAuditLogWriter auditLogWriter,
    ICurrentUser currentUser) : IAssistantService
{
    private const int ResultLimit = 6;
    private const double MinimumSimilarityScore = 0.35;
    private const string FallbackAnswer = "I cannot verify this from the authorized documents.";

    /// <inheritdoc />
    public async Task<AssistantResponse> AskAsync(string question, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(question);
        var user = await currentUser.GetAsync(cancellationToken);
        var stopwatch = Stopwatch.StartNew();
        var maskedQuestion = piiMaskingService.Mask(question);

        try
        {
            var queryEmbedding = await embeddingService.EmbedAsync(maskedQuestion.Text, cancellationToken);
            var matches = await repository.SearchAsync(user.SubjectId, user.Roles, queryEmbedding, ResultLimit, cancellationToken);
            var relevantMatches = matches
                .Where(match => match.Score >= MinimumSimilarityScore)
                .ToArray();

            if (relevantMatches.Length == 0)
            {
                await WriteAuditAsync(user, maskedQuestion, FallbackAnswer, [], stopwatch, cancellationToken);
                return new AssistantResponse { Answer = FallbackAnswer, Sources = [] };
            }

            var answer = piiMaskingService.Mask(
                await chatCompletionService.CompleteAsync(maskedQuestion.Text, relevantMatches, cancellationToken)).Text;
            var sources = relevantMatches
                .Select(match => new SourceCitation
                {
                    DocumentId = match.Document.Id,
                    FileName = match.Document.FileName,
                    ChunkIndex = match.Chunk.ChunkIndex,
                    Score = match.Score,
                    Excerpt = match.Chunk.Content.Length > 300
                        ? $"{match.Chunk.Content[..300]}..."
                        : match.Chunk.Content
                })
                .ToArray();

            await WriteAuditAsync(user, maskedQuestion, answer, relevantMatches, stopwatch, cancellationToken);
            return new AssistantResponse { Answer = answer, Sources = sources };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            await TryWriteFailureAuditAsync(user, maskedQuestion, stopwatch);
            throw;
        }
    }

    private async Task WriteAuditAsync(
        CurrentUserSnapshot user,
        PiiMaskingResult maskedQuestion,
        string answer,
        IReadOnlyList<SearchResult> matches,
        Stopwatch stopwatch,
        CancellationToken cancellationToken)
    {
        await auditLogWriter.WriteAsync(new AuditRecord
        {
            Id = Guid.NewGuid(),
            SubjectId = user.SubjectId,
            Role = user.Role,
            Question = maskedQuestion.Text,
            PiiMasked = maskedQuestion.WasMasked,
            Answer = piiMaskingService.Mask(answer).Text,
            Sources = matches
                .Select(match => new AuditSource
                {
                    DocumentId = match.Document.Id,
                    ChunkIndex = match.Chunk.ChunkIndex,
                    Score = match.Score
                })
                .ToArray(),
            ResponseTimeMilliseconds = stopwatch.ElapsedMilliseconds,
            CreatedAtUtc = DateTimeOffset.UtcNow
        }, cancellationToken);
    }

    private async Task TryWriteFailureAuditAsync(CurrentUserSnapshot user, PiiMaskingResult maskedQuestion, Stopwatch stopwatch)
    {
        try
        {
            await WriteAuditAsync(
                user,
                maskedQuestion,
                "The request could not be completed.",
                [],
                stopwatch,
                CancellationToken.None);
        }
        catch
        {
        }
    }
}
