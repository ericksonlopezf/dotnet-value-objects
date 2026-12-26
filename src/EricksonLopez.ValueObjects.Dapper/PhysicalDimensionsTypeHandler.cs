// Copyright © Erickson Lopez. MIT License.
using System;
using System.Data;
using System.Globalization;
using Dapper;

namespace EricksonLopez.ValueObjects.Dapper;

/// <summary>
/// Maps <see cref="PhysicalDimensions"/> values to and from a canonical invariant delimited representation (<c>L|W|H|Unit|GrossWeight</c>) in Dapper.
/// </summary>
public sealed class PhysicalDimensionsTypeHandler : SqlMapper.TypeHandler<PhysicalDimensions>
{
    private const string LosslessDecimalFormat = "0.############################";

    /// <summary>
    /// Assigns the canonical delimited representation of a <see cref="PhysicalDimensions"/> value to a database parameter.
    /// </summary>
    /// <param name="parameter">The target database parameter.</param>
    /// <param name="value">The <see cref="PhysicalDimensions"/> value to persist.</param>
    /// <exception cref="ArgumentNullException"><paramref name="parameter"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="value"/> is an uninitialized <c>default</c> instance.</exception>
    public override void SetValue(IDbDataParameter parameter, PhysicalDimensions value)
    {
        ArgumentNullException.ThrowIfNull(parameter);

        if (!value.IsInitialized)
        {
            throw new InvalidOperationException("Cannot persist an uninitialized 'PhysicalDimensions' (default) struct value.");
        }

        string weightPart = value.GrossWeight.HasValue
            ? MassWeightTypeHandler.FormatLossless(value.GrossWeight.Value)
            : string.Empty;

        parameter.Value = string.Format(
            CultureInfo.InvariantCulture,
            "{0}|{1}|{2}|{3}|{4}",
            value.Length.ToString(LosslessDecimalFormat, CultureInfo.InvariantCulture),
            value.Width.ToString(LosslessDecimalFormat, CultureInfo.InvariantCulture),
            value.Height.ToString(LosslessDecimalFormat, CultureInfo.InvariantCulture),
            value.Unit,
            weightPart);
    }

    /// <summary>
    /// Parses a delimited database string into a validated <see cref="PhysicalDimensions"/> instance.
    /// </summary>
    /// <param name="value">The raw database column value.</param>
    /// <returns>A validated <see cref="PhysicalDimensions"/> instance.</returns>
    /// <exception cref="DataException"><paramref name="value"/> is <see langword="null"/>, <see cref="DBNull"/>, malformed, or violates domain invariants.</exception>
    public override PhysicalDimensions Parse(object value)
    {
        if (value is null or DBNull)
        {
            throw new DataException("Cannot parse null database value into PhysicalDimensions.");
        }

        string raw = Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
        string[] parts = raw.Split('|');
        if (parts.Length is < 4 or > 5
            || !decimal.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out decimal length)
            || !decimal.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out decimal width)
            || !decimal.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out decimal height)
            || !TryParseDimensionUnit(parts[3], out DimensionUnit unit))
        {
            throw new DataException($"Invalid PhysicalDimensions database representation '{raw}'.");
        }

        MassWeight? weight = null;
        if (parts.Length == 5 && !string.IsNullOrWhiteSpace(parts[4]))
        {
            if (!MassWeightTypeHandler.TryParseLossless(parts[4], out MassWeight parsedWeight))
            {
                throw new DataException($"Invalid GrossWeight in PhysicalDimensions '{raw}'.");
            }

            weight = parsedWeight;
        }

        var created = PhysicalDimensions.Create(length, width, height, unit, weight);
        return created.IsSuccess
            ? created.Value
            : throw new DataException(created.Error.Description);
    }

    private static bool TryParseDimensionUnit(string raw, out DimensionUnit unit)
    {
        string normalized = raw.Trim().ToLowerInvariant();
        switch (normalized)
        {
            case "mm":
            case "millimeter":
                unit = DimensionUnit.Millimeter;
                return true;
            case "cm":
            case "centimeter":
                unit = DimensionUnit.Centimeter;
                return true;
            case "m":
            case "meter":
                unit = DimensionUnit.Meter;
                return true;
            case "in":
            case "inch":
                unit = DimensionUnit.Inch;
                return true;
            case "ft":
            case "foot":
                unit = DimensionUnit.Foot;
                return true;
            default:
                unit = default;
                return false;
        }
    }
}
