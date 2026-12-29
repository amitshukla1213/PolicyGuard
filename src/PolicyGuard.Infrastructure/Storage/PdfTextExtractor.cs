using System.Text;
using PolicyGuard.Application.Abstractions;
using UglyToad.PdfPig;

namespace PolicyGuard.Infrastructure.Storage;

/// <summary>
/// Extracts text from PDF, Markdown, and plain-text documents.
/// </summary>
public sealed class PdfTextExtractor : ITextExtractor
{
    /// <inheritdoc />
    public async Task<string> ExtractAsync(string fileName, string contentType, Stream content, CancellationToken cancellationToken = default)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (extension == ".pdf" || string.Equals(contentType, "application/pdf", StringComparison.OrdinalIgnoreCase))
        {
            using var pdf = PdfDocument.Open(content);
            var builder = new StringBuilder();
            foreach (var page in pdf.GetPages())
            {
                cancellationToken.ThrowIfCancellationRequested();
                builder.AppendLine(page.Text);
            }

            return builder.ToString();
        }

        if (extension is ".txt" or ".md" or ".markdown" || contentType.StartsWith("text/", StringComparison.OrdinalIgnoreCase))
        {
            using var reader = new StreamReader(content, leaveOpen: true);
            return await reader.ReadToEndAsync(cancellationToken);
        }

        throw new NotSupportedException("Only PDF, Markdown, and plain-text documents are supported by this MVP.");
    }
}
