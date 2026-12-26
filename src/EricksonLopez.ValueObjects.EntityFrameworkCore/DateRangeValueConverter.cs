// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EricksonLopez.ValueObjects.EntityFrameworkCore;

/// <summary>
/// Provides an Entity Framework Core <see cref="ValueConverter{TModel, TProvider}"/> for <see cref="DateRange"/>.
/// </summary>
public sealed class DateRangeValueConverter : ValueConverter<DateRange, string>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DateRangeValueConverter"/> class.
    /// </summary>
    public DateRangeValueConverter()
        : base(
            range => FormatToProvider(range),
            value => ParseFromProvider(value))
    {
    }

    private static string FormatToProvider(DateRange range)
    {
        if (!range.IsInitialized)
        {
            throw new InvalidOperationException("Cannot persist an uninitialized 'DateRange' struct Value Object.");
        }

        return string.Concat(
            "[",
            range.Start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            " .. ",
            range.End.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            "]");
    }

    private static DateRange ParseFromProvider(string value) =>
        DateRange.TryParse(value, CultureInfo.InvariantCulture, out DateRange parsed)
            ? parsed
            : throw new InvalidOperationException($"Cannot convert '{value}' to 'DateRange'.");
}
