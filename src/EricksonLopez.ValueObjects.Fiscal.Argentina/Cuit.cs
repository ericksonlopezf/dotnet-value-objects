// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.Argentina;

/// <summary>
/// Represents an Argentine CUIT (Clave Única de Identificación Tributaria)
/// administered by ARCA (Agencia de Recaudación y Control Aduanero, formerly AFIP).
/// </summary>
/// <remarks>
/// <para>Structure: exactly 11 ASCII numeric digits structured as <c>XY-XXXXXXXX-Z</c>:
/// <list type="bullet">
///   <item><term>XY (Prefix)</term><description>20, 23, 24, 27 (Physical persons), 30, 33, 34 (Legal entities), or 50, 51, 55 (Foreign entities under RG 4208).</description></item>
///   <item><term>XXXXXXXX (Document)</term><description>8-digit non-zero national identity number or corporate registration.</description></item>
///   <item><term>Z (Check digit)</term><description>Modulo 11 verification digit computed with weights <c>[5, 4, 3, 2, 7, 6, 5, 4, 3, 2]</c> where remainder <c>1</c> is strictly invalid.</description></item>
/// </list>
/// </para>
/// </remarks>
[RegulatoryRule("AR.CUIT.001")]
[SensitiveData]
[DebuggerDisplay("{ToMaskedString(),nq}")]
[ValueObject]
public readonly record struct Cuit : IValueObject<Cuit>, ISpanParsable<Cuit>, IUtf8SpanParsable<Cuit>, IComparable<Cuit>, IComparable, IFormattable
{
    private const int MaxInputLength = 64;

    private readonly string _value;

    private Cuit(string value) => _value = value;

    /// <summary>
    /// Gets the raw 11-digit numeric value of the CUIT.
    /// </summary>
    public string Value => _value ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this instance has been explicitly initialized and does not represent the default struct state.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_value);

    /// <summary>
    /// Gets the 2-digit type prefix (e.g. 20, 27, 30).
    /// </summary>
    public int TypePrefix => !string.IsNullOrEmpty(_value) && _value.Length >= 2
        ? ((_value[0] - '0') * 10) + (_value[1] - '0')
        : 0;

    /// <summary>
    /// Gets the middle 8-digit document sequence.
    /// </summary>
    public string DocumentNumber => !string.IsNullOrEmpty(_value) && _value.Length >= 10
        ? _value[2..10]
        : string.Empty;

    /// <summary>
    /// Gets the verification check digit.
    /// </summary>
    public int VerificationDigit => !string.IsNullOrEmpty(_value) && _value.Length >= 11
        ? _value[10] - '0'
        : 0;

    /// <summary>
    /// Gets a value indicating whether this CUIT belongs to a physical person (prefixes 20, 23, 24, 27, 50).
    /// </summary>
    public bool IsIndividual => TypePrefix is 20 or 23 or 24 or 27 or 50;

    /// <summary>
    /// Gets a value indicating whether this CUIT belongs to a legal entity (prefixes 30, 33, 34, 51, 55).
    /// </summary>
    public bool IsCompany => TypePrefix is 30 or 33 or 34 or 51 or 55;

    /// <summary>
    /// Creates a validated <see cref="Cuit"/> from an 11-digit raw string or formatted <c>XX-XXXXXXXX-X</c>.
    /// </summary>
    /// <param name="value">The raw or formatted 11-digit CUIT string.</param>
    /// <returns>A <see cref="Result{Cuit}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Cuit> Create(string? value) =>
        value is null
            ? Result<Cuit>.Failure(Error.Validation("Cuit.InvalidLength", "The CUIT must contain exactly 11 numeric digits."))
            : Create(value.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="Cuit"/> from a character span.
    /// </summary>
    /// <param name="input">A character span containing the raw or formatted CUIT digits.</param>
    /// <returns>A <see cref="Result{Cuit}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Cuit> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxInputLength)
        {
            return Result<Cuit>.Failure(Error.Validation(
                "Cuit.InvalidLength", "The CUIT input exceeds the maximum allowed length."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<Cuit>.Failure(Error.Validation(
                "Cuit.InvalidLength", "The CUIT must contain exactly 11 numeric digits."));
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
                    return Result<Cuit>.Failure(Error.Validation(
                        "Cuit.InvalidLength", "The CUIT must contain exactly 11 numeric digits."));
                }

                buffer[count++] = c;
            }
            else if (c is '-' or '.')
            {
                if (i == 0 || i == trimmed.Length - 1 || trimmed[i - 1] is '-' or '.')
                {
                    return Result<Cuit>.Failure(Error.Validation(
                        "Cuit.InvalidCharacters", "The CUIT contains misplaced separator characters."));
                }
            }
            else
            {
                return Result<Cuit>.Failure(Error.Validation(
                    "Cuit.InvalidCharacters", "The CUIT contains invalid characters."));
            }
        }

        if (count != 11)
        {
            return Result<Cuit>.Failure(Error.Validation(
                "Cuit.InvalidLength", "The CUIT must contain exactly 11 numeric digits."));
        }

        int prefix = ((buffer[0] - '0') * 10) + (buffer[1] - '0');
        if (prefix is not (20 or 23 or 24 or 27 or 30 or 33 or 34 or 50 or 51 or 55))
        {
            return Result<Cuit>.Failure(Error.Validation(
                "Cuit.InvalidPrefix", "The CUIT type prefix is not a recognized ARCA/AFIP prefix."));
        }

        if (buffer[2..10] is "00000000")
        {
            return Result<Cuit>.Failure(Error.Validation(
                "Cuit.InvalidDocument", "The CUIT document number cannot consist of all zeros."));
        }

        int providedDv = buffer[10] - '0';
        if (!TryComputeModulo11Digit(buffer[..10], out int computedDv) || computedDv != providedDv)
        {
            return Result<Cuit>.Failure(Error.Validation(
                "Cuit.InvalidVerificationDigit", "The CUIT verification digit does not match the ARCA Modulo 11 checksum."));
        }

        return Result<Cuit>.Success(new Cuit(new string(buffer)));
    }

    internal static bool TryComputeModulo11Digit(ReadOnlySpan<char> first10Digits, out int verificationDigit)
    {
        if (first10Digits.Length != 10)
        {
            verificationDigit = -1;
            return false;
        }

        ReadOnlySpan<int> weights = [5, 4, 3, 2, 7, 6, 5, 4, 3, 2];
        int sum = 0;
        for (int i = 0; i < 10; i++)
        {
            char c = first10Digits[i];
            if (!char.IsAsciiDigit(c))
            {
                verificationDigit = -1;
                return false;
            }

            sum += (c - '0') * weights[i];
        }

        int remainder = sum % 11;
        if (remainder == 1)
        {
            verificationDigit = -1;
            return false;
        }

        verificationDigit = remainder == 0 ? 0 : 11 - remainder;
        return true;
    }

    /// <summary>
    /// Calculates the Modulo 11 check digit for the first 10 digits of a CUIT, CUIL, or CDI.
    /// </summary>
    /// <param name="first10Digits">A 10-character span containing the first 10 ASCII numeric digits.</param>
    /// <returns>The computed Modulo 11 verification digit (0 to 9).</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="first10Digits"/> does not contain exactly 10 ASCII digits, or produces Modulo 11 remainder <c>1</c>
    /// (which requires prefix reassignment to <c>23</c> or <c>33</c> under ARCA RG 10).
    /// </exception>
    public static int CalculateVerificationDigit(ReadOnlySpan<char> first10Digits)
    {
        if (first10Digits.Length != 10)
        {
            throw new ArgumentException("The input must contain exactly 10 ASCII numeric digits.", nameof(first10Digits));
        }

        for (int i = 0; i < 10; i++)
        {
            if (!char.IsAsciiDigit(first10Digits[i]))
            {
                throw new ArgumentException("The input must contain only ASCII numeric digits.", nameof(first10Digits));
            }
        }

        if (!TryComputeModulo11Digit(first10Digits, out int dv))
        {
            throw new ArgumentException(
                "Modulo 11 remainder 1 cannot form a valid single-digit check digit without ARCA prefix reassignment (23/33).",
                nameof(first10Digits));
        }

        return dv;
    }

    /// <summary>
    /// Gets the CUIT formatted in its standard canonical ARCA format: <c>XX-XXXXXXXX-X</c>.
    /// </summary>
    public string Formatted => !string.IsNullOrEmpty(_value) && _value.Length == 11
        ? $"{_value[..2]}-{_value[2..10]}-{_value[10]}"
        : string.Empty;

    /// <summary>
    /// Returns a redacted representation of the CUIT leaving only the last 2 document digits and verification digit visible.
    /// </summary>
    /// <returns>The masked CUIT string (e.g. <c>"**-******78-6"</c>), or <see cref="string.Empty"/> when uninitialized.</returns>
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
    /// Formats the CUIT according to the specified format specifier (<c>"G"</c> for formatted or <c>"M"</c> for masked).
    /// </summary>
    /// <param name="format">The format specifier (<c>null</c>, <c>""</c>, <c>"G"</c>, <c>"g"</c>, <c>"M"</c>, or <c>"m"</c>).</param>
    /// <param name="formatProvider">An optional format provider (unused).</param>
    /// <returns>The formatted CUIT string.</returns>
    /// <exception cref="FormatException"><paramref name="format"/> is not a supported format specifier.</exception>
    public string ToString(string? format, IFormatProvider? formatProvider) =>
        format switch
        {
            null or "" or "G" or "g" => Formatted,
            "M" or "m" => ToMaskedString(),
            _ => throw new FormatException($"The '{format}' format string is not supported.")
        };

    /// <inheritdoc/>
    public int CompareTo(Cuit other)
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
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="Cuit"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is Cuit other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(Cuit)}.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="Cuit"/> is less than the right <see cref="Cuit"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cuit"/> to compare.</param>
    /// <param name="right">The second <see cref="Cuit"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(Cuit left, Cuit right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="Cuit"/> is less than or equal to the right <see cref="Cuit"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cuit"/> to compare.</param>
    /// <param name="right">The second <see cref="Cuit"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(Cuit left, Cuit right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="Cuit"/> is greater than the right <see cref="Cuit"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cuit"/> to compare.</param>
    /// <param name="right">The second <see cref="Cuit"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(Cuit left, Cuit right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="Cuit"/> is greater than or equal to the right <see cref="Cuit"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cuit"/> to compare.</param>
    /// <param name="right">The second <see cref="Cuit"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(Cuit left, Cuit right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="Cuit"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Cuit"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is <see langword="null"/> or is not a valid 11-digit Argentine CUIT.</exception>
    public static Cuit Parse(string s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res) ? res : throw new FormatException("Invalid CUIT value.");

    /// <summary>
    /// Parses a character span into a validated <see cref="Cuit"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Cuit"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 11-digit Argentine CUIT.</exception>
    public static Cuit Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res) ? res : throw new FormatException("Invalid CUIT value.");

    /// <summary>
    /// Attempts to parse a character span into a <see cref="Cuit"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Cuit"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Cuit result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="Cuit"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Cuit"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out Cuit result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>
    /// Parses a UTF-8 byte span into a validated <see cref="Cuit"/> instance.
    /// </summary>
    /// <param name="utf8Text">The UTF-8 encoded CUIT text to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Cuit"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="utf8Text"/> is not a valid UTF-8 Argentine CUIT representation.</exception>
    public static Cuit Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider = null) =>
        TryParse(utf8Text, provider, out var res) ? res : throw new FormatException("Invalid UTF-8 CUIT representation.");

    /// <summary>
    /// Attempts to parse a UTF-8 byte span into a <see cref="Cuit"/> instance.
    /// </summary>
    /// <param name="utf8Text">The UTF-8 encoded CUIT text to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Cuit"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="utf8Text"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out Cuit result)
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
