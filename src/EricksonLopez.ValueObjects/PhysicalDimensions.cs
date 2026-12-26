// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents multi-unit physical package/product dimensions (<c>Length × Width × Height</c>) with optional
/// <see cref="MassWeight"/>, cubic volume conversions, and IATA courier volumetric/chargeable weight calculation.
/// </summary>
public readonly record struct PhysicalDimensions : IValueObject<PhysicalDimensions>, IEquatable<PhysicalDimensions>
{
    private const decimal MaxCentimeters = 100_000m;

    /// <summary>Gets the length in <see cref="Unit"/>.</summary>
    public decimal Length { get; }

    /// <summary>Gets the width in <see cref="Unit"/>.</summary>
    public decimal Width { get; }

    /// <summary>Gets the height in <see cref="Unit"/>.</summary>
    public decimal Height { get; }

    /// <summary>Gets the linear measurement unit.</summary>
    public DimensionUnit Unit { get; }

    /// <summary>Gets the optional gross physical weight.</summary>
    public MassWeight? GrossWeight { get; }

    /// <summary>Gets a value indicating whether this struct was initialized through <see cref="Create"/>.</summary>
    public bool IsInitialized { get; }

    /// <summary>Gets a value indicating whether this struct is uninitialized (<c>default(PhysicalDimensions)</c>).</summary>
    public bool IsEmpty => !IsInitialized;

    /// <summary>Gets the cubic volume in <c>Unit³</c>.</summary>
    public decimal Volume => IsInitialized ? Length * Width * Height : 0m;

    /// <summary>Gets the cubic volume normalized to cubic centimeters (<c>cm³</c>).</summary>
    public decimal VolumeCm3
    {
        get
        {
            if (!IsInitialized) return 0m;
            decimal lCm = ToCentimeters(Length, Unit);
            decimal wCm = ToCentimeters(Width, Unit);
            decimal hCm = ToCentimeters(Height, Unit);
            return Math.Round(lCm * wCm * hCm, 6, MidpointRounding.AwayFromZero);
        }
    }

    /// <summary>Gets the cubic volume normalized to cubic meters (<c>m³</c>).</summary>
    public decimal VolumeM3 => IsInitialized ? Math.Round(VolumeCm3 / 1_000_000m, 8, MidpointRounding.AwayFromZero) : 0m;

    private PhysicalDimensions(
        decimal length,
        decimal width,
        decimal height,
        DimensionUnit unit,
        MassWeight? grossWeight)
    {
        Length = length == 0m ? 0m : length;
        Width = width == 0m ? 0m : width;
        Height = height == 0m ? 0m : height;
        Unit = unit;
        GrossWeight = grossWeight;
        IsInitialized = true;
    }

    /// <summary>
    /// Creates a validated <see cref="PhysicalDimensions"/> instance.
    /// </summary>
    /// <param name="length">Non-negative length.</param>
    /// <param name="width">Non-negative width.</param>
    /// <param name="height">Non-negative height.</param>
    /// <param name="unit">Linear dimension unit (defaults to <see cref="DimensionUnit.Centimeter"/>).</param>
    /// <param name="grossWeight">Optional validated <see cref="MassWeight"/>.</param>
    /// <returns>A <see cref="Result{PhysicalDimensions}"/> containing the validated dimensions or a validation error.</returns>
    public static Result<PhysicalDimensions> Create(
        decimal length,
        decimal width,
        decimal height,
        DimensionUnit unit = DimensionUnit.Centimeter,
        MassWeight? grossWeight = null)
    {
        if ((uint)unit > (uint)DimensionUnit.Foot)
        {
            return Result<PhysicalDimensions>.Failure(Error.Validation(
                "PhysicalDimensions.InvalidUnit",
                $"Unsupported dimension unit '{unit}'."));
        }

        if (length < 0m)
        {
            return Result<PhysicalDimensions>.Failure(Error.Validation(
                "PhysicalDimensions.NegativeLength",
                "Length cannot be negative."));
        }

        if (width < 0m)
        {
            return Result<PhysicalDimensions>.Failure(Error.Validation(
                "PhysicalDimensions.NegativeWidth",
                "Width cannot be negative."));
        }

        if (height < 0m)
        {
            return Result<PhysicalDimensions>.Failure(Error.Validation(
                "PhysicalDimensions.NegativeHeight",
                "Height cannot be negative."));
        }

        if (grossWeight.HasValue && !grossWeight.Value.IsInitialized)
        {
            return Result<PhysicalDimensions>.Failure(Error.Validation(
                "PhysicalDimensions.InvalidGrossWeight",
                "Provided gross weight must be an initialized MassWeight."));
        }

        bool exceedsBounds;
        try
        {
            exceedsBounds = ToCentimeters(length, unit) > MaxCentimeters
                || ToCentimeters(width, unit) > MaxCentimeters
                || ToCentimeters(height, unit) > MaxCentimeters;
        }
        catch (OverflowException)
        {
            exceedsBounds = true;
        }

        if (exceedsBounds)
        {
            return Result<PhysicalDimensions>.Failure(Error.Validation(
                "PhysicalDimensions.OutOfRange",
                "Linear dimensions exceed maximum supported industrial bound (100,000 cm)."));
        }

        return Result<PhysicalDimensions>.Success(
            new PhysicalDimensions(length, width, height, unit, grossWeight));
    }

    /// <summary>
    /// Converts linear dimensions to <paramref name="targetUnit"/> while preserving <see cref="GrossWeight"/>.
    /// </summary>
    /// <param name="targetUnit">The destination linear measurement unit.</param>
    /// <returns>A <see cref="PhysicalDimensions"/> instance in <paramref name="targetUnit"/>, or <c>default(PhysicalDimensions)</c> if uninitialized.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="targetUnit"/> is not a valid <see cref="DimensionUnit"/> value.</exception>
    public PhysicalDimensions ConvertTo(DimensionUnit targetUnit)
    {
        if ((uint)targetUnit > (uint)DimensionUnit.Foot)
        {
            throw new ArgumentOutOfRangeException(nameof(targetUnit), $"Unsupported dimension unit '{targetUnit}'.");
        }

        if (!IsInitialized)
        {
            return default;
        }

        if (Unit == targetUnit)
        {
            return this;
        }

        decimal l = Math.Round(FromCentimeters(ToCentimeters(Length, Unit), targetUnit), 6, MidpointRounding.AwayFromZero);
        decimal w = Math.Round(FromCentimeters(ToCentimeters(Width, Unit), targetUnit), 6, MidpointRounding.AwayFromZero);
        decimal h = Math.Round(FromCentimeters(ToCentimeters(Height, Unit), targetUnit), 6, MidpointRounding.AwayFromZero);
        return new PhysicalDimensions(l, w, h, targetUnit, GrossWeight);
    }

    /// <summary>
    /// Calculates IATA / courier volumetric weight (<c>VolumeCm3 / dimensionalDivisor</c>) as a <see cref="MassWeight"/> in kilograms.
    /// </summary>
    /// <param name="dimensionalDivisor">Courier dimensional divisor in <c>cm³/kg</c> (defaults to <c>5000</c>).</param>
    /// <returns>A <see cref="Result{MassWeight}"/> containing the volumetric weight in kilograms.</returns>
    public Result<MassWeight> CalculateVolumetricWeight(decimal dimensionalDivisor = 5000m)
    {
        if (!IsInitialized)
        {
            return Result<MassWeight>.Failure(Error.Validation(
                "PhysicalDimensions.Uninitialized",
                "Cannot calculate volumetric weight on default PhysicalDimensions."));
        }

        if (dimensionalDivisor <= 0m)
        {
            return Result<MassWeight>.Failure(Error.Validation(
                "PhysicalDimensions.InvalidDivisor",
                "Dimensional divisor must be strictly positive."));
        }

        decimal volumetricKg = Math.Round(VolumeCm3 / dimensionalDivisor, 4, MidpointRounding.AwayFromZero);
        return MassWeight.FromKilograms(volumetricKg);
    }

    /// <summary>
    /// Calculates the freight chargeable weight (the greater of <see cref="GrossWeight"/> and volumetric weight) in kilograms.
    /// </summary>
    /// <param name="dimensionalDivisor">Courier dimensional divisor in <c>cm³/kg</c> (defaults to <c>5000</c>).</param>
    /// <returns>A <see cref="Result{MassWeight}"/> containing the chargeable weight in kilograms.</returns>
    public Result<MassWeight> CalculateChargeableWeight(decimal dimensionalDivisor = 5000m)
    {
        var volumetricResult = CalculateVolumetricWeight(dimensionalDivisor);
        if (volumetricResult.IsFailure)
        {
            return volumetricResult;
        }

        var volumetric = volumetricResult.Value;
        if (!GrossWeight.HasValue)
        {
            return Result<MassWeight>.Success(volumetric);
        }

        var grossKg = GrossWeight.Value.ConvertTo(WeightUnit.Kilogram);
        return Result<MassWeight>.Success(grossKg >= volumetric ? grossKg : volumetric);
    }

    /// <inheritdoc />
    public override string ToString()
    {
        if (!IsInitialized)
        {
            return string.Empty;
        }

        string dims = string.Format(
            CultureInfo.InvariantCulture,
            "{0:0.####}x{1:0.####}x{2:0.####} {3}",
            Length,
            Width,
            Height,
            GetUnitSymbol(Unit));

        return GrossWeight.HasValue
            ? string.Concat(dims, " (", GrossWeight.Value.ToString(), ")")
            : dims;
    }

    internal static string GetUnitSymbol(DimensionUnit unit) => unit switch
    {
        DimensionUnit.Millimeter => "mm",
        DimensionUnit.Centimeter => "cm",
        DimensionUnit.Meter => "m",
        DimensionUnit.Inch => "in",
        DimensionUnit.Foot => "ft",
        _ => "cm"
    };

    private static decimal ToCentimeters(decimal value, DimensionUnit unit) => unit switch
    {
        DimensionUnit.Millimeter => value / 10m,
        DimensionUnit.Centimeter => value,
        DimensionUnit.Meter => value * 100m,
        DimensionUnit.Inch => value * 2.54m,
        DimensionUnit.Foot => value * 30.48m,
        _ => value
    };

    private static decimal FromCentimeters(decimal cm, DimensionUnit unit) => unit switch
    {
        DimensionUnit.Millimeter => cm * 10m,
        DimensionUnit.Centimeter => cm,
        DimensionUnit.Meter => cm / 100m,
        DimensionUnit.Inch => cm / 2.54m,
        DimensionUnit.Foot => cm / 30.48m,
        _ => cm
    };
}
