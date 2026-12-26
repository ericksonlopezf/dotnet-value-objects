// Copyright © Erickson Lopez. MIT License.
namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Represents calculated statutory tax penalties under the Dominican Tax Code (Ley 11-92).
/// </summary>
/// <param name="BaseTaxAmount">The unpaid statutory base tax amount.</param>
/// <param name="LateMonths">The number of late months (any fraction of a month counts as a full month).</param>
/// <param name="SurchargeRate">The cumulative surcharge rate (Art. 252: 10% first month + 4% each additional month).</param>
/// <param name="SurchargeAmount">The calculated surcharge monetary amount rounded to 2 decimal places.</param>
/// <param name="InterestAmount">The calculated indemnifying interest monetary amount (Art. 27) rounded to 2 decimal places.</param>
/// <param name="TotalAmount">The total statutory amount due (BaseTaxAmount + SurchargeAmount + InterestAmount).</param>
public sealed record TaxPenaltyResult(
    decimal BaseTaxAmount,
    int LateMonths,
    decimal SurchargeRate,
    decimal SurchargeAmount,
    decimal InterestAmount,
    decimal TotalAmount);
