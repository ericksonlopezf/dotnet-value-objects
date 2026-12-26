// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Represents a Dominican Republic ISR or ITBIS withholding rate governed by Tax Code Art. 305/309,
/// Presidential Regulation 254-06, and DGII General Norms 02-05, 07-07, and 13-11.
/// </summary>
public readonly record struct WithholdingRate :
    IValueObject<WithholdingRate>,
    IEquatable<WithholdingRate>,
    IComparable<WithholdingRate>,
    IComparable,
    IParsable<WithholdingRate>,
    ISpanParsable<WithholdingRate>
{
    private const decimal ZeroScaleNormalizer = 1.0000000000000000000000000000m;

    /// <summary>
    /// Gets a zero-percent (exempt) withholding rate instance.
    /// </summary>
    public static WithholdingRate Zero => new(0m);

    /// <summary>
    /// Gets the normalized fractional withholding rate in <c>[0.00, 1.00]</c> (e.g., <c>0.01</c> for 1%, <c>0.10</c> for 10%, <c>1.00</c> for 100%).
    /// </summary>
    public decimal Fraction { get; }

    /// <summary>
    /// Gets the withholding rate expressed as a percentage between 0 and 100.
    /// </summary>
    public decimal Percentage => (Fraction * 100m) / ZeroScaleNormalizer;

    /// <summary>
    /// Gets a value indicating whether this <see cref="WithholdingRate"/> was initialized via a factory rather than <c>default(WithholdingRate)</c>.
    /// </summary>
    public bool IsInitialized { get; }

    /// <summary>
    /// Gets a value indicating whether this instance is uninitialized (<c>default(WithholdingRate)</c>).
    /// </summary>
    public bool IsEmpty => !IsInitialized;

    /// <summary>
    /// Gets a value indicating whether this withholding rate matches a canonical DGII statutory tier (2%, 5%, 10%, 27%, 30%, or 100%).
    /// </summary>
    public bool IsStatutory => IsInitialized && IsStatutoryRate(Fraction);

    private WithholdingRate(decimal fraction)
    {
        Fraction = fraction / ZeroScaleNormalizer;
        IsInitialized = true;
    }

    /// <summary>
    /// Creates a validated <see cref="WithholdingRate"/> from a percentage value in <c>[0, 100]</c> with at most 6 decimal places.
    /// For example, <c>1m</c> represents <c>1%</c> (<see cref="Fraction"/> = <c>0.01m</c>), <c>10m</c> represents <c>10%</c> (<see cref="Fraction"/> = <c>0.10m</c>),
    /// and <c>100m</c> represents <c>100%</c> (<see cref="Fraction"/> = <c>1.00m</c>).
    /// </summary>
    /// <param name="rate">The withholding rate expressed as a percentage in <c>[0, 100]</c>.</param>
    /// <returns>A <see cref="Result{WithholdingRate}"/> containing the validated rate or a validation error.</returns>
    public static Result<WithholdingRate> Create(decimal rate)
    {
        if (rate is < 0m or > 100m)
        {
            return Result<WithholdingRate>.Failure(Error.Validation(
                "WithholdingRate.OutOfRange",
                "Withholding rate percentage must be between 0 and 100."));
        }

        if (decimal.Round(rate, 6) != rate)
        {
            return Result<WithholdingRate>.Failure(Error.Validation(
                "WithholdingRate.TooManyDecimals",
                "Withholding rate percentage supports at most 6 decimal places."));
        }

        return Result<WithholdingRate>.Success(new WithholdingRate(rate / 100m));
    }

    /// <summary>
    /// Creates a validated <see cref="WithholdingRate"/> from a fractional rate in <c>[0.00, 1.00]</c> (e.g., <c>0.10m</c> for 10%).
    /// </summary>
    /// <param name="fraction">The fractional withholding rate in <c>[0.00, 1.00]</c>.</param>
    /// <returns>A <see cref="Result{WithholdingRate}"/> containing the validated rate or a validation error.</returns>
    public static Result<WithholdingRate> FromFraction(decimal fraction)
    {
        if (fraction is < 0m or > 1m)
        {
            return Result<WithholdingRate>.Failure(Error.Validation(
                "WithholdingRate.OutOfRange",
                "Withholding rate fraction must be between 0 and 1."));
        }

        decimal percentage = fraction * 100m;
        if (decimal.Round(percentage, 6) != percentage)
        {
            return Result<WithholdingRate>.Failure(Error.Validation(
                "WithholdingRate.TooManyDecimals",
                "Withholding rate fraction supports at most 8 decimal places (6 percentage decimal places)."));
        }

        return Result<WithholdingRate>.Success(new WithholdingRate(fraction));
    }

    /// <summary>
    /// Computes the rounded withholding amount for a given raw numeric base amount.
    /// </summary>
    /// <param name="baseAmount">The non-negative taxable base or ITBIS amount.</param>
    /// <param name="decimals">Decimal rounding precision between 0 and 28 (defaults to 2).</param>
    /// <returns>A <see cref="Result{Decimal}"/> with the computed withholding amount.</returns>
    public Result<decimal> ComputeWithholding(decimal baseAmount, int decimals = 2)
    {
        if (!IsInitialized)
        {
            return Result<decimal>.Failure(Error.Validation(
                "WithholdingRate.Uninitialized", "Cannot compute withholding with an uninitialized WithholdingRate."));
        }

        if (baseAmount < 0m)
        {
            return Result<decimal>.Failure(Error.Validation(
                "WithholdingRate.NegativeBase", "Taxable base amount cannot be negative."));
        }

        if (decimals is < 0 or > 28)
        {
            return Result<decimal>.Failure(Error.Validation(
                "WithholdingRate.InvalidDecimals", "Decimal rounding precision must be between 0 and 28."));
        }

        return Math.Round(baseAmount * Fraction, decimals, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Calculates the statutory withholding <see cref="Money"/> amount for a monetary base using commercial rounding (<see cref="MidpointRounding.AwayFromZero"/>)
    /// to the currency's standard decimal places.
    /// </summary>
    /// <param name="baseAmount">The initialized, non-negative monetary base amount.</param>
    /// <returns>A <see cref="Money"/> instance representing the withheld tax amount in the same currency.</returns>
    /// <exception cref="DomainException">This <see cref="WithholdingRate"/> or <paramref name="baseAmount"/> is uninitialized, or <paramref name="baseAmount"/> is negative.</exception>
    public Money CalculateWithholding(Money baseAmount)
    {
        if (!IsInitialized)
        {
            throw new DomainException("Cannot calculate withholding with an uninitialized WithholdingRate.");
        }

        if (!baseAmount.IsInitialized)
        {
            throw new DomainException("Cannot calculate withholding on an uninitialized Money instance.");
        }

        if (baseAmount.Amount < 0m)
        {
            throw new DomainException("Taxable base amount cannot be negative.");
        }

        decimal rounded = Math.Round(
            baseAmount.Amount * Fraction,
            baseAmount.Currency.DecimalPlaces,
            MidpointRounding.AwayFromZero);

        return Money.Create(rounded, baseAmount.Currency).Value;
    }

    /// <inheritdoc />
    public int CompareTo(WithholdingRate other)
    {
        int initComparison = IsInitialized.CompareTo(other.IsInitialized);
        return initComparison != 0 ? initComparison : Fraction.CompareTo(other.Fraction);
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
            : throw new ArgumentException($"Object is not a {nameof(WithholdingRate)}.", nameof(obj));
    }

    /// <summary>Determines whether one <see cref="WithholdingRate"/> is strictly less than another.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(WithholdingRate left, WithholdingRate right) => left.CompareTo(right) < 0;

    /// <summary>Determines whether one <see cref="WithholdingRate"/> is less than or equal to another.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(WithholdingRate left, WithholdingRate right) => left.CompareTo(right) <= 0;

    /// <summary>Determines whether one <see cref="WithholdingRate"/> is strictly greater than another.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(WithholdingRate left, WithholdingRate right) => left.CompareTo(right) > 0;

    /// <summary>Determines whether one <see cref="WithholdingRate"/> is greater than or equal to another.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(WithholdingRate left, WithholdingRate right) => left.CompareTo(right) >= 0;

    /// <inheritdoc />
    public override string ToString()
        => IsInitialized ? $"{Percentage.ToString("0.######", CultureInfo.InvariantCulture)}%" : string.Empty;

    /// <summary>
    /// Parses a string into a validated <see cref="WithholdingRate"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <returns>A validated <see cref="WithholdingRate"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid withholding rate percentage.</exception>
    public static WithholdingRate Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="WithholdingRate"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="WithholdingRate"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out WithholdingRate result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="WithholdingRate"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <returns>A validated <see cref="WithholdingRate"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid withholding rate percentage.</exception>
    public static WithholdingRate Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        ReadOnlySpan<char> cleaned = s.Trim().TrimEnd('%').Trim();
        if (!cleaned.IsEmpty && decimal.TryParse(cleaned, NumberStyles.Number, provider ?? CultureInfo.InvariantCulture, out decimal val))
        {
            Result<WithholdingRate> res = Create(val);
            if (res.IsSuccess)
            {
                return res.Value;
            }

            throw new FormatException(res.Error.Description);
        }

        throw new FormatException("Cannot parse input as WithholdingRate.");
    }

    /// <summary>
    /// Attempts to parse a character span into a <see cref="WithholdingRate"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="WithholdingRate"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out WithholdingRate result)
    {
        ReadOnlySpan<char> cleaned = s.Trim().TrimEnd('%').Trim();
        if (!cleaned.IsEmpty && decimal.TryParse(cleaned, NumberStyles.Number, provider ?? CultureInfo.InvariantCulture, out decimal val))
        {
            Result<WithholdingRate> res = Create(val);
            if (res.IsSuccess)
            {
                result = res.Value;
                return true;
            }
        }

        result = default;
        return false;
    }

    private static bool IsStatutoryRate(decimal fraction)
        => fraction is 0.02m or 0.05m or 0.10m or 0.27m or 0.30m or 1.00m;
}
