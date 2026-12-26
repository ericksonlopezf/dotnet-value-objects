// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Represents a validated Dominican Republic Social Security Number (NSS - Social Security Treasury / TSS).
/// Exactly 9 ASCII numeric digits validated against the official TSS Modulo 9 (SUIR Plus) / Modulo 10 check-digit algorithm.
/// </summary>
[RegulatoryRule("DO.TSS.001")]
[SensitiveData]
[DebuggerDisplay("{ToMaskedString(),nq}")]
public sealed record Nss : StringValueObject<Nss>, IParsable<Nss>, ISpanParsable<Nss>, IFormattable
{
    private const int MaxInputLength = 32;

    private Nss(string value) : base(value) { }

    /// <summary>Reconstitutes an instance from persistence storage without validation.</summary>
    internal static Nss Reconstitute(string value) => new(value);

    /// <summary>Hydrates an instance from persistence storage.</summary>
    internal static Nss Hydrate(string value) => new(value);

    /// <summary>
    /// Creates a validated <see cref="Nss"/> instance from a raw or formatted 9-digit string.
    /// </summary>
    /// <param name="value">The raw or formatted 9-digit NSS string (hyphens and whitespace are stripped).</param>
    /// <returns>A <see cref="Result{Nss}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Nss> Create(string? value)
    {
        if (value is null || value.Length == 0)
        {
            return Result<Nss>.Failure(Error.Validation(
                "Nss.Required", "NSS is required."));
        }

        if (value.Length > MaxInputLength)
        {
            return Result<Nss>.Failure(Error.Validation(
                "Nss.InvalidLength", "NSS input exceeds maximum allowed length."));
        }

        return CreateFromSpan(value.AsSpan());
    }

    private static Result<Nss> CreateFromSpan(ReadOnlySpan<char> value)
    {
        if (value.Length > MaxInputLength)
        {
            return Result<Nss>.Failure(Error.Validation(
                "Nss.InvalidLength", "NSS input exceeds maximum allowed length."));
        }

        if (value.IsEmpty || value.IsWhiteSpace())
        {
            return Result<Nss>.Failure(Error.Validation(
                "Nss.Required", "NSS is required."));
        }

        Span<char> digitsBuffer = stackalloc char[9];
        int digitCount = 0;
        bool exceededMaxDigits = false;
        foreach (char c in value)
        {
            if (char.IsAsciiDigit(c))
            {
                if (digitCount >= 9)
                {
                    exceededMaxDigits = true;
                }
                else
                {
                    digitsBuffer[digitCount++] = c;
                }
            }
            else if (c != '-' && !char.IsWhiteSpace(c))
            {
                return Result<Nss>.Failure(Error.Validation(
                    "Nss.InvalidCharacters", "NSS must contain only numeric digits, hyphens, or whitespace."));
            }
        }

        if (exceededMaxDigits || digitCount != 9)
        {
            return Result<Nss>.Failure(Error.Validation(
                "Nss.InvalidLength", "NSS must contain exactly 9 numeric digits."));
        }

        ReadOnlySpan<char> digits = digitsBuffer[..9];
        if (!NssChecksum.ValidateNss(digits))
        {
            return Result<Nss>.Failure(Error.Validation(
                "Nss.InvalidCheckDigit", "NSS has an invalid TSS Modulo 9/10 check digit."));
        }

        return Result<Nss>.Success(new Nss(digits.ToString()));
    }

    /// <summary>
    /// Gets the NSS formatted in the standard format: <c>XXX-XXXXXX</c>.
    /// </summary>
    public string Formatted => Value.Length == 9 ? $"{Value[..3]}-{Value[3..]}" : Value;

    /// <summary>
    /// Returns a PII-redacted representation of the NSS (<c>***-***XXX</c>) suitable for logs and debuggers.
    /// </summary>
    /// <returns>The masked NSS string.</returns>
    public string ToMaskedString() => Value.Length switch
    {
        9 => $"***-***{Value[6..9]}",
        0 => string.Empty,
        _ => "***"
    };

    /// <summary>
    /// Formats the NSS according to the specified format specifier (<c>"M"</c> for masked, <c>"G"</c> or empty for canonical unmasked).
    /// </summary>
    /// <param name="format">The format specifier (<c>"M"</c> for masked; <c>"G"</c>, <see langword="null"/>, or empty for canonical).</param>
    /// <param name="formatProvider">An optional format provider.</param>
    /// <returns>The formatted NSS representation.</returns>
    /// <exception cref="FormatException"><paramref name="format"/> is not a supported format specifier.</exception>
    public string ToString(string? format, IFormatProvider? formatProvider = null)
    {
        if (string.IsNullOrEmpty(format) || string.Equals(format, "G", StringComparison.OrdinalIgnoreCase))
        {
            return ToString();
        }

        if (string.Equals(format, "M", StringComparison.OrdinalIgnoreCase))
        {
            return ToMaskedString();
        }

        throw new FormatException($"The '{format}' format string is not supported.");
    }

    /// <summary>
    /// Parses a string into a validated <see cref="Nss"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Nss"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 9-digit Dominican NSS.</exception>
    public static Nss Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Attempts to parse a string into an <see cref="Nss"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Nss"/> if parsing succeeded; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [NotNullWhen(true)] out Nss? result)
    {
        if (s is null)
        {
            result = null;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="Nss"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Nss"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 9-digit Dominican NSS.</exception>
    public static Nss Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        Result<Nss> res = CreateFromSpan(s);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into an <see cref="Nss"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Nss"/> if parsing succeeded; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, [NotNullWhen(true)] out Nss? result)
    {
        Result<Nss> res = CreateFromSpan(s);
        if (res.IsSuccess)
        {
            result = res.Value;
            return true;
        }

        result = null;
        return false;
    }
}
