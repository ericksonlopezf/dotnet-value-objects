// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.Peru;

/// <summary>
/// Represents a SUNAT Product Code (Catálogo 25 - UNSPSC de 8 dígitos).
/// Implements deferred temporal regression (strict 8-digit UNSPSC mandatory starting from 01-Jan-2027).
/// </summary>
[RegulatoryRule("CAT.VAL.001")]
[ValueObject]
public readonly record struct SunatProductCode : IValueObject<SunatProductCode>, ISpanParsable<SunatProductCode>, IComparable<SunatProductCode>, IComparable
{
    private const int MaxInputLength = 64;
    private const int MaxPre2027SkuLength = 30;
    private static readonly DateOnly StrictEnforcementDate = new(2027, 1, 1);

    private readonly string _code;

    private SunatProductCode(string code) => _code = code;

    /// <summary>
    /// Gets the SUNAT Product Code (Catálogo 25) or validated pre-2027 internal product SKU.
    /// </summary>
    public string Code => _code ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this <see cref="SunatProductCode"/> instance was initialized through a factory rather than <c>default(SunatProductCode)</c>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_code);

    /// <summary>
    /// Creates a validated <see cref="SunatProductCode"/> evaluating the temporal regression rule CAT.VAL.001.
    /// </summary>
    /// <param name="code">The SUNAT product code or pre-2027 internal SKU string.</param>
    /// <param name="effectiveDate">The invoice or operation effective date.</param>
    /// <returns>A <see cref="Result{SunatProductCode}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<SunatProductCode> Create(string? code, DateOnly effectiveDate)
    {
        if (code is null)
        {
            return effectiveDate >= StrictEnforcementDate
                ? Result<SunatProductCode>.Failure(Error.Validation("SunatProductCode.InvalidLength", "The SUNAT product code must contain exactly 8 digits."))
                : Result<SunatProductCode>.Failure(Error.Validation("SunatProductCode.Required", "The SUNAT product code is required."));
        }

        return Create(code.AsSpan(), effectiveDate);
    }

    /// <summary>
    /// Creates a validated <see cref="SunatProductCode"/> evaluating the temporal regression rule CAT.VAL.001.
    /// </summary>
    /// <param name="input">The SUNAT product code or pre-2027 internal SKU character span.</param>
    /// <param name="effectiveDate">The invoice or operation effective date.</param>
    /// <returns>A <see cref="Result{SunatProductCode}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<SunatProductCode> Create(ReadOnlySpan<char> input, DateOnly effectiveDate)
    {
        if (effectiveDate >= StrictEnforcementDate)
        {
            return Create(input);
        }

        if (input.Length > MaxInputLength)
        {
            return Result<SunatProductCode>.Failure(Error.Validation(
                "SunatProductCode.TooLong", "The SUNAT product code must not exceed 30 characters."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<SunatProductCode>.Failure(Error.Validation(
                "SunatProductCode.Required", "The SUNAT product code is required."));
        }

        if (trimmed.Length > MaxPre2027SkuLength)
        {
            return Result<SunatProductCode>.Failure(Error.Validation(
                "SunatProductCode.TooLong", "The SUNAT product code must not exceed 30 characters."));
        }

        bool allAsciiDigits = true;
        foreach (char c in trimmed)
        {
            if (char.IsAsciiDigit(c))
            {
                continue;
            }

            allAsciiDigits = false;
            if (!char.IsAsciiLetter(c) && c is not ('-' or '_' or '.'))
            {
                return Result<SunatProductCode>.Failure(Error.Validation(
                    "SunatProductCode.InvalidCharacters",
                    "The SUNAT product code must contain only ASCII letters, digits, hyphens, underscores, or dots."));
            }
        }

        if (trimmed.Length == 8 && allAsciiDigits && !IsValidUnspscDigits(trimmed))
        {
            return Result<SunatProductCode>.Failure(Error.Validation(
                "SunatProductCode.InvalidUnspscCode",
                "An 8-digit UNSPSC product code cannot consist of all zeros or use segment '00'."));
        }

        return Result<SunatProductCode>.Success(new SunatProductCode(trimmed.ToString()));
    }

    /// <summary>
    /// Creates a validated <see cref="SunatProductCode"/> using strict 8-digit UNSPSC validation (post-2027 behavior).
    /// </summary>
    /// <param name="code">The 8-digit UNSPSC SUNAT product code string.</param>
    /// <returns>A <see cref="Result{SunatProductCode}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<SunatProductCode> Create(string? code) =>
        code is null
            ? Result<SunatProductCode>.Failure(Error.Validation("SunatProductCode.InvalidLength", "The SUNAT product code must contain exactly 8 digits."))
            : Create(code.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="SunatProductCode"/> using strict 8-digit UNSPSC validation (post-2027 behavior).
    /// </summary>
    /// <param name="input">The 8-digit UNSPSC SUNAT product code character span.</param>
    /// <returns>A <see cref="Result{SunatProductCode}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<SunatProductCode> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxInputLength)
        {
            return Result<SunatProductCode>.Failure(Error.Validation(
                "SunatProductCode.InvalidLength", "The SUNAT product code input exceeds the maximum allowed length."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.Length != 8)
        {
            return Result<SunatProductCode>.Failure(Error.Validation(
                "SunatProductCode.InvalidLength", "The SUNAT product code must contain exactly 8 digits."));
        }

        foreach (char c in trimmed)
        {
            if (!char.IsAsciiDigit(c))
            {
                return Result<SunatProductCode>.Failure(Error.Validation(
                    "SunatProductCode.InvalidCharacters", "The SUNAT product code must only contain ASCII numeric digits."));
            }
        }

        if (!IsValidUnspscDigits(trimmed))
        {
            return Result<SunatProductCode>.Failure(Error.Validation(
                "SunatProductCode.InvalidUnspscCode",
                "The SUNAT UNSPSC product code cannot consist of all zeros or use segment '00'."));
        }

        return Result<SunatProductCode>.Success(new SunatProductCode(trimmed.ToString()));
    }

    private static bool IsValidUnspscDigits(ReadOnlySpan<char> digits8) =>
        digits8 is not "00000000" && digits8[..2] is not "00";

    /// <inheritdoc/>
    public override string ToString() => Code;

    /// <inheritdoc/>
    public int CompareTo(SunatProductCode other)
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
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="SunatProductCode"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is SunatProductCode other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(SunatProductCode)}.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="SunatProductCode"/> is less than the right <see cref="SunatProductCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="SunatProductCode"/> to compare.</param>
    /// <param name="right">The second <see cref="SunatProductCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(SunatProductCode left, SunatProductCode right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="SunatProductCode"/> is less than or equal to the right <see cref="SunatProductCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="SunatProductCode"/> to compare.</param>
    /// <param name="right">The second <see cref="SunatProductCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(SunatProductCode left, SunatProductCode right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="SunatProductCode"/> is greater than the right <see cref="SunatProductCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="SunatProductCode"/> to compare.</param>
    /// <param name="right">The second <see cref="SunatProductCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(SunatProductCode left, SunatProductCode right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="SunatProductCode"/> is greater than or equal to the right <see cref="SunatProductCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="SunatProductCode"/> to compare.</param>
    /// <param name="right">The second <see cref="SunatProductCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(SunatProductCode left, SunatProductCode right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="SunatProductCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="SunatProductCode"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid SUNAT product code.</exception>
    public static SunatProductCode Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return TryParse(s.AsSpan(), provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid SunatProductCode: '{s}'." : "Invalid SunatProductCode.");
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="SunatProductCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="SunatProductCode"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid SUNAT product code.</exception>
    public static SunatProductCode Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid SunatProductCode: '{s.ToString()}'." : "Invalid SunatProductCode.");

    /// <summary>
    /// Attempts to parse a character span into a <see cref="SunatProductCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="SunatProductCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out SunatProductCode result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="SunatProductCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="SunatProductCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out SunatProductCode result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }
}
