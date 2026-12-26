// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Text;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.Argentina;

/// <summary>
/// Represents an Argentine CDI (Clave de Identificación)
/// issued by ARCA/AFIP (RG 3995) to individuals or foreign/diplomatic entities who do not hold a CUIT or CUIL.
/// </summary>
/// <remarks>
/// <para>Structure: exactly 11 ASCII numeric digits structured as <c>XY-XXXXXXXX-Z</c> with a valid CDI prefix
/// (<c>20, 23, 24, 27, 30, 33, 34, 80, 83, 87</c>), a non-zero 8-digit sequence, and an ARCA Modulo 11 check digit.</para>
/// </remarks>
[SensitiveData]
[DebuggerDisplay("{ToMaskedString(),nq}")]
[ValueObject]
public readonly record struct Cdi : IValueObject<Cdi>, ISpanParsable<Cdi>, IUtf8SpanParsable<Cdi>, IComparable<Cdi>, IComparable, IFormattable
{
    private const int MaxInputLength = 64;

    private readonly string _value;

    private Cdi(string value) => _value = value;

    /// <summary>
    /// Gets the raw 11-digit numeric value of the CDI.
    /// </summary>
    public string Value => _value ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this instance has been explicitly initialized and does not represent the default struct state.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_value);

    /// <summary>
    /// Gets the 2-digit CDI prefix (e.g. 87, 20, 27, 30).
    /// </summary>
    public int TypePrefix => !string.IsNullOrEmpty(_value) && _value.Length >= 2
        ? ((_value[0] - '0') * 10) + (_value[1] - '0')
        : 0;

    /// <summary>
    /// Gets the verification check digit.
    /// </summary>
    public int VerificationDigit => !string.IsNullOrEmpty(_value) && _value.Length >= 11
        ? _value[10] - '0'
        : 0;

    /// <summary>
    /// Creates a validated <see cref="Cdi"/> from an 11-digit raw string or formatted <c>XX-XXXXXXXX-X</c>.
    /// </summary>
    /// <param name="value">The raw or formatted 11-digit CDI string.</param>
    /// <returns>A <see cref="Result{Cdi}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Cdi> Create(string? value) =>
        value is null
            ? Result<Cdi>.Failure(Error.Validation("Cdi.InvalidLength", "The CDI must contain exactly 11 numeric digits."))
            : Create(value.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="Cdi"/> from a character span.
    /// </summary>
    /// <param name="input">A character span containing the raw or formatted CDI digits.</param>
    /// <returns>A <see cref="Result{Cdi}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Cdi> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxInputLength)
        {
            return Result<Cdi>.Failure(Error.Validation(
                "Cdi.InvalidLength", "The CDI input exceeds the maximum allowed length."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<Cdi>.Failure(Error.Validation(
                "Cdi.InvalidLength", "The CDI must contain exactly 11 numeric digits."));
        }

        Span<char> buffer = stackalloc char[11];
        int count = 0;

        for (int i = 0; i < trimmed.Length; i++)
        {
            char c = trimmed[i];
            if (char.IsAsciiDigit(c))
            {
                if (count >= 11)
                {
                    return Result<Cdi>.Failure(Error.Validation(
                        "Cdi.InvalidLength", "The CDI must contain exactly 11 numeric digits."));
                }

                buffer[count++] = c;
            }
            else if (c is '-' or '.')
            {
                if (i == 0 || i == trimmed.Length - 1 || trimmed[i - 1] is '-' or '.')
                {
                    return Result<Cdi>.Failure(Error.Validation(
                        "Cdi.InvalidCharacters", "The CDI contains misplaced separator characters."));
                }
            }
            else
            {
                return Result<Cdi>.Failure(Error.Validation(
                    "Cdi.InvalidCharacters", "The CDI contains invalid characters."));
            }
        }

        if (count != 11)
        {
            return Result<Cdi>.Failure(Error.Validation(
                "Cdi.InvalidLength", "The CDI must contain exactly 11 numeric digits."));
        }

        int prefix = ((buffer[0] - '0') * 10) + (buffer[1] - '0');
        if (prefix is not (20 or 23 or 24 or 27 or 30 or 33 or 34 or 80 or 83 or 87))
        {
            return Result<Cdi>.Failure(Error.Validation(
                "Cdi.InvalidPrefix", "The CDI prefix is not a recognized ARCA/AFIP CDI prefix."));
        }

        if (buffer[2..10] is "00000000")
        {
            return Result<Cdi>.Failure(Error.Validation(
                "Cdi.InvalidDocument", "The CDI sequence number cannot consist of all zeros."));
        }

        int providedDv = buffer[10] - '0';
        if (!Cuit.TryComputeModulo11Digit(buffer[..10], out int computedDv) || computedDv != providedDv)
        {
            return Result<Cdi>.Failure(Error.Validation(
                "Cdi.InvalidVerificationDigit", "The CDI verification digit does not match the ARCA Modulo 11 checksum."));
        }

        return Result<Cdi>.Success(new Cdi(new string(buffer)));
    }

    /// <summary>
    /// Calculates the Modulo 11 check digit for the first 10 digits of a CDI.
    /// </summary>
    /// <param name="first10Digits">A 10-character span containing the first 10 ASCII numeric digits.</param>
    /// <returns>The computed Modulo 11 verification digit (0 to 9).</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="first10Digits"/> does not contain exactly 10 ASCII digits, or produces Modulo 11 remainder <c>1</c>.
    /// </exception>
    public static int CalculateVerificationDigit(ReadOnlySpan<char> first10Digits) =>
        Cuit.CalculateVerificationDigit(first10Digits);

    /// <summary>
    /// Gets the CDI formatted in standard format: <c>XX-XXXXXXXX-X</c>.
    /// </summary>
    public string Formatted => !string.IsNullOrEmpty(_value) && _value.Length == 11
        ? $"{_value[..2]}-{_value[2..10]}-{_value[10]}"
        : string.Empty;

    /// <summary>
    /// Returns a redacted representation of the CDI leaving only the last 2 sequence digits and verification digit visible.
    /// </summary>
    /// <returns>The masked CDI string (e.g. <c>"**-******78-3"</c>), or <see cref="string.Empty"/> when uninitialized.</returns>
    public string ToMaskedString()
    {
        if (!IsInitialized || _value.Length != 11)
        {
            return string.Empty;
        }

        Span<char> masked = stackalloc char[13];
        "**-******".AsSpan().CopyTo(masked);
        masked[9] = _value[8];
        masked[10] = _value[9];
        masked[11] = '-';
        masked[12] = _value[10];
        return new string(masked);
    }

    /// <inheritdoc/>
    public override string ToString() => Formatted;

    /// <summary>
    /// Formats the CDI according to the specified format specifier (<c>"G"</c> for formatted or <c>"M"</c> for masked).
    /// </summary>
    /// <param name="format">The format specifier (<c>null</c>, <c>""</c>, <c>"G"</c>, <c>"g"</c>, <c>"M"</c>, or <c>"m"</c>).</param>
    /// <param name="formatProvider">An optional format provider (unused).</param>
    /// <returns>The formatted CDI string.</returns>
    /// <exception cref="FormatException"><paramref name="format"/> is not a supported format specifier.</exception>
    public string ToString(string? format, IFormatProvider? formatProvider) =>
        format switch
        {
            null or "" or "G" or "g" => Formatted,
            "M" or "m" => ToMaskedString(),
            _ => throw new FormatException($"The '{format}' format string is not supported.")
        };

    /// <inheritdoc/>
    public int CompareTo(Cdi other)
    {
        if (!IsInitialized)
        {
            return other.IsInitialized ? -1 : 0;
        }

        if (!other.IsInitialized)
        {
            return 1;
        }

        return string.Compare(_value, other._value, StringComparison.Ordinal);
    }

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="Cdi"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is Cdi other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(Cdi)}.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="Cdi"/> is less than the right <see cref="Cdi"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cdi"/> to compare.</param>
    /// <param name="right">The second <see cref="Cdi"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(Cdi left, Cdi right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="Cdi"/> is less than or equal to the right <see cref="Cdi"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cdi"/> to compare.</param>
    /// <param name="right">The second <see cref="Cdi"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(Cdi left, Cdi right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="Cdi"/> is greater than the right <see cref="Cdi"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cdi"/> to compare.</param>
    /// <param name="right">The second <see cref="Cdi"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(Cdi left, Cdi right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="Cdi"/> is greater than or equal to the right <see cref="Cdi"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cdi"/> to compare.</param>
    /// <param name="right">The second <see cref="Cdi"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(Cdi left, Cdi right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="Cdi"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Cdi"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is <see langword="null"/> or is not a valid 11-digit Argentine CDI.</exception>
    public static Cdi Parse(string s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res) ? res : throw new FormatException("Invalid CDI value.");

    /// <summary>
    /// Parses a character span into a validated <see cref="Cdi"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Cdi"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 11-digit Argentine CDI.</exception>
    public static Cdi Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res) ? res : throw new FormatException("Invalid CDI value.");

    /// <summary>
    /// Attempts to parse a character span into a <see cref="Cdi"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Cdi"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Cdi result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="Cdi"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Cdi"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out Cdi result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>
    /// Parses a UTF-8 byte span into a validated <see cref="Cdi"/> instance.
    /// </summary>
    /// <param name="utf8Text">The UTF-8 encoded CDI text to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Cdi"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="utf8Text"/> is not a valid UTF-8 Argentine CDI representation.</exception>
    public static Cdi Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider = null) =>
        TryParse(utf8Text, provider, out var res) ? res : throw new FormatException("Invalid UTF-8 CDI representation.");

    /// <summary>
    /// Attempts to parse a UTF-8 byte span into a <see cref="Cdi"/> instance.
    /// </summary>
    /// <param name="utf8Text">The UTF-8 encoded CDI text to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Cdi"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="utf8Text"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out Cdi result)
    {
        if (utf8Text.Length > MaxInputLength)
        {
            result = default;
            return false;
        }

        Span<char> chars = stackalloc char[MaxInputLength];
        int written = Encoding.UTF8.GetChars(utf8Text, chars);
        return TryParse(chars[..written], provider, out result);
    }
}
