using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using PolicyGuard.Application.Abstractions;
using PolicyGuard.Application.Models;
using PolicyGuard.Domain.Entities;
using PolicyGuard.Infrastructure.Configuration;

namespace PolicyGuard.Infrastructure.Persistence;

/// <summary>
/// Persists document metadata and vectors in SQL Server.
/// </summary>
public sealed class SqlServerDocumentRepository(IOptions<SqlServerOptions> options) : IDocumentRepository
{
    /// <inheritdoc />
    public async Task AddDocumentAsync(Document document, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection(options.Value.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO documents (id, file_name, content_type, storage_path, owner_id, created_at_utc, chunk_count)
            VALUES (@id, @file_name, @content_type, @storage_path, @owner_id, @created_at_utc, @chunk_count)
            """;
        AddParameter(command, "@id", System.Data.SqlDbType.UniqueIdentifier, document.Id);
        AddParameter(command, "@file_name", System.Data.SqlDbType.NVarChar, document.FileName);
        AddParameter(command, "@content_type", System.Data.SqlDbType.NVarChar, document.ContentType);
        AddParameter(command, "@storage_path", System.Data.SqlDbType.NVarChar, document.StoragePath);
        AddParameter(command, "@owner_id", System.Data.SqlDbType.NVarChar, document.OwnerId);
        AddParameter(command, "@created_at_utc", System.Data.SqlDbType.DateTimeOffset, document.CreatedAtUtc);
        AddParameter(command, "@chunk_count", System.Data.SqlDbType.Int, document.ChunkCount);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task AddRoleAssignmentsAsync(Guid documentId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default)
    {
        if (roles.Count == 0)
        {
            return;
        }

        await using var connection = CreateConnection(options.Value.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        foreach (var role in roles.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "INSERT INTO document_role_assignments (document_id, role_name) VALUES (@document_id, @role_name)";
            AddParameter(command, "@document_id", System.Data.SqlDbType.UniqueIdentifier, documentId);
            AddParameter(command, "@role_name", System.Data.SqlDbType.NVarChar, role, 100);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    /// <inheritdoc />
    public async Task AddChunkAsync(DocumentChunk chunk, IReadOnlyList<float> embedding, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection(options.Value.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO document_chunks (id, document_id, chunk_index, content, embedding)
            VALUES (@id, @document_id, @chunk_index, @content, @embedding)
            """;
        AddParameter(command, "@id", System.Data.SqlDbType.UniqueIdentifier, chunk.Id);
        AddParameter(command, "@document_id", System.Data.SqlDbType.UniqueIdentifier, chunk.DocumentId);
        AddParameter(command, "@chunk_index", System.Data.SqlDbType.Int, chunk.ChunkIndex);
        AddParameter(command, "@content", System.Data.SqlDbType.NVarChar, chunk.Content, -1);
        AddParameter(command, "@embedding", System.Data.SqlDbType.NVarChar, JsonSerializer.Serialize(embedding), -1);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SearchResult>> SearchAsync(string subjectId, IReadOnlyCollection<string> roles, IReadOnlyList<float> embedding, int limit, CancellationToken cancellationToken = default)
    {
        if (limit <= 0)
        {
            return [];
        }

        await using var connection = CreateConnection(options.Value.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT d.id, d.file_name, d.content_type, d.storage_path, d.owner_id, d.created_at_utc, d.chunk_count,
                   c.id, c.document_id, c.chunk_index, c.content, c.embedding
            FROM document_chunks c
            INNER JOIN documents d ON d.id = c.document_id
            WHERE d.owner_id = @owner_id
               OR EXISTS (
                    SELECT 1
                    FROM document_role_assignments dra
                    WHERE dra.document_id = d.id
                      AND dra.role_name IN (SELECT value FROM STRING_SPLIT(@roles, ',')))
            """;
        AddParameter(command, "@owner_id", System.Data.SqlDbType.NVarChar, subjectId);
        AddParameter(command, "@roles", System.Data.SqlDbType.NVarChar, string.Join(',', roles), -1);

        var results = new List<SearchResult>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var storedEmbedding = JsonSerializer.Deserialize<float[]>(reader.GetString(11)) ?? [];
            results.Add(new SearchResult
            {
                Document = Document.Reconstitute(
                    reader.GetGuid(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetString(3),
                    reader.GetString(4),
                    reader.GetFieldValue<DateTimeOffset>(5),
                    reader.GetInt32(6)),
                Chunk = DocumentChunk.Reconstitute(
                    reader.GetGuid(7),
                    reader.GetGuid(8),
                    reader.GetInt32(9),
                    reader.GetString(10)),
                Score = CosineSimilarity(embedding, storedEmbedding)
            });
        }

        return results
            .OrderByDescending(result => result.Score)
            .Take(limit)
            .ToArray();
    }

    private static SqlConnection CreateConnection(string connectionString) => new(connectionString);

    private static void AddParameter(SqlCommand command, string name, System.Data.SqlDbType type, object value, int? size = null)
    {
        var parameter = size.HasValue
            ? command.Parameters.Add(name, type, size.Value)
            : command.Parameters.Add(name, type);
        parameter.Value = value;
    }

    private static double CosineSimilarity(IReadOnlyList<float> left, IReadOnlyList<float> right)
    {
        if (left.Count != right.Count || left.Count == 0)
        {
            return 0;
        }

        double dotProduct = 0;
        double leftMagnitude = 0;
        double rightMagnitude = 0;
        for (var index = 0; index < left.Count; index++)
        {
            dotProduct += left[index] * right[index];
            leftMagnitude += left[index] * left[index];
            rightMagnitude += right[index] * right[index];
        }

        return leftMagnitude == 0 || rightMagnitude == 0
            ? 0
            : dotProduct / (Math.Sqrt(leftMagnitude) * Math.Sqrt(rightMagnitude));
    }
}
