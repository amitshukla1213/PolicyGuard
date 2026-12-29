namespace PolicyGuard.Infrastructure.Configuration;

/// <summary>
/// Configuration for local document storage.
/// </summary>
public sealed class StorageOptions
{
    /// <summary>
    /// Gets or sets the local root directory for original files.
    /// </summary>
    public string RootPath { get; set; } = "App_Data/documents";
}
