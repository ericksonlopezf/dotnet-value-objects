// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EricksonLopez.ValueObjects.Serialization.Json;

/// <summary>
/// Provides a <see cref="JsonConverter{T}"/> for serializing and deserializing <see cref="Range{T}"/> instances.
/// </summary>
/// <typeparam name="T">The underlying value type contained in the range.</typeparam>
public sealed class RangeJsonConverter<T> : JsonConverter<Range<T>>
    where T : struct, IComparable<T>, IEquatable<T>
{
    /// <summary>
    /// Reads and validates a <see cref="Range{T}"/> instance from a JSON object.
    /// </summary>
    /// <param name="reader">The JSON reader positioned at the token to read.</param>
    /// <param name="typeToConvert">The type to convert.</param>
    /// <param name="options">The serializer options in use.</param>
    /// <returns>A validated <see cref="Range{T}"/> instance.</returns>
    /// <exception cref="JsonException">The JSON token is not an object, required bounds are missing, or range invariants are violated.</exception>
    [UnconditionalSuppressMessage("AOT", "IL2026:RequiresUnreferencedCode", Justification = "Converter lookup is resolved for known primitives or registered JsonSerializerContexts.")]
    [UnconditionalSuppressMessage("AOT", "IL3050:RequiresDynamicCode", Justification = "AOT compilation preserves types referenced in JsonTypeInfo.")]
    public override Range<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException("Expected StartObject token when deserializing Range.");
        }

        var converter = (JsonConverter<T>)options.GetConverter(typeof(T));
        T? start = null;
        T? end = null;

        while (JsonReaderHelper.ReadSkippingComments(ref reader))
        {
            if (reader.TokenType == JsonTokenType.EndObject)
            {
                break;
            }

            string? propertyName = reader.GetString();
            if (JsonReaderHelper.MatchesProperty(propertyName, "start", options, nameof(Range<T>.Start)))
            {
                JsonReaderHelper.AdvanceToPropertyValue(ref reader, nameof(Range<T>.Start), "Range");
                start = converter.Read(ref reader, typeof(T), options);
            }
            else if (JsonReaderHelper.MatchesProperty(propertyName, "end", options, nameof(Range<T>.End)))
            {
                JsonReaderHelper.AdvanceToPropertyValue(ref reader, nameof(Range<T>.End), "Range");
                end = converter.Read(ref reader, typeof(T), options);
            }
            else
            {
                JsonReaderHelper.SkipPropertyValue(ref reader, "Range");
            }
        }

        if (start is null || end is null)
        {
            throw new JsonException("Range requires both 'Start' and 'End' properties.");
        }

        var result = Range<T>.Create(start.Value, end.Value);
        if (result.IsFailure)
        {
            throw new JsonException($"Invalid Range deserialization: {result.Error.Description}");
        }

        return result.Value;
    }

    /// <summary>
    /// Writes an initialized <see cref="Range{T}"/> instance as a JSON object.
    /// </summary>
    /// <param name="writer">The JSON writer to write to.</param>
    /// <param name="value">The <see cref="Range{T}"/> instance to serialize.</param>
    /// <param name="options">The serializer options in use.</param>
    /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
    /// <exception cref="JsonException"><paramref name="value"/> is an uninitialized <c>default</c> instance.</exception>
    [UnconditionalSuppressMessage("AOT", "IL2026:RequiresUnreferencedCode", Justification = "Converter lookup is resolved for known primitives or registered JsonSerializerContexts.")]
    [UnconditionalSuppressMessage("AOT", "IL3050:RequiresDynamicCode", Justification = "AOT compilation preserves types referenced in JsonTypeInfo.")]
    public override void Write(Utf8JsonWriter writer, Range<T> value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer, nameof(writer));
        if (!value.IsInitialized)
        {
            throw new JsonException(JsonReaderHelper.UninitializedStructMessage);
        }

        var converter = (JsonConverter<T>)options.GetConverter(typeof(T));

        writer.WriteStartObject();
        writer.WritePropertyName(JsonReaderHelper.ResolvePropertyName(options, nameof(Range<T>.Start), nameof(Range<T>.Start)));
        converter.Write(writer, value.Start, options);
        writer.WritePropertyName(JsonReaderHelper.ResolvePropertyName(options, nameof(Range<T>.End), nameof(Range<T>.End)));
        converter.Write(writer, value.End, options);
        writer.WriteEndObject();
    }
}
