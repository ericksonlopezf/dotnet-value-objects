// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.Chile;

/// <summary>
/// Represents a Chilean Professional Service Fee Withholding Rate (Retención de Honorarios)
/// governed by the gradual increase established in Ley 21.133.
/// </summary>
/// <remarks>
/// <para>Statutory rate schedule:
/// <list type="bullet">
///   <item><description>2019 (and earlier): 10.00%</description></item>
///   <item><description>2020: 10.75%</description></item>
///   <item><description>2021: 11.50%</description></item>
///   <item><description>2022: 12.25%</description></item>
///   <item><description>2023: 13.00%</description></item>
///   <item><description>2024: 13.75%</description></item>
///   <item><description>2025: 14.50%</description></item>
///   <item><description>2026: 15.25%</description></item>
///   <item><description>2027: 16.00%</description></item>
///   <item><description>2028+: 17.00%</description></item>
/// </list>
/// </para>
/// </remarks>
[RegulatoryRule("TAX.RATE")]
[ValueObject]
public readonly record struct WithholdingRate : IValueObject<WithholdingRate>, ISpanParsable<WithholdingRate>, IComparable<WithholdingRate>, IComparable
{
    private const int MaxInputLength = 64;

    private readonly decimal _percentage;

    private WithholdingRate(decimal percentage) => _percentage = percentage;

    /// <summary>
    /// Gets the percentage value (e.g. 13.75m).
    /// </summary>
    public decimal Percentage => _percentage;

    /// <summary>
    /// Gets the fractional rate for direct calculation (e.g. 0.1375m).
    /// </summary>
    public decimal Fraction => _percentage / 100m;

    /// <summary>
    /// Gets a value indicating whether this <see cref="WithholdingRate"/> instance was initialized through a factory rather than <c>default(WithholdingRate)</c>.
    /// </summary>
    public bool IsInitialized => _percentage > 0m;

    /// <summary>
    /// Creates a validated <see cref="WithholdingRate"/> from a percentage rate.
    /// </summary>
    /// <param name="percentage">The statutory withholding percentage under Ley 21.133 (e.g. 10.75, 13.75).</param>
    /// <returns>A <see cref="Result{WithholdingRate}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<WithholdingRate> Create(decimal percentage)
    {
        return percentage switch
        {
            10.0m or 10.75m or 11.5m or 12.25m or 13.0m or 13.75m or 14.5m or 15.25m or 16.0m or 17.0m =>
                Result<WithholdingRate>.Success(new WithholdingRate(percentage)),
            _ => Result<WithholdingRate>.Failure(Error.Validation(
                "WithholdingRate.InvalidRate",
                $"The fee withholding rate '{percentage.ToString(CultureInfo.InvariantCulture)}%' does not match the statutory schedule of Law 21.133."))
        };
    }

    /// <summary>
    /// Gets the statutory withholding rate for a given calendar year under Ley 21.133.
    /// </summary>
    /// <param name="year">The calendar year to evaluate.</param>
    /// <returns>The statutory <see cref="WithholdingRate"/> for the specified year.</returns>
    public static WithholdingRate ForYear(int year)
    {
        decimal rate = year switch
        {
            <= 2019 => 10.00m,
            2020 => 10.75m,
            2021 => 11.50m,
            2022 => 12.25m,
            2023 => 13.00m,
            2024 => 13.75m,
            2025 => 14.50m,
            2026 => 15.25m,
            2027 => 16.00m,
            _ => 17.00m
        };

        return new WithholdingRate(rate);
    }

    /// <summary>
    /// Creates a validated <see cref="WithholdingRate"/> from a text span.
    /// </summary>
    /// <param name="input">A character span containing the percentage value, optionally suffixed with <c>%</c>.</param>
    /// <returns>A <see cref="Result{WithholdingRate}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<WithholdingRate> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxInputLength)
        {
            return Result<WithholdingRate>.Failure(Error.Validation(
                "WithholdingRate.InvalidFormat", "The withholding rate format exceeds the maximum allowed length."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.EndsWith("%", StringComparison.Ordinal))
        {
            trimmed = trimmed[..^1].TrimEnd();
        }

        if (trimmed.IsEmpty || !char.IsAsciiDigit(trimmed[0]) || !char.IsAsciiDigit(trimmed[^1]) ||
            !decimal.TryParse(trimmed, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal percentage))
        {
            return Result<WithholdingRate>.Failure(Error.Validation(
                "WithholdingRate.InvalidFormat", "The withholding rate must be a valid decimal number."));
        }

        return Create(percentage);
    }

    /// <summary>
    /// Creates a validated <see cref="WithholdingRate"/> from a nullable string.
    /// </summary>
    /// <param name="input">A string containing the percentage value, optionally suffixed with <c>%</c>.</param>
    /// <returns>A <see cref="Result{WithholdingRate}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<WithholdingRate> Create(string? input) =>
        input is null
            ? Result<WithholdingRate>.Failure(Error.Validation("WithholdingRate.InvalidFormat", "The withholding rate must be a valid decimal number."))
            : Create(input.AsSpan());

    /// <summary>
    /// Calculates the professional fee withholding amount for the specified gross monetary amount using commercial rounding.
    /// </summary>
    /// <param name="amount">The gross fee <see cref="Money"/> amount.</param>
    /// <returns>A new <see cref="Money"/> instance representing the calculated withholding amount.</returns>
    /// <exception cref="DomainException">This <see cref="WithholdingRate"/> or <paramref name="amount"/> is uninitialized.</exception>
    public Money CalculateWithholding(Money amount)
    {
        if (!IsInitialized)
        {
            throw new DomainException("Cannot calculate withholding using an uninitialized WithholdingRate.");
        }

        if (!amount.IsInitialized)
        {
            throw new DomainException("Cannot calculate withholding on an uninitialized Money value.");
        }

        return amount.CalculateTax(_percentage);
    }

    /// <inheritdoc/>
    public override string ToString() => IsInitialized ? $"{_percentage.ToString("0.##", CultureInfo.InvariantCulture)}%" : string.Empty;

    /// <inheritdoc/>
    public int CompareTo(WithholdingRate other)
    {
        if (!IsInitialized)
        {
            return other.IsInitialized ? -1 : 0;
        }

        if (!other.IsInitialized)
        {
            return 1;
        }

        return _percentage.CompareTo(other._percentage);
    }

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="WithholdingRate"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is WithholdingRate other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(WithholdingRate)}.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="WithholdingRate"/> is less than the right <see cref="WithholdingRate"/>.
    /// </summary>
    /// <param name="left">The first <see cref="WithholdingRate"/> to compare.</param>
    /// <param name="right">The second <see cref="WithholdingRate"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(WithholdingRate left, WithholdingRate right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="WithholdingRate"/> is less than or equal to the right <see cref="WithholdingRate"/>.
    /// </summary>
    /// <param name="left">The first <see cref="WithholdingRate"/> to compare.</param>
    /// <param name="right">The second <see cref="WithholdingRate"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(WithholdingRate left, WithholdingRate right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="WithholdingRate"/> is greater than the right <see cref="WithholdingRate"/>.
    /// </summary>
    /// <param name="left">The first <see cref="WithholdingRate"/> to compare.</param>
    /// <param name="right">The second <see cref="WithholdingRate"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(WithholdingRate left, WithholdingRate right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="WithholdingRate"/> is greater than or equal to the right <see cref="WithholdingRate"/>.
    /// </summary>
    /// <param name="left">The first <see cref="WithholdingRate"/> to compare.</param>
    /// <param name="right">The second <see cref="WithholdingRate"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(WithholdingRate left, WithholdingRate right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="WithholdingRate"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="WithholdingRate"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> does not match a statutory withholding rate under Ley 21.133.</exception>
    public static WithholdingRate Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return TryParse(s.AsSpan(), provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid WithholdingRate: '{s}'." : "Invalid WithholdingRate.");
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="WithholdingRate"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="WithholdingRate"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> does not match a statutory withholding rate under Ley 21.133.</exception>
    public static WithholdingRate Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid WithholdingRate: '{s.ToString()}'." : "Invalid WithholdingRate.");

    /// <summary>
    /// Attempts to parse a character span into a <see cref="WithholdingRate"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="WithholdingRate"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out WithholdingRate result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="WithholdingRate"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="WithholdingRate"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out WithholdingRate result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }
}
