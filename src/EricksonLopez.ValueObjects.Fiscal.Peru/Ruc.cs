// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Text;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.Peru;

/// <summary>
/// Represents a Peruvian RUC (Registro Único de Contribuyentes)
/// administered by SUNAT (Superintendencia Nacional de Aduanas y de Administración Tributaria).
/// </summary>
/// <remarks>
/// <para>Structure: exactly 11 ASCII numeric digits:
/// <list type="bullet">
///   <item><term>Prefix (2 digits)</term><description>10 (Natural person with DNI), 15 (Natural person with CE), 17 (Natural person with Passport), 20 (Legal entity).</description></item>
///   <item><term>Middle (8 digits)</term><description>Non-zero identity document sequence or company registration sequence.</description></item>
///   <item><term>Check Digit (1 digit)</term><description>Modulo 11 verification digit weighted by <c>[5, 4, 3, 2, 7, 6, 5, 4, 3, 2]</c>.</description></item>
/// </list>
/// </para>
/// </remarks>
[RegulatoryRule("PE.RUC.001")]
[SensitiveData]
[DebuggerDisplay("{ToMaskedString(),nq}")]
[ValueObject]
public readonly record struct Ruc : IValueObject<Ruc>, ISpanParsable<Ruc>, IUtf8SpanParsable<Ruc>, IComparable<Ruc>, IComparable, IFormattable
{
    private const int MaxInputLength = 64;

    private readonly string _value;

    private Ruc(string value) => _value = value;

    /// <summary>
    /// Gets the raw 11-digit numeric RUC string.
    /// </summary>
    public string Value => _value ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this instance has been explicitly initialized and does not represent the default struct state.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_value);

    /// <summary>
    /// Gets the 2-digit prefix (10, 15, 17, 20).
    /// </summary>
    public int Prefix => !string.IsNullOrEmpty(_value) && _value.Length >= 2
        ? ((_value[0] - '0') * 10) + (_value[1] - '0')
        : 0;

    /// <summary>
    /// Gets a value indicating whether this RUC belongs to a natural person (prefixes 10, 15, 17).
    /// </summary>
    public bool IsNaturalPerson => Prefix is 10 or 15 or 17;

    /// <summary>
    /// Gets a value indicating whether this RUC belongs to a legal entity (prefix 20).
    /// </summary>
    public bool IsLegalEntity => Prefix == 20;

    /// <summary>
    /// Creates a validated <see cref="Ruc"/> from an 11-digit string.
    /// </summary>
    /// <param name="value">The 11-digit RUC string.</param>
    /// <returns>A <see cref="Result{Ruc}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Ruc> Create(string? value) =>
        value is null
            ? Result<Ruc>.Failure(Error.Validation("Ruc.InvalidLength", "The RUC must contain exactly 11 numeric digits."))
            : Create(value.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="Ruc"/> from a character span.
    /// </summary>
    /// <param name="input">The character span representation.</param>
    /// <returns>A <see cref="Result{Ruc}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Ruc> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxInputLength)
        {
            return Result<Ruc>.Failure(Error.Validation(
                "Ruc.InvalidLength", "The RUC input exceeds the maximum allowed length."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.Length != 11)
        {
            return Result<Ruc>.Failure(Error.Validation(
                "Ruc.InvalidLength", "The RUC must contain exactly 11 numeric digits."));
        }

        foreach (char c in trimmed)
        {
            if (!char.IsAsciiDigit(c))
            {
                return Result<Ruc>.Failure(Error.Validation(
                    "Ruc.InvalidCharacters", "The RUC must only contain ASCII numeric digits."));
            }
        }

        int prefix = ((trimmed[0] - '0') * 10) + (trimmed[1] - '0');
        if (prefix is not (10 or 15 or 17 or 20))
        {
            return Result<Ruc>.Failure(Error.Validation(
                "Ruc.InvalidPrefix", "The RUC type prefix is invalid (allowed: 10, 15, 17, 20)."));
        }

        if (trimmed[2..10] is "00000000")
        {
            return Result<Ruc>.Failure(Error.Validation(
                "Ruc.InvalidDocument", "The RUC identification sequence cannot consist of all zeros."));
        }

        int computedDv = CalculateVerificationDigit(trimmed[..10]);
        int providedDv = trimmed[10] - '0';

        if (computedDv != providedDv)
        {
            return Result<Ruc>.Failure(Error.Validation(
                "Ruc.InvalidVerificationDigit",
                "The RUC verification check digit does not match the SUNAT Modulo 11 checksum."));
        }

        return Result<Ruc>.Success(new Ruc(trimmed.ToString()));
    }

    /// <summary>
    /// Computes the SUNAT Modulo 11 check digit for the first 10 digits of a RUC.
    /// </summary>
    /// <param name="first10Digits">The span containing the first 10 ASCII numeric digits.</param>
    /// <returns>The computed verification digit (0-9).</returns>
    /// <exception cref="ArgumentException"><paramref name="first10Digits"/> does not contain exactly 10 ASCII numeric digits.</exception>
    public static int CalculateVerificationDigit(ReadOnlySpan<char> first10Digits)
    {
        if (first10Digits.Length != 10)
        {
            throw new ArgumentException("The input must contain exactly 10 ASCII numeric digits.", nameof(first10Digits));
        }

        ReadOnlySpan<int> weights = [5, 4, 3, 2, 7, 6, 5, 4, 3, 2];
        int sum = 0;
        for (int i = 0; i < 10; i++)
        {
            char c = first10Digits[i];
            if (!char.IsAsciiDigit(c))
            {
                throw new ArgumentException("The input must contain only ASCII numeric digits.", nameof(first10Digits));
            }

            sum += (c - '0') * weights[i];
        }

        int remainder = sum % 11;
        int check = 11 - remainder;

        return check switch
        {
            10 => 0,
            11 => 1,
            _ => check
        };
    }

    /// <summary>
    /// Returns a PII-redacted representation of the RUC leaving only the last 4 digits visible.
    /// </summary>
    /// <returns>The masked RUC string (e.g. <c>"*******9014"</c>), or <see cref="string.Empty"/> when uninitialized.</returns>
    public string ToMaskedString()
    {
        if (!IsInitialized || _value.Length != 11)
        {
            return string.Empty;
        }

        Span<char> masked = stackalloc char[11];
        masked[..7].Fill('*');
        _value.AsSpan(7, 4).CopyTo(masked[7..]);
        return new string(masked);
    }

    /// <inheritdoc/>
    public override string ToString() => Value;

    /// <summary>
    /// Formats the RUC according to the specified format specifier (<c>"G"</c> for raw or <c>"M"</c> for masked).
    /// </summary>
    /// <param name="format">The format specifier (<c>null</c>, <c>""</c>, <c>"G"</c>, <c>"g"</c>, <c>"M"</c>, or <c>"m"</c>).</param>
    /// <param name="formatProvider">An optional format provider (unused).</param>
    /// <returns>The formatted RUC string.</returns>
    /// <exception cref="FormatException"><paramref name="format"/> is not a supported format specifier.</exception>
    public string ToString(string? format, IFormatProvider? formatProvider) =>
        format switch
        {
            null or "" or "G" or "g" => Value,
            "M" or "m" => ToMaskedString(),
            _ => throw new FormatException($"The '{format}' format string is not supported.")
        };

    /// <inheritdoc/>
    public int CompareTo(Ruc other)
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
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="Ruc"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is Ruc other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(Ruc)}.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="Ruc"/> is less than the right <see cref="Ruc"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Ruc"/> to compare.</param>
    /// <param name="right">The second <see cref="Ruc"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(Ruc left, Ruc right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="Ruc"/> is less than or equal to the right <see cref="Ruc"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Ruc"/> to compare.</param>
    /// <param name="right">The second <see cref="Ruc"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(Ruc left, Ruc right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="Ruc"/> is greater than the right <see cref="Ruc"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Ruc"/> to compare.</param>
    /// <param name="right">The second <see cref="Ruc"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(Ruc left, Ruc right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="Ruc"/> is greater than or equal to the right <see cref="Ruc"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Ruc"/> to compare.</param>
    /// <param name="right">The second <see cref="Ruc"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(Ruc left, Ruc right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="Ruc"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Ruc"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid Peruvian RUC.</exception>
    public static Ruc Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return TryParse(s.AsSpan(), provider, out var res) ? res : throw new FormatException("Invalid RUC value.");
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="Ruc"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Ruc"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid Peruvian RUC.</exception>
    public static Ruc Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res) ? res : throw new FormatException("Invalid RUC value.");

    /// <summary>
    /// Attempts to parse a character span into a <see cref="Ruc"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Ruc"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Ruc result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="Ruc"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Ruc"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out Ruc result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>
    /// Parses a UTF-8 byte span into a validated <see cref="Ruc"/> instance.
    /// </summary>
    /// <param name="utf8Text">The UTF-8 encoded RUC text to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Ruc"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="utf8Text"/> is not a valid UTF-8 Peruvian RUC representation.</exception>
    public static Ruc Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider = null) =>
        TryParse(utf8Text, provider, out var res) ? res : throw new FormatException("Invalid UTF-8 RUC representation.");

    /// <summary>
    /// Attempts to parse a UTF-8 byte span into a <see cref="Ruc"/> instance.
    /// </summary>
    /// <param name="utf8Text">The UTF-8 encoded RUC text to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Ruc"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="utf8Text"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out Ruc result)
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
