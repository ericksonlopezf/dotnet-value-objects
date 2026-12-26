// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.Colombia;

/// <summary>
/// Represents a Colombian Unique Electronic Invoice Code (CUFE),
/// the mandatory cryptographic identifier for Electronic Sales Invoices (Resolution 000165/2023).
/// </summary>
/// <remarks>
/// <para>Structure: a 96-character lowercase hexadecimal string generated via SHA-384 hashing
/// concatenating invoice fields and the technical key (<c>TechnicalKey</c>).</para>
/// </remarks>
[RegulatoryRule("CO.CUFE.001")]
[ValueObject]
public readonly record struct Cufe : IValueObject<Cufe>, ISpanParsable<Cufe>, IComparable<Cufe>, IComparable
{
    private const int MaxRawInputLength = 128;

    private readonly string _value;

    private Cufe(string value) => _value = value;

    /// <summary>
    /// Gets the raw 96-character hexadecimal CUFE value.
    /// </summary>
    public string Value => _value ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this <see cref="Cufe"/> instance was initialized through a factory rather than <c>default(Cufe)</c>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_value);

    /// <summary>
    /// Creates a validated <see cref="Cufe"/> instance from a 96-character hexadecimal string.
    /// </summary>
    /// <param name="value">A string containing the 96-hex-character SHA-384 CUFE code.</param>
    /// <returns>A <see cref="Result{Cufe}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Cufe> Create(string? value) =>
        Create(value.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="Cufe"/> instance from a character span.
    /// </summary>
    /// <param name="input">A character span containing the 96-hex-character SHA-384 CUFE code.</param>
    /// <returns>A <see cref="Result{Cufe}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Cufe> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxRawInputLength)
        {
            return Result<Cufe>.Failure(Error.Validation(
                "Cufe.InvalidLength", "The CUFE must contain exactly 96 hexadecimal characters (SHA-384)."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.Length != 96)
        {
            return Result<Cufe>.Failure(Error.Validation(
                "Cufe.InvalidLength", "The CUFE must contain exactly 96 hexadecimal characters (SHA-384)."));
        }

        Span<char> lower = stackalloc char[96];
        for (int i = 0; i < 96; i++)
        {
            char c = trimmed[i];
            if (!char.IsAsciiHexDigit(c))
            {
                return Result<Cufe>.Failure(Error.Validation(
                    "Cufe.InvalidCharacters", "The CUFE contains characters that are not valid ASCII hexadecimal digits."));
            }

            lower[i] = char.ToLowerInvariant(c);
        }

        return Result<Cufe>.Success(new Cufe(lower.ToString()));
    }

    /// <inheritdoc/>
    public override string ToString() => Value;

    /// <inheritdoc/>
    public int CompareTo(Cufe other)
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
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not of type <see cref="Cufe"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is Cufe other
            ? CompareTo(other)
            : throw new ArgumentException("Object must be of type Cufe.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="Cufe"/> is less than the right <see cref="Cufe"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cufe"/> to compare.</param>
    /// <param name="right">The second <see cref="Cufe"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(Cufe left, Cufe right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="Cufe"/> is less than or equal to the right <see cref="Cufe"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cufe"/> to compare.</param>
    /// <param name="right">The second <see cref="Cufe"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(Cufe left, Cufe right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="Cufe"/> is greater than the right <see cref="Cufe"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cufe"/> to compare.</param>
    /// <param name="right">The second <see cref="Cufe"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(Cufe left, Cufe right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="Cufe"/> is greater than or equal to the right <see cref="Cufe"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cufe"/> to compare.</param>
    /// <param name="right">The second <see cref="Cufe"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(Cufe left, Cufe right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="Cufe"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Cufe"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 96-character hexadecimal CUFE code.</exception>
    public static Cufe Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="Cufe"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Cufe"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 96-character hexadecimal CUFE code.</exception>
    public static Cufe Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        var res = Create(s);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into a <see cref="Cufe"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Cufe"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Cufe result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="Cufe"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Cufe"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out Cufe result) =>
        TryParse(s.AsSpan(), provider, out result);
}
