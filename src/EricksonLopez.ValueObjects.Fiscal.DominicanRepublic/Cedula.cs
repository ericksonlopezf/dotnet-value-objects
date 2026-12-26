// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Represents a validated Dominican Republic Cédula de Identidad y Electoral.
/// Exactly 11 ASCII numeric digits validated against official JCE series ranges (001–155, 223–229, and 402)
/// and the official Modulo 10 (Luhn) checksum algorithm.
/// </summary>
[RegulatoryRule("BASE.ID.006")]
[SensitiveData]
[DebuggerDisplay("{ToMaskedString(),nq}")]
public sealed record Cedula : StringValueObject<Cedula>, IParsable<Cedula>, ISpanParsable<Cedula>, IFormattable
{
    private const int MaxInputLength = 32;

    private Cedula(string value) : base(value) { }

    /// <summary>
    /// Creates a validated <see cref="Cedula"/> instance from a raw or formatted 11-digit string.
    /// </summary>
    /// <param name="value">The raw or formatted 11-digit Cédula string (hyphens and whitespace are stripped).</param>
    /// <returns>A <see cref="Result{Cedula}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Cedula> Create(string? value)
    {
        if (value is null || value.Length == 0)
        {
            return Result<Cedula>.Failure(Error.Validation(
                "Cedula.Required", "Cedula is required."));
        }

        if (value.Length > MaxInputLength)
        {
            return Result<Cedula>.Failure(Error.Validation(
                "Cedula.InvalidLength", "Cedula input exceeds maximum allowed length."));
        }

        return CreateFromSpan(value.AsSpan());
    }

    private static Result<Cedula> CreateFromSpan(ReadOnlySpan<char> value)
    {
        if (value.Length > MaxInputLength)
        {
            return Result<Cedula>.Failure(Error.Validation(
                "Cedula.InvalidLength", "Cedula input exceeds maximum allowed length."));
        }

        if (value.IsEmpty || value.IsWhiteSpace())
        {
            return Result<Cedula>.Failure(Error.Validation(
                "Cedula.Required", "Cedula is required."));
        }

        Span<char> digitsBuffer = stackalloc char[11];
        int digitCount = 0;
        foreach (char c in value)
        {
            if (char.IsAsciiDigit(c))
            {
                if (digitCount >= 11)
                {
                    return Result<Cedula>.Failure(Error.Validation(
                        "Cedula.InvalidLength", "Cedula must contain exactly 11 numeric digits."));
                }

                digitsBuffer[digitCount++] = c;
            }
            else if (c != '-' && !char.IsWhiteSpace(c))
            {
                return Result<Cedula>.Failure(Error.Validation(
                    "Cedula.InvalidCharacters", "Cedula must contain only numeric digits, hyphens, or whitespace."));
            }
        }

        if (digitCount != 11)
        {
            return Result<Cedula>.Failure(Error.Validation(
                "Cedula.InvalidLength", "Cedula must contain exactly 11 numeric digits."));
        }

        ReadOnlySpan<char> digits = digitsBuffer[..11];
        if (HasRepeatedDigits(digits))
        {
            return Result<Cedula>.Failure(Error.Validation(
                "Cedula.InvalidPattern", "Cedula cannot consist of repeated identical digits."));
        }

        if (!CedulaChecksum.ValidateSeries(digits))
        {
            return Result<Cedula>.Failure(Error.Validation(
                "Cedula.InvalidSeries", "Cedula has an invalid JCE series (valid ranges: 001-155, 223-229, or 402)."));
        }

        if (!CedulaChecksum.ValidateCedula(digits))
        {
            return Result<Cedula>.Failure(Error.Validation(
                "Cedula.InvalidCheckDigit", "Cedula has an invalid Modulo 10 check digit."));
        }

        return Result<Cedula>.Success(new Cedula(digits.ToString()));
    }

    /// <summary>
    /// Gets the Cédula formatted in the official JCE format: <c>XXX-XXXXXXX-X</c>.
    /// </summary>
    public string Formatted => Value.Length == 11
        ? $"{Value[..3]}-{Value[3..10]}-{Value[10]}"
        : Value;

    /// <summary>
    /// Returns a PII-redacted representation of the Cédula (<c>***-****XXX-X</c>) suitable for logs and debuggers.
    /// </summary>
    /// <returns>The masked Cédula string.</returns>
    public string ToMaskedString() => Value.Length switch
    {
        11 => $"***-****{Value[7..10]}-{Value[10]}",
        0 => string.Empty,
        _ => "***"
    };

    /// <summary>
    /// Formats the Cédula according to the specified format specifier (<c>"M"</c> for masked, <c>"G"</c> or empty for canonical unmasked).
    /// </summary>
    /// <param name="format">The format specifier (<c>"M"</c> for masked; <c>"G"</c>, <see langword="null"/>, or empty for canonical).</param>
    /// <param name="formatProvider">An optional format provider.</param>
    /// <returns>The formatted Cédula representation.</returns>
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
    /// Parses a string into a validated <see cref="Cedula"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Cedula"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 11-digit Dominican Cédula.</exception>
    public static Cedula Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="Cedula"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Cedula"/> if parsing succeeded; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [NotNullWhen(true)] out Cedula? result)
    {
        if (s is null)
        {
            result = null;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="Cedula"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Cedula"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 11-digit Dominican Cédula.</exception>
    public static Cedula Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        Result<Cedula> res = CreateFromSpan(s);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into a <see cref="Cedula"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Cedula"/> if parsing succeeded; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, [NotNullWhen(true)] out Cedula? result)
    {
        Result<Cedula> res = CreateFromSpan(s);
        if (res.IsSuccess)
        {
            result = res.Value;
            return true;
        }

        result = null;
        return false;
    }

    private static bool HasRepeatedDigits(ReadOnlySpan<char> digits)
    {
        for (int i = 1; i < digits.Length; i++)
        {
            if (digits[i] != digits[0])
            {
                return false;
            }
        }

        return true;
    }
}
