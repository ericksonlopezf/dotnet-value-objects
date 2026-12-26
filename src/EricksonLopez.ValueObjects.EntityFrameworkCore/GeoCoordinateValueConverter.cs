// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EricksonLopez.ValueObjects.EntityFrameworkCore;

/// <summary>
/// Provides a lossless (<c>"G17"</c> invariant) Entity Framework Core <see cref="ValueConverter{TModel, TProvider}"/> for <see cref="GeoCoordinate"/>.
/// </summary>
public sealed class GeoCoordinateValueConverter : ValueConverter<GeoCoordinate, string>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GeoCoordinateValueConverter"/> class.
    /// </summary>
    public GeoCoordinateValueConverter()
        : base(
            coord => FormatToProvider(coord),
            value => ParseFromProvider(value))
    {
    }

    private static string FormatToProvider(GeoCoordinate coordinate)
    {
        if (!coordinate.IsInitialized)
        {
            throw new InvalidOperationException("Cannot persist an uninitialized 'GeoCoordinate' struct Value Object.");
        }

        return coordinate.ToString("G17", CultureInfo.InvariantCulture);
    }

    private static GeoCoordinate ParseFromProvider(string value) =>
        GeoCoordinate.TryParse(value, CultureInfo.InvariantCulture, out GeoCoordinate parsed)
            ? parsed
            : throw new InvalidOperationException($"Cannot convert '{value}' to 'GeoCoordinate'.");
}
