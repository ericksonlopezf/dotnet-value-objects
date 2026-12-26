// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Centralized validation and normalization pipeline for string-based Value Objects.
/// Ensures consistent behavior across all VOs: unpaired UTF-16 surrogate rejection, control character rejection,
/// whitespace normalization, length validation, and timeout-bounded pattern matching.
/// </summary>
internal static partial class StringPipeline
{
    [GeneratedRegex(@"^[\p{L}\p{M}'\u2019 .-]+$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 250)]
    private static partial Regex HumanNameRegex();

    [GeneratedRegex(@"^[\p{L}\p{M}\p{N}&.,'\u2019()/#@+:; -]+$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 250)]
    private static partial Regex BusinessNameRegex();

    [GeneratedRegex(@"^[A-Z0-9][A-Z0-9._/-]*$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 250)]
    private static partial Regex CodeRegex();

    [GeneratedRegex(@"^[A-Z0-9][A-Z0-9 ._/-]*$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 250)]
    private static partial Regex LooseIdentifierRegex();

    [GeneratedRegex(@"^[A-Z0-9][A-Z0-9 ._/@|:+-]*$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 250)]
    private static partial Regex AuditActorRegex();

    /// <summary>Gets the regular expression pattern for human names (letters, marks, ASCII/typographic apostrophes, spaces, periods, hyphens).</summary>
    public static Regex HumanNamePattern => HumanNameRegex();

    /// <summary>Gets the regular expression pattern for business names (letters, marks, digits, common punctuation).</summary>
    public static Regex BusinessNamePattern => BusinessNameRegex();

    /// <summary>Gets the regular expression pattern for strict code formats (alphanumeric, periods, underscores, slashes, hyphens).</summary>
    public static Regex CodePattern => CodeRegex();

    /// <summary>Gets the regular expression pattern for loose identifiers (alphanumeric, spaces, periods, underscores, slashes, hyphens).</summary>
    public static Regex LooseIdentifierPattern => LooseIdentifierRegex();

    /// <summary>Gets the regular expression pattern for audit actor identifiers (supports email `@`, OAuth `|`, URN `:`, and `+`).</summary>
    public static Regex AuditActorPattern => AuditActorRegex();

    /// <summary>
    /// Validates and constructs a value object through the standard normalization and validation pipeline.
    /// </summary>
    public static Result<T> Required<T>(
        string? value,
        string fieldName,
        int minLength,
        int maxLength,
        Func<string, T> factory,
        Func<string, string>? normalize = null,
        Regex? pattern = null,
        string? patternMessage = null)
    {
        if (value is null || string.IsNullOrWhiteSpace(value))
        {
            return Result<T>.Failure(Error.Validation(
                $"{fieldName}.Required",
                $"{fieldName} is required."));
        }

        int preAllocationCeiling = Math.Max(4_096, (int)Math.Min((long)maxLength * 4L, 40_000L));
        if (value.Length > preAllocationCeiling)
        {
            return Result<T>.Failure(Error.Validation(
                $"{fieldName}.TooLong",
                $"{fieldName} must contain at most {maxLength} characters."));
        }

        if (ContainsUnpairedSurrogate(value.AsSpan()))
        {
            return Result<T>.Failure(Error.Validation(
                $"{fieldName}.ControlCharacters",
                $"{fieldName} contains malformed UTF-16 surrogate characters."));
        }

        string trimmed = value.Trim();
        string rawNormalized = normalize is null ? trimmed : normalize(trimmed).Trim();

        if (ContainsUnpairedSurrogate(rawNormalized.AsSpan()))
        {
            return Result<T>.Failure(Error.Validation(
                $"{fieldName}.ControlCharacters",
                $"{fieldName} contains malformed UTF-16 surrogate characters."));
        }

        string normalized = rawNormalized.Normalize(NormalizationForm.FormC);

        if (ContainsControlCharacters(normalized))
        {
            return Result<T>.Failure(Error.Validation(
                $"{fieldName}.ControlCharacters",
                $"{fieldName} cannot contain control characters."));
        }

        if (normalized.Length < minLength)
        {
            return Result<T>.Failure(Error.Validation(
                $"{fieldName}.TooShort",
                $"{fieldName} must contain at least {minLength} characters."));
        }

        if (normalized.Length > maxLength)
        {
            return Result<T>.Failure(Error.Validation(
                $"{fieldName}.TooLong",
                $"{fieldName} must contain at most {maxLength} characters."));
        }

        if (pattern is not null && !SafeIsMatch(pattern, normalized))
        {
            return Result<T>.Failure(Error.Validation(
                $"{fieldName}.InvalidFormat",
                patternMessage ?? $"{fieldName} has an invalid format."));
        }

        return Result<T>.Success(factory(normalized));
    }

    /// <summary>
    /// Evaluates a regular expression safely, treating <see cref="RegexMatchTimeoutException"/> as a non-match validation failure.
    /// </summary>
    public static bool SafeIsMatch(Regex pattern, string input)
    {
        try
        {
            return pattern.IsMatch(input);
        }
        catch (RegexMatchTimeoutException)
        {
            return false;
        }
    }

    /// <summary>
    /// Validates and returns the normalized string using standard pipeline rules.
    /// </summary>
    public static Result<string> RequiredString(
        string? value,
        string fieldName,
        int minLength,
        int maxLength,
        Func<string, string>? normalize = null,
        Regex? pattern = null,
        string? patternMessage = null)
    {
        return Required(value, fieldName, minLength, maxLength,
            static v => v, normalize, pattern, patternMessage);
    }

    /// <summary>
    /// Determines whether the character span contains any unpaired UTF-16 high or low surrogate code unit.
    /// </summary>
    public static bool ContainsUnpairedSurrogate(ReadOnlySpan<char> span)
    {
        for (int i = 0; i < span.Length; i++)
        {
            char c = span[i];
            if (char.IsHighSurrogate(c))
            {
                if (i + 1 >= span.Length || !char.IsLowSurrogate(span[i + 1]))
                {
                    return true;
                }

                i++;
            }
            else if (char.IsLowSurrogate(c))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Performs branchless constant-time equality comparison across two UTF-16 strings without leaking content or length match timing.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    public static bool FixedTimeEquals(string? left, string? right)
    {
        if (left is null || right is null)
        {
            return left is null && right is null;
        }

        int leftLen = left.Length;
        int rightLen = right.Length;
        int diff = leftLen ^ rightLen;
        int maxLen = leftLen >= rightLen ? leftLen : rightLen;
        for (int i = 0; i < maxLen; i++)
        {
            int lc = i < leftLen ? left[i] : 0;
            int rc = i < rightLen ? right[i] : 0;
            diff |= lc ^ rc;
        }

        return diff == 0;
    }

    /// <summary>
    /// Performs branchless constant-time ordinal comparison across two UTF-16 strings without early exit.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    public static int FixedTimeCompareTo(string? left, string? right)
    {
        if (left is null || right is null)
        {
            if (left is null && right is null) return 0;
            return left is null ? -1 : 1;
        }

        int leftLen = left.Length;
        int rightLen = right.Length;
        int maxLen = leftLen >= rightLen ? leftLen : rightLen;
        int minLen = leftLen <= rightLen ? leftLen : rightLen;

        int result = 0;
        int decided = 0;

        for (int i = 0; i < maxLen; i++)
        {
            int lc = i < leftLen ? left[i] : 0;
            int rc = i < rightLen ? right[i] : 0;
            int diff = lc - rc;

            int inCommon = (i - minLen) >> 31;
            int nonZero = (diff | -diff) >> 31;
            int sign = (diff >> 31) | 1;
            int selectMask = ~decided & inCommon & nonZero;

            result |= selectMask & sign;
            decided |= selectMask;
        }

        int lenDiff = leftLen - rightLen;
        int lenNonZero = (lenDiff | -lenDiff) >> 31;
        int lenSign = (lenDiff >> 31) | 1;
        result |= ~decided & lenNonZero & lenSign;

        return result;
    }

    /// <summary>
    /// Trims and collapses multiple whitespace characters into a single space.
    /// </summary>
    public static string CollapseWhitespace(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;

        var builder = new StringBuilder(value.Length);
        bool hasPendingSpace = false;

        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            if (char.IsWhiteSpace(c))
            {
                if (builder.Length > 0)
                {
                    hasPendingSpace = true;
                }
            }
            else
            {
                if (hasPendingSpace)
                {
                    builder.Append(' ');
                    hasPendingSpace = false;
                }

                builder.Append(c);
            }
        }

        return builder.ToString();
    }

    /// <summary>Normalizes a human name by trimming and collapsing multiple spaces into a single space.</summary>
    public static string NormalizeHumanName(string value) => CollapseWhitespace(value);

    /// <summary>Normalizes a business name by trimming and collapsing multiple spaces into a single space.</summary>
    public static string NormalizeBusinessName(string value) => CollapseWhitespace(value);

    /// <summary>Trims and converts the string to uppercase invariant.</summary>
    public static string NormalizeTrimUpper(string value) => value.Trim().ToUpperInvariant();

    /// <summary>Collapses whitespace and converts the code to uppercase invariant.</summary>
    public static string NormalizeCode(string value) => CollapseWhitespace(value).ToUpperInvariant();

    /// <summary>Trims and converts the string to lowercase invariant.</summary>
    public static string NormalizeLower(string value) => value.Trim().ToLowerInvariant();

    /// <summary>
    /// Determines whether the string contains any Unicode control, format (BiDi/zero-width), unassigned, or unpaired surrogate characters in a single O(N) pass.
    /// </summary>
    public static bool ContainsControlCharacters(string value) =>
        value is not null && ContainsControlCharacters(value.AsSpan());

    /// <summary>
    /// Determines whether the character span contains any Unicode control, format (BiDi/zero-width), unassigned, or unpaired surrogate characters in a single O(N) pass.
    /// </summary>
    public static bool ContainsControlCharacters(ReadOnlySpan<char> span)
    {
        for (int i = 0; i < span.Length; i++)
        {
            char c = span[i];
            if (c <= 0x007F)
            {
                if (c < 0x0020 || c == 0x007F)
                {
                    return true;
                }

                continue;
            }

            if (char.IsHighSurrogate(c))
            {
                if (i + 1 >= span.Length || !char.IsLowSurrogate(span[i + 1]))
                {
                    return true;
                }

                i++;
                continue;
            }

            if (char.IsLowSurrogate(c) || char.IsControl(c))
            {
                return true;
            }

            UnicodeCategory category = char.GetUnicodeCategory(c);
            if (category is UnicodeCategory.Format or UnicodeCategory.OtherNotAssigned)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Strips Unicode Category 'Format' (Cf) characters (e.g. Zero-Width Non-Joiner, RTL marks) from the string.
    /// </summary>
    public static string StripFormatCharacters(string value)
    {
        if (string.IsNullOrEmpty(value)) return value;

        var builder = new StringBuilder(value.Length);
        foreach (char c in value)
        {
            if (char.GetUnicodeCategory(c) != UnicodeCategory.Format)
            {
                builder.Append(c);
            }
        }

        return builder.ToString();
    }
}
