// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents a structured document number serving as the primary identity of a business document
/// (for example, an invoice number or purchase order number), normalized to uppercase.
/// </summary>
/// <remarks>
/// <para>Validation rules: required, 1–60 characters, uppercase alphanumeric with <c>. _ / -</c> separators.</para>
/// <para>Selection guidance across identifier types:
/// <list type="bullet">
///   <item><c>DocumentNumber</c>: the document's own identifier (such as invoice <c>FAC-2026-0001</c>, purchase order <c>OC-2026-0042</c>, or NCF sequence <c>B0100000001</c>).</item>
///   <item><c>ReferenceNumber</c>: an internal pointer to another document or operation (such as a payment reference <c>REF-987654</c> or check number <c>CHK-001234</c>).</item>
///   <item><c>ExternalReference</c>: an external third-party identifier not controlled by the organization (such as a supplier invoice number or bank transaction ID).</item>
/// </list>
/// </para>
/// </remarks>
public sealed record DocumentNumber : StringValueObject<DocumentNumber>
{
    private DocumentNumber(string value) : base(value) { }

    /// <summary>
    /// Creates a new <see cref="DocumentNumber"/> instance after validating and normalizing the document number.
    /// </summary>
    /// <param name="value">The raw document number string.</param>
    /// <returns>A <see cref="Result{DocumentNumber}"/> containing the created instance or a validation error.</returns>
    public static Result<DocumentNumber> Create(string? value)
    {
        return StringPipeline.Required(value, nameof(DocumentNumber), 1, 60,
            static n => new DocumentNumber(n),
            StringPipeline.NormalizeCode,
            StringPipeline.CodePattern,
            "Document number must start with an alphanumeric character and contain only " +
            "letters, digits, periods, underscores, slashes, or hyphens.");
    }
}



