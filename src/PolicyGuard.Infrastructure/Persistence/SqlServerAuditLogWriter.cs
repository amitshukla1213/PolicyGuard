using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using PolicyGuard.Application.Abstractions;
using PolicyGuard.Application.Models;
using PolicyGuard.Infrastructure.Configuration;

namespace PolicyGuard.Infrastructure.Persistence;

/// <summary>
/// Persists assistant audit records in SQL Server.
/// </summary>
public sealed class SqlServerAuditLogWriter(IOptions<SqlServerOptions> options) : IAuditLogWriter
{
    /// <inheritdoc />
    public async Task WriteAsync(AuditRecord record, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(options.Value.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO audit_log (
                id, subject_id, role, question, pii_masked, answer, sources_json, response_time_ms, created_at_utc)
            VALUES (
                @id, @subject_id, @role, @question, @pii_masked, @answer, @sources_json, @response_time_ms, @created_at_utc)
            """;

        AddParameter(command, "@id", System.Data.SqlDbType.UniqueIdentifier, record.Id);
        AddParameter(command, "@subject_id", System.Data.SqlDbType.NVarChar, record.SubjectId, 450);
        AddParameter(command, "@role", System.Data.SqlDbType.NVarChar, record.Role, 100);
        AddParameter(command, "@question", System.Data.SqlDbType.NVarChar, record.Question, -1);
        AddParameter(command, "@pii_masked", System.Data.SqlDbType.Bit, record.PiiMasked);
        AddParameter(command, "@answer", System.Data.SqlDbType.NVarChar, record.Answer, -1);
        AddParameter(command, "@sources_json", System.Data.SqlDbType.NVarChar, JsonSerializer.Serialize(record.Sources), -1);
        AddParameter(command, "@response_time_ms", System.Data.SqlDbType.BigInt, record.ResponseTimeMilliseconds);
        AddParameter(command, "@created_at_utc", System.Data.SqlDbType.DateTimeOffset, record.CreatedAtUtc);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static void AddParameter(SqlCommand command, string name, System.Data.SqlDbType type, object value, int? size = null)
    {
        var parameter = size.HasValue
            ? command.Parameters.Add(name, type, size.Value)
            : command.Parameters.Add(name, type);
        parameter.Value = value;
    }
}
