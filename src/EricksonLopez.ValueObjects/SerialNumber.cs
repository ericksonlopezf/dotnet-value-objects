// Copyright © Erickson Lopez. MIT License.
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents a unique manufacturing or inventory item serial number, normalized to uppercase.
/// </summary>
/// <remarks>
/// Required, 1-80 characters, containing uppercase alphanumeric characters and standard separators (<c>. _ / -</c>).
/// </remarks>
public sealed record SerialNumber : StringValueObject<SerialNumber>
{
    private SerialNumber(string value) : base(value) { }

    /// <summary>
    /// Creates a new <see cref="SerialNumber"/> instance after validating and normalizing to uppercase.
    /// </summary>
    /// <param name="value">The raw serial number string.</param>
    /// <returns>A <see cref="Result{SerialNumber}"/> containing the created instance or a validation error.</returns>
    public static Result<SerialNumber> Create(string? value)
    {
        return StringPipeline.Required(value, nameof(SerialNumber), 1, 80,
            static n => new SerialNumber(n), StringPipeline.NormalizeCode,
            StringPipeline.CodePattern,
            "Serial number must contain uppercase alphanumeric characters and standard separators.");
    }
}


