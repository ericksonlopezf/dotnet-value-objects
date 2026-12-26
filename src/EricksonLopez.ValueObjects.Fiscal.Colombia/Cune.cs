// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.Colombia;

/// <summary>
/// Represents a Colombian Unique Electronic Payroll Code (CUNE),
/// the mandatory cryptographic identifier for Electronic Payroll Support Documents (Resolution 000013/2021).
/// </summary>
/// <remarks>
/// <para>Structure: a 96-character lowercase hexadecimal string generated via SHA-384 hashing
/// concatenating employer NIT, employee identification, payroll dates, amounts, and software PIN.</para>
/// </remarks>
[RegulatoryRule("CO.CUNE.001")]
[ValueObject]
public readonly record struct Cune : IValueObject<Cune>, ISpanParsable<Cune>, IComparable<Cune>, IComparable
{
    private const int MaxRawInputLength = 128;

    private readonly string _value;

    private Cune(string value) => _value = value;

    /// <summary>
    /// Gets the raw 96-character hexadecimal CUNE value.
    /// </summary>
    public string Value => _value ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this <see cref="Cune"/> instance was initialized through a factory rather than <c>default(Cune)</c>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_value);

    /// <summary>
    /// Creates a validated <see cref="Cune"/> instance from a 96-character hexadecimal string.
    /// </summary>
    /// <param name="value">A string containing the 96-hex-character SHA-384 CUNE code.</param>
    /// <returns>A <see cref="Result{Cune}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Cune> Create(string? value) =>
        Create(value.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="Cune"/> instance from a character span.
    /// </summary>
    /// <param name="input">A character span containing the 96-hex-character SHA-384 CUNE code.</param>
    /// <returns>A <see cref="Result{Cune}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Cune> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxRawInputLength)
        {
            return Result<Cune>.Failure(Error.Validation(
                "Cune.InvalidLength", "The CUNE must contain exactly 96 hexadecimal characters (SHA-384)."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.Length != 96)
        {
            return Result<Cune>.Failure(Error.Validation(
                "Cune.InvalidLength", "The CUNE must contain exactly 96 hexadecimal characters (SHA-384)."));
        }

        Span<char> lower = stackalloc char[96];
        for (int i = 0; i < 96; i++)
        {
            char c = trimmed[i];
            if (!char.IsAsciiHexDigit(c))
            {
                return Result<Cune>.Failure(Error.Validation(
                    "Cune.InvalidCharacters", "The CUNE contains characters that are not valid ASCII hexadecimal digits."));
            }

            lower[i] = char.ToLowerInvariant(c);
        }

        return Result<Cune>.Success(new Cune(lower.ToString()));
    }

    /// <inheritdoc/>
    public override string ToString() => Value;

    /// <inheritdoc/>
    public int CompareTo(Cune other)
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
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not of type <see cref="Cune"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is Cune other
            ? CompareTo(other)
            : throw new ArgumentException("Object must be of type Cune.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="Cune"/> is less than the right <see cref="Cune"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cune"/> to compare.</param>
    /// <param name="right">The second <see cref="Cune"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(Cune left, Cune right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="Cune"/> is less than or equal to the right <see cref="Cune"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cune"/> to compare.</param>
    /// <param name="right">The second <see cref="Cune"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(Cune left, Cune right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="Cune"/> is greater than the right <see cref="Cune"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cune"/> to compare.</param>
    /// <param name="right">The second <see cref="Cune"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(Cune left, Cune right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="Cune"/> is greater than or equal to the right <see cref="Cune"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cune"/> to compare.</param>
    /// <param name="right">The second <see cref="Cune"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(Cune left, Cune right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="Cune"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Cune"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 96-character hexadecimal CUNE code.</exception>
    public static Cune Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="Cune"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Cune"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 96-character hexadecimal CUNE code.</exception>
    public static Cune Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        var res = Create(s);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into a <see cref="Cune"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Cune"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Cune result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="Cune"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Cune"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out Cune result) =>
        TryParse(s.AsSpan(), provider, out result);
}
