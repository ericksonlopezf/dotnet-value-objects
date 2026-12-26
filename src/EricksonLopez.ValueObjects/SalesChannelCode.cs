// Copyright © Erickson Lopez. MIT License.
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents a commercial sales channel identifier (e.g., <c>WEB</c>, <c>POS_STORE_01</c>, <c>MOBILE_APP</c>, <c>B2B_PORTAL</c>), normalized to uppercase.
/// </summary>
/// <remarks>
/// Required, 1-40 characters, containing uppercase alphanumeric characters and standard separators (<c>. _ / -</c>).
/// </remarks>
public sealed record SalesChannelCode : StringValueObject<SalesChannelCode>
{
    private SalesChannelCode(string value) : base(value) { }

    /// <summary>
    /// Creates a new <see cref="SalesChannelCode"/> instance after validating and normalizing to uppercase.
    /// </summary>
    /// <param name="value">The raw sales channel code string.</param>
    /// <returns>A <see cref="Result{SalesChannelCode}"/> containing the created instance or a validation error.</returns>
    public static Result<SalesChannelCode> Create(string? value)
    {
        return StringPipeline.Required(value, nameof(SalesChannelCode), 1, 40,
            static n => new SalesChannelCode(n), StringPipeline.NormalizeCode,
            StringPipeline.CodePattern,
            "Sales channel code must contain uppercase alphanumeric characters and standard separators.");
    }
}


