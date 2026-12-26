// Copyright © Erickson Lopez. MIT License.
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents a payment or POS transaction receipt identifier, normalized to uppercase.
/// </summary>
/// <remarks>
/// Required, 1-60 characters, containing uppercase alphanumeric characters and standard separators (<c>. _ / -</c>).
/// </remarks>
public sealed record ReceiptNumber : StringValueObject<ReceiptNumber>
{
    private ReceiptNumber(string value) : base(value) { }

    /// <summary>
    /// Creates a new <see cref="ReceiptNumber"/> instance after validating and normalizing to uppercase.
    /// </summary>
    /// <param name="value">The raw receipt identifier string.</param>
    /// <returns>A <see cref="Result{ReceiptNumber}"/> containing the created instance or a validation error.</returns>
    public static Result<ReceiptNumber> Create(string? value)
    {
        return StringPipeline.Required(value, nameof(ReceiptNumber), 1, 60,
            static n => new ReceiptNumber(n), StringPipeline.NormalizeCode,
            StringPipeline.CodePattern,
            "Receipt number must contain uppercase alphanumeric characters and standard separators.");
    }
}


