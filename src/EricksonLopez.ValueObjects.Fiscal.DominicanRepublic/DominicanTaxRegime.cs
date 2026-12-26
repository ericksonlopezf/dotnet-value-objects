// Copyright © Erickson Lopez. MIT License.
namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Specifies the Dominican Republic taxpayer regime for DGII statutory obligation resolution.
/// </summary>
public enum DominicanTaxRegime
{
    /// <summary>Ordinary taxpayer regime (Régimen Ordinario).</summary>
    Ordinary = 1,

    /// <summary>Simplified Taxation Regime (Régimen Simplificado de Tributación — Decreto 265-19).</summary>
    Rst = 2,

    /// <summary>Export Free Zone Regime (Zonas Francas de Exportación — Ley 8-90).</summary>
    FreeZone = 3
}
