// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.Colombia;

/// <summary>
/// Represents a 4-digit Colombian CIIU economic activity code (Clasificación Industrial Internacional Uniforme, Revisión 4 adaptada para Colombia).
/// Required by the DIAN in the RUT (Registro Único Tributario) and electronic documents.
/// </summary>
[ValueObject]
public readonly record struct CiiuCode : IValueObject<CiiuCode>, ISpanParsable<CiiuCode>, IComparable<CiiuCode>, IComparable
{
    private const int MaxRawInputLength = 128;

    private readonly string _code;

    private CiiuCode(string code) => _code = code;

    /// <summary>
    /// Gets the 4-digit CIIU code.
    /// </summary>
    public string Code => _code ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this <see cref="CiiuCode"/> instance was initialized through a factory rather than <c>default(CiiuCode)</c>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_code);

    /// <summary>
    /// Creates a validated <see cref="CiiuCode"/> instance from a 4-digit string.
    /// </summary>
    /// <param name="code">The CIIU activity code string (e.g. <c>"6201"</c>).</param>
    /// <returns>A <see cref="Result{CiiuCode}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<CiiuCode> Create(string? code) =>
        Create(code.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="CiiuCode"/> instance from a character span.
    /// </summary>
    /// <param name="input">A character span containing the CIIU activity code.</param>
    /// <returns>A <see cref="Result{CiiuCode}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<CiiuCode> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxRawInputLength)
        {
            return Result<CiiuCode>.Failure(Error.Validation(
                "CiiuCode.InvalidLength", "The CIIU economic activity code must contain exactly 4 numeric digits."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.Length != 4)
        {
            return Result<CiiuCode>.Failure(Error.Validation(
                "CiiuCode.InvalidLength", "The CIIU economic activity code must contain exactly 4 numeric digits."));
        }

        foreach (char c in trimmed)
        {
            if (!char.IsAsciiDigit(c))
            {
                return Result<CiiuCode>.Failure(Error.Validation(
                    "CiiuCode.InvalidCharacters", "The CIIU code must only contain ASCII numeric characters."));
            }
        }

        if (trimmed.SequenceEqual("0000"))
        {
            return Result<CiiuCode>.Failure(Error.Validation(
                "CiiuCode.InvalidCode", "The CIIU economic activity code cannot be '0000'."));
        }

        return Result<CiiuCode>.Success(new CiiuCode(trimmed.ToString()));
    }

    /// <inheritdoc/>
    public override string ToString() => Code;

    /// <inheritdoc/>
    public int CompareTo(CiiuCode other)
    {
        if (!IsInitialized)
        {
            return other.IsInitialized ? -1 : 0;
        }

        if (!other.IsInitialized)
        {
            return 1;
        }

        return string.Compare(_code, other._code, StringComparison.Ordinal);
    }

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not of type <see cref="CiiuCode"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is CiiuCode other
            ? CompareTo(other)
            : throw new ArgumentException("Object must be of type CiiuCode.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="CiiuCode"/> is less than the right <see cref="CiiuCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="CiiuCode"/> to compare.</param>
    /// <param name="right">The second <see cref="CiiuCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(CiiuCode left, CiiuCode right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="CiiuCode"/> is less than or equal to the right <see cref="CiiuCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="CiiuCode"/> to compare.</param>
    /// <param name="right">The second <see cref="CiiuCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(CiiuCode left, CiiuCode right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="CiiuCode"/> is greater than the right <see cref="CiiuCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="CiiuCode"/> to compare.</param>
    /// <param name="right">The second <see cref="CiiuCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(CiiuCode left, CiiuCode right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="CiiuCode"/> is greater than or equal to the right <see cref="CiiuCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="CiiuCode"/> to compare.</param>
    /// <param name="right">The second <see cref="CiiuCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(CiiuCode left, CiiuCode right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="CiiuCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="CiiuCode"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 4-digit Colombian CIIU economic activity code.</exception>
    public static CiiuCode Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="CiiuCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="CiiuCode"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 4-digit Colombian CIIU economic activity code.</exception>
    public static CiiuCode Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        var res = Create(s);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into a <see cref="CiiuCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="CiiuCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out CiiuCode result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="CiiuCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="CiiuCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out CiiuCode result) =>
        TryParse(s.AsSpan(), provider, out result);
}
