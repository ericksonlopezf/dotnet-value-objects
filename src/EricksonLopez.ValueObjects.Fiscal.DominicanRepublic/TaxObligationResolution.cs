// Copyright © Erickson Lopez. MIT License.
namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Represents the evaluated statutory filing status and normative citation for a Dominican tax obligation.
/// </summary>
public readonly record struct TaxObligationResolution : IValueObject<TaxObligationResolution>
{
    private readonly string? _legalBasis;

    /// <summary>Gets the evaluated filing requirement status.</summary>
    public TaxObligationStatus Status { get; }

    /// <summary>Gets the Dominican statutory citation explaining the resolution.</summary>
    public string LegalBasis => _legalBasis ?? string.Empty;

    /// <summary>Gets a value indicating whether this resolution was initialized by <see cref="DominicanTaxObligationResolver"/>.</summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_legalBasis);

    internal TaxObligationResolution(TaxObligationStatus status, string legalBasis)
    {
        Status = status;
        _legalBasis = legalBasis;
    }

    /// <summary>
    /// Returns a human-readable summary of the tax obligation resolution, or <see cref="string.Empty"/> when uninitialized.
    /// </summary>
    /// <returns>The formatted resolution string when initialized; otherwise <see cref="string.Empty"/>.</returns>
    public override string ToString() =>
        !IsInitialized ? string.Empty : $"{Status}: {LegalBasis}";
}
