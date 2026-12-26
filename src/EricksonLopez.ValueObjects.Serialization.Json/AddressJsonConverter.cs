// Copyright © Erickson Lopez. MIT License.
using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EricksonLopez.ValueObjects.Serialization.Json;

/// <summary>
/// Provides a <see cref="JsonConverter{T}"/> for serializing and deserializing composite <see cref="Address"/> instances.
/// </summary>
public sealed class AddressJsonConverter : JsonConverter<Address>
{
    /// <summary>
    /// Reads and validates an <see cref="Address"/> instance from a JSON object, or returns <see langword="null"/> for a JSON null token.
    /// </summary>
    /// <param name="reader">The JSON reader positioned at the token to read.</param>
    /// <param name="typeToConvert">The type to convert.</param>
    /// <param name="options">The serializer options in use.</param>
    /// <returns>A validated <see cref="Address"/> instance, or <see langword="null"/> if the token is <see cref="JsonTokenType.Null"/>.</returns>
    /// <exception cref="JsonException">The JSON token is invalid, required properties are missing, or domain validation fails.</exception>
    public override Address? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return null;
        }

        if (reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException($"Expected StartObject token when deserializing Address, got '{reader.TokenType}'.");
        }

        string? street = null;
        string? city = null;
        string? province = null;
        string? countryStr = null;
        string? postalCodeStr = null;

        while (JsonReaderHelper.ReadSkippingComments(ref reader))
        {
            if (reader.TokenType == JsonTokenType.EndObject)
            {
                break;
            }

            string? propName = reader.GetString();
            if (JsonReaderHelper.MatchesProperty(propName, "street", options, nameof(Address.Street)))
            {
                street = JsonReaderHelper.ReadNullableString(ref reader, "street", nameof(Address));
            }
            else if (JsonReaderHelper.MatchesProperty(propName, "city", options, nameof(Address.City)))
            {
                city = JsonReaderHelper.ReadNullableString(ref reader, "city", nameof(Address));
            }
            else if (JsonReaderHelper.MatchesProperty(propName, "province", options, nameof(Address.Province)) ||
                     JsonReaderHelper.MatchesProperty(propName, "state", options, "State"))
            {
                province = JsonReaderHelper.ReadNullableString(ref reader, "province", nameof(Address));
            }
            else if (JsonReaderHelper.MatchesProperty(propName, "country", options, nameof(Address.Country)))
            {
                countryStr = JsonReaderHelper.ReadNullableString(ref reader, "country", nameof(Address));
            }
            else if (JsonReaderHelper.MatchesProperty(propName, "postalCode", "postal_code", options, nameof(Address.PostalCode)))
            {
                postalCodeStr = JsonReaderHelper.ReadNullableString(ref reader, "postalCode", nameof(Address));
            }
            else
            {
                JsonReaderHelper.SkipPropertyValue(ref reader, nameof(Address));
            }
        }

        if (countryStr is null || string.IsNullOrWhiteSpace(countryStr))
        {
            throw new JsonException("Address requires a 'country' property.");
        }

        var countryResult = Country.Create(countryStr);
        if (countryResult.IsFailure)
        {
            throw new JsonException($"Invalid country code in Address: {countryResult.Error.Description}");
        }

        PostalCode? postalCode = null;
        if (postalCodeStr is not null && !string.IsNullOrWhiteSpace(postalCodeStr))
        {
            var postalResult = PostalCode.Create(postalCodeStr);
            if (postalResult.IsFailure)
            {
                throw new JsonException($"Invalid postal code in Address: {postalResult.Error.Description}");
            }

            postalCode = postalResult.Value;
        }

        var addressResult = Address.Create(street, city, province, countryResult.Value, postalCode);
        if (addressResult.IsFailure)
        {
            throw new JsonException($"Failed to deserialize Address: {addressResult.Error.Description}");
        }

        return addressResult.Value;
    }

    /// <summary>
    /// Writes an <see cref="Address"/> instance as a JSON object, or writes a JSON null value when <paramref name="value"/> is <see langword="null"/>.
    /// </summary>
    /// <param name="writer">The JSON writer to write to.</param>
    /// <param name="value">The <see cref="Address"/> instance to serialize.</param>
    /// <param name="options">The serializer options in use.</param>
    /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
    public override void Write(Utf8JsonWriter writer, Address value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer, nameof(writer));
        if (value is null)
        {
            writer.WriteNullValue();
            return;
        }

        writer.WriteStartObject();
        writer.WriteString(JsonReaderHelper.ResolvePropertyName(options, nameof(Address.Street), "street"), value.Street);
        writer.WriteString(JsonReaderHelper.ResolvePropertyName(options, nameof(Address.City), "city"), value.City);
        writer.WriteString(JsonReaderHelper.ResolvePropertyName(options, nameof(Address.Province), "province"), value.Province);
        writer.WriteString(JsonReaderHelper.ResolvePropertyName(options, nameof(Address.Country), "country"), value.Country.Value);
        string postalProp = JsonReaderHelper.ResolvePropertyName(options, nameof(Address.PostalCode), "postalCode");
        if (value.PostalCode is not null)
        {
            writer.WriteString(postalProp, value.PostalCode.Value);
        }
        else
        {
            writer.WriteNull(postalProp);
        }

        writer.WriteEndObject();
    }
}
