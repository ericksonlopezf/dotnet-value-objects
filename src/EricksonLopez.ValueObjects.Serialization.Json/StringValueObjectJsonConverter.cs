// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Serialization.Json;

/// <summary>
/// Provides a specialized <see cref="JsonConverter{T}"/> for string-backed Value Objects.
/// </summary>
/// <typeparam name="TSelf">The concrete string Value Object type.</typeparam>
public abstract class StringValueObjectJsonConverter<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TSelf> : JsonConverter<TSelf>
    where TSelf : SingleValueObject<TSelf, string>
{
    /// <summary>
    /// Reads and validates a <typeparamref name="TSelf"/> instance from a JSON string token, or returns <see langword="null"/> for a JSON null token.
    /// </summary>
    /// <param name="reader">The JSON reader positioned at the token to read.</param>
    /// <param name="typeToConvert">The type to convert.</param>
    /// <param name="options">The serializer options in use.</param>
    /// <returns>A validated <typeparamref name="TSelf"/> instance, or <see langword="null"/> if the token is <see cref="JsonTokenType.Null"/>.</returns>
    /// <exception cref="JsonException">The JSON token is not a string or domain validation fails.</exception>
    public override TSelf? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return null;
        }

        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException($"Expected String token when deserializing '{typeof(TSelf).Name}', got '{reader.TokenType}'.");
        }

        string? str = reader.GetString();
        if (str is null)
        {
            return null;
        }

        Result<TSelf> result = CreateInstance(str);
        if (result.IsFailure)
        {
            throw new JsonException($"Failed to deserialize '{typeof(TSelf).Name}': {result.Error.Description}");
        }

        return result.Value;
    }

    /// <summary>
    /// Writes a <typeparamref name="TSelf"/> instance as a JSON string value, or writes a JSON null value when <paramref name="value"/> is <see langword="null"/>.
    /// </summary>
    /// <param name="writer">The JSON writer to write to.</param>
    /// <param name="value">The <typeparamref name="TSelf"/> instance to serialize.</param>
    /// <param name="options">The serializer options in use.</param>
    /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
    public override void Write(Utf8JsonWriter writer, TSelf value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer, nameof(writer));
        if (value is null)
        {
            writer.WriteNullValue();
            return;
        }

        writer.WriteStringValue(value.Value);
    }

    /// <summary>
    /// Creates a new instance of the string Value Object from its string representation.
    /// </summary>
    /// <param name="value">The underlying string value to wrap.</param>
    /// <returns>A <see cref="Result{TSelf}"/> containing the created Value Object or a validation error.</returns>
    protected abstract Result<TSelf> CreateInstance(string value);
}
