// Copyright © Erickson Lopez. MIT License.
using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EricksonLopez.ValueObjects.Serialization.Json;

/// <summary>
/// Provides a <see cref="JsonConverter{T}"/> for serializing and deserializing composite <see cref="FullName"/> instances.
/// </summary>
public sealed class FullNameJsonConverter : JsonConverter<FullName>
{
    /// <summary>
    /// Reads and validates a <see cref="FullName"/> instance from a JSON object, or returns <see langword="null"/> for a JSON null token.
    /// </summary>
    /// <param name="reader">The JSON reader positioned at the token to read.</param>
    /// <param name="typeToConvert">The type to convert.</param>
    /// <param name="options">The serializer options in use.</param>
    /// <returns>A validated <see cref="FullName"/> instance, or <see langword="null"/> if the token is <see cref="JsonTokenType.Null"/>.</returns>
    /// <exception cref="JsonException">The JSON token is not an object or domain validation fails.</exception>
    public override FullName? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return null;
        }

        if (reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException($"Expected StartObject token when deserializing FullName, got '{reader.TokenType}'.");
        }

        string? firstName = null;
        string? lastName = null;
        string? middleName = null;

        while (JsonReaderHelper.ReadSkippingComments(ref reader))
        {
            if (reader.TokenType == JsonTokenType.EndObject)
            {
                break;
            }

            string? propName = reader.GetString();
            if (JsonReaderHelper.MatchesProperty(propName, "firstName", "first_name", options, nameof(FullName.FirstName)))
            {
                firstName = JsonReaderHelper.ReadNullableString(ref reader, "firstName", nameof(FullName));
            }
            else if (JsonReaderHelper.MatchesProperty(propName, "lastName", "last_name", options, nameof(FullName.LastName)))
            {
                lastName = JsonReaderHelper.ReadNullableString(ref reader, "lastName", nameof(FullName));
            }
            else if (JsonReaderHelper.MatchesProperty(propName, "middleName", "middle_name", options, nameof(FullName.MiddleName)))
            {
                middleName = JsonReaderHelper.ReadNullableString(ref reader, "middleName", nameof(FullName));
            }
            else
            {
                JsonReaderHelper.SkipPropertyValue(ref reader, nameof(FullName));
            }
        }

        var result = FullName.Create(firstName, lastName, middleName);
        if (result.IsFailure)
        {
            throw new JsonException($"Failed to deserialize FullName: {result.Error.Description}");
        }

        return result.Value;
    }

    /// <summary>
    /// Writes a <see cref="FullName"/> instance as a JSON object, or writes a JSON null value when <paramref name="value"/> is <see langword="null"/>.
    /// </summary>
    /// <param name="writer">The JSON writer to write to.</param>
    /// <param name="value">The <see cref="FullName"/> instance to serialize.</param>
    /// <param name="options">The serializer options in use.</param>
    /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
    public override void Write(Utf8JsonWriter writer, FullName value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer, nameof(writer));
        if (value is null)
        {
            writer.WriteNullValue();
            return;
        }

        writer.WriteStartObject();
        writer.WriteString(JsonReaderHelper.ResolvePropertyName(options, nameof(FullName.FirstName), "firstName"), value.FirstName.Value);
        string middleProp = JsonReaderHelper.ResolvePropertyName(options, nameof(FullName.MiddleName), "middleName");
        if (value.MiddleName is not null)
        {
            writer.WriteString(middleProp, value.MiddleName.Value);
        }
        else
        {
            writer.WriteNull(middleProp);
        }

        writer.WriteString(JsonReaderHelper.ResolvePropertyName(options, nameof(FullName.LastName), "lastName"), value.LastName.Value);
        writer.WriteString(JsonReaderHelper.ResolvePropertyName(options, nameof(FullName.Value), "value"), value.Value);
        writer.WriteEndObject();
    }
}
