// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.Chile;

/// <summary>
/// Represents a formal Chilean DTE Document Reference (Referencia DTE, Ley 19.983 / SII)
/// used in Credit/Debit Notes to reference the original document.
/// </summary>
/// <remarks>
/// <para>Reference codes (<see cref="ReferenceCode"/>):
/// <list type="bullet">
///   <item><term>1</term><description>Cancels Reference Document (Anula Documento de Referencia)</description></item>
///   <item><term>2</term><description>Corrects Reference Document Text (Corrige Texto Documento de Referencia)</description></item>
///   <item><term>3</term><description>Corrects Amounts (Corrige Montos)</description></item>
/// </list>
/// </para>
/// </remarks>
[ValueObject]
public readonly record struct DocumentReference : IValueObject<DocumentReference>
{
    private const int MaxReasonLength = 512;

    /// <summary>Gets the target DTE document type code.</summary>
    public DteTypeCode TargetType { get; }

    /// <summary>Gets the fiscal folio number of the referenced document.</summary>
    public FiscalFolio Folio { get; }

    /// <summary>Gets the issue date of the referenced document.</summary>
    public DateOnly Date { get; }

    /// <summary>Gets the reference reason code (1 = Cancel, 2 = Correct text, 3 = Correct amounts).</summary>
    public byte ReferenceCode { get; }

    /// <summary>Gets the optional descriptive reason for the reference.</summary>
    public string? Reason { get; }

    /// <summary>
    /// Gets a value indicating whether this <see cref="DocumentReference"/> instance was initialized through a factory rather than <c>default(DocumentReference)</c>.
    /// </summary>
    public bool IsInitialized => TargetType.IsInitialized && Folio.IsInitialized && ReferenceCode is 1 or 2 or 3;

    private DocumentReference(DteTypeCode targetType, FiscalFolio folio, DateOnly date, byte referenceCode, string? reason)
    {
        TargetType = targetType;
        Folio = folio;
        Date = date;
        ReferenceCode = referenceCode;
        Reason = reason;
    }

    /// <summary>
    /// Creates a validated <see cref="DocumentReference"/> instance.
    /// </summary>
    /// <param name="targetType">The DTE document type being referenced.</param>
    /// <param name="folio">The fiscal folio number of the referenced document.</param>
    /// <param name="date">The emission date of the referenced document.</param>
    /// <param name="referenceCode">The reason code: 1 (Anula), 2 (Corrige Texto), or 3 (Corrige Montos).</param>
    /// <param name="reason">An optional non-whitespace free-text reason for the reference.</param>
    /// <returns>A <see cref="Result{DocumentReference}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<DocumentReference> Create(DteTypeCode targetType, FiscalFolio folio, DateOnly date, byte referenceCode, string? reason = null)
    {
        if (!targetType.IsInitialized)
        {
            return Result<DocumentReference>.Failure(Error.Validation(
                "DocumentReference.InvalidTargetType", "The referenced DTE document type must be initialized."));
        }

        if (!folio.IsInitialized)
        {
            return Result<DocumentReference>.Failure(Error.Validation(
                "DocumentReference.InvalidFolio", "The referenced fiscal folio must be initialized."));
        }

        if (date == default)
        {
            return Result<DocumentReference>.Failure(Error.Validation(
                "DocumentReference.InvalidDate", "The referenced document emission date is required."));
        }

        if (referenceCode is not (1 or 2 or 3))
        {
            return Result<DocumentReference>.Failure(Error.Validation(
                "DocumentReference.InvalidReferenceCode", "The reference code must be 1 (Cancel), 2 (Correct Text), or 3 (Correct Amounts)."));
        }

        string? normalizedReason = null;
        if (reason is not null)
        {
            if (reason.Length > MaxReasonLength)
            {
                return Result<DocumentReference>.Failure(Error.Validation(
                    "DocumentReference.InvalidReason", "The reference reason exceeds the maximum allowed length."));
            }

            if (string.IsNullOrWhiteSpace(reason))
            {
                return Result<DocumentReference>.Failure(Error.Validation(
                    "DocumentReference.InvalidReason", "The reference reason cannot be empty or whitespace when provided."));
            }

            for (int i = 0; i < reason.Length; i++)
            {
                char c = reason[i];
                if (char.IsHighSurrogate(c))
                {
                    if (i + 1 >= reason.Length || !char.IsLowSurrogate(reason[i + 1]))
                    {
                        return Result<DocumentReference>.Failure(Error.Validation(
                            "DocumentReference.InvalidReason", "The reference reason must not contain unpaired UTF-16 surrogates."));
                    }

                    i++;
                    continue;
                }

                if (char.IsLowSurrogate(c) || char.IsControl(c) || char.GetUnicodeCategory(c) is UnicodeCategory.Format or UnicodeCategory.OtherNotAssigned)
                {
                    return Result<DocumentReference>.Failure(Error.Validation(
                        "DocumentReference.InvalidReason", "The reference reason must not contain control, format, or unpaired surrogate characters."));
                }
            }

            normalizedReason = reason.Trim();
        }

        return Result<DocumentReference>.Success(new DocumentReference(targetType, folio, date, referenceCode, normalizedReason));
    }

    /// <inheritdoc/>
    public override string ToString() => IsInitialized
        ? $"DTE {TargetType.Code.ToString(CultureInfo.InvariantCulture)} Folio {Folio.Value.ToString(CultureInfo.InvariantCulture)} ({Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}) CodRef: {ReferenceCode.ToString(CultureInfo.InvariantCulture)}"
        : string.Empty;
}
