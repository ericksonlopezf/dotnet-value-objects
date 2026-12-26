// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.Colombia;

/// <summary>
/// Represents a Colombian Unique Electronic Document Code (CUDE),
/// the mandatory cryptographic identifier for Credit Notes, Debit Notes, Support Documents,
/// and Electronic POS (Resolution 000165/2023).
/// </summary>
/// <remarks>
/// <para>Structure: a 96-character lowercase hexadecimal string generated via SHA-384 hashing
/// using the software provider PIN (<c>SoftwarePin</c>).</para>
/// </remarks>
[RegulatoryRule("CO.CUDE.001")]
[ValueObject]
public readonly record struct Cude : IValueObject<Cude>, ISpanParsable<Cude>, IComparable<Cude>, IComparable
{
    private const int MaxRawInputLength = 128;

    private readonly string _value;

    private Cude(string value) => _value = value;

    /// <summary>
    /// Gets the raw 96-character hexadecimal CUDE value.
    /// </summary>
    public string Value => _value ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this <see cref="Cude"/> instance was initialized through a factory rather than <c>default(Cude)</c>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_value);

    /// <summary>
    /// Creates a validated <see cref="Cude"/> instance from a 96-character hexadecimal string.
    /// </summary>
    /// <param name="value">A string containing the 96-hex-character SHA-384 CUDE code.</param>
    /// <returns>A <see cref="Result{Cude}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Cude> Create(string? value) =>
        Create(value.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="Cude"/> instance from a character span.
    /// </summary>
    /// <param name="input">A character span containing the 96-hex-character SHA-384 CUDE code.</param>
    /// <returns>A <see cref="Result{Cude}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Cude> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxRawInputLength)
        {
            return Result<Cude>.Failure(Error.Validation(
                "Cude.InvalidLength", "The CUDE must contain exactly 96 hexadecimal characters (SHA-384)."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.Length != 96)
        {
            return Result<Cude>.Failure(Error.Validation(
                "Cude.InvalidLength", "The CUDE must contain exactly 96 hexadecimal characters (SHA-384)."));
        }

        Span<char> lower = stackalloc char[96];
        for (int i = 0; i < 96; i++)
        {
            char c = trimmed[i];
            if (!char.IsAsciiHexDigit(c))
            {
                return Result<Cude>.Failure(Error.Validation(
                    "Cude.InvalidCharacters", "The CUDE contains characters that are not valid ASCII hexadecimal digits."));
            }

            lower[i] = char.ToLowerInvariant(c);
        }

        return Result<Cude>.Success(new Cude(lower.ToString()));
    }

    /// <inheritdoc/>
    public override string ToString() => Value;

    /// <inheritdoc/>
    public int CompareTo(Cude other)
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
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not of type <see cref="Cude"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is Cude other
            ? CompareTo(other)
            : throw new ArgumentException("Object must be of type Cude.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="Cude"/> is less than the right <see cref="Cude"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cude"/> to compare.</param>
    /// <param name="right">The second <see cref="Cude"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(Cude left, Cude right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="Cude"/> is less than or equal to the right <see cref="Cude"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cude"/> to compare.</param>
    /// <param name="right">The second <see cref="Cude"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(Cude left, Cude right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="Cude"/> is greater than the right <see cref="Cude"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cude"/> to compare.</param>
    /// <param name="right">The second <see cref="Cude"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(Cude left, Cude right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="Cude"/> is greater than or equal to the right <see cref="Cude"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cude"/> to compare.</param>
    /// <param name="right">The second <see cref="Cude"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(Cude left, Cude right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="Cude"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Cude"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 96-character hexadecimal CUDE code.</exception>
    public static Cude Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="Cude"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Cude"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 96-character hexadecimal CUDE code.</exception>
    public static Cude Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        var res = Create(s);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into a <see cref="Cude"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Cude"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Cude result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="Cude"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Cude"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out Cude result) =>
        TryParse(s.AsSpan(), provider, out result);
}
