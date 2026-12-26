// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.Peru;

/// <summary>
/// Represents a Peruvian Tax Period (Período Tributario SIRE / PLE / Declara Fácil SUNAT).
/// </summary>
/// <remarks>
/// <para>Canonical format: exactly 6 ASCII numeric digits <c>YYYYMM</c> (e.g. <c>"202608"</c> for August 2026).</para>
/// </remarks>
[ValueObject]
public readonly record struct TaxPeriod : IValueObject<TaxPeriod>, ISpanParsable<TaxPeriod>, IComparable<TaxPeriod>, IComparable
{
    private const int MaxInputLength = 64;

    private readonly int _year;
    private readonly byte _month;

    private TaxPeriod(int year, byte month)
    {
        _year = year;
        _month = month;
    }

    /// <summary>
    /// Gets the 4-digit tax year.
    /// </summary>
    public int Year => _year;

    /// <summary>
    /// Gets the tax month (1 to 12).
    /// </summary>
    public byte Month => _month;

    /// <summary>
    /// Gets a value indicating whether this <see cref="TaxPeriod"/> instance was initialized through a factory rather than <c>default(TaxPeriod)</c>.
    /// </summary>
    public bool IsInitialized => _year is >= 2000 and <= 2100 && _month is >= 1 and <= 12;

    /// <summary>
    /// Creates a validated <see cref="TaxPeriod"/> from year and month components.
    /// </summary>
    /// <param name="year">The tax year (2000-2100).</param>
    /// <param name="month">The tax month (1-12).</param>
    /// <returns>A <see cref="Result{TaxPeriod}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<TaxPeriod> Create(int year, int month)
    {
        if (year is < 2000 or > 2100)
        {
            return Result<TaxPeriod>.Failure(Error.Validation(
                "TaxPeriod.InvalidYear", $"The tax year ({year.ToString(CultureInfo.InvariantCulture)}) must be between 2000 and 2100."));
        }

        if (month is < 1 or > 12)
        {
            return Result<TaxPeriod>.Failure(Error.Validation(
                "TaxPeriod.InvalidMonth", $"The tax month ({month.ToString(CultureInfo.InvariantCulture)}) must be between 1 and 12."));
        }

        return Result<TaxPeriod>.Success(new TaxPeriod(year, (byte)month));
    }

    /// <summary>
    /// Creates a validated <see cref="TaxPeriod"/> from a 6-digit <c>YYYYMM</c> string.
    /// </summary>
    /// <param name="value">The 6-digit string representation.</param>
    /// <returns>A <see cref="Result{TaxPeriod}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<TaxPeriod> Create(string? value) =>
        value is null
            ? Result<TaxPeriod>.Failure(Error.Validation("TaxPeriod.InvalidLength", "The tax period must have exactly 6 digits (YYYYMM format)."))
            : Create(value.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="TaxPeriod"/> from a character span.
    /// </summary>
    /// <param name="input">The 6-digit character span representation.</param>
    /// <returns>A <see cref="Result{TaxPeriod}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<TaxPeriod> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxInputLength)
        {
            return Result<TaxPeriod>.Failure(Error.Validation(
                "TaxPeriod.InvalidLength", "The tax period input exceeds the maximum allowed length."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.Length != 6)
        {
            return Result<TaxPeriod>.Failure(Error.Validation(
                "TaxPeriod.InvalidLength", "The tax period must have exactly 6 digits (YYYYMM format)."));
        }

        foreach (char c in trimmed)
        {
            if (!char.IsAsciiDigit(c))
            {
                return Result<TaxPeriod>.Failure(Error.Validation(
                    "TaxPeriod.InvalidFormat", "The tax period must contain only ASCII numeric digits."));
            }
        }

        int year = ((trimmed[0] - '0') * 1000) + ((trimmed[1] - '0') * 100) + ((trimmed[2] - '0') * 10) + (trimmed[3] - '0');
        int month = ((trimmed[4] - '0') * 10) + (trimmed[5] - '0');

        return Create(year, month);
    }

    /// <summary>
    /// Gets the period formatted in standard <c>YYYYMM</c> representation, or <see cref="string.Empty"/> when uninitialized.
    /// </summary>
    public string Formatted => IsInitialized
        ? $"{_year.ToString("D4", CultureInfo.InvariantCulture)}{_month.ToString("D2", CultureInfo.InvariantCulture)}"
        : string.Empty;

    /// <inheritdoc/>
    public override string ToString() => Formatted;

    /// <inheritdoc/>
    public int CompareTo(TaxPeriod other)
    {
        if (!IsInitialized)
        {
            return other.IsInitialized ? -1 : 0;
        }

        if (!other.IsInitialized)
        {
            return 1;
        }

        int yearComp = _year.CompareTo(other._year);
        return yearComp != 0 ? yearComp : _month.CompareTo(other._month);
    }

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="TaxPeriod"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is TaxPeriod other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(TaxPeriod)}.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="TaxPeriod"/> is less than the right <see cref="TaxPeriod"/>.
    /// </summary>
    /// <param name="left">The first <see cref="TaxPeriod"/> to compare.</param>
    /// <param name="right">The second <see cref="TaxPeriod"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(TaxPeriod left, TaxPeriod right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="TaxPeriod"/> is less than or equal to the right <see cref="TaxPeriod"/>.
    /// </summary>
    /// <param name="left">The first <see cref="TaxPeriod"/> to compare.</param>
    /// <param name="right">The second <see cref="TaxPeriod"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(TaxPeriod left, TaxPeriod right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="TaxPeriod"/> is greater than the right <see cref="TaxPeriod"/>.
    /// </summary>
    /// <param name="left">The first <see cref="TaxPeriod"/> to compare.</param>
    /// <param name="right">The second <see cref="TaxPeriod"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(TaxPeriod left, TaxPeriod right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="TaxPeriod"/> is greater than or equal to the right <see cref="TaxPeriod"/>.
    /// </summary>
    /// <param name="left">The first <see cref="TaxPeriod"/> to compare.</param>
    /// <param name="right">The second <see cref="TaxPeriod"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(TaxPeriod left, TaxPeriod right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="TaxPeriod"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="TaxPeriod"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 6-digit <c>YYYYMM</c> Peruvian tax period.</exception>
    public static TaxPeriod Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return TryParse(s.AsSpan(), provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid TaxPeriod: '{s}'." : "Invalid TaxPeriod.");
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="TaxPeriod"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="TaxPeriod"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 6-digit <c>YYYYMM</c> Peruvian tax period.</exception>
    public static TaxPeriod Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid TaxPeriod: '{s.ToString()}'." : "Invalid TaxPeriod.");

    /// <summary>
    /// Attempts to parse a character span into a <see cref="TaxPeriod"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="TaxPeriod"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out TaxPeriod result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="TaxPeriod"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="TaxPeriod"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out TaxPeriod result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }
}
