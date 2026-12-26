// Copyright © Erickson Lopez. MIT License.
using System.Text.RegularExpressions;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents a BCP 47 locale or culture code identifier (supporting <c>ll</c>, <c>ll-CC</c>, <c>ll-Ssss</c>, and <c>ll-Ssss-CC</c>).
/// </summary>
public sealed partial record LocaleCode : StringValueObject<LocaleCode>
{
    [GeneratedRegex(@"^[a-z]{2,3}(?:-[A-Z][a-z]{3})?(?:-(?:[A-Z]{2}|[0-9]{3}))?$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 250)]
    private static partial Regex LocalePattern();

    private LocaleCode(string value) : base(value) { }

    /// <summary>
    /// Creates a validated <see cref="LocaleCode"/> instance after normalizing language (lowercase), optional script (TitleCase), and region (UPPERCASE).
    /// </summary>
    /// <param name="value">The locale identifier string.</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the validated locale code, or a validation failure.</returns>
    public static Result<LocaleCode> Create(string? value)
    {
        return StringPipeline.Required(value, nameof(LocaleCode), 2, 10,
            static n => new LocaleCode(n), NormalizeLocale,
            LocalePattern(),
            "Locale code must be formatted as 'language' or 'language-COUNTRY' (e.g., 'es-DO', 'en-US').");
    }

    private static string NormalizeLocale(string raw)
    {
        string trimmed = raw.Trim().Replace('_', '-');
        string[] parts = trimmed.Split('-');
        if (parts.Length == 1)
        {
            return parts[0].ToLowerInvariant();
        }

        parts[0] = parts[0].ToLowerInvariant();
        for (int i = 1; i < parts.Length; i++)
        {
            string subtag = parts[i];
            if (subtag.Length == 4 && IsAllAsciiLetters(subtag))
            {
                parts[i] = string.Concat(
                    char.ToUpperInvariant(subtag[0]).ToString(),
                    subtag.Substring(1).ToLowerInvariant());
            }
            else
            {
                parts[i] = subtag.ToUpperInvariant();
            }
        }

        return string.Join("-", parts);
    }

    private static bool IsAllAsciiLetters(string value)
    {
        for (int i = 0; i < value.Length; i++)
        {
            if (!char.IsAsciiLetter(value[i]))
            {
                return false;
            }
        }

        return true;
    }
}
