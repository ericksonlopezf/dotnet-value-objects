// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents a validated non-negative physical mass/weight with lossless SI and imperial unit conversions.
/// </summary>
public readonly record struct MassWeight :
    IValueObject<MassWeight>,
    IComparable<MassWeight>,
    IComparable,
    IParsable<MassWeight>,
    ISpanParsable<MassWeight>
{
    private const decimal PoundsToKilograms = 0.45359237m;
    private const decimal OuncesToKilograms = 0.028349523125m;
    private const decimal MaxKilograms = 10_000_000m;

    /// <summary>Gets the numeric magnitude in <see cref="Unit"/>.</summary>
    public decimal Value { get; }

    /// <summary>Gets the measurement unit.</summary>
    public WeightUnit Unit { get; }

    /// <summary>Gets a value indicating whether this instance was initialized through a factory.</summary>
    public bool IsInitialized { get; }

    /// <summary>Gets a value indicating whether this instance is uninitialized (<c>default(MassWeight)</c>).</summary>
    public bool IsEmpty => !IsInitialized;

    private MassWeight(decimal value, WeightUnit unit)
    {
        Value = value == 0m ? 0m : value;
        Unit = unit;
        IsInitialized = true;
    }

    /// <summary>Gets a zero-kilogram weight instance.</summary>
    public static MassWeight Zero => new(0m, WeightUnit.Kilogram);

    /// <summary>
    /// Creates a validated <see cref="MassWeight"/> instance.
    /// </summary>
    /// <param name="value">Non-negative weight magnitude.</param>
    /// <param name="unit">Unit of weight (defaults to <see cref="WeightUnit.Kilogram"/>).</param>
    /// <returns>A <see cref="Result{MassWeight}"/> containing the validated weight or a validation failure.</returns>
    public static Result<MassWeight> Create(decimal value, WeightUnit unit = WeightUnit.Kilogram)
    {
        if ((uint)unit > (uint)WeightUnit.Pound)
        {
            return Result<MassWeight>.Failure(Error.Validation(
                "MassWeight.InvalidUnit",
                $"Unsupported weight unit '{unit}'."));
        }

        if (value < 0m)
        {
            return Result<MassWeight>.Failure(Error.Validation(
                "MassWeight.NegativeValue",
                "Weight value cannot be negative."));
        }

        decimal kg;
        try
        {
            kg = ToKilogramsCore(value, unit);
        }
        catch (OverflowException)
        {
            return Result<MassWeight>.Failure(Error.Validation(
                "MassWeight.OutOfRange",
                "Weight exceeds maximum supported industrial bound (10,000,000 kg)."));
        }

        if (kg > MaxKilograms)
        {
            return Result<MassWeight>.Failure(Error.Validation(
                "MassWeight.OutOfRange",
                "Weight exceeds maximum supported industrial bound (10,000,000 kg)."));
        }

        return Result<MassWeight>.Success(new MassWeight(value, unit));
    }

    /// <summary>Creates a validated <see cref="MassWeight"/> in kilograms.</summary>
    /// <param name="kilograms">The non-negative weight in kilograms.</param>
    /// <returns>A <see cref="Result{MassWeight}"/> containing the validated weight or a validation failure.</returns>
    public static Result<MassWeight> FromKilograms(decimal kilograms) => Create(kilograms, WeightUnit.Kilogram);

    /// <summary>Creates a validated <see cref="MassWeight"/> in grams.</summary>
    /// <param name="grams">The non-negative weight in grams.</param>
    /// <returns>A <see cref="Result{MassWeight}"/> containing the validated weight or a validation failure.</returns>
    public static Result<MassWeight> FromGrams(decimal grams) => Create(grams, WeightUnit.Gram);

    /// <summary>Creates a validated <see cref="MassWeight"/> in pounds.</summary>
    /// <param name="pounds">The non-negative weight in pounds.</param>
    /// <returns>A <see cref="Result{MassWeight}"/> containing the validated weight or a validation failure.</returns>
    public static Result<MassWeight> FromPounds(decimal pounds) => Create(pounds, WeightUnit.Pound);

    /// <summary>Creates a validated <see cref="MassWeight"/> in ounces.</summary>
    /// <param name="ounces">The non-negative weight in ounces.</param>
    /// <returns>A <see cref="Result{MassWeight}"/> containing the validated weight or a validation failure.</returns>
    public static Result<MassWeight> FromOunces(decimal ounces) => Create(ounces, WeightUnit.Ounce);

    /// <summary>Converts this weight to kilograms (<c>kg</c>).</summary>
    /// <returns>The equivalent weight in kilograms, or <c>0</c> if uninitialized.</returns>
    public decimal ToKilograms() => IsInitialized ? Math.Round(ToKilogramsCore(Value, Unit), 6, MidpointRounding.AwayFromZero) : 0m;

    /// <summary>Converts this weight to grams (<c>g</c>).</summary>
    /// <returns>The equivalent weight in grams, or <c>0</c> if uninitialized.</returns>
    public decimal ToGrams() => IsInitialized ? Math.Round(ToKilogramsCore(Value, Unit) * 1_000m, 4, MidpointRounding.AwayFromZero) : 0m;

    /// <summary>Converts this weight to pounds (<c>lb</c>).</summary>
    /// <returns>The equivalent weight in pounds, or <c>0</c> if uninitialized.</returns>
    public decimal ToPounds() => IsInitialized ? Math.Round(ToKilogramsCore(Value, Unit) / PoundsToKilograms, 4, MidpointRounding.AwayFromZero) : 0m;

    /// <summary>Converts this weight to ounces (<c>oz</c>).</summary>
    /// <returns>The equivalent weight in ounces, or <c>0</c> if uninitialized.</returns>
    public decimal ToOunces() => IsInitialized ? Math.Round(ToKilogramsCore(Value, Unit) / OuncesToKilograms, 4, MidpointRounding.AwayFromZero) : 0m;

    /// <summary>
    /// Converts this weight into <paramref name="targetUnit"/>.
    /// </summary>
    /// <param name="targetUnit">The destination weight unit.</param>
    /// <returns>A <see cref="MassWeight"/> in <paramref name="targetUnit"/>, or <c>default(MassWeight)</c> if uninitialized.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="targetUnit"/> is not a valid <see cref="WeightUnit"/> value.</exception>
    public MassWeight ConvertTo(WeightUnit targetUnit)
    {
        if ((uint)targetUnit > (uint)WeightUnit.Pound)
        {
            throw new ArgumentOutOfRangeException(nameof(targetUnit), $"Unsupported weight unit '{targetUnit}'.");
        }

        if (!IsInitialized)
        {
            return default;
        }

        if (Unit == targetUnit)
        {
            return this;
        }

        decimal kg = ToKilogramsCore(Value, Unit);
        decimal converted = FromKilogramsCore(kg, targetUnit);
        return new MassWeight(Math.Round(converted, 6, MidpointRounding.AwayFromZero), targetUnit);
    }

    /// <summary>
    /// Adds another <see cref="MassWeight"/> and returns the result in this instance's <see cref="Unit"/>.
    /// </summary>
    /// <param name="other">The other weight to add.</param>
    /// <returns>A <see cref="Result{MassWeight}"/> containing the sum or a validation failure.</returns>
    public Result<MassWeight> Add(MassWeight other)
    {
        if (!IsInitialized || !other.IsInitialized)
        {
            return Result<MassWeight>.Failure(Error.Validation(
                "MassWeight.Uninitialized",
                "Cannot add uninitialized MassWeight instances."));
        }

        decimal sumInCurrentUnit = Value + other.ConvertTo(Unit).Value;
        return Create(Math.Round(sumInCurrentUnit, 6, MidpointRounding.AwayFromZero), Unit);
    }

    /// <summary>
    /// Subtracts another <see cref="MassWeight"/> and returns the result in this instance's <see cref="Unit"/>.
    /// </summary>
    /// <param name="other">The other weight to subtract.</param>
    /// <returns>A <see cref="Result{MassWeight}"/> containing the difference or a validation failure.</returns>
    public Result<MassWeight> Subtract(MassWeight other)
    {
        if (!IsInitialized || !other.IsInitialized)
        {
            return Result<MassWeight>.Failure(Error.Validation(
                "MassWeight.Uninitialized",
                "Cannot subtract uninitialized MassWeight instances."));
        }

        decimal diffInCurrentUnit = Value - other.ConvertTo(Unit).Value;
        return Create(Math.Round(diffInCurrentUnit, 6, MidpointRounding.AwayFromZero), Unit);
    }

    /// <summary>
    /// Determines whether this instance represents the exact same physical mass as <paramref name="other"/> regardless of display <see cref="Unit"/>.
    /// </summary>
    /// <param name="other">The other <see cref="MassWeight"/> to compare physically.</param>
    /// <returns><see langword="true"/> if both instances are initialized and represent identical mass in kilograms; otherwise <see langword="false"/>.</returns>
    public bool HasSameMassAs(MassWeight other) =>
        IsInitialized && other.IsInitialized && ToKilogramsCore(Value, Unit) == ToKilogramsCore(other.Value, other.Unit);

    /// <inheritdoc />
    public int CompareTo(MassWeight other)
    {
        if (!IsInitialized && !other.IsInitialized) return 0;
        if (!IsInitialized) return -1;
        if (!other.IsInitialized) return 1;
        int kgComparison = ToKilogramsCore(Value, Unit).CompareTo(ToKilogramsCore(other.Value, other.Unit));
        if (kgComparison != 0) return kgComparison;
        int unitComparison = Unit.CompareTo(other.Unit);
        return unitComparison != 0 ? unitComparison : Value.CompareTo(other.Value);
    }

    /// <inheritdoc />
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not of type <see cref="MassWeight"/>.</exception>
    public int CompareTo(object? obj) =>
        obj is null
            ? 1
            : obj is MassWeight other
                ? CompareTo(other)
                : throw new ArgumentException("Object is not a MassWeight.", nameof(obj));

    /// <summary>Determines whether <paramref name="left"/> is lighter than <paramref name="right"/>.</summary>
    /// <param name="left">The first weight to compare.</param>
    /// <param name="right">The second weight to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is lighter than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(MassWeight left, MassWeight right) => left.CompareTo(right) < 0;

    /// <summary>Determines whether <paramref name="left"/> is lighter than or equal to <paramref name="right"/>.</summary>
    /// <param name="left">The first weight to compare.</param>
    /// <param name="right">The second weight to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is lighter than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(MassWeight left, MassWeight right) => left.CompareTo(right) <= 0;

    /// <summary>Determines whether <paramref name="left"/> is heavier than <paramref name="right"/>.</summary>
    /// <param name="left">The first weight to compare.</param>
    /// <param name="right">The second weight to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is heavier than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(MassWeight left, MassWeight right) => left.CompareTo(right) > 0;

    /// <summary>Determines whether <paramref name="left"/> is heavier than or equal to <paramref name="right"/>.</summary>
    /// <param name="left">The first weight to compare.</param>
    /// <param name="right">The second weight to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is heavier than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(MassWeight left, MassWeight right) => left.CompareTo(right) >= 0;

    /// <inheritdoc />
    public override string ToString() =>
        IsInitialized
            ? string.Format(CultureInfo.InvariantCulture, "{0:0.######} {1}", Value, GetUnitSymbol(Unit))
            : string.Empty;

    /// <summary>
    /// Parses a string (e.g., <c>"12.5 kg"</c>, <c>"10 lb"</c>, <c>"500 g"</c>) into a <see cref="MassWeight"/>.
    /// </summary>
    /// <param name="s">The string to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <returns>The parsed <see cref="MassWeight"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not in a valid weight format.</exception>
    public static MassWeight Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        if (TryParse(s, provider, out var result))
        {
            return result;
        }

        throw new FormatException($"Cannot parse '{s}' as MassWeight.");
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="MassWeight"/>.
    /// </summary>
    /// <param name="s">The string to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="MassWeight"/> if successful; otherwise, default.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out MassWeight result)
    {
        if (string.IsNullOrWhiteSpace(s))
        {
            result = default;
            return false;
        }

        return TryParse(s!.AsSpan(), provider, out result);
    }

    /// <summary>
    /// Parses a character span into a <see cref="MassWeight"/>.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <returns>The parsed <see cref="MassWeight"/>.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not in a valid weight format.</exception>
    public static MassWeight Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        if (TryParse(s, provider, out var result))
        {
            return result;
        }

        throw new FormatException($"Cannot parse '{s.ToString()}' as MassWeight.");
    }

    /// <summary>
    /// Attempts to parse a character span into a <see cref="MassWeight"/>.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="MassWeight"/> if successful; otherwise, default.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out MassWeight result)
    {
        var trimmed = s.Trim();
        if (trimmed.IsEmpty)
        {
            result = default;
            return false;
        }

        int splitIdx = trimmed.Length;
        while (splitIdx > 0 && char.IsAsciiLetter(trimmed[splitIdx - 1]))
        {
            splitIdx--;
        }

        var numSpan = trimmed.Slice(0, splitIdx).Trim();
        var unitSpan = trimmed.Slice(splitIdx).Trim();

        if (numSpan.IsEmpty || !decimal.TryParse(numSpan, NumberStyles.Number, provider ?? CultureInfo.InvariantCulture, out decimal val))
        {
            result = default;
            return false;
        }

        WeightUnit unit = WeightUnit.Kilogram;
        if (!unitSpan.IsEmpty && !TryParseUnit(unitSpan, out unit))
        {
            result = default;
            return false;
        }

        var created = Create(val, unit);
        if (created.IsSuccess)
        {
            result = created.Value;
            return true;
        }

        result = default;
        return false;
    }

    internal static string GetUnitSymbol(WeightUnit unit) => unit switch
    {
        WeightUnit.Milligram => "mg",
        WeightUnit.Gram => "g",
        WeightUnit.Kilogram => "kg",
        WeightUnit.MetricTon => "t",
        WeightUnit.Ounce => "oz",
        WeightUnit.Pound => "lb",
        _ => "kg"
    };

    private static bool TryParseUnit(ReadOnlySpan<char> unitSpan, out WeightUnit unit)
    {
        if (unitSpan.Equals("mg".AsSpan(), StringComparison.OrdinalIgnoreCase)) { unit = WeightUnit.Milligram; return true; }
        if (unitSpan.Equals("g".AsSpan(), StringComparison.OrdinalIgnoreCase)) { unit = WeightUnit.Gram; return true; }
        if (unitSpan.Equals("kg".AsSpan(), StringComparison.OrdinalIgnoreCase) || unitSpan.Equals("kgs".AsSpan(), StringComparison.OrdinalIgnoreCase)) { unit = WeightUnit.Kilogram; return true; }
        if (unitSpan.Equals("t".AsSpan(), StringComparison.OrdinalIgnoreCase) || unitSpan.Equals("ton".AsSpan(), StringComparison.OrdinalIgnoreCase)) { unit = WeightUnit.MetricTon; return true; }
        if (unitSpan.Equals("oz".AsSpan(), StringComparison.OrdinalIgnoreCase)) { unit = WeightUnit.Ounce; return true; }
        if (unitSpan.Equals("lb".AsSpan(), StringComparison.OrdinalIgnoreCase) || unitSpan.Equals("lbs".AsSpan(), StringComparison.OrdinalIgnoreCase)) { unit = WeightUnit.Pound; return true; }
        unit = default;
        return false;
    }

    private static decimal ToKilogramsCore(decimal value, WeightUnit unit) => unit switch
    {
        WeightUnit.Milligram => value / 1_000_000m,
        WeightUnit.Gram => value / 1_000m,
        WeightUnit.Kilogram => value,
        WeightUnit.MetricTon => value * 1_000m,
        WeightUnit.Ounce => value * OuncesToKilograms,
        WeightUnit.Pound => value * PoundsToKilograms,
        _ => value
    };

    private static decimal FromKilogramsCore(decimal kg, WeightUnit unit) => unit switch
    {
        WeightUnit.Milligram => kg * 1_000_000m,
        WeightUnit.Gram => kg * 1_000m,
        WeightUnit.Kilogram => kg,
        WeightUnit.MetricTon => kg / 1_000m,
        WeightUnit.Ounce => kg / OuncesToKilograms,
        WeightUnit.Pound => kg / PoundsToKilograms,
        _ => kg
    };
}
