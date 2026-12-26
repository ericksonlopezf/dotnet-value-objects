// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents an exchange rate between two ISO 4217 currencies.
/// </summary>
/// <remarks>
/// Does not encapsulate temporal validity; temporal context should be managed by the aggregate or repository.
/// </remarks>
public readonly record struct ExchangeRate :
    IValueObject<ExchangeRate>,
    IComparable<ExchangeRate>,
    IComparable
{
    private const decimal MaxRate = 1_000_000_000_000_000_000m;

    /// <summary>
    /// Gets the source ISO 4217 currency code.
    /// </summary>
    public CurrencyCode FromCurrency { get; }

    /// <summary>
    /// Gets the target ISO 4217 currency code.
    /// </summary>
    public CurrencyCode ToCurrency { get; }

    /// <summary>
    /// Gets the numerical exchange conversion rate from source to target currency.
    /// </summary>
    public decimal Rate { get; }

    /// <summary>
    /// Gets a value indicating whether this <see cref="ExchangeRate"/> instance was initialized through a factory rather than <c>default(ExchangeRate)</c>.
    /// </summary>
    public bool IsInitialized => Rate > 0m && FromCurrency.IsInitialized && ToCurrency.IsInitialized;

    /// <summary>
    /// Gets a value indicating whether this <see cref="ExchangeRate"/> instance is uninitialized (<c>default(ExchangeRate)</c>).
    /// </summary>
    public bool IsEmpty => !IsInitialized;

    private ExchangeRate(CurrencyCode fromCurrency, CurrencyCode toCurrency, decimal rate)
    {
        FromCurrency = fromCurrency;
        ToCurrency = toCurrency;
        Rate = rate == 0m ? 0m : rate;
    }

    /// <summary>
    /// Creates a validated <see cref="ExchangeRate"/> instance between two distinct currencies.
    /// </summary>
    /// <param name="fromCurrency">The source currency code.</param>
    /// <param name="toCurrency">The target currency code.</param>
    /// <param name="rate">The positive exchange rate factor.</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the validated exchange rate, or a validation failure.</returns>
    public static Result<ExchangeRate> Create(CurrencyCode fromCurrency, CurrencyCode toCurrency, decimal rate)
    {
        if (!fromCurrency.IsInitialized || !toCurrency.IsInitialized)
        {
            return Result<ExchangeRate>.Failure(Error.Validation(
                "ExchangeRate.UninitializedCurrency", "Exchange rate currencies must be initialized."));
        }

        if (fromCurrency == toCurrency)
        {
            return Result<ExchangeRate>.Failure(Error.Validation(
                "ExchangeRate.SameCurrency", "Exchange rate must convert between different currencies."));
        }

        if (rate <= 0m)
        {
            return Result<ExchangeRate>.Failure(Error.Validation(
                "ExchangeRate.NonPositive", "Exchange rate must be greater than zero."));
        }

        if (rate > MaxRate)
        {
            return Result<ExchangeRate>.Failure(Error.Validation(
                "ExchangeRate.OutOfRange", "Exchange rate exceeds the maximum supported value."));
        }

        if (!NumericValidation.IsScaleAtMost(rate, 12))
        {
            return Result<ExchangeRate>.Failure(Error.Validation(
                "ExchangeRate.TooManyDecimals", "Exchange rate supports at most 12 decimal places."));
        }

        return Result<ExchangeRate>.Success(new ExchangeRate(fromCurrency, toCurrency, rate));
    }

    /// <summary>
    /// Converts a <see cref="Money"/> amount from the source currency to the target currency,
    /// applying banker's rounding to the target currency's standard decimal places.
    /// </summary>
    /// <param name="amount">The monetary amount in the source currency to convert.</param>
    /// <returns>A successful <see cref="Result{Money}"/> containing the converted amount, or a validation failure.</returns>
    public Result<Money> Convert(Money amount)
    {
        if (!IsInitialized)
        {
            return Result<Money>.Failure(Error.Validation(
                "ExchangeRate.Uninitialized", "Cannot convert using an uninitialized exchange rate."));
        }

        return Convert(amount, ToCurrency.DecimalPlaces);
    }

    /// <summary>
    /// Converts a <see cref="Money"/> amount from the source currency to the target currency,
    /// applying banker's rounding to the specified target decimal scale.
    /// </summary>
    /// <param name="amount">The monetary amount in the source currency to convert.</param>
    /// <param name="decimals">The decimal scale override for the target monetary amount (between 0 and 6).</param>
    /// <returns>A successful <see cref="Result{Money}"/> containing the converted amount in the target currency, or a validation failure.</returns>
    public Result<Money> Convert(Money amount, int decimals)
    {
        if (!IsInitialized)
        {
            return Result<Money>.Failure(Error.Validation(
                "ExchangeRate.Uninitialized", "Cannot convert using an uninitialized exchange rate."));
        }

        if (!amount.IsInitialized)
        {
            return Result<Money>.Failure(Error.Validation(
                "Money.UninitializedCurrency", "Cannot operate on Money with uninitialized currency."));
        }

        if (decimals is < 0 or > 6)
        {
            return Result<Money>.Failure(Error.Validation(
                "ExchangeRate.InvalidDecimals", "Target decimal places must be between 0 and 6."));
        }

        if (amount.Currency != FromCurrency)
        {
            return Result<Money>.Failure(Error.Validation(
                "ExchangeRate.CurrencyMismatch",
                $"Cannot convert {amount.Currency} using an exchange rate for {FromCurrency}."));
        }

        try
        {
            decimal rounded = Math.Round(amount.Amount * Rate, decimals, MidpointRounding.ToEven);
            if (rounded == 0m)
            {
                rounded = 0m;
            }

            return Money.Create(rounded, ToCurrency, decimals);
        }
        catch (OverflowException)
        {
            return Result<Money>.Failure(Error.Validation(
                "Money.AmountOutOfRange", "Money amount is outside the supported range."));
        }
    }

    /// <summary>
    /// Calculates the inverse exchange rate converting from the target currency back to the source currency.
    /// </summary>
    /// <returns>A successful <see cref="Result{T}"/> containing the inverted exchange rate, or a failure if uninitialized or out of range.</returns>
    public Result<ExchangeRate> Inverse()
    {
        if (!IsInitialized)
        {
            return Result<ExchangeRate>.Failure(Error.Validation(
                "ExchangeRate.Uninitialized", "Cannot invert an uninitialized exchange rate."));
        }

        if (Rate <= 0m)
        {
            return Result<ExchangeRate>.Failure(Error.Validation(
                "ExchangeRate.InvalidRate", "Cannot invert an exchange rate with a zero or negative rate."));
        }

        try
        {
            decimal rawInverse = 1m / Rate;
            if (rawInverse > MaxRate)
            {
                return Result<ExchangeRate>.Failure(Error.Validation(
                    "ExchangeRate.OutOfRange", "Inverted exchange rate exceeds the maximum supported value."));
            }

            decimal inverseRate = Math.Round(rawInverse, 12, MidpointRounding.ToEven);
            if (inverseRate <= 0m || inverseRate > MaxRate)
            {
                return Result<ExchangeRate>.Failure(Error.Validation(
                    "ExchangeRate.OutOfRange", "Inverted exchange rate underflows or exceeds supported 12-decimal precision."));
            }

            return Create(ToCurrency, FromCurrency, inverseRate);
        }
        catch (OverflowException)
        {
            return Result<ExchangeRate>.Failure(Error.Validation(
                "ExchangeRate.OutOfRange", "Inverted exchange rate exceeds the maximum supported value."));
        }
    }

    /// <summary>
    /// Compares this exchange rate with another exchange rate by currency pair and rate magnitude.
    /// </summary>
    /// <param name="other">The other exchange rate to compare against.</param>
    /// <returns>A value indicating the relative order of the exchange rates.</returns>
    public int CompareTo(ExchangeRate other)
    {
        if (!IsInitialized)
        {
            return other.IsInitialized ? -1 : 0;
        }

        if (!other.IsInitialized)
        {
            return 1;
        }

        int fromCmp = FromCurrency.CompareTo(other.FromCurrency);
        if (fromCmp != 0)
        {
            return fromCmp;
        }

        int toCmp = ToCurrency.CompareTo(other.ToCurrency);
        if (toCmp != 0)
        {
            return toCmp;
        }

        return Rate.CompareTo(other.Rate);
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not of type <see cref="ExchangeRate"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is ExchangeRate other
            ? CompareTo(other)
            : throw new ArgumentException("Object is not an ExchangeRate.", nameof(obj));
    }

    /// <summary>Determines whether <paramref name="left"/> precedes <paramref name="right"/>.</summary>
    /// <param name="left">The first exchange rate to compare.</param>
    /// <param name="right">The second exchange rate to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(ExchangeRate left, ExchangeRate right) => left.CompareTo(right) < 0;

    /// <summary>Determines whether <paramref name="left"/> precedes or equals <paramref name="right"/>.</summary>
    /// <param name="left">The first exchange rate to compare.</param>
    /// <param name="right">The second exchange rate to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(ExchangeRate left, ExchangeRate right) => left.CompareTo(right) <= 0;

    /// <summary>Determines whether <paramref name="left"/> follows <paramref name="right"/>.</summary>
    /// <param name="left">The first exchange rate to compare.</param>
    /// <param name="right">The second exchange rate to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(ExchangeRate left, ExchangeRate right) => left.CompareTo(right) > 0;

    /// <summary>Determines whether <paramref name="left"/> follows or equals <paramref name="right"/>.</summary>
    /// <param name="left">The first exchange rate to compare.</param>
    /// <param name="right">The second exchange rate to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(ExchangeRate left, ExchangeRate right) => left.CompareTo(right) >= 0;

    /// <inheritdoc/>
    public override string ToString() =>
        IsInitialized
            ? $"{FromCurrency}/{ToCurrency} = {Rate.ToString(CultureInfo.InvariantCulture)}"
            : string.Empty;
}
