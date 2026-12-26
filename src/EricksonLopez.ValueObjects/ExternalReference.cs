// Copyright © Erickson Lopez. MIT License.
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents a reference code assigned by an external system (e.g., third-party API ID,
/// payment gateway reference, bank transaction ID, integration correlation key).
/// </summary>
/// <remarks>
/// <para>Case is preserved as-is because external systems may be case-sensitive and uppercasing would destroy reconciliation data.</para>
/// <para>Rules: required, 1-200 characters after trimming leading and trailing whitespace, no control characters, and no format restriction.</para>
/// </remarks>
public sealed record ExternalReference : StringValueObject<ExternalReference>
{
    private ExternalReference(string value) : base(value) { }

    /// <summary>
    /// Creates a new <see cref="ExternalReference"/> instance after trimming leading and trailing whitespace.
    /// </summary>
    /// <param name="value">The raw external reference string.</param>
    /// <returns>A <see cref="Result{ExternalReference}"/> containing the created instance or a validation error.</returns>
    public static Result<ExternalReference> Create(string? value)
    {
        return StringPipeline.Required(value, nameof(ExternalReference), 1, 200,
            static n => new ExternalReference(n),
            static raw => raw.Trim());
    }
}


