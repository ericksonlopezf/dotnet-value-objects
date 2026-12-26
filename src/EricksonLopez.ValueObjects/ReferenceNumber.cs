// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents an internal reference number used to correlate related documents
/// or operations within an organization, normalized to uppercase.
/// </summary>
/// <remarks>
/// <para>Unlike <see cref="DocumentNumber"/> which is a document's own identity, a <see cref="ReferenceNumber"/> points to another entity or process (while <see cref="ExternalReference"/> tracks third-party identifiers).</para>
/// <para>Rules: required, 1-80 characters, uppercase alphanumeric with <c>. _ / -</c> separators (for example, an invoice number being paid, a bank transfer reference like <c>REF-987654</c>, a check number like <c>CHK-001234</c>, or an ACH authorization code).</para>
/// </remarks>
public sealed record ReferenceNumber : StringValueObject<ReferenceNumber>
{
    private ReferenceNumber(string value) : base(value) { }

    /// <summary>
    /// Creates a new <see cref="ReferenceNumber"/> instance after validating and normalizing the reference number.
    /// </summary>
    /// <param name="value">The raw reference number string.</param>
    /// <returns>A <see cref="Result{ReferenceNumber}"/> containing the created instance or a validation error.</returns>
    public static Result<ReferenceNumber> Create(string? value)
    {
        return StringPipeline.Required(value, nameof(ReferenceNumber), 1, 80,
            static n => new ReferenceNumber(n),
            StringPipeline.NormalizeCode,
            StringPipeline.CodePattern,
            "Reference number must start with an alphanumeric character and contain only " +
            "letters, digits, periods, underscores, slashes, or hyphens.");
    }
}



