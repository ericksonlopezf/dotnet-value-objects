// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EricksonLopez.ValueObjects.Serialization.Json;

/// <summary>
/// Provides a <see cref="JsonConverter{T}"/> for serializing and deserializing <see cref="Money"/> instances
/// in structured object format (<c>{"amount": 100.50, "currency": "USD"}</c>) or string format (<c>"100.50 USD"</c>).
/// </summary>
public sealed class MoneyJsonConverter : JsonConverter<Money>
{
    /// <summary>
    /// Reads and validates a <see cref="Money"/> instance from a JSON object or formatted string token.
    /// </summary>
    /// <param name="reader">The JSON reader positioned at the token to read.</param>
    /// <param name="typeToConvert">The type to convert.</param>
    /// <param name="options">The serializer options in use.</param>
    /// <returns>A validated <see cref="Money"/> instance.</returns>
    /// <exception cref="JsonException">The JSON token is invalid, required properties are missing, or domain validation fails.</exception>
    public override Money Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            string? str = reader.GetString();
            if (str is null || string.IsNullOrWhiteSpace(str))
            {
                throw new JsonException("Cannot deserialize Money from empty or whitespace string.");
            }

            try
            {
                return Money.Parse(str, CultureInfo.InvariantCulture);
            }
            catch (FormatException ex)
            {
                throw new JsonException(ex.Message, ex);
            }
        }

        if (reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException($"Expected StartObject or String token when deserializing Money, got '{reader.TokenType}'.");
        }

        decimal? amount = null;
        string? currencyStr = null;

        while (JsonReaderHelper.ReadSkippingComments(ref reader))
        {
            if (reader.TokenType == JsonTokenType.EndObject)
            {
                break;
            }

            string? propName = reader.GetString();
            if (JsonReaderHelper.MatchesProperty(propName, "amount", options, nameof(Money.Amount)))
            {
                amount = JsonReaderHelper.ReadDecimal(ref reader, "amount", nameof(Money));
            }
            else if (JsonReaderHelper.MatchesProperty(propName, "currency", options, nameof(Money.Currency)) ||
                     JsonReaderHelper.MatchesProperty(propName, "currencyCode", "currency_code", options, "CurrencyCode"))
            {
                currencyStr = JsonReaderHelper.ReadNullableString(ref reader, "currency", nameof(Money));
            }
            else
            {
                JsonReaderHelper.SkipPropertyValue(ref reader, nameof(Money));
            }
        }

        if (amount is null)
        {
            throw new JsonException("Money object requires an 'amount' property.");
        }

        if (currencyStr is null || string.IsNullOrWhiteSpace(currencyStr))
        {
            throw new JsonException("Money object requires a 'currency' property.");
        }

        var currResult = CurrencyCode.Create(currencyStr);
        if (currResult.IsFailure)
        {
            throw new JsonException($"Invalid currency code '{currencyStr}': {currResult.Error.Description}");
        }

        int rawScale = (decimal.GetBits(amount.Value)[3] >> 16) & 0x7F;
        int effectiveDecimals = Math.Max(currResult.Value.DecimalPlaces, rawScale);
        var moneyResult = Money.Create(amount.Value, currResult.Value, effectiveDecimals);
        if (moneyResult.IsFailure)
        {
            throw new JsonException($"Failed to deserialize Money: {moneyResult.Error.Description}");
        }

        return moneyResult.Value;
    }

    /// <summary>
    /// Writes an initialized <see cref="Money"/> instance as a JSON object.
    /// </summary>
    /// <param name="writer">The JSON writer to write to.</param>
    /// <param name="value">The <see cref="Money"/> instance to serialize.</param>
    /// <param name="options">The serializer options in use.</param>
    /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
    /// <exception cref="JsonException"><paramref name="value"/> is an uninitialized <c>default</c> instance.</exception>
    public override void Write(Utf8JsonWriter writer, Money value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer, nameof(writer));
        if (!value.IsInitialized)
        {
            throw new JsonException(JsonReaderHelper.UninitializedStructMessage);
        }

        writer.WriteStartObject();
        writer.WriteNumber(JsonReaderHelper.ResolvePropertyName(options, nameof(Money.Amount), "amount"), value.Amount);
        writer.WriteString(JsonReaderHelper.ResolvePropertyName(options, nameof(Money.Currency), "currency"), value.Currency.Value);
        writer.WriteEndObject();
    }
}
