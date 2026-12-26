// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Commercial;

/// <summary>
/// Represents a calendar-date-driven commercial payment term (e.g., due on the 15th of the month with a 5-day cutoff rollover, or End-Of-Month).
/// </summary>
public sealed record DateDrivenPaymentTerm : PaymentTermSchedule
{
    /// <summary>Gets the target day of the month (1–31), or <c>31</c> when <see cref="IsEndOfMonth"/> is <see langword="true"/>.</summary>
    public int DueDayOfMonth { get; }

    /// <summary>Gets a value indicating whether payment falls on the last calendar day of the target month.</summary>
    public bool IsEndOfMonth { get; }

    /// <summary>Gets the minimum cutoff days before <see cref="DueDayOfMonth"/>; invoices within the cutoff window roll over by one additional month.</summary>
    public int CutoffDays { get; }

    /// <summary>Gets the number of base calendar months added after the invoice month (&gt;= 0).</summary>
    public int MonthsAfterInvoice { get; }

    /// <summary>Gets the optional day of the month by which early-payment discount applies.</summary>
    public int? DiscountDayOfMonth { get; }

    /// <summary>Gets the optional early-payment discount percentage (0–100).</summary>
    public decimal? DiscountPercentage { get; }

    private DateDrivenPaymentTerm(
        int dueDayOfMonth,
        bool isEndOfMonth,
        int cutoffDays,
        int monthsAfterInvoice,
        int? discountDayOfMonth,
        decimal? discountPercentage,
        decimal paymentPercentage)
        : base(paymentPercentage)
    {
        DueDayOfMonth = dueDayOfMonth;
        IsEndOfMonth = isEndOfMonth;
        CutoffDays = cutoffDays;
        MonthsAfterInvoice = monthsAfterInvoice;
        DiscountDayOfMonth = discountDayOfMonth;
        DiscountPercentage = discountPercentage;
    }

    /// <summary>
    /// Creates a validated <see cref="DateDrivenPaymentTerm"/> instance.
    /// </summary>
    /// <param name="dueDayOfMonth">Target day of month (1–31; ignored when <paramref name="isEndOfMonth"/> is <see langword="true"/>).</param>
    /// <param name="cutoffDays">Cutoff rollover threshold in days (0–30).</param>
    /// <param name="monthsAfterInvoice">Additional calendar months after invoice month (0–120).</param>
    /// <param name="discountDayOfMonth">Optional early-payment discount day of month (1–31).</param>
    /// <param name="discountPercentage">Optional early-payment discount percentage (0 &lt; p &lt;= 100).</param>
    /// <param name="isEndOfMonth">When <see langword="true"/>, anchors maturity to the last calendar day of the target month.</param>
    /// <param name="paymentPercentage">Percentage of gross invoice covered by this schedule slice (0 &lt; p &lt;= 100).</param>
    /// <returns>A <see cref="Result{DateDrivenPaymentTerm}"/> containing the validated schedule or an error.</returns>
    public static Result<DateDrivenPaymentTerm> Create(
        int dueDayOfMonth,
        int cutoffDays = 0,
        int monthsAfterInvoice = 0,
        int? discountDayOfMonth = null,
        decimal? discountPercentage = null,
        bool isEndOfMonth = false,
        decimal paymentPercentage = 100m)
    {
        if (!isEndOfMonth && (dueDayOfMonth < 1 || dueDayOfMonth > 31))
        {
            return Result<DateDrivenPaymentTerm>.Failure(Error.Validation(
                "PaymentTerm.InvalidDueDayOfMonth", "Due day of month must be between 1 and 31."));
        }

        if (cutoffDays < 0 || cutoffDays > 30)
        {
            return Result<DateDrivenPaymentTerm>.Failure(Error.Validation(
                "PaymentTerm.InvalidCutoffDays", "Cutoff days must be between 0 and 30."));
        }

        if (monthsAfterInvoice < 0 || monthsAfterInvoice > 120)
        {
            return Result<DateDrivenPaymentTerm>.Failure(Error.Validation(
                "PaymentTerm.InvalidMonthsAfterInvoice", "Months after invoice must be between 0 and 120."));
        }

        if (paymentPercentage <= 0m || paymentPercentage > 100m)
        {
            return Result<DateDrivenPaymentTerm>.Failure(Error.Validation(
                "PaymentTerm.InvalidPaymentPercentage", "Payment percentage must be greater than 0 and at most 100."));
        }

        if (discountDayOfMonth.HasValue)
        {
            if (discountDayOfMonth.Value < 1 || discountDayOfMonth.Value > 31)
            {
                return Result<DateDrivenPaymentTerm>.Failure(Error.Validation(
                    "PaymentTerm.InvalidDiscountDayOfMonth", "Discount day of month must be between 1 and 31."));
            }

            if (!discountPercentage.HasValue || discountPercentage.Value <= 0m || discountPercentage.Value > 100m)
            {
                return Result<DateDrivenPaymentTerm>.Failure(Error.Validation(
                    "PaymentTerm.InvalidDiscountPercentage", "A positive discount percentage is required when discount day of month is specified."));
            }
        }
        else if (discountPercentage.HasValue && discountPercentage.Value != 0m)
        {
            return Result<DateDrivenPaymentTerm>.Failure(Error.Validation(
                "PaymentTerm.DiscountDayRequired", "Discount day of month must be specified when a discount percentage is provided."));
        }

        int normalizedDueDay = isEndOfMonth ? 31 : dueDayOfMonth;
        return Result<DateDrivenPaymentTerm>.Success(new DateDrivenPaymentTerm(
            normalizedDueDay,
            isEndOfMonth,
            cutoffDays,
            monthsAfterInvoice,
            discountDayOfMonth,
            discountPercentage,
            paymentPercentage));
    }

    /// <inheritdoc />
    public override DateOnly CalculateDueDate(DateOnly invoiceDate)
    {
        DateOnly baseMonth = new DateOnly(invoiceDate.Year, invoiceDate.Month, 1).AddMonths(MonthsAfterInvoice);
        DateOnly candidateDue = ResolveDayInMonth(baseMonth.Year, baseMonth.Month, DueDayOfMonth, IsEndOfMonth);

        if (MonthsAfterInvoice == 0 && candidateDue < invoiceDate)
        {
            DateOnly nextMonth = baseMonth.AddMonths(1);
            candidateDue = ResolveDayInMonth(nextMonth.Year, nextMonth.Month, DueDayOfMonth, IsEndOfMonth);
        }

        if (CutoffDays > 0 && (candidateDue.DayNumber - invoiceDate.DayNumber) < CutoffDays)
        {
            DateOnly rolledMonth = new DateOnly(candidateDue.Year, candidateDue.Month, 1).AddMonths(1);
            candidateDue = ResolveDayInMonth(rolledMonth.Year, rolledMonth.Month, DueDayOfMonth, IsEndOfMonth);
        }

        return candidateDue;
    }

    /// <inheritdoc />
    public override DateOnly? CalculateDiscountExpirationDate(DateOnly invoiceDate)
    {
        if (!DiscountDayOfMonth.HasValue)
        {
            return null;
        }

        DateOnly dueDate = CalculateDueDate(invoiceDate);
        DateOnly candidate = ResolveDayInMonth(dueDate.Year, dueDate.Month, DiscountDayOfMonth.Value, isEndOfMonth: false);
        if (candidate > dueDate)
        {
            DateOnly prev = new DateOnly(dueDate.Year, dueDate.Month, 1).AddMonths(-1);
            candidate = ResolveDayInMonth(prev.Year, prev.Month, DiscountDayOfMonth.Value, isEndOfMonth: false);
        }

        return candidate >= invoiceDate ? candidate : null;
    }

    /// <inheritdoc />
    public override decimal CalculateDiscountAmount(
        decimal grossAmount,
        DateOnly paymentDate,
        DateOnly invoiceDate,
        int decimals = 2)
    {
        if (grossAmount <= 0m || !DiscountPercentage.HasValue || paymentDate < invoiceDate)
        {
            return 0m;
        }

        DateOnly? deadline = CalculateDiscountExpirationDate(invoiceDate);
        if (!deadline.HasValue || paymentDate > deadline.Value)
        {
            return 0m;
        }

        decimal sliceGross = grossAmount * (PaymentPercentage / 100m);
        return Math.Round(sliceGross * (DiscountPercentage.Value / 100m), decimals, MidpointRounding.AwayFromZero);
    }

    private static DateOnly ResolveDayInMonth(int year, int month, int requestedDay, bool isEndOfMonth)
    {
        int daysInMonth = DateTime.DaysInMonth(year, month);
        int clampedDay = isEndOfMonth ? daysInMonth : Math.Min(requestedDay, daysInMonth);
        return new DateOnly(year, month, clampedDay);
    }
}
