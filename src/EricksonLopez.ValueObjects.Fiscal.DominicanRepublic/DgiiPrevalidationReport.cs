// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Represents the statutory Dominican Republic DGII validation result produced by <see cref="DgiiPrevalidador"/>.
/// </summary>
public sealed record DgiiPrevalidationReport : IValueObject<DgiiPrevalidationReport>
{
    /// <summary>
    /// Gets the DGII format identifier (e.g., <c>606</c>, <c>607</c>, <c>608</c>, <c>609</c>, <c>623</c>).
    /// </summary>
    public string FormatCode { get; }

    /// <summary>
    /// Gets the validated issuer RNC or Cédula from the header.
    /// </summary>
    public string IssuerTaxId { get; }

    /// <summary>
    /// Gets the validated fiscal period (<c>YYYYMM</c> or <c>YYYY</c>).
    /// </summary>
    public string Period { get; }

    /// <summary>
    /// Gets the number of detail rows validated.
    /// </summary>
    public int ValidatedRowCount { get; }

    /// <summary>
    /// Gets a value indicating whether all header and row invariants passed without errors.
    /// </summary>
    public bool IsValid => Errors.Count == 0;

    /// <summary>
    /// Gets the immutable list of deterministic validation error messages.
    /// </summary>
    public IReadOnlyList<string> Errors { get; }

    internal DgiiPrevalidationReport(
        string formatCode,
        string issuerTaxId,
        string period,
        int validatedRowCount,
        IReadOnlyList<string> errors)
    {
        FormatCode = formatCode ?? string.Empty;
        IssuerTaxId = issuerTaxId ?? string.Empty;
        Period = period ?? string.Empty;
        ValidatedRowCount = validatedRowCount;
        Errors = errors is null || errors.Count == 0
            ? Array.AsReadOnly(Array.Empty<string>())
            : Array.AsReadOnly(errors.ToArray());
    }

    /// <summary>
    /// Determines structural value equality including sequence-equal <see cref="Errors"/>.
    /// </summary>
    /// <param name="other">The other report instance to compare against.</param>
    /// <returns><see langword="true"/> when all fields and error sequences match; otherwise <see langword="false"/>.</returns>
    public bool Equals(DgiiPrevalidationReport? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(FormatCode, other.FormatCode, StringComparison.Ordinal)
            && string.Equals(IssuerTaxId, other.IssuerTaxId, StringComparison.Ordinal)
            && string.Equals(Period, other.Period, StringComparison.Ordinal)
            && ValidatedRowCount == other.ValidatedRowCount
            && Errors.SequenceEqual(other.Errors, StringComparer.Ordinal);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        var hc = new HashCode();
        hc.Add(FormatCode, StringComparer.Ordinal);
        hc.Add(IssuerTaxId, StringComparer.Ordinal);
        hc.Add(Period, StringComparer.Ordinal);
        hc.Add(ValidatedRowCount);
        foreach (string err in Errors)
        {
            hc.Add(err, StringComparer.Ordinal);
        }

        return hc.ToHashCode();
    }
}
