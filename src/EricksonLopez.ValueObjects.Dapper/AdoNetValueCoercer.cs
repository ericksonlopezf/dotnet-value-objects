// Copyright © Erickson Lopez. MIT License.
using System;
using System.Data;
using System.Globalization;

namespace EricksonLopez.ValueObjects.Dapper;

internal static class AdoNetValueCoercer
{
    private static readonly string[] IsoDateTimeFormats =
    [
        "yyyy-MM-dd",
        "O",
        "s",
        "yyyy-MM-dd HH:mm:ss",
        "yyyy-MM-dd HH:mm:ss.FFFFFFF",
        "yyyy-MM-ddTHH:mm:ss",
        "yyyy-MM-ddTHH:mm:ss.FFFFFFF",
        "yyyy-MM-ddTHH:mm:ssK",
        "yyyy-MM-ddTHH:mm:ss.FFFFFFFK"
    ];

    public static TPrimitive Coerce<TPrimitive>(object value, string targetVoName, bool isSensitive)
        where TPrimitive : notnull
    {
        if (value is TPrimitive direct)
        {
            return direct;
        }

        try
        {
            object coerced = CoerceCore(value, typeof(TPrimitive));
            return (TPrimitive)coerced;
        }
        catch (Exception ex) when (ex is not DataException)
        {
            string safeReason = isSensitive
                ? "Sensitive database value could not be coerced to the target primitive type."
                : ex.Message;
            throw CreateMappingException(value, targetVoName, isSensitive, safeReason, isSensitive ? null : ex);
        }
    }

    public static DataException CreateMappingException(
        object rawValue,
        string targetVoName,
        bool isSensitive,
        string reason,
        Exception? innerException = null)
    {
        string displayValue = isSensitive
            ? "[REDACTED]"
            : Convert.ToString(rawValue, CultureInfo.InvariantCulture) ?? string.Empty;

        string message = $"Failed to map database value '{displayValue}' to '{targetVoName}': {reason}";
        return innerException is null
            ? new DataException(message)
            : new DataException(message, innerException);
    }

    private static object CoerceCore(object value, Type targetType)
    {
        if (targetType == typeof(string))
        {
            return CoerceToString(value);
        }

        if (targetType == typeof(DateOnly))
        {
            return CoerceToDateOnly(value);
        }

        if (targetType == typeof(TimeOnly))
        {
            return CoerceToTimeOnly(value);
        }

        if (targetType == typeof(Guid))
        {
            return CoerceToGuid(value);
        }

        if (targetType == typeof(DateTimeOffset))
        {
            return CoerceToDateTimeOffset(value);
        }

        if (targetType == typeof(int))
        {
            return Convert.ToInt32(value, CultureInfo.InvariantCulture);
        }

        if (targetType == typeof(long))
        {
            return Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }

        if (targetType == typeof(decimal))
        {
            return Convert.ToDecimal(value, CultureInfo.InvariantCulture);
        }

        return Convert.ChangeType(value, targetType, CultureInfo.InvariantCulture);
    }

    private static string CoerceToString(object value) => value switch
    {
        DateOnly dateOnly => dateOnly.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        TimeOnly timeOnly => timeOnly.Ticks % TimeSpan.TicksPerSecond == 0
            ? timeOnly.ToString("HH:mm:ss", CultureInfo.InvariantCulture)
            : timeOnly.ToString("HH:mm:ss.fffffff", CultureInfo.InvariantCulture),
        Guid guid => guid.ToString(),
        DateTimeOffset dto => dto.ToString("O", CultureInfo.InvariantCulture),
        DateTime dt => dt.ToString("O", CultureInfo.InvariantCulture),
        decimal dec => dec.ToString("0.############################", CultureInfo.InvariantCulture),
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty
    };

    private static DateOnly CoerceToDateOnly(object value)
    {
        if (value is DateTime dt)
        {
            return DateOnly.FromDateTime(dt);
        }

        if (value is DateTimeOffset dto)
        {
            return DateOnly.FromDateTime(dto.UtcDateTime);
        }

        if (value is string s)
        {
            string trimmed = s.Trim();
            if (DateOnly.TryParseExact(trimmed, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly exactDate)
                || DateOnly.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.None, out exactDate))
            {
                return exactDate;
            }

            if (DateTime.TryParseExact(trimmed, IsoDateTimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime parsedDt))
            {
                return DateOnly.FromDateTime(parsedDt);
            }

            throw new FormatException($"String '{trimmed}' was not recognized as a valid DateOnly.");
        }

        throw new InvalidCastException($"Cannot convert '{value.GetType().Name}' to DateOnly.");
    }

    private static TimeOnly CoerceToTimeOnly(object value)
    {
        if (value is TimeSpan ts)
        {
            return TimeOnly.FromTimeSpan(ts);
        }

        if (value is DateTime dt)
        {
            return TimeOnly.FromDateTime(dt);
        }

        if (value is string s)
        {
            return TimeOnly.Parse(s.Trim(), CultureInfo.InvariantCulture);
        }

        throw new InvalidCastException($"Cannot convert '{value.GetType().Name}' to TimeOnly.");
    }

    private static Guid CoerceToGuid(object value)
    {
        if (value is string s)
        {
            return Guid.Parse(s.Trim());
        }

        if (value is byte[] bytes && bytes.Length == 16)
        {
            return new Guid(bytes);
        }

        throw new InvalidCastException($"Cannot convert '{value.GetType().Name}' to Guid.");
    }

    private static DateTimeOffset CoerceToDateTimeOffset(object value)
    {
        if (value is DateTime dt)
        {
            DateTime normalized = dt.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(dt, DateTimeKind.Utc)
                : dt;
            return new DateTimeOffset(normalized);
        }

        if (value is string s)
        {
            return DateTimeOffset.Parse(s.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        }

        throw new InvalidCastException($"Cannot convert '{value.GetType().Name}' to DateTimeOffset.");
    }
}
