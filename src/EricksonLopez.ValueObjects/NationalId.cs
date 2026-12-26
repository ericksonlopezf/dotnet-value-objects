// Copyright © Erickson Lopez. MIT License.
using System.Diagnostics;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents a generic national identity document number for any country, normalized to uppercase.
/// </summary>
/// <remarks>
/// <para>For country-specific tax or civil IDs with checksum validation, use the dedicated fiscal satellites.</para>
/// <para>Rules: required, 4-40 characters, uppercase alphanumeric characters, spaces, periods, underscores, slashes, or hyphens.</para>
/// <para><c>ToString()</c> returns the mask configured in <see cref="SensitiveDataAttribute"/> to prevent PII leakage in logs and traces; access the raw value explicitly via <see cref="SingleValueObject{TSelf, TValue}.Value"/>.</para>
/// </remarks>
[SensitiveData(mask: "***")]
[DebuggerDisplay("{ToString(),nq}")]
public sealed record NationalId : StringValueObject<NationalId>
{
    /// <inheritdoc/>
    protected override bool IsSensitive => true;

    private NationalId(string value) : base(value) { }

    /// <summary>
    /// Creates a new <see cref="NationalId"/> instance after validating and normalizing to uppercase.
    /// </summary>
    /// <param name="value">The raw national identity document number.</param>
    /// <returns>A <see cref="Result{NationalId}"/> containing the created instance or a validation error.</returns>
    public static Result<NationalId> Create(string? value)
    {
        return StringPipeline.Required(value, nameof(NationalId), 4, 40,
            static n => new NationalId(n),
            StringPipeline.NormalizeTrimUpper,
            StringPipeline.LooseIdentifierPattern,
            "National ID must contain alphanumeric characters, spaces, periods, underscores, slashes, or hyphens.");
    }
}


