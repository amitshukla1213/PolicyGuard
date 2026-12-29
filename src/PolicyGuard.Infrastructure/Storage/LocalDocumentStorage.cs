using Microsoft.Extensions.Options;
using PolicyGuard.Application.Abstractions;
using PolicyGuard.Infrastructure.Configuration;

namespace PolicyGuard.Infrastructure.Storage;

/// <summary>
/// Stores document bytes in a local application volume.
/// </summary>
public sealed class LocalDocumentStorage(IOptions<StorageOptions> options) : IDocumentStorage
{
    private readonly string rootPath = Path.GetFullPath(options.Value.RootPath);

    /// <inheritdoc />
    public async Task<string> SaveAsync(string fileName, Stream content, CancellationToken cancellationToken = default)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        var safeName = $"{Guid.NewGuid():N}{extension}";
        Directory.CreateDirectory(rootPath);
        var fullPath = Path.Combine(rootPath, safeName);

        await using var destination = File.Create(fullPath);
        await content.CopyToAsync(destination, cancellationToken);
        return Path.GetRelativePath(rootPath, fullPath);
    }
}
