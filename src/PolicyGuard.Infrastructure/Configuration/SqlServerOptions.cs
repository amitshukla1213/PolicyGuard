namespace PolicyGuard.Infrastructure.Configuration;

/// <summary>
/// Configuration for SQL Server persistence.
/// </summary>
public sealed class SqlServerOptions
{
    /// <summary>
    /// Gets or sets the SQL Server connection string.
    /// </summary>
    public string ConnectionString { get; set; } = @"Server=(localdb)\MSSQLLocalDB;Database=PolicyGuard;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";

    /// <summary>
    /// Gets or sets the expected embedding vector dimension.
    /// </summary>
    public int EmbeddingDimensions { get; set; } = 768;
}
