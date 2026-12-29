using System.Text.RegularExpressions;
using PolicyGuard.Application.Abstractions;
using PolicyGuard.Application.Models;

namespace PolicyGuard.Infrastructure.Privacy;

/// <summary>
/// Applies deterministic, dependency-free masking rules for common PII types.
/// </summary>
public sealed class PiiMaskingService : IPiiMaskingService
{
    private static readonly Regex EmailRegex = new(
        @"(?<![\w.+-])[\w.!#$%&'*+/=?^`{|}~-]+@[\w-]+(?:\.[\w-]+)+(?![\w.-])",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex IbanRegex = new(
        @"\b[A-Z]{2}\d{2}(?:[\s-]?[A-Z0-9]){11,30}\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex PhoneRegex = new(
        @"(?<!\w)(?:\+\d{1,3}[\s.-]?)?(?:\(\d{3}\)[\s.-]?)?\d{3}[\s.-]\d{3}[\s.-]\d{4}(?!\w)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex LabeledNameRegex = new(
        @"(?im)(?<prefix>\b(?:employee\s+name|contact|reporter|requestor|person)\s*:\s*)(?<value>[A-Z][\p{L}'-]+(?:\s+[A-Z][\p{L}'-]+){1,3})\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <inheritdoc />
    public PiiMaskingResult Mask(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var replacements = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var counters = new Dictionary<string, int>(StringComparer.Ordinal);
        var wasMasked = false;

        var originalText = text;
        text = ReplaceMatches(text, EmailRegex, "EMAIL", match => match.Value.Trim().ToLowerInvariant(), replacements, counters);
        wasMasked |= !string.Equals(originalText, text, StringComparison.Ordinal);

        originalText = text;
        text = ReplaceMatches(text, IbanRegex, "IBAN", match => RemoveSeparators(match.Value).ToUpperInvariant(), replacements, counters);
        wasMasked |= !string.Equals(originalText, text, StringComparison.Ordinal);

        originalText = text;
        text = ReplaceMatches(text, PhoneRegex, "PHONE", match => RemoveSeparators(match.Value), replacements, counters);
        wasMasked |= !string.Equals(originalText, text, StringComparison.Ordinal);

        originalText = text;
        text = LabeledNameRegex.Replace(text, match =>
        {
            var normalized = Regex.Replace(match.Groups["value"].Value.Trim(), @"\s+", " ", RegexOptions.CultureInvariant);
            var placeholder = GetPlaceholder("PERSON", normalized, replacements, counters);
            return $"{match.Groups["prefix"].Value}{placeholder}";
        });
        wasMasked |= !string.Equals(originalText, text, StringComparison.Ordinal);

        return new PiiMaskingResult(text, wasMasked);
    }

    private static string ReplaceMatches(
        string text,
        Regex regex,
        string category,
        Func<Match, string> normalizer,
        IDictionary<string, string> replacements,
        IDictionary<string, int> counters)
    {
        return regex.Replace(text, match =>
            GetPlaceholder(category, normalizer(match), replacements, counters));
    }

    private static string GetPlaceholder(
        string category,
        string normalizedValue,
        IDictionary<string, string> replacements,
        IDictionary<string, int> counters)
    {
        var key = $"{category}:{normalizedValue}";
        if (replacements.TryGetValue(key, out var placeholder))
        {
            return placeholder;
        }

        counters[category] = counters.TryGetValue(category, out var count) ? count + 1 : 1;
        placeholder = $"[{category}_{counters[category]}]";
        replacements[key] = placeholder;
        return placeholder;
    }

    private static string RemoveSeparators(string value) =>
        value.Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal)
            .Replace(".", string.Empty, StringComparison.Ordinal)
            .Replace("(", string.Empty, StringComparison.Ordinal)
            .Replace(")", string.Empty, StringComparison.Ordinal);
}
