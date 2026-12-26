// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents a monetary amount denominated in a specific ISO 4217 currency.
/// </summary>
/// <remarks>
/// Enforces same-currency arithmetic and canonical rounding at domain boundaries.
/// <para>
/// Caution on value type defaults: as a value type (<c>readonly record struct</c>), C# permits
/// uninitialized instances via <c>default(Money)</c>. In an uninitialized instance, <see cref="Currency"/>
/// is unassigned, which violates domain invariants. Always create instances via <see cref="Create(decimal, CurrencyCode, int?)"/>,
/// <see cref="Zero(CurrencyCode)"/>, or designated domain factories.
/// </para>
/// </remarks>
public readonly record struct Money :
    IValueObject<Money>,
    IComparable<Money>,
    IComparable,
    IFormattable,
    ISpanFormattable,
    IParsable<Money>,
    ISpanParsable<Money>
{
    internal const decimal MaxAbsoluteAmount = 999_999_999_999_999.999999m;

    private static readonly decimal[] s_powersOf10 =
    [
        1m,
        10m,
        100m,
        1_000m,
        10_000m,
        100_000m,
        1_000_000m
    ];

    /// <summary>
    /// Gets the numerical monetary amount.
    /// </summary>
    public decimal Amount { get; }

    /// <summary>
    /// Gets the ISO 4217 currency code.
    /// </summary>
    public CurrencyCode Currency { get; }

    /// <summary>
    /// Gets a value indicating whether this <see cref="Money"/> instance was initialized through a factory or constructor rather than <c>default(Money)</c>.
    /// </summary>
    public bool IsInitialized => Currency.IsInitialized;

    /// <summary>
    /// Gets a value indicating whether this <see cref="Money"/> instance is uninitialized (<c>default(Money)</c>).
    /// </summary>
    public bool IsEmpty => !Currency.IsInitialized;

    /// <summary>
    /// Gets a zero-value <see cref="Money"/> instance denominated in US Dollars (USD).
    /// </summary>
    public static readonly Money ZeroUsd = new(0m, CurrencyCode.USD);

    internal Money(decimal amount, CurrencyCode currency)
    {
        Amount = amount == 0m ? 0m : amount;
        Currency = currency;
    }

    /// <summary>
    /// Creates a <see cref="Money"/> instance rounded to the specified decimal places using banker's rounding.
    /// </summary>
    /// <param name="amount">The numeric monetary amount.</param>
    /// <param name="currency">The currency code value object.</param>
    /// <param name="decimals">The optional number of decimal places to round to (0–6). If omitted, uses the currency's standard decimal places.</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the created monetary value, or a validation failure.</returns>
    public static Result<Money> Create(decimal amount, CurrencyCode currency, int? decimals = null)
    {
        if (!currency.IsInitialized)
        {
            return Result<Money>.Failure(Error.Validation(
                "Money.InvalidCurrency", "Currency code must be initialized."));
        }

        if (decimals.HasValue && (decimals.Value < 0 || decimals.Value > 6))
        {
            return Result<Money>.Failure(Error.Validation(
                "Money.InvalidDecimals", "Decimals must be between 0 and 6."));
        }

        if (amount == 0m)
        {
            amount = 0m;
        }

        if (Math.Abs(amount) > MaxAbsoluteAmount)
        {
            return Result<Money>.Failure(Error.Validation(
                "Money.AmountOutOfRange", "Money amount is outside the supported range."));
        }

        if (!NumericValidation.IsScaleAtMost(amount, 6))
        {
            return Result<Money>.Failure(Error.Validation(
                "Money.TooManyDecimals", "Money amount supports at most 6 decimal places."));
        }

        decimal rounded = Math.Round(amount, decimals ?? currency.DecimalPlaces, MidpointRounding.ToEven);
        if (rounded == 0m)
        {
            rounded = 0m;
        }

        if (Math.Abs(rounded) > MaxAbsoluteAmount)
        {
            return Result<Money>.Failure(Error.Validation(
                "Money.AmountOutOfRange", "Money amount is outside the supported range."));
        }

        return Result<Money>.Success(new Money(rounded, currency));
    }

    /// <summary>
    /// Creates a <see cref="Money"/> instance rounded to the specified decimal places using banker's rounding.
    /// </summary>
    /// <param name="amount">The numeric monetary amount.</param>
    /// <param name="currency">The currency code value object.</param>
    /// <param name="decimals">The number of decimal places to round to (0–6).</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the created monetary value, or a validation failure.</returns>
    public static Result<Money> Create(decimal amount, CurrencyCode currency, int decimals) =>
        Create(amount, currency, (int?)decimals);

    /// <summary>
    /// Creates a <see cref="Money"/> instance using a string currency code.
    /// </summary>
    /// <param name="amount">The numeric monetary amount.</param>
    /// <param name="currency">The ISO 4217 three-letter currency string.</param>
    /// <param name="decimals">The optional number of decimal places to round to (0–6).</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the created monetary value, or a validation failure.</returns>
    public static Result<Money> Create(decimal amount, string currency, int? decimals = null)
    {
        var currencyResult = CurrencyCode.Create(currency);
        if (currencyResult.IsFailure)
        {
            return Result<Money>.Failure(currencyResult.Error);
        }

        return Create(amount, currencyResult.Value, decimals);
    }

    /// <summary>
    /// Creates a <see cref="Money"/> instance denominated in Dominican Pesos (DOP).
    /// </summary>
    /// <param name="amount">The numeric monetary amount.</param>
    /// <returns>A <see cref="Money"/> instance in DOP.</returns>
    public static Money DOP(decimal amount) => Create(amount, CurrencyCode.DOP).Value;

    /// <summary>
    /// Creates a <see cref="Money"/> instance denominated in US Dollars (USD).
    /// </summary>
    /// <param name="amount">The numeric monetary amount.</param>
    /// <returns>A <see cref="Money"/> instance in USD.</returns>
    public static Money USD(decimal amount) => Create(amount, CurrencyCode.USD).Value;

    /// <summary>
    /// Creates a <see cref="Money"/> instance denominated in Euros (EUR).
    /// </summary>
    /// <param name="amount">The numeric monetary amount.</param>
    /// <returns>A <see cref="Money"/> instance in EUR.</returns>
    public static Money EUR(decimal amount) => Create(amount, CurrencyCode.EUR).Value;

    /// <summary>
    /// Creates a <see cref="Money"/> instance that requires a non-negative amount (greater than or equal to zero).
    /// </summary>
    /// <param name="amount">The non-negative numeric amount.</param>
    /// <param name="currency">The currency code value object.</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the created monetary value, or a validation failure.</returns>
    public static Result<Money> CreateNonNegative(decimal amount, CurrencyCode currency)
    {
        if (amount < 0m)
        {
            return Result<Money>.Failure(Error.Validation(
                "Money.NegativeAmount", "Money amount cannot be negative."));
        }

        return Create(amount, currency);
    }

    /// <summary>
    /// Creates a zero-value <see cref="Money"/> instance in the specified currency.
    /// </summary>
    /// <param name="currency">The target currency code.</param>
    /// <returns>A zero-value monetary amount in the specified currency.</returns>
    /// <exception cref="DomainException"><paramref name="currency"/> is uninitialized.</exception>
    public static Money Zero(CurrencyCode currency)
    {
        if (!currency.IsInitialized)
        {
            throw new DomainException("Cannot create Money with uninitialized currency.");
        }

        return new(0m, currency);
    }

    /// <summary>
    /// Adds another monetary amount to this instance, ensuring both amounts share the same currency.
    /// </summary>
    /// <param name="other">The monetary amount to add.</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the sum, or a currency mismatch error.</returns>
    public Result<Money> Add(Money other)
    {
        if (!Currency.IsInitialized || !other.Currency.IsInitialized)
        {
            return Result<Money>.Failure(Error.Validation(
                "Money.UninitializedCurrency", "Cannot operate on Money with uninitialized currency."));
        }

        if (Currency != other.Currency)
        {
            return Result<Money>.Failure(Error.Validation(
                "Money.CurrencyMismatch", $"Cannot add '{other.Currency}' to '{Currency}'."));
        }

        try
        {
            decimal newAmount = Amount + other.Amount;
            if (newAmount == 0m)
            {
                newAmount = 0m;
            }

            if (Math.Abs(newAmount) > MaxAbsoluteAmount)
            {
                return Result<Money>.Failure(Error.Validation(
                    "Money.AmountOutOfRange", "Money amount is outside the supported range."));
            }

            return new Money(newAmount, Currency);
        }
        catch (OverflowException)
        {
            return Result<Money>.Failure(Error.Validation(
                "Money.AmountOutOfRange", "Money amount is outside the supported range."));
        }
    }

    /// <summary>
    /// Subtracts another monetary amount from this instance, ensuring both amounts share the same currency.
    /// </summary>
    /// <param name="other">The monetary amount to subtract.</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the difference, or a currency mismatch error.</returns>
    public Result<Money> Subtract(Money other)
    {
        if (!Currency.IsInitialized || !other.Currency.IsInitialized)
        {
            return Result<Money>.Failure(Error.Validation(
                "Money.UninitializedCurrency", "Cannot operate on Money with uninitialized currency."));
        }

        if (Currency != other.Currency)
        {
            return Result<Money>.Failure(Error.Validation(
                "Money.CurrencyMismatch", $"Cannot subtract '{other.Currency}' from '{Currency}'."));
        }

        try
        {
            decimal newAmount = Amount - other.Amount;
            if (newAmount == 0m)
            {
                newAmount = 0m;
            }

            if (Math.Abs(newAmount) > MaxAbsoluteAmount)
            {
                return Result<Money>.Failure(Error.Validation(
                    "Money.AmountOutOfRange", "Money amount is outside the supported range."));
            }

            return new Money(newAmount, Currency);
        }
        catch (OverflowException)
        {
            return Result<Money>.Failure(Error.Validation(
                "Money.AmountOutOfRange", "Money amount is outside the supported range."));
        }
    }

    /// <summary>
    /// Attempts to multiply the monetary amount by a scalar factor using banker's rounding without throwing exceptions.
    /// </summary>
    /// <param name="factor">The multiplier factor.</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the product, or a validation error if out of range or uninitialized.</returns>
    public Result<Money> TryMultiply(decimal factor)
    {
        if (!Currency.IsInitialized)
        {
            return Result<Money>.Failure(Error.Validation(
                "Money.UninitializedCurrency", "Cannot operate on Money with uninitialized currency."));
        }

        try
        {
            decimal newAmount = Math.Round(Amount * factor, Currency.DecimalPlaces, MidpointRounding.ToEven);
            if (newAmount == 0m)
            {
                newAmount = 0m;
            }

            if (Math.Abs(newAmount) > MaxAbsoluteAmount)
            {
                return Result<Money>.Failure(Error.Validation(
                    "Money.AmountOutOfRange", "Money amount is outside the supported range."));
            }

            return new Money(newAmount, Currency);
        }
        catch (OverflowException)
        {
            return Result<Money>.Failure(Error.Validation(
                "Money.AmountOutOfRange", "Money amount is outside the supported range."));
        }
    }

    /// <summary>
    /// Multiplies the monetary amount by a scalar factor using banker's rounding.
    /// </summary>
    /// <param name="factor">The multiplier factor.</param>
    /// <returns>The product rounded to the currency's standard decimal places.</returns>
    /// <exception cref="DomainException">Currency is uninitialized or amount is outside supported range.</exception>
    public Money Multiply(decimal factor)
    {
        var result = TryMultiply(factor);
        if (result.IsFailure)
        {
            throw new DomainException(result.Error.Description);
        }

        return result.Value;
    }

    /// <summary>
    /// Divides the monetary amount by a scalar divisor using monadic error handling.
    /// </summary>
    /// <param name="divisor">The divisor to divide by.</param>
    /// <returns>A successful <see cref="Result{Money}"/> containing the quotient, or a validation/division-by-zero error.</returns>
    public Result<Money> Divide(decimal divisor)
    {
        if (!Currency.IsInitialized)
        {
            return Result<Money>.Failure(Error.Validation(
                "Money.UninitializedCurrency", "Cannot operate on Money with uninitialized currency."));
        }

        if (divisor == 0m)
        {
            return Result<Money>.Failure(Error.Validation("Money.DivisionByZero", "Cannot divide money by zero."));
        }

        try
        {
            decimal quotient = Math.Round(Amount / divisor, Currency.DecimalPlaces, MidpointRounding.ToEven);
            if (quotient == 0m)
            {
                quotient = 0m;
            }

            if (Math.Abs(quotient) > MaxAbsoluteAmount)
            {
                return Result<Money>.Failure(Error.Validation(
                    "Money.AmountOutOfRange", "Money amount is outside the supported range."));
            }

            return Result<Money>.Success(new Money(quotient, Currency));
        }
        catch (OverflowException)
        {
            return Result<Money>.Failure(Error.Validation(
                "Money.AmountOutOfRange", "Money amount is outside the supported range."));
        }
    }

    /// <summary>
    /// Attempts to apply a percentage to this monetary amount using banker's rounding without throwing exceptions.
    /// </summary>
    /// <param name="percentage">The percentage to apply.</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the calculated share, or a validation error.</returns>
    public Result<Money> TryApplyPercentage(Percentage percentage) => TryMultiply(percentage.Fraction);

    /// <summary>
    /// Applies a percentage to this monetary amount using banker's rounding.
    /// </summary>
    /// <param name="percentage">The percentage to apply.</param>
    /// <returns>The calculated monetary share.</returns>
    /// <exception cref="DomainException">Currency is uninitialized or amount is outside supported range.</exception>
    public Money ApplyPercentage(Percentage percentage)
    {
        var result = TryApplyPercentage(percentage);
        if (result.IsFailure)
        {
            throw new DomainException(result.Error.Description);
        }

        return result.Value;
    }

    /// <summary>
    /// Applies a percentage discount to this monetary amount using commercial rounding (away from zero).
    /// </summary>
    /// <param name="percentage">The discount percentage (e.g. 10 for 10%).</param>
    /// <returns>A new <see cref="Money"/> instance representing the discounted amount.</returns>
    /// <exception cref="DomainException">Currency is uninitialized or resulting amount exceeds domain bounds.</exception>
    public Money ApplyDiscount(decimal percentage)
    {
        EnsureInitialized();

        try
        {
            decimal discount = Math.Round(Amount * (percentage / 100m), Currency.DecimalPlaces, MidpointRounding.AwayFromZero);
            decimal discounted = Amount - discount;
            if (discounted == 0m)
            {
                discounted = 0m;
            }

            DomainException.ThrowIf(Math.Abs(discounted) > MaxAbsoluteAmount, "Money amount is outside the supported range.");
            return new Money(discounted, Currency);
        }
        catch (OverflowException)
        {
            throw new DomainException("Money amount is outside the supported range.");
        }
    }

    /// <summary>
    /// Calculates the tax amount based on the specified tax rate using commercial rounding (away from zero).
    /// </summary>
    /// <param name="taxRate">The tax rate percentage (e.g. 18 for 18% ITBIS).</param>
    /// <returns>A new <see cref="Money"/> instance representing the tax amount.</returns>
    /// <exception cref="DomainException">Currency is uninitialized or resulting amount exceeds domain bounds.</exception>
    public Money CalculateTax(decimal taxRate)
    {
        EnsureInitialized();

        try
        {
            decimal tax = Math.Round(Amount * (taxRate / 100m), Currency.DecimalPlaces, MidpointRounding.AwayFromZero);
            if (tax == 0m)
            {
                tax = 0m;
            }

            DomainException.ThrowIf(Math.Abs(tax) > MaxAbsoluteAmount, "Money amount is outside the supported range.");
            return new Money(tax, Currency);
        }
        catch (OverflowException)
        {
            throw new DomainException("Money amount is outside the supported range.");
        }
    }

    /// <summary>
    /// Returns a new monetary amount with the calculated tax added using commercial rounding.
    /// </summary>
    /// <param name="taxRate">The tax rate percentage (e.g. 18 for 18% ITBIS).</param>
    /// <returns>A new <see cref="Money"/> instance representing the total amount including tax.</returns>
    /// <exception cref="DomainException">Currency is uninitialized or resulting amount exceeds domain bounds.</exception>
    public Money WithTax(decimal taxRate)
    {
        EnsureInitialized();

        try
        {
            decimal total = Amount + CalculateTax(taxRate).Amount;
            if (total == 0m)
            {
                total = 0m;
            }

            DomainException.ThrowIf(Math.Abs(total) > MaxAbsoluteAmount, "Money amount is outside the supported range.");
            return new Money(total, Currency);
        }
        catch (OverflowException)
        {
            throw new DomainException("Money amount is outside the supported range.");
        }
    }

    /// <summary>
    /// Returns the negated monetary amount.
    /// </summary>
    /// <returns>A new <see cref="Money"/> instance with the negated amount.</returns>
    /// <exception cref="DomainException">Currency is uninitialized.</exception>
    public Money Negate()
    {
        EnsureInitialized();
        return new(-Amount, Currency);
    }

    /// <summary>
    /// Returns the absolute value of this monetary amount.
    /// </summary>
    /// <returns>A new <see cref="Money"/> instance with a non-negative amount.</returns>
    /// <exception cref="DomainException">Currency is uninitialized.</exception>
    public Money Abs()
    {
        EnsureInitialized();
        return new(Math.Abs(Amount), Currency);
    }

    /// <summary>
    /// Allocates the monetary amount proportionally across the specified integer ratios without fractional currency loss.
    /// </summary>
    /// <remarks>
    /// <para>Implements Martin Fowler's proportional allocation algorithm. Each share is truncated to the
    /// effective decimal precision (at least <see cref="CurrencyCode.DecimalPlaces"/>, or the effective scale of
    /// <see cref="Amount"/> up to 6 decimals when constructed with custom precision), and any indivisible remainder
    /// is distributed one minimum unit at a time to the earliest shares so that the allocated sum always equals <see cref="Amount"/>.</para>
    /// <para>Returns an empty array when <paramref name="ratios"/> is empty.</para>
    /// </remarks>
    /// <param name="ratios">The positive integer ratios used to divide the amount.</param>
    /// <returns>
    /// An array of <see cref="Money"/> instances representing each allocated portion, one per ratio.
    /// Returns an empty array if <paramref name="ratios"/> is empty.
    /// </returns>
    /// <exception cref="DomainException">Currency is uninitialized.</exception>
    /// <exception cref="ArgumentException"><paramref name="ratios"/> contains a value less than or equal to zero.</exception>
    public Money[] Allocate(params ReadOnlySpan<int> ratios)
    {
        EnsureInitialized();

        if (ratios.Length == 0)
        {
            return [];
        }

        int totalRatio = 0;
        checked
        {
            for (int i = 0; i < ratios.Length; i++)
            {
                if (ratios[i] <= 0)
                {
                    throw new ArgumentException("Ratios must be strictly positive.", nameof(ratios));
                }

                totalRatio += ratios[i];
            }
        }

        int effectiveDecimals = Math.Max(Currency.DecimalPlaces, NumericValidation.GetEffectiveScale(Amount, 6));
        if (effectiveDecimals > 6)
        {
            effectiveDecimals = 6;
        }

        decimal scaleFactor = s_powersOf10[effectiveDecimals];
        decimal minUnit = 1m / scaleFactor;

        var results = new Money[ratios.Length];
        decimal remainder = Amount;

        for (int i = 0; i < ratios.Length; i++)
        {
            decimal share;
            try
            {
                share = Math.Truncate(Amount * ratios[i] / totalRatio * scaleFactor) / scaleFactor;
            }
            catch (OverflowException)
            {
                decimal ratioFraction = (decimal)ratios[i] / totalRatio;
                share = Math.Truncate(Amount * ratioFraction * scaleFactor) / scaleFactor;
            }

            results[i] = new Money(share, Currency);
            remainder -= share;
        }

        decimal step = Amount >= 0m ? minUnit : -minUnit;
        decimal totalStepsDecimal = Math.Abs(remainder / minUnit);
        int totalSteps = (int)Math.Round(totalStepsDecimal, 0, MidpointRounding.AwayFromZero);

        if (totalSteps > 0)
        {
            for (int i = 0; i < totalSteps && i < results.Length; i++)
            {
                results[i] = new Money(results[i].Amount + step, Currency);
            }
        }

        return results;
    }

    /// <summary>
    /// Splits the monetary amount into equal parts, distributing any remainder units across initial parts.
    /// </summary>
    /// <param name="parts">The positive number of parts to divide into.</param>
    /// <returns>An array of <see cref="Money"/> instances representing the divided parts.</returns>
    /// <exception cref="DomainException">Currency is uninitialized or <paramref name="parts"/> is less than or equal to zero.</exception>
    public Money[] Distribute(int parts)
    {
        EnsureInitialized();
        DomainException.ThrowIf(parts <= 0, $"Cannot distribute Money into {parts} parts.");

        Span<int> ratios = parts <= 128 ? stackalloc int[parts] : new int[parts];
        ratios.Fill(1);
        return Allocate(ratios);
    }

    /// <summary>
    /// Gets a value indicating whether the monetary amount is zero.
    /// </summary>
    public bool IsZero => Amount == 0m;

    /// <summary>
    /// Gets a value indicating whether the monetary amount is strictly positive.
    /// </summary>
    public bool IsPositive => Amount > 0m;

    /// <summary>
    /// Gets a value indicating whether the monetary amount is strictly negative.
    /// </summary>
    public bool IsNegative => Amount < 0m;

    /// <summary>
    /// Determines whether this amount is strictly greater than another amount in the same currency.
    /// </summary>
    /// <param name="other">The monetary amount to compare with.</param>
    /// <returns><see langword="true"/> if this amount is greater; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="DomainException"><paramref name="other"/> has a different currency.</exception>
    public bool IsGreaterThan(Money other)
    {
        EnsureSameCurrency(other);
        return Amount > other.Amount;
    }

    /// <summary>
    /// Determines whether this amount is greater than or equal to another amount in the same currency.
    /// </summary>
    /// <param name="other">The monetary amount to compare with.</param>
    /// <returns><see langword="true"/> if this amount is greater than or equal; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="DomainException"><paramref name="other"/> has a different currency.</exception>
    public bool IsGreaterThanOrEqual(Money other)
    {
        EnsureSameCurrency(other);
        return Amount >= other.Amount;
    }

    /// <summary>
    /// Determines whether this amount is strictly less than another amount in the same currency.
    /// </summary>
    /// <param name="other">The monetary amount to compare with.</param>
    /// <returns><see langword="true"/> if this amount is less; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="DomainException"><paramref name="other"/> has a different currency.</exception>
    public bool IsLessThan(Money other)
    {
        EnsureSameCurrency(other);
        return Amount < other.Amount;
    }

    /// <summary>
    /// Determines whether this amount is less than or equal to another amount in the same currency.
    /// </summary>
    /// <param name="other">The monetary amount to compare with.</param>
    /// <returns><see langword="true"/> if this amount is less than or equal; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="DomainException"><paramref name="other"/> has a different currency.</exception>
    public bool IsLessThanOrEqual(Money other)
    {
        EnsureSameCurrency(other);
        return Amount <= other.Amount;
    }

    /// <summary>
    /// Compares this monetary amount to another amount denominated in the same currency.
    /// </summary>
    /// <param name="other">The monetary amount to compare against.</param>
    /// <returns>A value indicating the relative order of the amounts being compared.</returns>
    /// <exception cref="DomainException"><paramref name="other"/> has a different currency.</exception>
    public int CompareTo(Money other)
    {
        if (!IsInitialized)
        {
            return other.IsInitialized ? -1 : 0;
        }

        if (!other.IsInitialized)
        {
            return 1;
        }

        EnsureSameCurrency(other);
        return Amount.CompareTo(other.Amount);
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not of type <see cref="Money"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is Money other
            ? CompareTo(other)
            : throw new ArgumentException("Object is not a Money instance.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left monetary amount is less than the right monetary amount.
    /// </summary>
    /// <param name="a">The first monetary amount to compare.</param>
    /// <param name="b">The second monetary amount to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="a"/> is less than <paramref name="b"/>; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="DomainException">The currencies of <paramref name="a"/> and <paramref name="b"/> do not match.</exception>
    public static bool operator <(Money a, Money b) => a.CompareTo(b) < 0;

    /// <summary>
    /// Determines whether the left monetary amount is greater than the right monetary amount.
    /// </summary>
    /// <param name="a">The first monetary amount to compare.</param>
    /// <param name="b">The second monetary amount to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="a"/> is greater than <paramref name="b"/>; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="DomainException">The currencies of <paramref name="a"/> and <paramref name="b"/> do not match.</exception>
    public static bool operator >(Money a, Money b) => a.CompareTo(b) > 0;

    /// <summary>
    /// Determines whether the left monetary amount is less than or equal to the right monetary amount.
    /// </summary>
    /// <param name="a">The first monetary amount to compare.</param>
    /// <param name="b">The second monetary amount to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="a"/> is less than or equal to <paramref name="b"/>; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="DomainException">The currencies of <paramref name="a"/> and <paramref name="b"/> do not match.</exception>
    public static bool operator <=(Money a, Money b) => a.CompareTo(b) <= 0;

    /// <summary>
    /// Determines whether the left monetary amount is greater than or equal to the right monetary amount.
    /// </summary>
    /// <param name="a">The first monetary amount to compare.</param>
    /// <param name="b">The second monetary amount to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="a"/> is greater than or equal to <paramref name="b"/>; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="DomainException">The currencies of <paramref name="a"/> and <paramref name="b"/> do not match.</exception>
    public static bool operator >=(Money a, Money b) => a.CompareTo(b) >= 0;

    /// <summary>
    /// Rounds the monetary amount to the specified number of decimal places using banker's rounding (to nearest even).
    /// </summary>
    /// <param name="decimals">The optional decimal places to round to (0–6). If omitted, uses the currency's standard decimal places.</param>
    /// <returns>A new <see cref="Money"/> instance with the rounded amount.</returns>
    /// <exception cref="DomainException">Currency is uninitialized, <paramref name="decimals"/> is out of [0, 6], or rounded amount exceeds maximum bounds.</exception>
    public Money Round(int? decimals = null)
    {
        EnsureInitialized();
        int targetDecimals = decimals ?? Currency.DecimalPlaces;
        DomainException.ThrowIf(targetDecimals < 0 || targetDecimals > 6, "Decimals must be between 0 and 6.");

        decimal rounded = Math.Round(Amount, targetDecimals, MidpointRounding.ToEven);
        if (rounded == 0m)
        {
            rounded = 0m;
        }

        DomainException.ThrowIf(Math.Abs(rounded) > MaxAbsoluteAmount, "Money amount is outside the supported range.");
        return new Money(rounded, Currency);
    }

    /// <summary>
    /// Rounds the monetary amount to the specified number of decimal places using commercial rounding (away from zero).
    /// </summary>
    /// <param name="decimals">The optional decimal places to round to (0–6). If omitted, uses the currency's standard decimal places.</param>
    /// <returns>A new <see cref="Money"/> instance with the rounded amount.</returns>
    /// <exception cref="DomainException">Currency is uninitialized, <paramref name="decimals"/> is out of [0, 6], or rounded amount exceeds maximum bounds.</exception>
    public Money RoundCommercial(int? decimals = null)
    {
        EnsureInitialized();
        int targetDecimals = decimals ?? Currency.DecimalPlaces;
        DomainException.ThrowIf(targetDecimals < 0 || targetDecimals > 6, "Decimals must be between 0 and 6.");

        decimal rounded = Math.Round(Amount, targetDecimals, MidpointRounding.AwayFromZero);
        if (rounded == 0m)
        {
            rounded = 0m;
        }

        DomainException.ThrowIf(Math.Abs(rounded) > MaxAbsoluteAmount, "Money amount is outside the supported range.");
        return new Money(rounded, Currency);
    }

    /// <summary>
    /// Rounds Dominican Peso (DOP) amounts to 2 decimal places using <see cref="MidpointRounding.AwayFromZero"/>
    /// per Dominican fiscal regulations (DGII), returning non-DOP amounts unchanged.
    /// </summary>
    /// <returns>A new <see cref="Money"/> instance rounded to 2 decimal places when denominated in DOP; otherwise, this instance.</returns>
    /// <exception cref="DomainException">Currency is uninitialized or rounded amount exceeds maximum bounds.</exception>
    public Money RoundDop()
    {
        EnsureInitialized();
        if (Currency != CurrencyCode.DOP)
        {
            return this;
        }

        decimal rounded = Math.Round(Amount, 2, MidpointRounding.AwayFromZero);
        if (rounded == 0m)
        {
            rounded = 0m;
        }

        DomainException.ThrowIf(Math.Abs(rounded) > MaxAbsoluteAmount, "Money amount is outside the supported range.");
        return new Money(rounded, Currency);
    }

    /// <summary>
    /// Adds two monetary amounts having the same currency.
    /// </summary>
    /// <remarks>
    /// Use <see cref="Add(Money)"/> for defensive workflows returning <see cref="Result{T}"/>.
    /// The <c>+</c> operator is designed for ergonomic expressions where invariants are assumed to hold;
    /// a currency mismatch is treated as an unrecoverable domain error throwing <see cref="DomainException"/>.
    /// </remarks>
    /// <param name="a">The first monetary amount.</param>
    /// <param name="b">The second monetary amount.</param>
    /// <returns>The resulting sum.</returns>
    /// <exception cref="DomainException">The currencies of <paramref name="a"/> and <paramref name="b"/> do not match.</exception>
    public static Money operator +(Money a, Money b)
    {
        var res = a.Add(b);
        if (res.IsFailure) throw new DomainException(res.Error.Description);
        return res.Value;
    }

    /// <summary>
    /// Subtracts the second monetary amount from the first when both have the same currency.
    /// </summary>
    /// <remarks>
    /// Use <see cref="Subtract(Money)"/> for defensive workflows returning <see cref="Result{T}"/>.
    /// The <c>-</c> operator is designed for ergonomic expressions where invariants are assumed to hold;
    /// a currency mismatch is treated as an unrecoverable domain error throwing <see cref="DomainException"/>.
    /// </remarks>
    /// <param name="a">The first monetary amount.</param>
    /// <param name="b">The second monetary amount to subtract.</param>
    /// <returns>The resulting difference.</returns>
    /// <exception cref="DomainException">The currencies of <paramref name="a"/> and <paramref name="b"/> do not match.</exception>
    public static Money operator -(Money a, Money b)
    {
        var res = a.Subtract(b);
        if (res.IsFailure) throw new DomainException(res.Error.Description);
        return res.Value;
    }

    /// <summary>
    /// Multiplies a monetary amount by a decimal scalar factor.
    /// </summary>
    /// <param name="a">The monetary amount.</param>
    /// <param name="b">The scalar multiplier.</param>
    /// <returns>The product rounded to the currency's standard decimal places.</returns>
    /// <exception cref="DomainException">Currency is uninitialized or resulting amount is outside the supported range.</exception>
    public static Money operator *(Money a, decimal b) => a.Multiply(b);

    /// <summary>
    /// Multiplies a decimal scalar factor by a monetary amount.
    /// </summary>
    /// <param name="a">The scalar multiplier.</param>
    /// <param name="b">The monetary amount.</param>
    /// <returns>The product rounded to the currency's standard decimal places.</returns>
    /// <exception cref="DomainException">Currency is uninitialized or resulting amount is outside the supported range.</exception>
    public static Money operator *(decimal a, Money b) => b.Multiply(a);

    /// <summary>
    /// Negates the specified monetary amount.
    /// </summary>
    /// <param name="a">The monetary amount to negate.</param>
    /// <returns>The negated monetary amount.</returns>
    /// <exception cref="DomainException">Currency is uninitialized.</exception>
    public static Money operator -(Money a) => a.Negate();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(Money other) =>
        DecimalsEqual(Amount, other.Amount) && Currency.Equals(other.Currency);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool DecimalsEqual(in decimal left, in decimal right)
    {
        ref readonly DecimalLayout a = ref Unsafe.As<decimal, DecimalLayout>(ref Unsafe.AsRef(in left));
        ref readonly DecimalLayout b = ref Unsafe.As<decimal, DecimalLayout>(ref Unsafe.AsRef(in right));
        if (a.Flags == b.Flags)
        {
            return a.Lo64 == b.Lo64 && a.Hi32 == b.Hi32;
        }

        return left == right;
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct DecimalLayout
    {
        public readonly int Flags;
        public readonly uint Hi32;
        public readonly ulong Lo64;
    }

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Amount, Currency);

    /// <inheritdoc/>
    public override string ToString() => ToString(null, null);

    /// <inheritdoc cref="IFormattable.ToString(string?, IFormatProvider?)"/>
    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        if (!IsInitialized)
        {
            return string.Empty;
        }

        int effectiveDecimals = Math.Max(Currency.DecimalPlaces, NumericValidation.GetEffectiveScale(Amount, 6));
        string numFormat = string.IsNullOrEmpty(format) ? GetDefaultNumberFormat(effectiveDecimals) : format!;
        string formattedAmount = Amount.ToString(numFormat, formatProvider ?? CultureInfo.InvariantCulture);
        return $"{formattedAmount} {Currency.Value}";
    }

    /// <summary>
    /// Formats the monetary amount using cultural currency symbols (<c>RD$</c> for DOP, <c>US$</c> for USD, <c>€</c> for EUR) and <see cref="CultureInfo.InvariantCulture"/>.
    /// </summary>
    /// <returns>A formatted currency string, or <see cref="string.Empty"/> if uninitialized.</returns>
    public string ToFormattedString() => ToFormattedString(null);

    /// <summary>
    /// Formats the monetary amount using cultural currency symbols (<c>RD$</c> for DOP, <c>US$</c> for USD, <c>€</c> for EUR) and the specified format provider (defaulting to <see cref="CultureInfo.InvariantCulture"/>).
    /// </summary>
    /// <param name="formatProvider">An optional format provider, defaulting to <see cref="CultureInfo.InvariantCulture"/>.</param>
    /// <returns>A formatted currency string, or <see cref="string.Empty"/> if uninitialized.</returns>
    public string ToFormattedString(IFormatProvider? formatProvider)
    {
        if (!IsInitialized)
        {
            return string.Empty;
        }

        string symbol = Currency.Value switch
        {
            "DOP" => "RD$",
            "USD" => "US$",
            "EUR" => "€",
            _ => Currency.Value
        };

        int effectiveDecimals = Math.Max(Currency.DecimalPlaces, NumericValidation.GetEffectiveScale(Amount, 6));
        string formattedAmount = Amount.ToString(GetDefaultNumberFormat(effectiveDecimals), formatProvider ?? CultureInfo.InvariantCulture);
        return $"{symbol} {formattedAmount}";
    }

    /// <summary>
    /// Attempts to format the value of the current monetary instance into the provided character span.
    /// </summary>
    /// <param name="destination">The span in which to write this instance's value formatted as a span of characters.</param>
    /// <param name="charsWritten">When this method returns, contains the number of characters that were written in <paramref name="destination"/>.</param>
    /// <param name="format">A span containing the characters that represent a standard or custom format string.</param>
    /// <param name="provider">An optional object that supplies culture-specific formatting information.</param>
    /// <returns><see langword="true"/> if the formatting was successful; otherwise, <see langword="false"/>.</returns>
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        if (!IsInitialized)
        {
            charsWritten = 0;
            return true;
        }

        int effectiveDecimals = Math.Max(Currency.DecimalPlaces, NumericValidation.GetEffectiveScale(Amount, 6));
        ReadOnlySpan<char> numFormat = format.IsEmpty
            ? GetDefaultNumberFormat(effectiveDecimals).AsSpan()
            : format;

        if (!Amount.TryFormat(destination, out int amountChars, numFormat, provider ?? CultureInfo.InvariantCulture))
        {
            charsWritten = 0;
            return false;
        }

        string currencyStr = Currency.Value;
        int needed = amountChars + 1 + currencyStr.Length;
        if (destination.Length < needed)
        {
            charsWritten = 0;
            return false;
        }

        destination[amountChars] = ' ';
        currencyStr.AsSpan().CopyTo(destination[(amountChars + 1)..]);
        charsWritten = needed;
        return true;
    }

    /// <summary>
    /// Parses a string into a <see cref="Money"/> instance.
    /// </summary>
    /// <param name="s">The string to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <returns>The parsed <see cref="Money"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> cannot be parsed as a valid monetary value.</exception>
    public static Money Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return TryParse(s.AsSpan(), provider, out var result)
            ? result
            : throw new FormatException($"Cannot parse '{s}' as Money.");
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="Money"/> instance.
    /// </summary>
    /// <param name="s">The string to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <param name="result">When this method returns, contains the parsed monetary instance if successful; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Money result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>
    /// Parses a span of characters into a <see cref="Money"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <returns>The parsed <see cref="Money"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> cannot be parsed as a valid monetary value.</exception>
    public static Money Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var result)
            ? result
            : throw new FormatException($"Cannot parse '{s.ToString()}' as Money.");

    /// <summary>
    /// Attempts to parse a span of characters into a <see cref="Money"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <param name="result">When this method returns, contains the parsed monetary instance if successful; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Money result)
    {
        result = default;
        ReadOnlySpan<char> trimmed = s.Trim();
        if (trimmed.IsEmpty)
        {
            return false;
        }

        int firstSpace = trimmed.IndexOf(' ');
        int lastSpace = trimmed.LastIndexOf(' ');

        if (firstSpace < 0)
        {
            return false;
        }

        // Case 1: "100.50 USD" -> amount at start, currency at end
        ReadOnlySpan<char> candidateAmount = trimmed[..lastSpace].Trim();
        ReadOnlySpan<char> candidateCurrency = trimmed[(lastSpace + 1)..].Trim();

        if (CurrencyCode.TryParse(candidateCurrency, provider, out var curr1) &&
            decimal.TryParse(candidateAmount, NumberStyles.Number | NumberStyles.AllowCurrencySymbol, provider ?? CultureInfo.InvariantCulture, out decimal amt1))
        {
            int scale1 = Math.Max(curr1.DecimalPlaces, NumericValidation.GetEffectiveScale(amt1, 7));
            var res = scale1 <= 6 ? Create(amt1, curr1, scale1) : Create(amt1, curr1);
            if (res.IsSuccess)
            {
                result = res.Value;
                return true;
            }
        }

        // Case 2: "USD 100.50" -> currency at start, amount at end
        candidateCurrency = trimmed[..firstSpace].Trim();
        candidateAmount = trimmed[(firstSpace + 1)..].Trim();

        if (CurrencyCode.TryParse(candidateCurrency, provider, out var curr2) &&
            decimal.TryParse(candidateAmount, NumberStyles.Number | NumberStyles.AllowCurrencySymbol, provider ?? CultureInfo.InvariantCulture, out decimal amt2))
        {
            int scale2 = Math.Max(curr2.DecimalPlaces, NumericValidation.GetEffectiveScale(amt2, 7));
            var res = scale2 <= 6 ? Create(amt2, curr2, scale2) : Create(amt2, curr2);
            if (res.IsSuccess)
            {
                result = res.Value;
                return true;
            }
        }

        return false;
    }

    private static string GetDefaultNumberFormat(int decimals) => decimals switch
    {
        0 => "N0",
        1 => "N1",
        2 => "N2",
        3 => "N3",
        4 => "N4",
        5 => "N5",
        6 => "N6",
        _ => "N2"
    };

    private void EnsureInitialized()
    {
        if (!Currency.IsInitialized)
        {
            throw new DomainException("Cannot operate on Money with uninitialized currency.");
        }
    }

    private void EnsureSameCurrency(Money other)
    {
        DomainException.ThrowIf(
            !Currency.IsInitialized || !other.Currency.IsInitialized,
            "Cannot operate on Money with uninitialized currency.");

        DomainException.ThrowIf(
            Currency != other.Currency,
            $"Cannot operate on Money with different currencies: '{Currency}' vs '{other.Currency}'.");
    }
}
