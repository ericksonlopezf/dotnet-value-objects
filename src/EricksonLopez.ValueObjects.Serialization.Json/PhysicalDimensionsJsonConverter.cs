// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EricksonLopez.ValueObjects.Serialization.Json;

/// <summary>
/// Provides an AOT-compatible <see cref="JsonConverter{T}"/> for serializing and deserializing <see cref="PhysicalDimensions"/> instances.
/// </summary>
public sealed class PhysicalDimensionsJsonConverter : JsonConverter<PhysicalDimensions>
{
    /// <summary>
    /// Reads and validates a <see cref="PhysicalDimensions"/> instance from a JSON object.
    /// </summary>
    /// <param name="reader">The JSON reader positioned at the token to read.</param>
    /// <param name="typeToConvert">The type to convert.</param>
    /// <param name="options">The serializer options in use.</param>
    /// <returns>A validated <see cref="PhysicalDimensions"/> instance.</returns>
    /// <exception cref="JsonException">The JSON token is null or not an object, required dimensions are missing, or domain validation fails.</exception>
    public override PhysicalDimensions Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            throw new JsonException("Cannot deserialize null into PhysicalDimensions.");
        }

        if (reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException($"Expected StartObject when deserializing PhysicalDimensions, got '{reader.TokenType}'.");
        }

        decimal? length = null;
        decimal? width = null;
        decimal? height = null;
        DimensionUnit unit = DimensionUnit.Centimeter;
        MassWeight? grossWeight = null;
        bool anyProp = false;

        while (JsonReaderHelper.ReadSkippingComments(ref reader))
        {
            if (reader.TokenType == JsonTokenType.EndObject)
            {
                break;
            }

            anyProp = true;
            string? propName = reader.GetString();

            if (JsonReaderHelper.MatchesProperty(propName, "length", options, nameof(PhysicalDimensions.Length)))
            {
                length = JsonReaderHelper.ReadDecimal(ref reader, "length", nameof(PhysicalDimensions));
            }
            else if (JsonReaderHelper.MatchesProperty(propName, "width", options, nameof(PhysicalDimensions.Width)))
            {
                width = JsonReaderHelper.ReadDecimal(ref reader, "width", nameof(PhysicalDimensions));
            }
            else if (JsonReaderHelper.MatchesProperty(propName, "height", options, nameof(PhysicalDimensions.Height)))
            {
                height = JsonReaderHelper.ReadDecimal(ref reader, "height", nameof(PhysicalDimensions));
            }
            else if (JsonReaderHelper.MatchesProperty(propName, "unit", options, nameof(PhysicalDimensions.Unit)))
            {
                JsonReaderHelper.AdvanceToPropertyValue(ref reader, "unit", nameof(PhysicalDimensions));
                if (reader.TokenType == JsonTokenType.String)
                {
                    string u = reader.GetString() ?? string.Empty;
                    unit = ParseDimensionUnit(u);
                }
                else if (reader.TokenType == JsonTokenType.Number)
                {
                    if (!reader.TryGetInt32(out int unitNumeric))
                    {
                        throw new JsonException("Numeric 'unit' value is out of Int32 range when deserializing PhysicalDimensions.");
                    }

                    unit = (DimensionUnit)unitNumeric;
                }
                else
                {
                    throw new JsonException($"Expected String or Number for 'unit' when deserializing PhysicalDimensions, got '{reader.TokenType}'.");
                }
            }
            else if (JsonReaderHelper.MatchesProperty(propName, "grossWeight", "gross_weight", options, nameof(PhysicalDimensions.GrossWeight)))
            {
                JsonReaderHelper.AdvanceToPropertyValue(ref reader, "grossWeight", nameof(PhysicalDimensions));
                if (reader.TokenType == JsonTokenType.Null)
                {
                    grossWeight = null;
                }
                else if (reader.TokenType == JsonTokenType.String)
                {
                    string rawWeight = reader.GetString() ?? string.Empty;
                    if (!MassWeight.TryParse(rawWeight, CultureInfo.InvariantCulture, out var parsedWeight))
                    {
                        throw new JsonException($"Invalid grossWeight '{rawWeight}' when deserializing PhysicalDimensions.");
                    }

                    grossWeight = parsedWeight;
                }
                else
                {
                    throw new JsonException($"Expected String or Null for grossWeight, got '{reader.TokenType}'.");
                }
            }
            else
            {
                JsonReaderHelper.SkipPropertyValue(ref reader, nameof(PhysicalDimensions));
            }
        }

        if (!anyProp || !length.HasValue || !width.HasValue || !height.HasValue)
        {
            throw new JsonException("PhysicalDimensions JSON must specify length, width, and height.");
        }

        var result = PhysicalDimensions.Create(length.Value, width.Value, height.Value, unit, grossWeight);
        return result.IsSuccess
            ? result.Value
            : throw new JsonException(result.Error.Description);
    }

    /// <summary>
    /// Writes an initialized <see cref="PhysicalDimensions"/> instance as a JSON object.
    /// </summary>
    /// <param name="writer">The JSON writer to write to.</param>
    /// <param name="value">The <see cref="PhysicalDimensions"/> instance to serialize.</param>
    /// <param name="options">The serializer options in use.</param>
    /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
    /// <exception cref="JsonException"><paramref name="value"/> is an uninitialized <c>default</c> instance.</exception>
    public override void Write(Utf8JsonWriter writer, PhysicalDimensions value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer, nameof(writer));
        if (!value.IsInitialized)
        {
            throw new JsonException(JsonReaderHelper.UninitializedStructMessage);
        }

        writer.WriteStartObject();
        writer.WriteNumber(JsonReaderHelper.ResolvePropertyName(options, nameof(PhysicalDimensions.Length), "length"), value.Length);
        writer.WriteNumber(JsonReaderHelper.ResolvePropertyName(options, nameof(PhysicalDimensions.Width), "width"), value.Width);
        writer.WriteNumber(JsonReaderHelper.ResolvePropertyName(options, nameof(PhysicalDimensions.Height), "height"), value.Height);
        writer.WriteString(JsonReaderHelper.ResolvePropertyName(options, nameof(PhysicalDimensions.Unit), "unit"), value.Unit.ToString());
        string grossWeightProp = JsonReaderHelper.ResolvePropertyName(options, nameof(PhysicalDimensions.GrossWeight), "grossWeight");
        if (value.GrossWeight.HasValue)
        {
            writer.WriteString(grossWeightProp, JsonReaderHelper.FormatMassWeight(value.GrossWeight.Value));
        }
        else
        {
            writer.WriteNull(grossWeightProp);
        }

        writer.WriteEndObject();
    }

    private static DimensionUnit ParseDimensionUnit(string raw) => raw.Trim().ToLowerInvariant() switch
    {
        "mm" => DimensionUnit.Millimeter,
        "cm" => DimensionUnit.Centimeter,
        "m" => DimensionUnit.Meter,
        "in" => DimensionUnit.Inch,
        "ft" => DimensionUnit.Foot,
        _ => Enum.TryParse<DimensionUnit>(raw.Trim(), ignoreCase: true, out var parsed)
            ? parsed
            : throw new JsonException($"Unknown DimensionUnit '{raw}'.")
    };
}
