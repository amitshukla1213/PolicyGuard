using Microsoft.AspNetCore.Components.Forms;
using PolicyGuard.Application.Abstractions;
using PolicyGuard.Application.Models;
using PolicyGuard.Application.Authorization;

namespace PolicyGuard.Web.ViewModels;

/// <summary>
/// Presentation state and commands for the PolicyGuard home screen.
/// </summary>
public sealed class HomeViewModel(
    IDocumentService documentService,
    IAssistantService assistantService,
    ICurrentUser currentUser)
{
    private const long MaximumFileSize = 25 * 1024 * 1024;

    /// <summary>
    /// Gets or sets the question entered by the user.
    /// </summary>
    public string Question { get; set; } = string.Empty;

    /// <summary>
    /// Gets the selected browser file.
    /// </summary>
    public IBrowserFile? SelectedFile { get; private set; }

    /// <summary>
    /// Gets the generated answer.
    /// </summary>
    public string? Answer { get; private set; }

    /// <summary>
    /// Gets the answer sources.
    /// </summary>
    public IReadOnlyList<SourceCitation> Sources { get; private set; } = [];

    /// <summary>
    /// Gets the current status message.
    /// </summary>
    public string? StatusMessage { get; private set; }

    /// <summary>
    /// Gets a value indicating whether a command is running.
    /// </summary>
    public bool IsBusy { get; private set; }

    /// <summary>
    /// Gets the roles selected for the next uploaded document.
    /// </summary>
    public HashSet<string> SelectedAccessRoles { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets the supported document access roles.
    /// </summary>
    public IReadOnlyList<string> AvailableAccessRoles { get; private set; } = [];

    /// <summary>
    /// Loads the roles assigned to the current user for document access selection.
    /// </summary>
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        var user = await currentUser.GetAsync(cancellationToken);
        AvailableAccessRoles = user.Roles
            .Where(PolicyGuardRoles.IsSupported)
            .OrderBy(role => role)
            .ToArray();

        foreach (var role in AvailableAccessRoles)
        {
            SelectedAccessRoles.Add(role);
        }
    }

    /// <summary>
    /// Gets whether a role is selected for the next upload.
    /// </summary>
    public bool IsAccessRoleSelected(string role) => SelectedAccessRoles.Contains(role);

    /// <summary>
    /// Changes whether a role is selected for the next upload.
    /// </summary>
    public void SetAccessRole(string role, bool selected)
    {
        if (selected)
        {
            SelectedAccessRoles.Add(role);
        }
        else
        {
            SelectedAccessRoles.Remove(role);
        }
    }

    /// <summary>
    /// Selects a document for upload.
    /// </summary>
    public void SetFile(InputFileChangeEventArgs args)
    {
        SelectedFile = args.File;
        StatusMessage = SelectedFile is null ? "No file selected." : $"Selected {SelectedFile.Name}.";
    }

    /// <summary>
    /// Uploads and indexes the selected document.
    /// </summary>
    public async Task UploadAsync()
    {
        if (SelectedFile is null)
        {
            StatusMessage = "Select a PDF, Markdown, or text file first.";
            return;
        }

        IsBusy = true;
        StatusMessage = "Extracting text and creating embeddings...";
        try
        {
            await using var stream = SelectedFile.OpenReadStream(MaximumFileSize);
            var result = await documentService.IngestAsync(
                SelectedFile.Name,
                SelectedFile.ContentType,
                stream,
                accessRoles: SelectedAccessRoles.Count == 0 ? null : SelectedAccessRoles.ToArray());
            StatusMessage = $"Indexed {result.Document.FileName} in {result.IndexedChunks} searchable chunks.";
        }
        catch (Exception exception)
        {
            StatusMessage = $"Upload failed: {exception.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Asks the assistant a question grounded in accessible documents.
    /// </summary>
    public async Task AskAsync()
    {
        if (string.IsNullOrWhiteSpace(Question))
        {
            StatusMessage = "Enter a question first.";
            return;
        }

        IsBusy = true;
        StatusMessage = "Searching indexed documents...";
        try
        {
            var response = await assistantService.AskAsync(Question);
            Answer = response.Answer;
            Sources = response.Sources;
            StatusMessage = $"Answer generated from {Sources.Count} source chunks.";
        }
        catch (Exception exception)
        {
            StatusMessage = $"Question failed: {exception.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
