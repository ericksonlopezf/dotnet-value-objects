// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EricksonLopez.ValueObjects.EntityFrameworkCore;

/// <summary>
/// Provides an Entity Framework Core <see cref="ValueConverter{TModel, TProvider}"/> for <see cref="MassWeight"/>.
/// </summary>
public sealed class MassWeightValueConverter : ValueConverter<MassWeight, string>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MassWeightValueConverter"/> class.
    /// </summary>
    public MassWeightValueConverter()
        : base(
            weight => FormatToProvider(weight),
            value => ParseFromProvider(value))
    {
    }

    private static string FormatToProvider(MassWeight weight)
    {
        if (!weight.IsInitialized)
        {
            throw new InvalidOperationException("Cannot persist an uninitialized 'MassWeight' struct Value Object.");
        }

        string numeric = weight.Value.ToString("0.############################", CultureInfo.InvariantCulture);
        string unit = weight.Unit switch
        {
            WeightUnit.Milligram => "mg",
            WeightUnit.Gram => "g",
            WeightUnit.Kilogram => "kg",
            WeightUnit.MetricTon => "t",
            WeightUnit.Ounce => "oz",
            WeightUnit.Pound => "lb",
            _ => "kg"
        };

        return string.Concat(numeric, " ", unit);
    }

    private static MassWeight ParseFromProvider(string value) =>
        MassWeight.TryParse(value, CultureInfo.InvariantCulture, out MassWeight parsed)
            ? parsed
            : throw new InvalidOperationException($"Cannot convert '{value}' to 'MassWeight'.");
}
