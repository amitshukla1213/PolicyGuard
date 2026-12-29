namespace PolicyGuard.Application.Models;

/// <summary>
/// Contains masked text and whether any personal data was detected.
/// </summary>
public sealed record PiiMaskingResult(string Text, bool WasMasked);
