// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Represents DGII-required informational subtotals and balance invariants for electronic invoice (e-CF) documents
/// according to Norma General 05-2019 and Law 32-23.
/// </summary>
[RegulatoryRule("DO.ECF.TOT.001")]
public sealed record EcfInformationalSubtotal : ValueObject
{
    /// <summary>Represents the maximum allowed rounding tolerance in DGII tax calculations (RD$ 0.50).</summary>
    public static readonly decimal DgiiTolerance = 0.50m;

    /// <summary>Gets the sum of items taxed at the standard 18% ITBIS rate.</summary>
    public Money TaxedAmountTotal { get; }

    /// <summary>Gets the sum of items taxed at the reduced 16% ITBIS rate (tourism or food service).</summary>
    public Money TaxedAmountReduced { get; }

    /// <summary>Gets the sum of exempt items (Monto Exento).</summary>
    public Money ExemptAmount { get; }

    /// <summary>Gets the total ITBIS on 18% items.</summary>
    public Money TotalItbis { get; }

    /// <summary>Gets the total ITBIS on 16% items.</summary>
    public Money TotalItbisReduced { get; }

    /// <summary>Gets the non-billable amount (tips, deposits, or statutory informational withholdings).</summary>
    public Money NonBillableAmount { get; }

    /// <summary>Gets the grand total of the document (Monto Total).</summary>
    public Money TotalAmount { get; }

    /// <summary>Gets the non-taxable amount (Monto No Gravado).</summary>
    public Money NonTaxableAmount { get; }

    /// <summary>Gets the Impuesto Selectivo al Consumo (ISC - excise tax) amount.</summary>
    public Money IscAmount { get; }

    /// <summary>Gets the sum of other taxes not classified in standard buckets (Otros Impuestos / Tasas).</summary>
    public Money OtherTaxesAmount { get; }

    private EcfInformationalSubtotal(
        Money taxedAmountTotal,
        Money taxedAmountReduced,
        Money exemptAmount,
        Money totalItbis,
        Money totalItbisReduced,
        Money nonBillableAmount,
        Money totalAmount,
        Money nonTaxableAmount,
        Money iscAmount,
        Money otherTaxesAmount)
    {
        TaxedAmountTotal = taxedAmountTotal;
        TaxedAmountReduced = taxedAmountReduced;
        ExemptAmount = exemptAmount;
        TotalItbis = totalItbis;
        TotalItbisReduced = totalItbisReduced;
        NonBillableAmount = nonBillableAmount;
        TotalAmount = totalAmount;
        NonTaxableAmount = nonTaxableAmount;
        IscAmount = iscAmount;
        OtherTaxesAmount = otherTaxesAmount;
    }

    /// <summary>
    /// Creates a validated <see cref="EcfInformationalSubtotal"/> instance enforcing DGII balance invariants.
    /// </summary>
    /// <param name="taxedAmountTotal">Sum of items taxed at standard 18% ITBIS rate.</param>
    /// <param name="taxedAmountReduced">Sum of items taxed at reduced 16% ITBIS rate.</param>
    /// <param name="exemptAmount">Sum of exempt items (Monto Exento).</param>
    /// <param name="totalItbis">Total ITBIS on 18% items.</param>
    /// <param name="totalItbisReduced">Total ITBIS on 16% items.</param>
    /// <param name="nonBillableAmount">Non-billable amount (Monto No Facturable).</param>
    /// <param name="totalAmount">Grand total of the document (Monto Total).</param>
    /// <param name="nonTaxableAmount">Non-taxable amount (Monto No Gravado).</param>
    /// <param name="iscAmount">Impuesto Selectivo al Consumo (ISC).</param>
    /// <param name="otherTaxesAmount">Other taxes and fees (Otros Impuestos).</param>
    /// <returns>A <see cref="Result{EcfInformationalSubtotal}"/> containing the validated subtotals or a domain validation error.</returns>
    public static Result<EcfInformationalSubtotal> Create(
        Money taxedAmountTotal,
        Money taxedAmountReduced,
        Money exemptAmount,
        Money totalItbis,
        Money totalItbisReduced,
        Money nonBillableAmount,
        Money totalAmount,
        Money nonTaxableAmount,
        Money iscAmount,
        Money otherTaxesAmount)
    {
        if (!totalAmount.IsInitialized ||
            !taxedAmountTotal.IsInitialized ||
            !taxedAmountReduced.IsInitialized ||
            !exemptAmount.IsInitialized ||
            !totalItbis.IsInitialized ||
            !totalItbisReduced.IsInitialized ||
            !nonBillableAmount.IsInitialized ||
            !nonTaxableAmount.IsInitialized ||
            !iscAmount.IsInitialized ||
            !otherTaxesAmount.IsInitialized)
        {
            return Result<EcfInformationalSubtotal>.Failure(Error.Validation(
                "EcfInformationalSubtotal.UninitializedMoney",
                "All subtotal monetary fields must be initialized Money instances."));
        }

        CurrencyCode currency = totalAmount.Currency;

        if (taxedAmountTotal.Currency != currency ||
            taxedAmountReduced.Currency != currency ||
            exemptAmount.Currency != currency ||
            totalItbis.Currency != currency ||
            totalItbisReduced.Currency != currency ||
            nonBillableAmount.Currency != currency ||
            nonTaxableAmount.Currency != currency ||
            iscAmount.Currency != currency ||
            otherTaxesAmount.Currency != currency)
        {
            return Result<EcfInformationalSubtotal>.Failure(Error.Validation(
                "EcfInformationalSubtotal.CurrencyMismatch", "All subtotal fields must share the exact same currency code."));
        }

        if (taxedAmountTotal.Amount < 0m ||
            taxedAmountReduced.Amount < 0m ||
            exemptAmount.Amount < 0m ||
            totalItbis.Amount < 0m ||
            totalItbisReduced.Amount < 0m ||
            totalAmount.Amount < 0m ||
            nonTaxableAmount.Amount < 0m ||
            iscAmount.Amount < 0m ||
            otherTaxesAmount.Amount < 0m)
        {
            return Result<EcfInformationalSubtotal>.Failure(Error.Validation(
                "EcfInformationalSubtotal.NegativeAmount",
                "Taxable bases, exempt amounts, tax amounts, and document grand total cannot be negative."));
        }

        // DGII Balance Invariant:
        // TotalAmount = TaxedAmountTotal + TaxedAmountReduced + ExemptAmount + NonTaxableAmount + TotalItbis + TotalItbisReduced + IscAmount + OtherTaxesAmount + NonBillableAmount
        decimal calculatedTotal = taxedAmountTotal.Amount
            + taxedAmountReduced.Amount
            + exemptAmount.Amount
            + nonTaxableAmount.Amount
            + totalItbis.Amount
            + totalItbisReduced.Amount
            + iscAmount.Amount
            + otherTaxesAmount.Amount
            + nonBillableAmount.Amount;

        decimal difference = Math.Abs(totalAmount.Amount - calculatedTotal);
        if (difference > DgiiTolerance)
        {
            return Result<EcfInformationalSubtotal>.Failure(Error.Validation(
                "EcfInformationalSubtotal.BalanceMismatch",
                $"DGII e-CF totals balance error. Stated total: {totalAmount.Amount}, Calculated sum: {calculatedTotal}, Difference: {difference} exceeds tolerance {DgiiTolerance}."));
        }

        return Result<EcfInformationalSubtotal>.Success(new EcfInformationalSubtotal(
            taxedAmountTotal, taxedAmountReduced, exemptAmount,
            totalItbis, totalItbisReduced, nonBillableAmount,
            totalAmount, nonTaxableAmount, iscAmount, otherTaxesAmount));
    }
}
