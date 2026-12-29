using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;
using PolicyGuard.Application.Abstractions;
using PolicyGuard.Infrastructure.Configuration;
using PolicyGuard.Infrastructure.Identity;
using PolicyGuard.Infrastructure.Gemini;
using PolicyGuard.Infrastructure.Persistence;
using PolicyGuard.Infrastructure.Privacy;
using PolicyGuard.Infrastructure.Storage;

namespace PolicyGuard.Infrastructure;

/// <summary>
/// Registers PolicyGuard infrastructure adapters.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds persistence, storage, Identity persistence, and Gemini adapters.
    /// </summary>
    public static IServiceCollection AddPolicyGuardInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<GeminiOptions>().Bind(configuration.GetSection("Gemini"));
        services.AddOptions<SqlServerOptions>().Bind(configuration.GetSection("SqlServer"));
        services.AddOptions<StorageOptions>().Bind(configuration.GetSection("Storage"));

        services.AddHttpContextAccessor();
        var connectionString = configuration.GetConnectionString("PolicyGuard")
            ?? configuration.GetSection("SqlServer")["ConnectionString"]
            ?? throw new InvalidOperationException("SqlServer:ConnectionString is required.");
        var identityConnectionString = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connectionString)
        {
            InitialCatalog = "PolicyGuardIdentity"
        }.ConnectionString;
        services.AddDbContext<PolicyGuardIdentityDbContext>(options => options.UseSqlServer(identityConnectionString));
        services.AddScoped<IdentityDatabaseInitializer>();
        services.AddSingleton<DatabaseInitializer>();
        services.AddScoped<IDocumentRepository, SqlServerDocumentRepository>();
        services.AddScoped<IAuditLogWriter, SqlServerAuditLogWriter>();
        services.AddSingleton<IPiiMaskingService, PiiMaskingService>();
        services.AddSingleton<IDocumentStorage, LocalDocumentStorage>();
        services.AddScoped<ITextExtractor, PdfTextExtractor>();
        services.AddScoped<ICurrentUser, AuthenticatedCurrentUser>();

        services.AddHttpClient<GeminiEmbeddingService>((sp, client) =>
        {
            var apiKey = sp.GetRequiredService<IOptions<GeminiOptions>>().Value.ApiKey;
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new InvalidOperationException("Gemini:ApiKey is required. Configure it with user secrets or an environment variable.");
            }

            client.BaseAddress = new Uri("https://generativelanguage.googleapis.com/");
            client.DefaultRequestHeaders.Add("x-goog-api-key", apiKey);
            client.Timeout = TimeSpan.FromMinutes(5);
        });
        services.AddHttpClient<GeminiChatCompletionService>((sp, client) =>
        {
            var apiKey = sp.GetRequiredService<IOptions<GeminiOptions>>().Value.ApiKey;
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new InvalidOperationException("Gemini:ApiKey is required. Configure it with user secrets or an environment variable.");
            }

            client.BaseAddress = new Uri("https://generativelanguage.googleapis.com/");
            client.DefaultRequestHeaders.Add("x-goog-api-key", apiKey);
            client.Timeout = TimeSpan.FromMinutes(5);
        });
        services.AddScoped<IEmbeddingService>(sp => sp.GetRequiredService<GeminiEmbeddingService>());
        services.AddScoped<IChatCompletionService>(sp => sp.GetRequiredService<GeminiChatCompletionService>());

        return services;
    }
}
