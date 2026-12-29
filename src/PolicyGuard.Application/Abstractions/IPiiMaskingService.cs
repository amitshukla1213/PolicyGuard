using PolicyGuard.Application.Models;

namespace PolicyGuard.Application.Abstractions;

/// <summary>
/// Masks personal data before text is persisted or sent to an AI provider.
/// </summary>
public interface IPiiMaskingService
{
    /// <summary>
    /// Replaces detected personal data with deterministic placeholders.
    /// </summary>
    PiiMaskingResult Mask(string text);
}
