// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Represents a fiscal year-month period (e.g., 2024-01 = January 2024).
/// Supports sequential navigation and comparison.
/// </summary>
/// <remarks>
/// <para>Validation rules: Year in [2000, 2100], Month in [1, 12].</para>
/// <para>Used across Fiscal, Accounting, and Billing contexts.</para>
/// <para>Navigation: <see cref="TryNext"/> and <see cref="TryPrevious"/> return
/// <see cref="Result{FiscalPeriod}"/>, while <see cref="Next"/> and <see cref="Previous"/> throw
/// <see cref="DomainException"/> if uninitialized or out of the [2000, 2100] boundary.</para>
/// </remarks>
[ValueObject]
public readonly record struct FiscalPeriod :
    IValueObject<FiscalPeriod>,
    IComparable<FiscalPeriod>,
    IComparable,
    IParsable<FiscalPeriod>,
    ISpanParsable<FiscalPeriod>
{
    /// <summary>Gets the calendar year.</summary>
    public int Year { get; }

    /// <summary>Gets the month (1-12).</summary>
    public int Month { get; }

    /// <summary>Gets a value indicating whether this instance was initialized through a factory rather than <c>default(FiscalPeriod)</c>.</summary>
    public bool IsInitialized => Year >= 2000 && Year <= 2100 && Month >= 1 && Month <= 12;

    /// <summary>Gets the first date of the fiscal period.</summary>
    public DateOnly Start => IsInitialized ? new(Year, Month, 1) : default;

    /// <summary>Gets the last date of the fiscal period.</summary>
    public DateOnly End => IsInitialized ? new(Year, Month, DateTime.DaysInMonth(Year, Month)) : default;

    /// <summary>
    /// Gets the statutory DGII filing deadline for this period (the 20th day of the following month).
    /// </summary>
    public DateOnly FilingDeadline
    {
        get
        {
            if (!IsInitialized)
            {
                return default;
            }

            int nextMonth = Month == 12 ? 1 : Month + 1;
            int nextYear = Month == 12 ? Year + 1 : Year;
            return new DateOnly(nextYear, nextMonth, 20);
        }
    }

    private FiscalPeriod(int year, int month)
    {
        Year = year;
        Month = month;
    }

    /// <summary>
    /// Creates a <see cref="FiscalPeriod"/> from year and month integers.
    /// </summary>
    /// <param name="year">The calendar year (2000–2100 inclusive).</param>
    /// <param name="month">The calendar month (1–12 inclusive).</param>
    /// <returns>A <see cref="Result{FiscalPeriod}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<FiscalPeriod> Create(int year, int month)
    {
        if (year is < 2000 or > 2100)
        {
            return Result<FiscalPeriod>.Failure(Error.Validation(
                "FiscalPeriod.InvalidYear", $"Year {year} is out of valid range (2000-2100)."));
        }

        if (month is < 1 or > 12)
        {
            return Result<FiscalPeriod>.Failure(Error.Validation(
                "FiscalPeriod.InvalidMonth", $"Month {month} must be between 1 and 12."));
        }

        return Result<FiscalPeriod>.Success(new FiscalPeriod(year, month));
    }

    /// <summary>
    /// Parses a string representation in either <c>YYYYMM</c> (e.g. <c>202608</c>) or <c>YYYY-MM</c> (e.g. <c>2026-08</c>).
    /// </summary>
    /// <param name="value">A string in <c>YYYYMM</c> or <c>YYYY-MM</c> format.</param>
    /// <returns>A <see cref="Result{FiscalPeriod}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<FiscalPeriod> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Result<FiscalPeriod>.Failure(Error.Validation(
                "FiscalPeriod.Required", "Fiscal period is required."));
        }

        return CreateFromSpan(value.AsSpan());
    }

    private static Result<FiscalPeriod> CreateFromSpan(ReadOnlySpan<char> value)
    {
        ReadOnlySpan<char> trimmed = value.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<FiscalPeriod>.Failure(Error.Validation(
                "FiscalPeriod.Required", "Fiscal period is required."));
        }

        Span<char> digits = stackalloc char[6];
        if (trimmed.Length == 6)
        {
            trimmed.CopyTo(digits);
        }
        else if (trimmed.Length == 7 && trimmed[4] == '-')
        {
            trimmed[..4].CopyTo(digits);
            trimmed.Slice(5, 2).CopyTo(digits[4..]);
        }
        else
        {
            return Result<FiscalPeriod>.Failure(Error.Validation(
                "FiscalPeriod.InvalidFormat",
                "Fiscal period must be in 'YYYYMM' or 'YYYY-MM' format."));
        }

        for (int i = 0; i < 6; i++)
        {
            if (!char.IsAsciiDigit(digits[i]))
            {
                return Result<FiscalPeriod>.Failure(Error.Validation(
                    "FiscalPeriod.InvalidFormat",
                    "Fiscal period must be in 'YYYYMM' or 'YYYY-MM' format."));
            }
        }

        int number = int.Parse(digits, NumberStyles.None, CultureInfo.InvariantCulture);
        int year = number / 100;
        int month = number % 100;

        return Create(year, month);
    }

    /// <summary>
    /// Creates a <see cref="FiscalPeriod"/> containing the specified date.
    /// </summary>
    /// <param name="date">The calendar date within [2000-01-01, 2100-12-31].</param>
    /// <returns>A validated <see cref="FiscalPeriod"/> instance.</returns>
    /// <exception cref="DomainException">Thrown when <paramref name="date"/> falls outside the [2000, 2100] year range.</exception>
    public static FiscalPeriod FromDate(DateOnly date)
    {
        Result<FiscalPeriod> res = TryFromDate(date);
        return res.IsSuccess ? res.Value : throw new DomainException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to create a <see cref="FiscalPeriod"/> containing the specified date.
    /// </summary>
    /// <param name="date">The calendar date.</param>
    /// <returns>A <see cref="Result{FiscalPeriod}"/> containing the validated period or a range error.</returns>
    public static Result<FiscalPeriod> TryFromDate(DateOnly date) => Create(date.Year, date.Month);

    /// <summary>
    /// Checks whether the filing deadline has elapsed relative to the provided reference date.
    /// </summary>
    /// <param name="currentDate">The reference date to evaluate.</param>
    /// <returns><see langword="true"/> if the filing deadline has elapsed; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="DomainException">This <see cref="FiscalPeriod"/> is uninitialized.</exception>
    public bool IsDue(DateOnly currentDate)
    {
        if (!IsInitialized)
        {
            throw new DomainException("Cannot evaluate filing deadline on an uninitialized FiscalPeriod.");
        }

        return currentDate > FilingDeadline;
    }

    /// <summary>Gets the next sequential fiscal period.</summary>
    /// <returns>The next sequential <see cref="FiscalPeriod"/>.</returns>
    /// <exception cref="DomainException">This instance is uninitialized or navigation exceeds year 2100.</exception>
    public FiscalPeriod Next()
    {
        Result<FiscalPeriod> res = TryNext();
        return res.IsSuccess ? res.Value : throw new DomainException(res.Error.Description);
    }

    /// <summary>Attempts to advance to the next sequential fiscal period within [2000, 2100].</summary>
    /// <returns>A <see cref="Result{FiscalPeriod}"/> containing the next period or a boundary error.</returns>
    public Result<FiscalPeriod> TryNext()
    {
        if (!IsInitialized)
        {
            return Result<FiscalPeriod>.Failure(Error.Validation(
                "FiscalPeriod.Uninitialized", "Cannot navigate from an uninitialized FiscalPeriod."));
        }

        return Month == 12 ? Create(Year + 1, 1) : Create(Year, Month + 1);
    }

    /// <summary>Gets the previous sequential fiscal period.</summary>
    /// <returns>The previous sequential <see cref="FiscalPeriod"/>.</returns>
    /// <exception cref="DomainException">This instance is uninitialized or navigation precedes year 2000.</exception>
    public FiscalPeriod Previous()
    {
        Result<FiscalPeriod> res = TryPrevious();
        return res.IsSuccess ? res.Value : throw new DomainException(res.Error.Description);
    }

    /// <summary>Attempts to move to the previous sequential fiscal period within [2000, 2100].</summary>
    /// <returns>A <see cref="Result{FiscalPeriod}"/> containing the previous period or a boundary error.</returns>
    public Result<FiscalPeriod> TryPrevious()
    {
        if (!IsInitialized)
        {
            return Result<FiscalPeriod>.Failure(Error.Validation(
                "FiscalPeriod.Uninitialized", "Cannot navigate from an uninitialized FiscalPeriod."));
        }

        return Month == 1 ? Create(Year - 1, 12) : Create(Year, Month - 1);
    }

    /// <inheritdoc/>
    public int CompareTo(FiscalPeriod other)
    {
        int yearComparison = Year.CompareTo(other.Year);
        return yearComparison != 0 ? yearComparison : Month.CompareTo(other.Month);
    }

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="FiscalPeriod"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is FiscalPeriod other
            ? CompareTo(other)
            : throw new ArgumentException("Object is not a FiscalPeriod", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="FiscalPeriod"/> is less than the right <see cref="FiscalPeriod"/>.
    /// </summary>
    /// <param name="left">The first <see cref="FiscalPeriod"/> to compare.</param>
    /// <param name="right">The second <see cref="FiscalPeriod"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(FiscalPeriod left, FiscalPeriod right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="FiscalPeriod"/> is less than or equal to the right <see cref="FiscalPeriod"/>.
    /// </summary>
    /// <param name="left">The first <see cref="FiscalPeriod"/> to compare.</param>
    /// <param name="right">The second <see cref="FiscalPeriod"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(FiscalPeriod left, FiscalPeriod right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="FiscalPeriod"/> is greater than the right <see cref="FiscalPeriod"/>.
    /// </summary>
    /// <param name="left">The first <see cref="FiscalPeriod"/> to compare.</param>
    /// <param name="right">The second <see cref="FiscalPeriod"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(FiscalPeriod left, FiscalPeriod right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="FiscalPeriod"/> is greater than or equal to the right <see cref="FiscalPeriod"/>.
    /// </summary>
    /// <param name="left">The first <see cref="FiscalPeriod"/> to compare.</param>
    /// <param name="right">The second <see cref="FiscalPeriod"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(FiscalPeriod left, FiscalPeriod right) => left.CompareTo(right) >= 0;

    /// <inheritdoc/>
    public override string ToString() => IsInitialized ? $"{Year}{Month:D2}" : string.Empty;

    /// <summary>
    /// Parses a string into a validated <see cref="FiscalPeriod"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="FiscalPeriod"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid fiscal period.</exception>
    public static FiscalPeriod Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="FiscalPeriod"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="FiscalPeriod"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid fiscal period.</exception>
    public static FiscalPeriod Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res) ? res : throw new FormatException("Invalid FiscalPeriod.");

    /// <summary>
    /// Attempts to parse a character span into a <see cref="FiscalPeriod"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="FiscalPeriod"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out FiscalPeriod result)
    {
        Result<FiscalPeriod> res = CreateFromSpan(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="FiscalPeriod"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="FiscalPeriod"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out FiscalPeriod result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }
}
