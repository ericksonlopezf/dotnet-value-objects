// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Calculates Dominican Republic Tax Code (Ley 11-92) late tax surcharges and indemnifying interest.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><description>Art. 252 (Recargo por Mora): 10% for the first month plus 4% for each additional month or fraction thereof.</description></item>
/// <item><description>Art. 27 (Interés Indemnizatorio): 1.10% per month or fraction thereof (DGII statutory rate).</description></item>
/// </list>
/// </remarks>
[RegulatoryRule("DO.DGII.CT.ART27_252")]
public static class TaxPenaltyCalculator
{
    /// <summary>
    /// Represents the current statutory monthly indemnifying interest rate (1.10% per Art. 27 of Ley 11-92 / DGII statutory rate).
    /// </summary>
    public const decimal DefaultMonthlyInterestRate = 0.0110m;

    /// <summary>
    /// Represents the statutory surcharge rate for the first month or fraction thereof (10% per Art. 252 of Ley 11-92).
    /// </summary>
    public const decimal FirstMonthSurchargeRate = 0.10m;

    /// <summary>
    /// Represents the statutory progressive surcharge rate for each subsequent month or fraction thereof (4% per Art. 252 of Ley 11-92).
    /// </summary>
    public const decimal AdditionalMonthSurchargeRate = 0.04m;

    /// <summary>
    /// Computes late tax penalties, surcharges, and indemnifying interest under Dominican Tax Code (Ley 11-92).
    /// </summary>
    /// <param name="taxAmount">The unpaid statutory tax amount.</param>
    /// <param name="dueDate">The statutory deadline / expiration date.</param>
    /// <param name="paymentDate">The actual or simulated payment date.</param>
    /// <param name="monthlyInterestRate">Monthly interest rate (default 1.10% / <c>0.0110</c>).</param>
    /// <returns>A <see cref="TaxPenaltyResult"/> with late months, rates, surcharge, interest, and total due.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="monthlyInterestRate"/> is negative.</exception>
    public static TaxPenaltyResult Calculate(
        decimal taxAmount,
        DateTime dueDate,
        DateTime paymentDate,
        decimal monthlyInterestRate = DefaultMonthlyInterestRate)
    {
        if (monthlyInterestRate < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(monthlyInterestRate), "Monthly interest rate cannot be negative.");
        }

        if (paymentDate <= dueDate || taxAmount <= 0m)
        {
            return new TaxPenaltyResult(
                BaseTaxAmount: taxAmount,
                LateMonths: 0,
                SurchargeRate: 0m,
                SurchargeAmount: 0m,
                InterestAmount: 0m,
                TotalAmount: taxAmount);
        }

        int lateMonths = 0;
        DateTime cursor = dueDate;
        while (cursor < paymentDate)
        {
            lateMonths++;
            cursor = dueDate.AddMonths(lateMonths);
        }

        decimal surchargeRate = FirstMonthSurchargeRate;
        if (lateMonths > 1)
        {
            surchargeRate += (lateMonths - 1) * AdditionalMonthSurchargeRate;
        }

        decimal surchargeAmount = Math.Round(taxAmount * surchargeRate, 2, MidpointRounding.AwayFromZero);
        decimal interestAmount = Math.Round(taxAmount * (lateMonths * monthlyInterestRate), 2, MidpointRounding.AwayFromZero);
        decimal totalAmount = taxAmount + surchargeAmount + interestAmount;

        return new TaxPenaltyResult(
            BaseTaxAmount: taxAmount,
            LateMonths: lateMonths,
            SurchargeRate: surchargeRate,
            SurchargeAmount: surchargeAmount,
            InterestAmount: interestAmount,
            TotalAmount: totalAmount);
    }

    /// <summary>
    /// Computes late tax penalties, surcharges, and indemnifying interest using <see cref="DateOnly"/> dates.
    /// </summary>
    /// <param name="taxAmount">The unpaid statutory tax amount.</param>
    /// <param name="dueDate">The statutory deadline / expiration date.</param>
    /// <param name="paymentDate">The actual or simulated payment date.</param>
    /// <param name="monthlyInterestRate">Monthly interest rate (default 1.10% / <c>0.0110</c>).</param>
    /// <returns>A <see cref="TaxPenaltyResult"/> with late months, rates, surcharge, interest, and total due.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="monthlyInterestRate"/> is negative.</exception>
    public static TaxPenaltyResult Calculate(
        decimal taxAmount,
        DateOnly dueDate,
        DateOnly paymentDate,
        decimal monthlyInterestRate = DefaultMonthlyInterestRate) =>
        Calculate(
            taxAmount,
            dueDate.ToDateTime(TimeOnly.MinValue),
            paymentDate.ToDateTime(TimeOnly.MinValue),
            monthlyInterestRate);
}
