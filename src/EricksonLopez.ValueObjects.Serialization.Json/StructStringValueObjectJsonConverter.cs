// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Serialization.Json;

/// <summary>
/// Provides an AOT-compatible <see cref="JsonConverter{T}"/> base class for stack-allocated struct Value Objects backed by a string representation.
/// </summary>
/// <typeparam name="TSelf">The concrete struct Value Object type.</typeparam>
public abstract class StructStringValueObjectJsonConverter<TSelf> : JsonConverter<TSelf>
    where TSelf : struct
{
    /// <summary>
    /// Reads and validates a <typeparamref name="TSelf"/> struct instance from a JSON string token.
    /// </summary>
    /// <param name="reader">The JSON reader positioned at the token to read.</param>
    /// <param name="typeToConvert">The type to convert.</param>
    /// <param name="options">The serializer options in use.</param>
    /// <returns>A validated <typeparamref name="TSelf"/> instance.</returns>
    /// <exception cref="JsonException">The JSON token is null, is not a string, or violates domain invariants.</exception>
    public override TSelf Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            throw new JsonException($"Cannot deserialize null into non-nullable struct '{typeof(TSelf).Name}'.");
        }

        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException($"Expected string token for {typeof(TSelf).Name}, got {reader.TokenType}.");
        }

        string raw = reader.GetString() ?? string.Empty;
        Result<TSelf> result = CreateInstance(raw);
        if (result.IsFailure)
        {
            throw new JsonException(result.Error.Description);
        }

        return result.Value;
    }

    /// <summary>
    /// Writes an initialized <typeparamref name="TSelf"/> struct instance as a JSON string value.
    /// </summary>
    /// <param name="writer">The JSON writer to write to.</param>
    /// <param name="value">The <typeparamref name="TSelf"/> instance to serialize.</param>
    /// <param name="options">The serializer options in use.</param>
    /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
    /// <exception cref="JsonException"><paramref name="value"/> is an uninitialized <c>default</c> instance.</exception>
    public override void Write(Utf8JsonWriter writer, TSelf value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer, nameof(writer));
        if (!IsInitialized(value))
        {
            throw new JsonException(JsonReaderHelper.UninitializedStructMessage);
        }

        writer.WriteStringValue(FormatValue(value));
    }

    /// <summary>
    /// Determines whether the specified struct Value Object instance is initialized rather than <c>default</c>.
    /// </summary>
    /// <param name="value">The struct instance to evaluate.</param>
    /// <returns><see langword="true"/> if initialized; otherwise, <see langword="false"/>.</returns>
    protected virtual bool IsInitialized(TSelf value) =>
        !EqualityComparer<TSelf>.Default.Equals(value, default);

    /// <summary>
    /// Creates and validates an instance of <typeparamref name="TSelf"/> from its raw string representation.
    /// </summary>
    /// <param name="value">The string read from JSON.</param>
    /// <returns>A <see cref="Result{TSelf}"/> containing the validated struct or a validation error.</returns>
    protected abstract Result<TSelf> CreateInstance(string value);

    /// <summary>
    /// Extracts the raw unmasked string representation from <typeparamref name="TSelf"/> for JSON serialization.
    /// Subclasses wrapping <see cref="SensitiveDataAttribute"/> types must override this method to return the raw value property rather than a masked <c>ToString()</c>.
    /// </summary>
    /// <param name="value">The struct instance to format.</param>
    /// <returns>The string representation to write to JSON.</returns>
    protected virtual string FormatValue(TSelf value) => value.ToString() ?? string.Empty;
}
