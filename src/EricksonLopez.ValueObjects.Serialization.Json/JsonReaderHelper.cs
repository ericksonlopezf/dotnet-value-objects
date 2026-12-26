// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using System.Text.Json;

namespace EricksonLopez.ValueObjects.Serialization.Json;

internal static class JsonReaderHelper
{
    internal const string UninitializedStructMessage = "Cannot serialize an uninitialized struct Value Object.";

    internal static bool ReadSkippingComments(ref Utf8JsonReader reader)
    {
        while (reader.Read())
        {
            if (reader.TokenType != JsonTokenType.Comment)
            {
                return true;
            }
        }

        return false;
    }

    internal static void AdvanceToPropertyValue(ref Utf8JsonReader reader, string propertyName, string typeName)
    {
        if (!ReadSkippingComments(ref reader))
        {
            throw new JsonException($"Unexpected end of JSON after property '{propertyName}' when deserializing {typeName}.");
        }
    }

    internal static string? ReadNullableString(ref Utf8JsonReader reader, string propertyName, string typeName)
    {
        AdvanceToPropertyValue(ref reader, propertyName, typeName);

        if (reader.TokenType == JsonTokenType.Null)
        {
            return null;
        }

        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException($"Expected String token for property '{propertyName}' when deserializing {typeName}, got '{reader.TokenType}'.");
        }

        return reader.GetString();
    }

    internal static decimal ReadDecimal(ref Utf8JsonReader reader, string propertyName, string typeName)
    {
        AdvanceToPropertyValue(ref reader, propertyName, typeName);

        if (reader.TokenType != JsonTokenType.Number)
        {
            throw new JsonException($"Expected Number token for property '{propertyName}' when deserializing {typeName}, got '{reader.TokenType}'.");
        }

        if (!reader.TryGetDecimal(out decimal value))
        {
            throw new JsonException($"Numeric value for property '{propertyName}' when deserializing {typeName} is out of decimal range.");
        }

        return value;
    }

    internal static decimal? ReadNullableDecimal(ref Utf8JsonReader reader, string propertyName, string typeName)
    {
        AdvanceToPropertyValue(ref reader, propertyName, typeName);

        if (reader.TokenType == JsonTokenType.Null)
        {
            return null;
        }

        if (reader.TokenType != JsonTokenType.Number)
        {
            throw new JsonException($"Expected Number or Null token for property '{propertyName}' when deserializing {typeName}, got '{reader.TokenType}'.");
        }

        if (!reader.TryGetDecimal(out decimal value))
        {
            throw new JsonException($"Numeric value for property '{propertyName}' when deserializing {typeName} is out of decimal range.");
        }

        return value;
    }

    internal static double ReadDouble(ref Utf8JsonReader reader, string propertyName, string typeName)
    {
        AdvanceToPropertyValue(ref reader, propertyName, typeName);

        if (reader.TokenType != JsonTokenType.Number || !reader.TryGetDouble(out double value))
        {
            throw new JsonException($"Expected valid IEEE-754 Number token for property '{propertyName}' when deserializing {typeName}, got '{reader.TokenType}'.");
        }

        return value;
    }

    internal static int ReadInt32(ref Utf8JsonReader reader, string propertyName, string typeName)
    {
        AdvanceToPropertyValue(ref reader, propertyName, typeName);

        if (reader.TokenType != JsonTokenType.Number || !reader.TryGetInt32(out int value))
        {
            throw new JsonException($"Expected Int32 Number token for property '{propertyName}' when deserializing {typeName}, got '{reader.TokenType}'.");
        }

        return value;
    }

    internal static int? ReadNullableInt32(ref Utf8JsonReader reader, string propertyName, string typeName)
    {
        AdvanceToPropertyValue(ref reader, propertyName, typeName);

        if (reader.TokenType == JsonTokenType.Null)
        {
            return null;
        }

        if (reader.TokenType != JsonTokenType.Number || !reader.TryGetInt32(out int value))
        {
            throw new JsonException($"Expected Int32 Number or Null token for property '{propertyName}' when deserializing {typeName}, got '{reader.TokenType}'.");
        }

        return value;
    }

    internal static bool ReadBoolean(ref Utf8JsonReader reader, string propertyName, string typeName)
    {
        AdvanceToPropertyValue(ref reader, propertyName, typeName);

        if (reader.TokenType == JsonTokenType.True)
        {
            return true;
        }

        if (reader.TokenType == JsonTokenType.False)
        {
            return false;
        }

        throw new JsonException($"Expected Boolean token for property '{propertyName}' when deserializing {typeName}, got '{reader.TokenType}'.");
    }

    internal static void SkipPropertyValue(ref Utf8JsonReader reader, string typeName)
    {
        if (!ReadSkippingComments(ref reader))
        {
            throw new JsonException($"Unexpected end of JSON while skipping property in {typeName}.");
        }

        if (reader.TokenType == JsonTokenType.StartObject || reader.TokenType == JsonTokenType.StartArray)
        {
            reader.Skip();
        }
    }

    internal static bool MatchesProperty(
        string? propertyName,
        string canonicalName,
        JsonSerializerOptions? options,
        string pascalCase) =>
        MatchesProperty(propertyName, canonicalName, canonicalName, options, pascalCase);

    internal static bool MatchesProperty(
        string? propertyName,
        string camelCase,
        string snakeCase,
        JsonSerializerOptions? options,
        string pascalCase)
    {
        if (propertyName is null || propertyName.Length == 0)
        {
            return false;
        }

        if (string.Equals(propertyName, camelCase, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(propertyName, snakeCase, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (options?.PropertyNamingPolicy is { } policy)
        {
            string converted = policy.ConvertName(pascalCase);
            if (string.Equals(propertyName, converted, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    internal static string ResolvePropertyName(JsonSerializerOptions? options, string pascalCase, string defaultName) =>
        options?.PropertyNamingPolicy?.ConvertName(pascalCase) ?? defaultName;

    internal static string FormatMassWeight(MassWeight weight)
    {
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
}
