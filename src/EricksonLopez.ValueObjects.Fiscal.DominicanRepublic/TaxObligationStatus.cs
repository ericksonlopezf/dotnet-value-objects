// Copyright © Erickson Lopez. MIT License.
namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Represents the statutory filing status of a DGII tax declaration under a taxpayer's regime.
/// </summary>
public enum TaxObligationStatus
{
    /// <summary>Filing is mandatory in every applicable period.</summary>
    Mandatory = 1,

    /// <summary>Filing is mandatory only when reportable transactions occur in the period.</summary>
    Conditional = 2,

    /// <summary>Taxpayer is statutorily exempt from filing under the active regime.</summary>
    Exempt = 3
}
