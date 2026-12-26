// Copyright © Erickson Lopez. MIT License.
using System;
using System.Data;
using System.Globalization;
using Dapper;

namespace EricksonLopez.ValueObjects.Dapper;

/// <summary>
/// Maps <see cref="MassWeight"/> values to and from canonical invariant strings or numeric kilograms in Dapper without scientific-notation truncation.
/// </summary>
public sealed class MassWeightTypeHandler : SqlMapper.TypeHandler<MassWeight>
{
    private const string LosslessDecimalFormat = "0.############################";

    /// <summary>
    /// Assigns the lossless invariant representation of a <see cref="MassWeight"/> to a database parameter.
    /// </summary>
    /// <param name="parameter">The target database parameter.</param>
    /// <param name="value">The <see cref="MassWeight"/> value to persist.</param>
    /// <exception cref="ArgumentNullException"><paramref name="parameter"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="value"/> is an uninitialized <c>default</c> instance.</exception>
    public override void SetValue(IDbDataParameter parameter, MassWeight value)
    {
        ArgumentNullException.ThrowIfNull(parameter);

        if (!value.IsInitialized)
        {
            throw new InvalidOperationException("Cannot persist an uninitialized 'MassWeight' (default) struct value.");
        }

        parameter.Value = FormatLossless(value);
    }

    /// <summary>
    /// Parses a numeric or formatted string database value into a validated <see cref="MassWeight"/> instance.
    /// </summary>
    /// <param name="value">The raw database column value.</param>
    /// <returns>A validated <see cref="MassWeight"/> instance.</returns>
    /// <exception cref="DataException"><paramref name="value"/> is <see langword="null"/>, <see cref="DBNull"/>, overflows <see cref="decimal"/>, or cannot be parsed as a valid <see cref="MassWeight"/>.</exception>
    public override MassWeight Parse(object value)
    {
        if (value is null or DBNull)
        {
            throw new DataException("Cannot parse null database value into MassWeight.");
        }

        if (value is decimal dec)
        {
            return CreateFromKilogramsOrThrow(dec);
        }

        if (value is double or float or sbyte or byte or short or ushort or int or uint or long or ulong)
        {
            decimal coercedDecimal;
            try
            {
                coercedDecimal = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
            }
            catch (Exception ex) when (ex is OverflowException or FormatException or InvalidCastException)
            {
                throw new DataException($"Failed to convert numeric database value to MassWeight: {ex.Message}", ex);
            }

            return CreateFromKilogramsOrThrow(coercedDecimal);
        }

        string raw = Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
        if (TryParseLossless(raw, out MassWeight parsed))
        {
            return parsed;
        }

        throw new DataException($"Failed to parse MassWeight from '{raw}'.");
    }

    internal static string FormatLossless(MassWeight weight)
    {
        string symbol = weight.Unit switch
        {
            WeightUnit.Milligram => "mg",
            WeightUnit.Gram => "g",
            WeightUnit.MetricTon => "t",
            WeightUnit.Ounce => "oz",
            WeightUnit.Pound => "lb",
            _ => "kg"
        };

        return string.Concat(weight.Value.ToString(LosslessDecimalFormat, CultureInfo.InvariantCulture), " ", symbol);
    }

    internal static bool TryParseLossless(string raw, out MassWeight parsed)
    {
        if (MassWeight.TryParse(raw, CultureInfo.InvariantCulture, out parsed))
        {
            return true;
        }

        string trimmed = raw.Trim();
        if (trimmed.Length == 0)
        {
            parsed = default;
            return false;
        }

        if (decimal.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal bareKilograms))
        {
            var res = MassWeight.FromKilograms(bareKilograms);
            if (res.IsSuccess)
            {
                parsed = res.Value;
                return true;
            }
        }

        int lastSpace = trimmed.LastIndexOf(' ');
        if (lastSpace != -1)
        {
            string numberPart = trimmed[..lastSpace].Trim();
            string unitPart = trimmed[(lastSpace + 1)..].Trim();
            if (decimal.TryParse(numberPart, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal magnitude))
            {
                string expanded = string.Concat(magnitude.ToString(LosslessDecimalFormat, CultureInfo.InvariantCulture), " ", unitPart);
                if (MassWeight.TryParse(expanded, CultureInfo.InvariantCulture, out parsed))
                {
                    return true;
                }
            }
        }

        parsed = default;
        return false;
    }

    private static MassWeight CreateFromKilogramsOrThrow(decimal kilograms)
    {
        var fromDec = MassWeight.FromKilograms(kilograms);
        return fromDec.IsSuccess
            ? fromDec.Value
            : throw new DataException(fromDec.Error.Description);
    }
}
