using PolicyGuard.Web.Components;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;
using PolicyGuard.Application.Abstractions;
using PolicyGuard.Application.Services;
using PolicyGuard.Infrastructure;
using PolicyGuard.Infrastructure.Persistence;
using PolicyGuard.Infrastructure.Identity;
using PolicyGuard.Application.Authorization;
using PolicyGuard.Web.Contracts;
using PolicyGuard.Web.ViewModels;
using PolicyGuard.Web.Identity;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddPolicyGuardInfrastructure(builder.Configuration);
builder.Services.AddScoped<ICurrentUser, BlazorCurrentUser>();
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.Password.RequireNonAlphanumeric = false;
    })
    .AddDefaultUI()
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<PolicyGuardIdentityDbContext>();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddRazorPages();
builder.Services.AddAuthorization();
builder.Services.AddScoped<IDocumentService, DocumentService>();
builder.Services.AddScoped<IAssistantService, AssistantService>();
builder.Services.AddScoped<HomeViewModel>();
builder.Services.AddHealthChecks();
builder.Services.AddRateLimiter(options => options.AddFixedWindowLimiter("document-ingestion", limiterOptions =>
{
    limiterOptions.PermitLimit = 10;
    limiterOptions.Window = TimeSpan.FromMinutes(1);
    limiterOptions.QueueLimit = 0;
}));
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation())
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddRuntimeInstrumentation());

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    try
    {
        await scope.ServiceProvider.GetRequiredService<IdentityDatabaseInitializer>().InitializeAsync();
        await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync();
    }
    catch (Exception exception)
    {
        scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
            .CreateLogger("PolicyGuard.Startup")
            .LogWarning(exception, "Database initialization was skipped. Start SQL Server LocalDB before indexing documents.");
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
app.UseRateLimiter();

app.MapStaticAssets();
app.MapHealthChecks("/health");
app.MapPost("/api/documents", async (HttpRequest request, IDocumentService documentService, CancellationToken cancellationToken) =>
{
    var fileName = request.Headers["X-File-Name"].ToString();
    if (string.IsNullOrWhiteSpace(fileName) || request.ContentLength is null or <= 0)
    {
        return Results.BadRequest("X-File-Name and a non-empty request body are required.");
    }

    var contentType = request.ContentType ?? "application/octet-stream";
    await using var stream = new MemoryStream();
    await request.Body.CopyToAsync(stream, cancellationToken);
    stream.Position = 0;
    return Results.Ok(await documentService.IngestAsync(fileName, contentType, stream, cancellationToken));
}).RequireRateLimiting("document-ingestion").RequireAuthorization();
app.MapPost("/api/assistant/ask", async (AskRequest request, IAssistantService assistantService, CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.Question))
    {
        return Results.BadRequest("Question is required.");
    }

    return Results.Ok(await assistantService.AskAsync(request.Question, cancellationToken));
}).RequireAuthorization();
app.MapPost("/api/admin/users/{email}/roles/{role}", async (
    string email,
    string role,
    UserManager<ApplicationUser> userManager,
    CancellationToken cancellationToken) =>
{
    if (!PolicyGuardRoles.IsSupported(role))
    {
        return Results.BadRequest($"Unsupported role. Use one of: {string.Join(", ", PolicyGuardRoles.All)}.");
    }

    var user = await userManager.FindByEmailAsync(email);
    if (user is null)
    {
        return Results.NotFound("User not found.");
    }

    if (!await userManager.IsInRoleAsync(user, role))
    {
        var result = await userManager.AddToRoleAsync(user, role);
        if (!result.Succeeded)
        {
            return Results.Problem(string.Join(';', result.Errors.Select(error => error.Description)));
        }
    }

    return Results.Ok(new { user.Email, Role = role });
}).RequireAuthorization(policy => policy.RequireRole("IT"));
app.MapRazorPages();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
