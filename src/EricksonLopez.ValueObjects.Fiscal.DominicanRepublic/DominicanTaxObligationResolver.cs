// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Resolves DGII filing obligations and exemptions across Ordinary, RST (Decree 265-19),
/// and Export Free Zone (Law 8-90) regimes.
/// </summary>
public static class DominicanTaxObligationResolver
{
    /// <summary>
    /// Resolves the statutory filing status for a <paramref name="declarationType"/> under <paramref name="regime"/> in <paramref name="period"/>.
    /// </summary>
    /// <param name="regime">The taxpayer's active tax regime.</param>
    /// <param name="declarationType">The target DGII declaration or informational report.</param>
    /// <param name="period">The validated fiscal period.</param>
    /// <returns>A <see cref="Result{TaxObligationResolution}"/> detailing whether the filing is mandatory, conditional, or exempt.</returns>
    public static Result<TaxObligationResolution> Resolve(
        DominicanTaxRegime regime,
        DominicanDeclarationType declarationType,
        FiscalPeriod? period)
    {
        if (period is null)
        {
            return Result<TaxObligationResolution>.Failure(Error.Validation(
                "TaxObligation.PeriodRequired", "Fiscal period is required."));
        }

        if (!Enum.IsDefined(regime))
        {
            return Result<TaxObligationResolution>.Failure(Error.Validation(
                "TaxObligation.InvalidRegime", "Dominican tax regime is not defined."));
        }

        if (!Enum.IsDefined(declarationType))
        {
            return Result<TaxObligationResolution>.Failure(Error.Validation(
                "TaxObligation.InvalidDeclarationType", "Dominican declaration type is not defined."));
        }

        return regime switch
        {
            DominicanTaxRegime.Rst => Result<TaxObligationResolution>.Success(ResolveRst(declarationType)),
            DominicanTaxRegime.FreeZone => Result<TaxObligationResolution>.Success(ResolveFreeZone(declarationType)),
            _ => Result<TaxObligationResolution>.Success(ResolveOrdinary(declarationType))
        };
    }

    private static TaxObligationResolution ResolveRst(DominicanDeclarationType type) => type switch
    {
        DominicanDeclarationType.Format608 => new TaxObligationResolution(
            TaxObligationStatus.Conditional,
            "Decree 265-19: RST taxpayers remit Format 608 when fiscal receipts are cancelled."),
        DominicanDeclarationType.RstAnnual => new TaxObligationResolution(
            TaxObligationStatus.Mandatory,
            "Decree 265-19: Annual RST declaration is mandatory."),
        DominicanDeclarationType.Ir3 or DominicanDeclarationType.Ir17 => new TaxObligationResolution(
            TaxObligationStatus.Conditional,
            "Tax Code Art. 307/309: Payroll and third-party withholdings apply when acting as withholding agent."),
        _ => new TaxObligationResolution(
            TaxObligationStatus.Exempt,
            "Decree 265-19 Art. 9: RST taxpayers are exempt from monthly 606/607/609, IT-1, IR-1/IR-2, and Asset Tax.")
    };

    private static TaxObligationResolution ResolveFreeZone(DominicanDeclarationType type) => type switch
    {
        DominicanDeclarationType.TaxableAssets => new TaxObligationResolution(
            TaxObligationStatus.Exempt,
            "Law 8-90 Art. 24: Export Free Zone enterprises are exempt from Taxable Assets tax."),
        DominicanDeclarationType.RstAnnual => new TaxObligationResolution(
            TaxObligationStatus.Exempt,
            "Decree 265-19: Export Free Zone enterprises do not file under RST."),
        DominicanDeclarationType.Format608 or DominicanDeclarationType.Format609 => new TaxObligationResolution(
            TaxObligationStatus.Conditional,
            "General Norm 07-2018: Format 608/609 required when cancellations or foreign payments occur."),
        _ => new TaxObligationResolution(
            TaxObligationStatus.Mandatory,
            "Law 8-90 & General Norm 05-2019: Informational reports 606/607, IT-1, IR-2 (informational/local sales), IR-3, and IR-17 remain required.")
    };

    private static TaxObligationResolution ResolveOrdinary(DominicanDeclarationType type) => type switch
    {
        DominicanDeclarationType.RstAnnual => new TaxObligationResolution(
            TaxObligationStatus.Exempt,
            "Ordinary regime taxpayers file IR-1/IR-2 instead of RST."),
        DominicanDeclarationType.Format608 or DominicanDeclarationType.Format609 or DominicanDeclarationType.Ir17 => new TaxObligationResolution(
            TaxObligationStatus.Conditional,
            "General Norm 07-2018 / Tax Code Art. 309: Required in periods with reportable operations."),
        _ => new TaxObligationResolution(
            TaxObligationStatus.Mandatory,
            "Dominican Tax Code (Law 11-92) & General Norm 07-2018: Mandatory periodic filing under Ordinary Regime.")
    };
}
