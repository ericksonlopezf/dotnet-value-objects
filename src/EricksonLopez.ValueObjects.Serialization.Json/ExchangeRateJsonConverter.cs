// Copyright © Erickson Lopez. MIT License.
using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EricksonLopez.ValueObjects.Serialization.Json;

/// <summary>
/// Provides a <see cref="JsonConverter{T}"/> for serializing and deserializing <see cref="ExchangeRate"/> instances
/// while strictly validating domain invariants.
/// </summary>
public sealed class ExchangeRateJsonConverter : JsonConverter<ExchangeRate>
{
    /// <summary>
    /// Reads and validates an <see cref="ExchangeRate"/> instance from a JSON object.
    /// </summary>
    /// <param name="reader">The JSON reader positioned at the token to read.</param>
    /// <param name="typeToConvert">The type to convert.</param>
    /// <param name="options">The serializer options in use.</param>
    /// <returns>A validated <see cref="ExchangeRate"/> instance.</returns>
    /// <exception cref="JsonException">The JSON token is invalid, required properties are missing, or domain validation fails.</exception>
    public override ExchangeRate Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException($"Expected StartObject token when deserializing ExchangeRate, got '{reader.TokenType}'.");
        }

        string? fromCurrencyStr = null;
        string? toCurrencyStr = null;
        decimal? rate = null;

        while (JsonReaderHelper.ReadSkippingComments(ref reader))
        {
            if (reader.TokenType == JsonTokenType.EndObject)
            {
                break;
            }

            string? propName = reader.GetString();
            if (JsonReaderHelper.MatchesProperty(propName, "fromCurrency", "from_currency", options, nameof(ExchangeRate.FromCurrency)) ||
                JsonReaderHelper.MatchesProperty(propName, "sourceCurrency", "source_currency", options, "SourceCurrency"))
            {
                fromCurrencyStr = JsonReaderHelper.ReadNullableString(ref reader, "fromCurrency", nameof(ExchangeRate));
            }
            else if (JsonReaderHelper.MatchesProperty(propName, "toCurrency", "to_currency", options, nameof(ExchangeRate.ToCurrency)) ||
                     JsonReaderHelper.MatchesProperty(propName, "targetCurrency", "target_currency", options, "TargetCurrency"))
            {
                toCurrencyStr = JsonReaderHelper.ReadNullableString(ref reader, "toCurrency", nameof(ExchangeRate));
            }
            else if (JsonReaderHelper.MatchesProperty(propName, "rate", options, nameof(ExchangeRate.Rate)))
            {
                rate = JsonReaderHelper.ReadDecimal(ref reader, "rate", nameof(ExchangeRate));
            }
            else
            {
                JsonReaderHelper.SkipPropertyValue(ref reader, nameof(ExchangeRate));
            }
        }

        if (fromCurrencyStr is null || string.IsNullOrWhiteSpace(fromCurrencyStr))
        {
            throw new JsonException("ExchangeRate requires a 'fromCurrency' property.");
        }

        if (toCurrencyStr is null || string.IsNullOrWhiteSpace(toCurrencyStr))
        {
            throw new JsonException("ExchangeRate requires a 'toCurrency' property.");
        }

        if (rate is null)
        {
            throw new JsonException("ExchangeRate requires a 'rate' property.");
        }

        var fromResult = CurrencyCode.Create(fromCurrencyStr);
        if (fromResult.IsFailure)
        {
            throw new JsonException($"Invalid 'fromCurrency' in ExchangeRate: {fromResult.Error.Description}");
        }

        var toResult = CurrencyCode.Create(toCurrencyStr);
        if (toResult.IsFailure)
        {
            throw new JsonException($"Invalid 'toCurrency' in ExchangeRate: {toResult.Error.Description}");
        }

        var createResult = ExchangeRate.Create(fromResult.Value, toResult.Value, rate.Value);
        if (createResult.IsFailure)
        {
            throw new JsonException($"Failed to deserialize ExchangeRate: {createResult.Error.Description}");
        }

        return createResult.Value;
    }

    /// <summary>
    /// Writes an initialized <see cref="ExchangeRate"/> instance as a JSON object.
    /// </summary>
    /// <param name="writer">The JSON writer to write to.</param>
    /// <param name="value">The <see cref="ExchangeRate"/> instance to serialize.</param>
    /// <param name="options">The serializer options in use.</param>
    /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
    /// <exception cref="JsonException"><paramref name="value"/> is an uninitialized <c>default</c> instance.</exception>
    public override void Write(Utf8JsonWriter writer, ExchangeRate value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer, nameof(writer));
        if (!value.IsInitialized)
        {
            throw new JsonException(JsonReaderHelper.UninitializedStructMessage);
        }

        writer.WriteStartObject();
        writer.WriteString(JsonReaderHelper.ResolvePropertyName(options, nameof(ExchangeRate.FromCurrency), "fromCurrency"), value.FromCurrency.Value);
        writer.WriteString(JsonReaderHelper.ResolvePropertyName(options, nameof(ExchangeRate.ToCurrency), "toCurrency"), value.ToCurrency.Value);
        writer.WriteNumber(JsonReaderHelper.ResolvePropertyName(options, nameof(ExchangeRate.Rate), "rate"), value.Rate);
        writer.WriteEndObject();
    }
}
