// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Commercial;

/// <summary>
/// Represents a standard elapsed-days commercial payment term (e.g., <c>Net 30</c>, <c>2/10 Net 30</c>).
/// </summary>
public sealed record StandardPaymentTerm : PaymentTermSchedule
{
    /// <summary>Gets the number of calendar days after invoice date until maturity (&gt;= 0).</summary>
    public int DueDays { get; }

    /// <summary>Gets the optional number of days within which early-payment discount applies.</summary>
    public int? DiscountDays { get; }

    /// <summary>Gets the optional early-payment discount percentage (0–100).</summary>
    public decimal? DiscountPercentage { get; }

    private StandardPaymentTerm(
        int dueDays,
        int? discountDays,
        decimal? discountPercentage,
        decimal paymentPercentage)
        : base(paymentPercentage)
    {
        DueDays = dueDays;
        DiscountDays = discountDays;
        DiscountPercentage = discountPercentage;
    }

    /// <summary>
    /// Creates a validated <see cref="StandardPaymentTerm"/> instance.
    /// </summary>
    /// <param name="dueDays">Days until invoice maturity (&gt;= 0).</param>
    /// <param name="discountDays">Optional prompt-payment discount window in days (&gt;= 0 and &lt; <paramref name="dueDays"/>).</param>
    /// <param name="discountPercentage">Optional prompt-payment discount percentage (0–100).</param>
    /// <param name="paymentPercentage">Percentage of gross invoice covered by this installment (0 &lt; p &lt;= 100, defaults to 100).</param>
    /// <returns>A <see cref="Result{StandardPaymentTerm}"/> containing the validated term or an error.</returns>
    public static Result<StandardPaymentTerm> Create(
        int dueDays,
        int? discountDays = null,
        decimal? discountPercentage = null,
        decimal paymentPercentage = 100m)
    {
        if (dueDays < 0 || dueDays > 3650)
        {
            return Result<StandardPaymentTerm>.Failure(Error.Validation(
                "PaymentTerm.InvalidDueDays", "Due days must be between 0 and 3650."));
        }

        if (paymentPercentage <= 0m || paymentPercentage > 100m)
        {
            return Result<StandardPaymentTerm>.Failure(Error.Validation(
                "PaymentTerm.InvalidPaymentPercentage", "Payment percentage must be greater than 0 and at most 100."));
        }

        if (discountDays.HasValue)
        {
            if (discountDays.Value < 0 || discountDays.Value >= dueDays)
            {
                return Result<StandardPaymentTerm>.Failure(Error.Validation(
                    "PaymentTerm.InvalidDiscountDays", "Discount days must be non-negative and strictly less than due days."));
            }

            if (!discountPercentage.HasValue || discountPercentage.Value <= 0m || discountPercentage.Value > 100m)
            {
                return Result<StandardPaymentTerm>.Failure(Error.Validation(
                    "PaymentTerm.InvalidDiscountPercentage", "A positive discount percentage (0 < p <= 100) is required when discount days are specified."));
            }
        }
        else if (discountPercentage.HasValue && discountPercentage.Value != 0m)
        {
            return Result<StandardPaymentTerm>.Failure(Error.Validation(
                "PaymentTerm.DiscountDaysRequired", "Discount days must be specified when a discount percentage is provided."));
        }

        return Result<StandardPaymentTerm>.Success(
            new StandardPaymentTerm(dueDays, discountDays, discountPercentage, paymentPercentage));
    }

    /// <inheritdoc />
    public override DateOnly CalculateDueDate(DateOnly invoiceDate)
        => invoiceDate.AddDays(DueDays);

    /// <inheritdoc />
    public override DateOnly? CalculateDiscountExpirationDate(DateOnly invoiceDate)
        => DiscountDays.HasValue ? invoiceDate.AddDays(DiscountDays.Value) : null;

    /// <inheritdoc />
    public override decimal CalculateDiscountAmount(
        decimal grossAmount,
        DateOnly paymentDate,
        DateOnly invoiceDate,
        int decimals = 2)
    {
        if (grossAmount <= 0m || !DiscountDays.HasValue || !DiscountPercentage.HasValue || paymentDate < invoiceDate)
        {
            return 0m;
        }

        DateOnly deadline = invoiceDate.AddDays(DiscountDays.Value);
        if (paymentDate > deadline)
        {
            return 0m;
        }

        decimal sliceGross = grossAmount * (PaymentPercentage / 100m);
        return Math.Round(sliceGross * (DiscountPercentage.Value / 100m), decimals, MidpointRounding.AwayFromZero);
    }
}
