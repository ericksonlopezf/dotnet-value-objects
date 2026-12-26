// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EricksonLopez.ValueObjects.EntityFrameworkCore;

/// <summary>
/// Provides an Entity Framework Core <see cref="ValueConverter{TModel, TProvider}"/> for <see cref="TimeRange"/>,
/// supporting both standard and overnight intervals.
/// </summary>
public sealed class TimeRangeValueConverter : ValueConverter<TimeRange, string>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TimeRangeValueConverter"/> class.
    /// </summary>
    public TimeRangeValueConverter()
        : base(
            range => FormatToProvider(range),
            value => ParseFromProvider(value))
    {
    }

    private static string FormatToProvider(TimeRange range)
    {
        if (!range.IsInitialized)
        {
            throw new InvalidOperationException("Cannot persist an uninitialized 'TimeRange' struct Value Object.");
        }

        bool hasSubSeconds = (range.Start.Ticks % TimeSpan.TicksPerSecond) != 0 ||
                             (range.End.Ticks % TimeSpan.TicksPerSecond) != 0;
        string format = hasSubSeconds ? "HH:mm:ss.fffffff" : "HH:mm:ss";
        return string.Concat(
            "[",
            range.Start.ToString(format, CultureInfo.InvariantCulture),
            " .. ",
            range.End.ToString(format, CultureInfo.InvariantCulture),
            "]");
    }

    private static TimeRange ParseFromProvider(string value) =>
        TimeRange.TryParse(value, CultureInfo.InvariantCulture, out TimeRange parsed)
            ? parsed
            : throw new InvalidOperationException($"Cannot convert '{value}' to 'TimeRange'.");
}
