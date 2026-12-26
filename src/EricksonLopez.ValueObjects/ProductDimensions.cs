// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents physical product dimensions (length, width, height in centimeters and gross weight in kilograms)
/// for warehouse bin capacity checks, courier shipping quotes, and volumetric landed-cost proration.
/// </summary>
public readonly record struct ProductDimensions : IValueObject<ProductDimensions>, IEquatable<ProductDimensions>
{
    private const decimal PoundsToKilograms = 0.45359237m;

    /// <summary>Gets the length in centimeters.</summary>
    public decimal LengthCm { get; }

    /// <summary>Gets the width in centimeters.</summary>
    public decimal WidthCm { get; }

    /// <summary>Gets the height in centimeters.</summary>
    public decimal HeightCm { get; }

    /// <summary>Gets the gross weight in kilograms.</summary>
    public decimal GrossWeightKg { get; }

    /// <summary>Gets a value indicating whether this struct was initialized through <see cref="Create"/>.</summary>
    public bool IsInitialized { get; }

    /// <summary>Gets a value indicating whether this struct is uninitialized (<c>default(ProductDimensions)</c>).</summary>
    public bool IsEmpty => !IsInitialized;

    /// <summary>Gets the computed cubic volume in cubic centimeters (<c>cm³</c>).</summary>
    public decimal VolumeCm3 => IsInitialized ? LengthCm * WidthCm * HeightCm : 0m;

    /// <summary>Gets the computed cubic volume in cubic meters (<c>m³</c>).</summary>
    public decimal VolumeM3 => IsInitialized ? VolumeCm3 / 1_000_000m : 0m;

    /// <summary>Gets the gross weight converted to pounds (<c>lb</c>) using the exact NIST definition (<c>1 lb = 0.45359237 kg</c>).</summary>
    public decimal GrossWeightLbs => IsInitialized ? Math.Round(GrossWeightKg / PoundsToKilograms, 4, MidpointRounding.AwayFromZero) : 0m;

    private ProductDimensions(decimal lengthCm, decimal widthCm, decimal heightCm, decimal grossWeightKg)
    {
        LengthCm = lengthCm == 0m ? 0m : lengthCm;
        WidthCm = widthCm == 0m ? 0m : widthCm;
        HeightCm = heightCm == 0m ? 0m : heightCm;
        GrossWeightKg = grossWeightKg == 0m ? 0m : grossWeightKg;
        IsInitialized = true;
    }

    /// <summary>
    /// Creates a validated <see cref="ProductDimensions"/> instance ensuring non-negative physical measurements.
    /// </summary>
    /// <param name="lengthCm">Length in centimeters (&gt;= 0).</param>
    /// <param name="widthCm">Width in centimeters (&gt;= 0).</param>
    /// <param name="heightCm">Height in centimeters (&gt;= 0).</param>
    /// <param name="grossWeightKg">Gross weight in kilograms (&gt;= 0).</param>
    /// <returns>A <see cref="Result{ProductDimensions}"/> containing the validated struct or an error.</returns>
    public static Result<ProductDimensions> Create(
        decimal lengthCm,
        decimal widthCm,
        decimal heightCm,
        decimal grossWeightKg)
    {
        if (lengthCm < 0m)
        {
            return Result<ProductDimensions>.Failure(Error.Validation(
                "ProductDimensions.NegativeLength", "Length in centimeters cannot be negative."));
        }

        if (widthCm < 0m)
        {
            return Result<ProductDimensions>.Failure(Error.Validation(
                "ProductDimensions.NegativeWidth", "Width in centimeters cannot be negative."));
        }

        if (heightCm < 0m)
        {
            return Result<ProductDimensions>.Failure(Error.Validation(
                "ProductDimensions.NegativeHeight", "Height in centimeters cannot be negative."));
        }

        if (grossWeightKg < 0m)
        {
            return Result<ProductDimensions>.Failure(Error.Validation(
                "ProductDimensions.NegativeWeight", "Gross weight in kilograms cannot be negative."));
        }

        if (lengthCm > 100_000m || widthCm > 100_000m || heightCm > 100_000m || grossWeightKg > 1_000_000m)
        {
            return Result<ProductDimensions>.Failure(Error.Validation(
                "ProductDimensions.OutOfRange", "Physical dimension or weight exceeds maximum supported industrial bounds."));
        }

        return Result<ProductDimensions>.Success(
            new ProductDimensions(lengthCm, widthCm, heightCm, grossWeightKg));
    }

    /// <summary>
    /// Calculates IATA / courier volumetric weight in kilograms (<c>VolumeCm3 / dimensionalDivisor</c>).
    /// </summary>
    /// <param name="dimensionalDivisor">The courier dimensional divisor (defaults to <c>5000</c> cm³/kg).</param>
    /// <returns>A <see cref="Result{Decimal}"/> containing the volumetric weight in kilograms.</returns>
    public Result<decimal> CalculateVolumetricWeightKg(decimal dimensionalDivisor = 5000m)
    {
        if (!IsInitialized)
        {
            return Result<decimal>.Failure(Error.Validation(
                "ProductDimensions.Uninitialized", "Cannot compute volumetric weight on default ProductDimensions."));
        }

        if (dimensionalDivisor <= 0m)
        {
            return Result<decimal>.Failure(Error.Validation(
                "ProductDimensions.InvalidDivisor", "Dimensional divisor must be strictly positive."));
        }

        return Math.Round(VolumeCm3 / dimensionalDivisor, 4, MidpointRounding.AwayFromZero);
    }

    /// <inheritdoc />
    public override string ToString()
        => IsInitialized
            ? string.Format(CultureInfo.InvariantCulture, "{0:0.##}x{1:0.##}x{2:0.##} cm ({3:0.###} kg)", LengthCm, WidthCm, HeightCm, GrossWeightKg)
            : string.Empty;
}
