using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PolicyGuard.Infrastructure.Configuration;

namespace PolicyGuard.Infrastructure.Persistence;

/// <summary>
/// Creates the MVP SQL Server schema.
/// </summary>
public sealed class DatabaseInitializer(
    IOptions<SqlServerOptions> options,
    ILogger<DatabaseInitializer> logger)
{
    /// <summary>
    /// Initializes the database and schema.
    /// </summary>
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        var configuredOptions = options.Value;
        if (string.IsNullOrWhiteSpace(configuredOptions.ConnectionString))
        {
            throw new InvalidOperationException("SqlServer:ConnectionString is required.");
        }

        if (configuredOptions.EmbeddingDimensions < 1)
        {
            throw new InvalidOperationException("EmbeddingDimensions must be greater than zero.");
        }

        var connectionStringBuilder = new SqlConnectionStringBuilder(configuredOptions.ConnectionString);
        if (string.IsNullOrWhiteSpace(connectionStringBuilder.InitialCatalog))
        {
            throw new InvalidOperationException("The SQL Server connection string must specify a database.");
        }

        var masterConnectionStringBuilder = new SqlConnectionStringBuilder(connectionStringBuilder.ConnectionString)
        {
            InitialCatalog = "master"
        };
        await using (var masterConnection = new SqlConnection(masterConnectionStringBuilder.ConnectionString))
        {
            await masterConnection.OpenAsync(cancellationToken);
            await using var createDatabaseCommand = masterConnection.CreateCommand();
            createDatabaseCommand.CommandText = """
                IF DB_ID(@database_name) IS NULL
                BEGIN
                    DECLARE @create_database nvarchar(max) = N'CREATE DATABASE ' + QUOTENAME(@database_name);
                    EXEC sp_executesql @create_database;
                END
                """;
            createDatabaseCommand.Parameters.Add("@database_name", System.Data.SqlDbType.NVarChar, 128).Value = connectionStringBuilder.InitialCatalog;
            await createDatabaseCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        await using var connection = new SqlConnection(connectionStringBuilder.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            IF OBJECT_ID(N'dbo.documents', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.documents (
                    id uniqueidentifier NOT NULL CONSTRAINT pk_documents PRIMARY KEY,
                    file_name nvarchar(260) NOT NULL,
                    content_type nvarchar(255) NOT NULL,
                    storage_path nvarchar(1024) NOT NULL,
                    owner_id nvarchar(450) NOT NULL,
                    created_at_utc datetimeoffset(7) NOT NULL,
                    chunk_count int NOT NULL
                );
            END;

            IF OBJECT_ID(N'dbo.document_chunks', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.document_chunks (
                    id uniqueidentifier NOT NULL CONSTRAINT pk_document_chunks PRIMARY KEY,
                    document_id uniqueidentifier NOT NULL,
                    chunk_index int NOT NULL,
                    content nvarchar(max) NOT NULL,
                    embedding nvarchar(max) NOT NULL,
                    CONSTRAINT fk_document_chunks_documents FOREIGN KEY (document_id)
                        REFERENCES dbo.documents(id) ON DELETE CASCADE,
                    CONSTRAINT uq_document_chunks_document_index UNIQUE (document_id, chunk_index)
                );
            END;

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_documents_owner_id' AND object_id = OBJECT_ID(N'dbo.documents'))
            BEGIN
                CREATE INDEX ix_documents_owner_id ON dbo.documents(owner_id);
            END;

            IF OBJECT_ID(N'dbo.document_role_assignments', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.document_role_assignments (
                    document_id uniqueidentifier NOT NULL,
                    role_name nvarchar(100) NOT NULL,
                    CONSTRAINT pk_document_role_assignments PRIMARY KEY (document_id, role_name),
                    CONSTRAINT fk_document_role_assignments_documents FOREIGN KEY (document_id)
                        REFERENCES dbo.documents(id) ON DELETE CASCADE
                );
            END;

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_document_role_assignments_role' AND object_id = OBJECT_ID(N'dbo.document_role_assignments'))
            BEGIN
                CREATE INDEX ix_document_role_assignments_role ON dbo.document_role_assignments(role_name, document_id);
            END;

            IF OBJECT_ID(N'dbo.audit_log', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.audit_log (
                    id uniqueidentifier NOT NULL CONSTRAINT pk_audit_log PRIMARY KEY,
                    subject_id nvarchar(450) NOT NULL,
                    role nvarchar(100) NOT NULL,
                    question nvarchar(max) NOT NULL,
                    pii_masked bit NOT NULL,
                    answer nvarchar(max) NOT NULL,
                    sources_json nvarchar(max) NOT NULL,
                    response_time_ms bigint NOT NULL,
                    created_at_utc datetimeoffset(7) NOT NULL
                );
            END;

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_audit_log_subject_created' AND object_id = OBJECT_ID(N'dbo.audit_log'))
            BEGIN
                CREATE INDEX ix_audit_log_subject_created ON dbo.audit_log(subject_id, created_at_utc);
            END;
            """;

        await command.ExecuteNonQueryAsync(cancellationToken);
        logger.LogInformation("PolicyGuard SQL Server schema is ready with {Dimensions}-dimensional embeddings.", configuredOptions.EmbeddingDimensions);
    }
}
