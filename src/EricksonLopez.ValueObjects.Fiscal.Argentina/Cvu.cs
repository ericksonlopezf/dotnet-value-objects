// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Text;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.Argentina;

/// <summary>
/// Represents an Argentine CVU (Clave Virtual Uniforme)
/// standardized by the Central Bank of Argentina (BCRA Comunicación "A" 6586) for Payment Service Providers (PSP / Fintechs).
/// </summary>
/// <remarks>
/// <para>Structure: exactly 22 ASCII numeric digits starting with <c>"000"</c> (PSP identifier),
/// non-zero PSP/account sequence, structured into two blocks with double Modulo 10 verification check digits.</para>
/// </remarks>
[SensitiveData]
[DebuggerDisplay("{ToMaskedString(),nq}")]
[ValueObject]
public readonly record struct Cvu : IValueObject<Cvu>, ISpanParsable<Cvu>, IUtf8SpanParsable<Cvu>, IComparable<Cvu>, IComparable, IFormattable
{
    private const int MaxInputLength = 64;

    private readonly Cbu _cbu;

    private Cvu(Cbu cbu) => _cbu = cbu;

    /// <summary>
    /// Gets the raw 22-digit CVU string.
    /// </summary>
    public string Value => _cbu.Value;

    /// <summary>
    /// Gets a value indicating whether this <see cref="Cvu"/> instance was initialized through a factory rather than <c>default(Cvu)</c>.
    /// </summary>
    public bool IsInitialized => _cbu.IsInitialized;

    /// <summary>
    /// Gets the 8-digit PSP routing block.
    /// </summary>
    public string PspCode => _cbu.Value.Length >= 8 ? _cbu.Value[..8] : string.Empty;

    /// <summary>
    /// Gets the 14-digit virtual account block.
    /// </summary>
    public string AccountNumber => _cbu.Value.Length >= 8 ? _cbu.Value[8..] : string.Empty;

    /// <summary>
    /// Creates a validated <see cref="Cvu"/> from a 22-digit numeric string.
    /// </summary>
    /// <param name="value">The 22-digit CVU string starting with <c>"000"</c>.</param>
    /// <returns>A <see cref="Result{Cvu}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Cvu> Create(string? value) =>
        value is null
            ? Result<Cvu>.Failure(Error.Validation("Cvu.InvalidLength", "The CVU must contain exactly 22 numeric digits."))
            : Create(value.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="Cvu"/> from a character span.
    /// </summary>
    /// <param name="input">A character span containing the 22-digit CVU digits.</param>
    /// <returns>A <see cref="Result{Cvu}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Cvu> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxInputLength)
        {
            return Result<Cvu>.Failure(Error.Validation(
                "Cvu.InvalidLength", "The CVU input exceeds the maximum allowed length."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.Length != 22)
        {
            return Result<Cvu>.Failure(Error.Validation(
                "Cvu.InvalidLength", "The CVU must contain exactly 22 numeric digits."));
        }

        foreach (char c in trimmed)
        {
            if (!char.IsAsciiDigit(c))
            {
                return Result<Cvu>.Failure(Error.Validation(
                    "Cvu.InvalidCharacters", "The CVU must only contain ASCII numeric digits."));
            }
        }

        if (!trimmed.StartsWith("000", StringComparison.Ordinal))
        {
            return Result<Cvu>.Failure(Error.Validation(
                "Cvu.InvalidPrefix", "The CVU must start with the digits '000' (PSP code)."));
        }

        if (trimmed is "0000000000000000000000")
        {
            return Result<Cvu>.Failure(Error.Validation(
                "Cvu.InvalidValue", "The CVU cannot consist of all zeros."));
        }

        int dv1 = Cbu.CalculateBlock1CheckDigit(trimmed[..7]);
        int providedDv1 = trimmed[7] - '0';
        if (dv1 != providedDv1)
        {
            return Result<Cvu>.Failure(Error.Validation(
                "Cbu.InvalidCheckDigit1", "The first check digit of the CVU does not match the BCRA Modulo 10 checksum."));
        }

        int dv2 = Cbu.CalculateBlock2CheckDigit(trimmed[8..21]);
        int providedDv2 = trimmed[21] - '0';
        if (dv2 != providedDv2)
        {
            return Result<Cvu>.Failure(Error.Validation(
                "Cbu.InvalidCheckDigit2", "The second check digit of the CVU does not match the BCRA Modulo 10 checksum."));
        }

        return Result<Cvu>.Success(new Cvu(Cbu.CreateUnchecked(trimmed.ToString())));
    }

    /// <summary>
    /// Returns a redacted representation of the CVU leaving only the last 4 characters visible.
    /// </summary>
    /// <returns>The masked CVU string (e.g. <c>"******************4565"</c>), or <see cref="string.Empty"/> when uninitialized.</returns>
    public string ToMaskedString() => _cbu.ToMaskedString();

    /// <inheritdoc/>
    public override string ToString() => Value;

    /// <summary>
    /// Formats the CVU according to the specified format specifier (<c>"G"</c> for raw or <c>"M"</c> for masked).
    /// </summary>
    /// <param name="format">The format specifier (<c>null</c>, <c>""</c>, <c>"G"</c>, <c>"g"</c>, <c>"M"</c>, or <c>"m"</c>).</param>
    /// <param name="formatProvider">An optional format provider (unused).</param>
    /// <returns>The formatted CVU string.</returns>
    /// <exception cref="FormatException"><paramref name="format"/> is not a supported format specifier.</exception>
    public string ToString(string? format, IFormatProvider? formatProvider) =>
        format switch
        {
            null or "" or "G" or "g" => Value,
            "M" or "m" => ToMaskedString(),
            _ => throw new FormatException($"The '{format}' format string is not supported.")
        };

    /// <inheritdoc/>
    public int CompareTo(Cvu other) => _cbu.CompareTo(other._cbu);

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="Cvu"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is Cvu other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(Cvu)}.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="Cvu"/> is less than the right <see cref="Cvu"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cvu"/> to compare.</param>
    /// <param name="right">The second <see cref="Cvu"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(Cvu left, Cvu right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="Cvu"/> is less than or equal to the right <see cref="Cvu"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cvu"/> to compare.</param>
    /// <param name="right">The second <see cref="Cvu"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(Cvu left, Cvu right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="Cvu"/> is greater than the right <see cref="Cvu"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cvu"/> to compare.</param>
    /// <param name="right">The second <see cref="Cvu"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(Cvu left, Cvu right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="Cvu"/> is greater than or equal to the right <see cref="Cvu"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cvu"/> to compare.</param>
    /// <param name="right">The second <see cref="Cvu"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(Cvu left, Cvu right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="Cvu"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Cvu"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is <see langword="null"/> or is not a valid 22-digit Argentine CVU.</exception>
    public static Cvu Parse(string s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res) ? res : throw new FormatException("Invalid CVU value.");

    /// <summary>
    /// Parses a character span into a validated <see cref="Cvu"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Cvu"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 22-digit Argentine CVU.</exception>
    public static Cvu Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res) ? res : throw new FormatException("Invalid CVU value.");

    /// <summary>
    /// Attempts to parse a character span into a <see cref="Cvu"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Cvu"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Cvu result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="Cvu"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Cvu"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out Cvu result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>
    /// Parses a UTF-8 byte span into a validated <see cref="Cvu"/> instance.
    /// </summary>
    /// <param name="utf8Text">The UTF-8 encoded CVU text to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Cvu"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="utf8Text"/> is not a valid UTF-8 Argentine CVU representation.</exception>
    public static Cvu Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider = null) =>
        TryParse(utf8Text, provider, out var res) ? res : throw new FormatException("Invalid UTF-8 CVU representation.");

    /// <summary>
    /// Attempts to parse a UTF-8 byte span into a <see cref="Cvu"/> instance.
    /// </summary>
    /// <param name="utf8Text">The UTF-8 encoded CVU text to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Cvu"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="utf8Text"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out Cvu result)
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
