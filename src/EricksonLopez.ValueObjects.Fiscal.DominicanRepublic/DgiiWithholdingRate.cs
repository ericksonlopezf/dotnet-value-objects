// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Represents a Dominican Republic statutory tax withholding rate (ISR / ITBIS retention)
/// per Dominican Tax Code Law 11-92 (Art. 309) and DGII General Norm 02-05 / 07-07 / 01-11.
/// </summary>
public readonly record struct DgiiWithholdingRate :
    IValueObject<DgiiWithholdingRate>,
    IEquatable<DgiiWithholdingRate>,
    IComparable<DgiiWithholdingRate>,
    IComparable
{
    private const decimal ZeroScaleNormalizer = 1.0000000000000000000000000000m;

    /// <summary>Gets the 0% exempt/no-withholding rate.</summary>
    public static DgiiWithholdingRate Zero => new(0m);

    /// <summary>Gets the 2% withholding rate for technical, transport, or construction payments to individuals or state contractors (Norma 07-07 / Ley 253-12).</summary>
    public static DgiiWithholdingRate IsrTwoPercent => new(0.02m);

    /// <summary>Gets the 5% withholding rate for state payments to suppliers of goods and services (Ley 253-12 Art. 10).</summary>
    public static DgiiWithholdingRate IsrStateFivePercent => new(0.05m);

    /// <summary>Gets the 10% withholding rate for professional fees, commissions, and property rentals paid to individuals (Art. 309 Ley 11-92).</summary>
    public static DgiiWithholdingRate IsrProfessionalTenPercent => new(0.10m);

    /// <summary>Gets the 27% withholding rate for payments abroad to non-residents (Art. 305 Ley 11-92).</summary>
    public static DgiiWithholdingRate IsrNonResidentTwentySevenPercent => new(0.27m);

    /// <summary>Gets the 30% ITBIS retention rate on professional services between corporate entities (Norma 02-05).</summary>
    public static DgiiWithholdingRate ItbisThirtyPercent => new(0.30m);

    /// <summary>Gets the 100% ITBIS retention rate on informal or unregistered providers or security services (Norma 02-05 / 07-09).</summary>
    public static DgiiWithholdingRate ItbisOneHundredPercent => new(1.00m);

    /// <summary>Gets the fractional retention rate in [0.00, 1.00].</summary>
    public decimal Fraction { get; }

    /// <summary>Gets the percentage representation in [0, 100].</summary>
    public decimal Percentage => (Fraction * 100m) / ZeroScaleNormalizer;

    /// <summary>Gets a value indicating whether this struct was initialized through a factory or statutory constant.</summary>
    public bool IsInitialized { get; }

    /// <summary>Gets a value indicating whether this instance represents a statutory DGII rate.</summary>
    public bool IsStatutory => IsInitialized && IsStatutoryRate(Fraction);

    private DgiiWithholdingRate(decimal fraction)
    {
        Fraction = fraction / ZeroScaleNormalizer;
        IsInitialized = true;
    }

    /// <summary>
    /// Creates a <see cref="DgiiWithholdingRate"/> from a decimal fraction in [0.00, 1.00].
    /// </summary>
    /// <param name="fraction">The fractional retention rate (e.g., <c>0.10m</c> for 10%).</param>
    /// <param name="requireStatutoryRate">When <see langword="true"/>, rejects rates outside canonical DGII norms.</param>
    /// <returns>A <see cref="Result{DgiiWithholdingRate}"/> containing the validated rate or an error.</returns>
    public static Result<DgiiWithholdingRate> FromFraction(decimal fraction, bool requireStatutoryRate = false)
    {
        if (fraction is < 0m or > 1m)
        {
            return Result<DgiiWithholdingRate>.Failure(Error.Validation(
                "DgiiWithholdingRate.OutOfRange", "Withholding rate fraction must be between 0.00 and 1.00."));
        }

        decimal percentage = fraction * 100m;
        if (decimal.Round(percentage, 6) != percentage)
        {
            return Result<DgiiWithholdingRate>.Failure(Error.Validation(
                "DgiiWithholdingRate.TooManyDecimals", "Withholding rate fraction supports at most 8 decimal places."));
        }

        if (requireStatutoryRate && fraction != 0m && !IsStatutoryRate(fraction))
        {
            return Result<DgiiWithholdingRate>.Failure(Error.Validation(
                "DgiiWithholdingRate.NonStatutory", $"Fraction '{fraction.ToString(CultureInfo.InvariantCulture)}' is not a canonical DGII statutory withholding rate."));
        }

        return Result<DgiiWithholdingRate>.Success(new DgiiWithholdingRate(fraction));
    }

    /// <summary>
    /// Creates a <see cref="DgiiWithholdingRate"/> from a percentage in [0, 100].
    /// </summary>
    /// <param name="percentage">The percentage rate (e.g., <c>10m</c> for 10%).</param>
    /// <param name="requireStatutoryRate">When <see langword="true"/>, rejects rates outside canonical DGII norms.</param>
    /// <returns>A <see cref="Result{DgiiWithholdingRate}"/> containing the validated rate or an error.</returns>
    public static Result<DgiiWithholdingRate> Create(decimal percentage, bool requireStatutoryRate = false)
    {
        if (percentage is < 0m or > 100m)
        {
            return Result<DgiiWithholdingRate>.Failure(Error.Validation(
                "DgiiWithholdingRate.OutOfRange", "Withholding rate percentage must be between 0 and 100."));
        }

        if (decimal.Round(percentage, 6) != percentage)
        {
            return Result<DgiiWithholdingRate>.Failure(Error.Validation(
                "DgiiWithholdingRate.TooManyDecimals", "Withholding rate percentage supports at most 6 decimal places."));
        }

        return FromFraction(percentage / 100m, requireStatutoryRate);
    }

    /// <summary>
    /// Computes the rounded withholding amount for a given base amount.
    /// </summary>
    /// <param name="baseAmount">The non-negative taxable base or ITBIS amount.</param>
    /// <param name="decimals">Decimal rounding precision between 0 and 28 (defaults to 2).</param>
    /// <returns>A <see cref="Result{Decimal}"/> with the computed withholding amount.</returns>
    public Result<decimal> ComputeWithholding(decimal baseAmount, int decimals = 2)
    {
        if (!IsInitialized)
        {
            return Result<decimal>.Failure(Error.Validation(
                "DgiiWithholdingRate.Uninitialized", "Cannot compute withholding with an uninitialized DgiiWithholdingRate."));
        }

        if (baseAmount < 0m)
        {
            return Result<decimal>.Failure(Error.Validation(
                "DgiiWithholdingRate.NegativeBase", "Taxable base amount cannot be negative."));
        }

        if (decimals is < 0 or > 28)
        {
            return Result<decimal>.Failure(Error.Validation(
                "DgiiWithholdingRate.InvalidDecimals", "Decimal rounding precision must be between 0 and 28."));
        }

        return Math.Round(baseAmount * Fraction, decimals, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Calculates the statutory withholding <see cref="Money"/> amount for a monetary base using commercial rounding (<see cref="MidpointRounding.AwayFromZero"/>)
    /// to the currency's standard decimal places.
    /// </summary>
    /// <param name="baseAmount">The initialized, non-negative monetary base amount.</param>
    /// <returns>A <see cref="Money"/> instance representing the withheld tax amount in the same currency.</returns>
    /// <exception cref="DomainException">This <see cref="DgiiWithholdingRate"/> or <paramref name="baseAmount"/> is uninitialized, or <paramref name="baseAmount"/> is negative.</exception>
    public Money CalculateWithholding(Money baseAmount)
    {
        if (!IsInitialized)
        {
            throw new DomainException("Cannot calculate withholding with an uninitialized DgiiWithholdingRate.");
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
    public int CompareTo(DgiiWithholdingRate other)
    {
        int initComparison = IsInitialized.CompareTo(other.IsInitialized);
        return initComparison != 0 ? initComparison : Fraction.CompareTo(other.Fraction);
    }

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="DgiiWithholdingRate"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is DgiiWithholdingRate other
            ? CompareTo(other)
            : throw new ArgumentException($"Object is not a {nameof(DgiiWithholdingRate)}.", nameof(obj));
    }

    /// <summary>Determines whether <paramref name="left"/> is strictly less than <paramref name="right"/>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(DgiiWithholdingRate left, DgiiWithholdingRate right) => left.CompareTo(right) < 0;

    /// <summary>Determines whether <paramref name="left"/> is less than or equal to <paramref name="right"/>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(DgiiWithholdingRate left, DgiiWithholdingRate right) => left.CompareTo(right) <= 0;

    /// <summary>Determines whether <paramref name="left"/> is strictly greater than <paramref name="right"/>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(DgiiWithholdingRate left, DgiiWithholdingRate right) => left.CompareTo(right) > 0;

    /// <summary>Determines whether <paramref name="left"/> is greater than or equal to <paramref name="right"/>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(DgiiWithholdingRate left, DgiiWithholdingRate right) => left.CompareTo(right) >= 0;

    /// <inheritdoc />
    public override string ToString()
        => IsInitialized ? $"{Percentage.ToString("0.######", CultureInfo.InvariantCulture)}%" : string.Empty;

    private static bool IsStatutoryRate(decimal fraction)
        => fraction is 0.02m or 0.05m or 0.10m or 0.27m or 0.30m or 1.00m;
}
