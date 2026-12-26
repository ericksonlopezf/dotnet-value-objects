// Copyright © Erickson Lopez. MIT License.
namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Specifies a Dominican Republic DGII tax return or informational report type.
/// </summary>
public enum DominicanDeclarationType
{
    /// <summary>Format 606 — Purchases of Goods and Services.</summary>
    Format606 = 1,

    /// <summary>Format 607 — Sales of Goods and Services.</summary>
    Format607 = 2,

    /// <summary>Format 608 — Cancelled Fiscal Receipts.</summary>
    Format608 = 3,

    /// <summary>Format 609 — Foreign Payments.</summary>
    Format609 = 4,

    /// <summary>IT-1 — Monthly Value-Added Tax (ITBIS) Return.</summary>
    It1 = 5,

    /// <summary>IR-1 — Annual Individual Income Tax Return.</summary>
    Ir1 = 6,

    /// <summary>IR-2 — Annual Corporate Income Tax Return.</summary>
    Ir2 = 7,

    /// <summary>IR-3 — Monthly Payroll Withholding Return.</summary>
    Ir3 = 8,

    /// <summary>IR-17 — Monthly Other Withholdings and Fringe Benefits Return.</summary>
    Ir17 = 9,

    /// <summary>Annual Simplified Taxation Regime (RST) Return.</summary>
    RstAnnual = 10,

    /// <summary>Taxable Corporate Assets Declaration (Impuesto a los Activos).</summary>
    TaxableAssets = 11
}
