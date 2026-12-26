// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Text;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.Argentina;

/// <summary>
/// Represents an Argentine Unique Labor Identification Code (CUIL)
/// administered by ANSES and ARCA for individuals in labor, social security, and tax relationships.
/// </summary>
/// <remarks>
/// <para>Structure: exactly 11 ASCII numeric digits structured as <c>XY-XXXXXXXX-Z</c> with personal prefixes <c>20, 23, 24, 27</c>.</para>
/// </remarks>
[SensitiveData]
[DebuggerDisplay("{ToMaskedString(),nq}")]
[ValueObject]
public readonly record struct Cuil : IValueObject<Cuil>, ISpanParsable<Cuil>, IUtf8SpanParsable<Cuil>, IComparable<Cuil>, IComparable, IFormattable
{
    private const int MaxInputLength = 64;

    private readonly Cuit _cuit;

    private Cuil(Cuit cuit) => _cuit = cuit;

    /// <summary>
    /// Gets the raw 11-digit numeric value of the CUIL.
    /// </summary>
    public string Value => _cuit.Value;

    /// <summary>
    /// Gets the underlying <see cref="Cuit"/> representation.
    /// </summary>
    public Cuit AsCuit => _cuit;

    /// <summary>
    /// Gets a value indicating whether this instance has been explicitly initialized and does not represent the default struct state.
    /// </summary>
    public bool IsInitialized => _cuit.IsInitialized;

    /// <summary>
    /// Creates a validated <see cref="Cuil"/> from an 11-digit raw string or formatted <c>XX-XXXXXXXX-X</c>.
    /// </summary>
    /// <param name="value">The raw or formatted 11-digit CUIL string.</param>
    /// <returns>A <see cref="Result{Cuil}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Cuil> Create(string? value) =>
        value is null
            ? Result<Cuil>.Failure(Error.Validation("Cuit.InvalidLength", "The CUIL must contain exactly 11 numeric digits."))
            : Create(value.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="Cuil"/> from a character span.
    /// </summary>
    /// <param name="input">A character span containing the raw or formatted CUIL digits.</param>
    /// <returns>A <see cref="Result{Cuil}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Cuil> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxInputLength)
        {
            return Result<Cuil>.Failure(Error.Validation(
                "Cuit.InvalidLength", "The CUIL input exceeds the maximum allowed length."));
        }

        var cuitResult = Cuit.Create(input);
        if (cuitResult.IsFailure)
        {
            return Result<Cuil>.Failure(cuitResult.Error);
        }

        if (cuitResult.Value.TypePrefix is not (20 or 23 or 24 or 27))
        {
            return Result<Cuil>.Failure(Error.Validation(
                "Cuil.InvalidPrefix", "The CUIL only accepts prefixes assigned to individual persons (20, 23, 24, 27)."));
        }

        return Result<Cuil>.Success(new Cuil(cuitResult.Value));
    }

    /// <summary>
    /// Gets the CUIL formatted in standard format: <c>XX-XXXXXXXX-X</c>.
    /// </summary>
    public string Formatted => _cuit.Formatted;

    /// <summary>
    /// Returns a redacted representation of the CUIL leaving only the last 2 document digits and verification digit visible.
    /// </summary>
    /// <returns>The masked CUIL string (e.g. <c>"**-******78-6"</c>), or <see cref="string.Empty"/> when uninitialized.</returns>
    public string ToMaskedString() => _cuit.ToMaskedString();

    /// <inheritdoc/>
    public override string ToString() => Formatted;

    /// <summary>
    /// Formats the CUIL according to the specified format specifier (<c>"G"</c> for formatted or <c>"M"</c> for masked).
    /// </summary>
    /// <param name="format">The format specifier (<c>null</c>, <c>""</c>, <c>"G"</c>, <c>"g"</c>, <c>"M"</c>, or <c>"m"</c>).</param>
    /// <param name="formatProvider">An optional format provider (unused).</param>
    /// <returns>The formatted CUIL string.</returns>
    /// <exception cref="FormatException"><paramref name="format"/> is not a supported format specifier.</exception>
    public string ToString(string? format, IFormatProvider? formatProvider) =>
        format switch
        {
            null or "" or "G" or "g" => Formatted,
            "M" or "m" => ToMaskedString(),
            _ => throw new FormatException($"The '{format}' format string is not supported.")
        };

    /// <inheritdoc/>
    public int CompareTo(Cuil other) => _cuit.CompareTo(other._cuit);

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="Cuil"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is Cuil other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(Cuil)}.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="Cuil"/> is less than the right <see cref="Cuil"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cuil"/> to compare.</param>
    /// <param name="right">The second <see cref="Cuil"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(Cuil left, Cuil right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="Cuil"/> is less than or equal to the right <see cref="Cuil"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cuil"/> to compare.</param>
    /// <param name="right">The second <see cref="Cuil"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(Cuil left, Cuil right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="Cuil"/> is greater than the right <see cref="Cuil"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cuil"/> to compare.</param>
    /// <param name="right">The second <see cref="Cuil"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(Cuil left, Cuil right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="Cuil"/> is greater than or equal to the right <see cref="Cuil"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cuil"/> to compare.</param>
    /// <param name="right">The second <see cref="Cuil"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(Cuil left, Cuil right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="Cuil"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Cuil"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is <see langword="null"/> or is not a valid 11-digit Argentine CUIL.</exception>
    public static Cuil Parse(string s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res) ? res : throw new FormatException("Invalid CUIL value.");

    /// <summary>
    /// Parses a character span into a validated <see cref="Cuil"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Cuil"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 11-digit Argentine CUIL.</exception>
    public static Cuil Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res) ? res : throw new FormatException("Invalid CUIL value.");

    /// <summary>
    /// Attempts to parse a character span into a <see cref="Cuil"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Cuil"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Cuil result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="Cuil"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Cuil"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out Cuil result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>
    /// Parses a UTF-8 byte span into a validated <see cref="Cuil"/> instance.
    /// </summary>
    /// <param name="utf8Text">The UTF-8 encoded CUIL text to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Cuil"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="utf8Text"/> is not a valid UTF-8 Argentine CUIL representation.</exception>
    public static Cuil Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider = null) =>
        TryParse(utf8Text, provider, out var res) ? res : throw new FormatException("Invalid UTF-8 CUIL representation.");

    /// <summary>
    /// Attempts to parse a UTF-8 byte span into a <see cref="Cuil"/> instance.
    /// </summary>
    /// <param name="utf8Text">The UTF-8 encoded CUIL text to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Cuil"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="utf8Text"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out Cuil result)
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
