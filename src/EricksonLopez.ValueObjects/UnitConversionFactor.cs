// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents an exact rational unit-of-measure conversion factor (<c>Numerator / Denominator</c>)
/// eliminating repeating-decimal truncation drift across packaging, inventory, and recipe conversions.
/// </summary>
public readonly record struct UnitConversionFactor : IValueObject<UnitConversionFactor>, IEquatable<UnitConversionFactor>
{
    /// <summary>
    /// Gets the identity 1:1 conversion factor (<c>1 / 1</c>).
    /// </summary>
    public static UnitConversionFactor Identity => new(1m, 1m);

    /// <summary>Gets the positive rational numerator.</summary>
    public decimal Numerator { get; }

    /// <summary>Gets the positive rational denominator.</summary>
    public decimal Denominator { get; }

    /// <summary>Gets a value indicating whether this factor was initialized via a factory.</summary>
    public bool IsInitialized => Numerator > 0m && Denominator > 0m;

    /// <summary>Gets a value indicating whether this factor is uninitialized (<c>default(UnitConversionFactor)</c>).</summary>
    public bool IsEmpty => !IsInitialized;

    /// <summary>Gets the decimal ratio (<c>Numerator / Denominator</c>), or <c>0</c> if uninitialized.</summary>
    public decimal Ratio => Denominator != 0m ? Numerator / Denominator : 0m;

    private UnitConversionFactor(decimal numerator, decimal denominator)
    {
        Numerator = numerator;
        Denominator = denominator;
    }

    /// <summary>
    /// Creates a validated rational <see cref="UnitConversionFactor"/> from positive <paramref name="numerator"/> and <paramref name="denominator"/>.
    /// </summary>
    /// <param name="numerator">The positive numerator.</param>
    /// <param name="denominator">The positive denominator (defaults to <c>1</c>).</param>
    /// <returns>A <see cref="Result{UnitConversionFactor}"/> containing the validated factor or an error.</returns>
    public static Result<UnitConversionFactor> Create(decimal numerator, decimal denominator = 1m)
    {
        if (numerator <= 0m)
        {
            return Result<UnitConversionFactor>.Failure(Error.Validation(
                "UnitConversionFactor.InvalidNumerator", "Conversion numerator must be strictly positive."));
        }

        if (denominator <= 0m)
        {
            return Result<UnitConversionFactor>.Failure(Error.Validation(
                "UnitConversionFactor.InvalidDenominator", "Conversion denominator must be strictly positive."));
        }

        return Result<UnitConversionFactor>.Success(new UnitConversionFactor(numerator, denominator));
    }

    /// <summary>
    /// Converts a source quantity to the target unit using exact rational multiplication prior to rounding.
    /// </summary>
    /// <param name="quantity">The quantity in source units.</param>
    /// <param name="decimals">The target decimal scale (0–6, defaults to 6).</param>
    /// <returns>A <see cref="Result{Decimal}"/> containing the converted quantity.</returns>
    public Result<decimal> Convert(decimal quantity, int decimals = 6)
    {
        if (!IsInitialized)
        {
            return Result<decimal>.Failure(Error.Validation(
                "UnitConversionFactor.Uninitialized", "Cannot convert using an uninitialized UnitConversionFactor."));
        }

        if (decimals is < 0 or > 6)
        {
            return Result<decimal>.Failure(Error.Validation(
                "UnitConversionFactor.InvalidScale", "Rounding decimals must be between 0 and 6."));
        }

        try
        {
            decimal converted = Math.Round((quantity * Numerator) / Denominator, decimals, MidpointRounding.AwayFromZero);
            return converted == 0m ? 0m : converted;
        }
        catch (OverflowException)
        {
            return Result<decimal>.Failure(Error.Validation(
                "UnitConversionFactor.Overflow", "Unit conversion resulted in an arithmetic overflow."));
        }
    }

    /// <summary>
    /// Returns the multiplicative inverse (<c>Denominator / Numerator</c>) of this conversion factor.
    /// </summary>
    /// <returns>A <see cref="Result{UnitConversionFactor}"/> containing the inverted factor.</returns>
    public Result<UnitConversionFactor> Invert()
    {
        if (!IsInitialized)
        {
            return Result<UnitConversionFactor>.Failure(Error.Validation(
                "UnitConversionFactor.Uninitialized", "Cannot invert an uninitialized UnitConversionFactor."));
        }

        return Result<UnitConversionFactor>.Success(new UnitConversionFactor(Denominator, Numerator));
    }

    /// <inheritdoc />
    public override string ToString()
        => IsInitialized
            ? string.Format(CultureInfo.InvariantCulture, "{0}/{1}", Numerator, Denominator)
            : string.Empty;
}
