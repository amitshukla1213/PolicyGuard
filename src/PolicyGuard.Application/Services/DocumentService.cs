using System.Text;
using PolicyGuard.Application.Authorization;
using PolicyGuard.Application.Abstractions;
using PolicyGuard.Application.Models;
using PolicyGuard.Domain.Entities;

namespace PolicyGuard.Application.Services;

/// <summary>
/// Implements the document ingestion pipeline.
/// </summary>
public sealed class DocumentService(
    IDocumentStorage storage,
    ITextExtractor textExtractor,
    IEmbeddingService embeddingService,
    IDocumentRepository repository,
    ICurrentUser currentUser,
    IPiiMaskingService piiMaskingService) : IDocumentService
{
    private const int ChunkSize = 1_200;
    private const int ChunkOverlap = 150;

    /// <inheritdoc />
    public async Task<DocumentUploadResult> IngestAsync(
        string fileName,
        string contentType,
        Stream content,
        CancellationToken cancellationToken = default,
        IReadOnlyCollection<string>? accessRoles = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(content);
        var user = await currentUser.GetAsync(cancellationToken);
        var supportedUserRoles = user.Roles.Where(PolicyGuardRoles.IsSupported).ToArray();
        var selectedRoles = accessRoles is null
            ? supportedUserRoles
            : accessRoles
                .Where(PolicyGuardRoles.IsSupported)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

        if (selectedRoles.Length == 0)
        {
            throw new InvalidOperationException("Select at least one supported access role.");
        }

        if (selectedRoles.Any(role => !supportedUserRoles.Contains(role, StringComparer.OrdinalIgnoreCase)))
        {
            throw new UnauthorizedAccessException("You can assign a document only to roles assigned to your account.");
        }

        await using var bufferedContent = new MemoryStream();
        await content.CopyToAsync(bufferedContent, cancellationToken);
        bufferedContent.Position = 0;
        var storagePath = await storage.SaveAsync(fileName, bufferedContent, cancellationToken);

        bufferedContent.Position = 0;
        var extractedText = await textExtractor.ExtractAsync(fileName, contentType, bufferedContent, cancellationToken);
        if (string.IsNullOrWhiteSpace(extractedText))
        {
            throw new InvalidDataException("The document did not contain searchable text.");
        }

        var document = Document.Create(
            Path.GetFileName(fileName),
            contentType,
            storagePath,
            user.SubjectId,
            DateTimeOffset.UtcNow);

        var maskedText = piiMaskingService.Mask(extractedText).Text;
        var chunks = Chunk(maskedText).ToArray();
        if (chunks.Length == 0)
        {
            throw new InvalidDataException("The document did not contain searchable text.");
        }

        document.SetChunkCount(chunks.Length);
        await repository.AddDocumentAsync(document, cancellationToken);
        await repository.AddRoleAssignmentsAsync(
            document.Id,
            selectedRoles,
            cancellationToken);

        for (var index = 0; index < chunks.Length; index++)
        {
            var chunk = DocumentChunk.Create(document.Id, index, chunks[index]);
            var embedding = await embeddingService.EmbedAsync(chunk.Content, cancellationToken);
            await repository.AddChunkAsync(chunk, embedding, cancellationToken);
        }

        return new DocumentUploadResult { Document = document, IndexedChunks = chunks.Length };
    }

    private static IEnumerable<string> Chunk(string text)
    {
        var normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).Trim();
        for (var start = 0; start < normalized.Length; start += ChunkSize - ChunkOverlap)
        {
            var length = Math.Min(ChunkSize, normalized.Length - start);
            var chunk = normalized.Substring(start, length).Trim();
            if (chunk.Length > 0)
            {
                yield return chunk;
            }

            if (start + length >= normalized.Length)
            {
                yield break;
            }
        }
    }
}
