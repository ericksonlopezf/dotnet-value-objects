// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Commercial;

/// <summary>
/// Abstract base Value Object modeling commercial Accounts Receivable / Accounts Payable payment term schedules,
/// prompt-payment discount expiration dates, and net payable amounts.
/// </summary>
public abstract record PaymentTermSchedule : IValueObject
{
    /// <summary>
    /// Allocates a gross <see cref="Money"/> invoice total across a full schedule whose slices sum to 100%,
    /// reconciling any rounding remainder onto the first installment so zero cents are lost.
    /// </summary>
    /// <param name="grossTotal">The initialized gross invoice total.</param>
    /// <param name="schedules">The installment schedule slices summing to 100%.</param>
    /// <returns>A <see cref="Result{T}"/> containing the penny-exact installment <see cref="Money"/> array.</returns>
    public static Result<Money[]> AllocateInstallments(Money grossTotal, System.Collections.Generic.IReadOnlyList<PaymentTermSchedule>? schedules)
    {
        if (!grossTotal.IsInitialized)
        {
            return Result<Money[]>.Failure(Error.Validation(
                "PaymentTerm.UninitializedMoney", "Gross total Money must be initialized."));
        }

        if (schedules is null || schedules.Count == 0)
        {
            return Result<Money[]>.Failure(Error.Validation(
                "PaymentTerm.EmptySchedule", "At least one payment term schedule slice is required."));
        }

        decimal totalPct = 0m;
        for (int i = 0; i < schedules.Count; i++)
        {
            if (schedules[i] is null)
            {
                return Result<Money[]>.Failure(Error.Validation(
                    "PaymentTerm.NullSlice", "Payment term schedule cannot contain null slices."));
            }

            totalPct += schedules[i].PaymentPercentage;
        }

        if (Math.Round(totalPct, 4, MidpointRounding.AwayFromZero) != 100m)
        {
            return Result<Money[]>.Failure(Error.Validation(
                "PaymentTerm.IncompleteSchedule", "Payment term schedule percentages must sum to 100%."));
        }

        int decimals = grossTotal.Currency.DecimalPlaces;
        var amounts = new Money[schedules.Count];
        decimal allocated = 0m;

        for (int i = 0; i < schedules.Count; i++)
        {
            decimal slice = Math.Round(grossTotal.Amount * (schedules[i].PaymentPercentage / 100m), decimals, MidpointRounding.AwayFromZero);
            amounts[i] = Money.Create(slice, grossTotal.Currency, decimals).Value;
            allocated += amounts[i].Amount;
        }

        decimal diff = grossTotal.Amount - allocated;
        if (diff != 0m)
        {
            amounts[0] = Money.Create(amounts[0].Amount + diff, grossTotal.Currency, decimals).Value;
        }

        return Result<Money[]>.Success(amounts);
    }
    /// <summary>
    /// Gets the percentage of the gross invoice amount governed by this schedule slice (0 &lt; percentage &lt;= 100).
    /// </summary>
    public decimal PaymentPercentage { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="PaymentTermSchedule"/> class.
    /// </summary>
    /// <param name="paymentPercentage">Percentage of the gross invoice amount covered by this term.</param>
    private protected PaymentTermSchedule(decimal paymentPercentage)
    {
        PaymentPercentage = paymentPercentage;
    }

    /// <summary>
    /// Calculates the deterministic maturity due date for an invoice issued on <paramref name="invoiceDate"/>.
    /// </summary>
    /// <param name="invoiceDate">The invoice issuance date.</param>
    /// <returns>The calculated due date.</returns>
    public abstract DateOnly CalculateDueDate(DateOnly invoiceDate);

    /// <summary>
    /// Calculates the last date on which an early-payment discount is valid, or <see langword="null"/> if no prompt-payment discount applies.
    /// </summary>
    /// <param name="invoiceDate">The invoice issuance date.</param>
    /// <returns>The discount expiration date, or <see langword="null"/>.</returns>
    public abstract DateOnly? CalculateDiscountExpirationDate(DateOnly invoiceDate);

    /// <summary>
    /// Calculates the early-payment cash discount amount earned when settled on <paramref name="paymentDate"/>.
    /// </summary>
    /// <param name="grossAmount">The gross invoice amount.</param>
    /// <param name="paymentDate">The settlement date.</param>
    /// <param name="invoiceDate">The invoice issuance date.</param>
    /// <param name="decimals">Decimal rounding precision (defaults to 2).</param>
    /// <returns>The rounded early-payment discount amount (&gt;= 0).</returns>
    public abstract decimal CalculateDiscountAmount(
        decimal grossAmount,
        DateOnly paymentDate,
        DateOnly invoiceDate,
        int decimals = 2);

    /// <summary>
    /// Calculates the net payable amount for this schedule slice on <paramref name="paymentDate"/> after any applicable early-payment discount.
    /// </summary>
    /// <param name="grossAmount">The gross invoice amount.</param>
    /// <param name="paymentDate">The settlement date.</param>
    /// <param name="invoiceDate">The invoice issuance date.</param>
    /// <param name="decimals">Decimal rounding precision (defaults to 2).</param>
    /// <returns>The rounded net payable amount.</returns>
    public decimal CalculateNetPayableAmount(
        decimal grossAmount,
        DateOnly paymentDate,
        DateOnly invoiceDate,
        int decimals = 2)
    {
        decimal sliceGross = Math.Round(grossAmount * (PaymentPercentage / 100m), decimals, MidpointRounding.AwayFromZero);
        decimal discount = CalculateDiscountAmount(grossAmount, paymentDate, invoiceDate, decimals);
        return Math.Max(0m, sliceGross - discount);
    }
}
