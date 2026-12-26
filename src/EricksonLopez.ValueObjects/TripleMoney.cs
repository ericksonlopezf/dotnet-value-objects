// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents a multi-currency monetary triplet containing Local Currency (LC), Foreign Currency (FC),
/// and System/Consolidation Currency (SC) amounts for international multi-company accounting.
/// </summary>
public readonly record struct TripleMoney : IValueObject<TripleMoney>
{
    /// <summary>
    /// Gets the amount denominated in Local Currency (e.g., DOP).
    /// </summary>
    public Money LocalCurrency { get; }

    /// <summary>
    /// Gets the amount denominated in Foreign/Transaction Currency (e.g., USD, EUR).
    /// </summary>
    public Money ForeignCurrency { get; }

    /// <summary>
    /// Gets the amount denominated in System/Consolidation Currency.
    /// </summary>
    public Money SystemCurrency { get; }

    /// <summary>
    /// Gets a value indicating whether all three monetary components are initialized.
    /// </summary>
    public bool IsInitialized =>
        LocalCurrency.IsInitialized &&
        ForeignCurrency.IsInitialized &&
        SystemCurrency.IsInitialized;

    /// <summary>
    /// Gets a value indicating whether this instance is uninitialized (<c>default(TripleMoney)</c>).
    /// </summary>
    public bool IsEmpty => !IsInitialized;

    private TripleMoney(Money localCurrency, Money foreignCurrency, Money systemCurrency)
    {
        LocalCurrency = localCurrency;
        ForeignCurrency = foreignCurrency;
        SystemCurrency = systemCurrency;
    }

    /// <summary>
    /// Creates a validated <see cref="TripleMoney"/> instance from its three monetary components.
    /// </summary>
    /// <param name="localCurrency">The Local Currency monetary amount.</param>
    /// <param name="foreignCurrency">The Foreign Currency monetary amount.</param>
    /// <param name="systemCurrency">The System Currency monetary amount.</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the created <see cref="TripleMoney"/>, or a validation failure.</returns>
    public static Result<TripleMoney> Create(
        Money localCurrency,
        Money foreignCurrency,
        Money systemCurrency)
    {
        if (!localCurrency.IsInitialized || !foreignCurrency.IsInitialized || !systemCurrency.IsInitialized)
        {
            return Result<TripleMoney>.Failure(Error.Validation(
                "TripleMoney.UninitializedComponent",
                "All three monetary components (LC, FC, SC) must have initialized currencies."));
        }

        return Result<TripleMoney>.Success(
            new TripleMoney(localCurrency, foreignCurrency, systemCurrency));
    }

    /// <summary>
    /// Creates a validated <see cref="TripleMoney"/> triplet from a transaction amount and the governing exchange rates to Local and System currencies.
    /// </summary>
    /// <param name="foreignAmount">The transaction amount in Foreign Currency (FC).</param>
    /// <param name="foreignToLocalRate">The exchange rate from Foreign Currency to Local Currency (or <see langword="null"/> when FC equals LC).</param>
    /// <param name="foreignToSystemRate">The exchange rate from Foreign Currency to System Currency (or <see langword="null"/> when FC equals SC).</param>
    /// <returns>A <see cref="Result{TripleMoney}"/> containing the coherent multi-currency triplet or a validation error.</returns>
    public static Result<TripleMoney> FromTransaction(
        Money foreignAmount,
        ExchangeRate? foreignToLocalRate,
        ExchangeRate? foreignToSystemRate)
    {
        if (!foreignAmount.IsInitialized)
        {
            return Result<TripleMoney>.Failure(Error.Validation(
                "TripleMoney.UninitializedComponent",
                "Foreign transaction amount must have an initialized currency."));
        }

        Money localAmount;
        if (foreignToLocalRate.HasValue)
        {
            var lcResult = foreignToLocalRate.Value.Convert(foreignAmount);
            if (lcResult.IsFailure)
            {
                return Result<TripleMoney>.Failure(lcResult.Error);
            }

            localAmount = lcResult.Value;
        }
        else
        {
            localAmount = foreignAmount;
        }

        Money systemAmount;
        if (foreignToSystemRate.HasValue)
        {
            var scResult = foreignToSystemRate.Value.Convert(foreignAmount);
            if (scResult.IsFailure)
            {
                return Result<TripleMoney>.Failure(scResult.Error);
            }

            systemAmount = scResult.Value;
        }
        else
        {
            systemAmount = foreignAmount;
        }

        return Create(localAmount, foreignAmount, systemAmount);
    }

    /// <summary>
    /// Reconstitutes a validated <see cref="TripleMoney"/> instance from six persisted database columns (3 amounts + 3 ISO currency codes).
    /// </summary>
    /// <param name="lcAmount">The Local Currency numeric amount.</param>
    /// <param name="lcCurrency">The Local Currency ISO 4217 code.</param>
    /// <param name="fcAmount">The Foreign Currency numeric amount.</param>
    /// <param name="fcCurrency">The Foreign Currency ISO 4217 code.</param>
    /// <param name="scAmount">The System Currency numeric amount.</param>
    /// <param name="scCurrency">The System Currency ISO 4217 code.</param>
    /// <returns>The reconstituted <see cref="TripleMoney"/> instance.</returns>
    /// <exception cref="DomainException">Any persisted currency code, decimal scale, or monetary amount violates domain invariants.</exception>
    public static TripleMoney Reconstitute(
        decimal lcAmount, string lcCurrency,
        decimal fcAmount, string fcCurrency,
        decimal scAmount, string scCurrency)
    {
        Money lc = ReconstituteComponent(lcAmount, lcCurrency, "LC");
        Money fc = ReconstituteComponent(fcAmount, fcCurrency, "FC");
        Money sc = ReconstituteComponent(scAmount, scCurrency, "SC");
        return new TripleMoney(lc, fc, sc);
    }

    /// <summary>
    /// Creates a zero-valued <see cref="TripleMoney"/> instance for the three specified currencies.
    /// </summary>
    /// <param name="lc">The Local Currency code.</param>
    /// <param name="fc">The Foreign Currency code.</param>
    /// <param name="sc">The System Currency code.</param>
    /// <returns>A zero-valued <see cref="TripleMoney"/> instance.</returns>
    /// <exception cref="DomainException">Any provided <see cref="CurrencyCode"/> is uninitialized.</exception>
    public static TripleMoney Zero(CurrencyCode lc, CurrencyCode fc, CurrencyCode sc) =>
        new(Money.Zero(lc), Money.Zero(fc), Money.Zero(sc));

    /// <summary>
    /// Attempts to add another <see cref="TripleMoney"/> instance component-wise without throwing exceptions.
    /// </summary>
    /// <param name="other">The other <see cref="TripleMoney"/> to add.</param>
    /// <param name="result">When this method returns, contains the component-wise sum if currencies match and remain within bounds; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if component-wise addition succeeded; otherwise, <see langword="false"/>.</returns>
    public bool TryAdd(TripleMoney other, out TripleMoney result)
    {
        var addResult = TryAdd(other);
        if (addResult.IsSuccess)
        {
            result = addResult.Value;
            return true;
        }

        result = default;
        return false;
    }

    /// <summary>
    /// Attempts to add another <see cref="TripleMoney"/> instance component-wise using monadic error handling.
    /// </summary>
    /// <param name="other">The other <see cref="TripleMoney"/> to add.</param>
    /// <returns>A <see cref="Result{TripleMoney}"/> containing the component-wise sum, or a validation failure if uninitialized, mismatched, or out of range.</returns>
    public Result<TripleMoney> TryAdd(TripleMoney other)
    {
        if (!IsInitialized || !other.IsInitialized)
        {
            return Result<TripleMoney>.Failure(Error.Validation(
                "TripleMoney.UninitializedComponent",
                "Cannot add uninitialized TripleMoney instances."));
        }

        var lcSum = LocalCurrency.Add(other.LocalCurrency);
        if (lcSum.IsFailure)
        {
            return Result<TripleMoney>.Failure(lcSum.Error);
        }

        var fcSum = ForeignCurrency.Add(other.ForeignCurrency);
        if (fcSum.IsFailure)
        {
            return Result<TripleMoney>.Failure(fcSum.Error);
        }

        var scSum = SystemCurrency.Add(other.SystemCurrency);
        if (scSum.IsFailure)
        {
            return Result<TripleMoney>.Failure(scSum.Error);
        }

        return Result<TripleMoney>.Success(new TripleMoney(lcSum.Value, fcSum.Value, scSum.Value));
    }

    /// <summary>
    /// Adds another <see cref="TripleMoney"/> instance to this instance component-wise.
    /// </summary>
    /// <param name="other">The other <see cref="TripleMoney"/> to add.</param>
    /// <returns>The component-wise sum.</returns>
    /// <exception cref="DomainException">Either instance is uninitialized, component currencies mismatch, or the sum exceeds supported bounds.</exception>
    public TripleMoney Add(TripleMoney other)
    {
        EnsureInitialized();
        other.EnsureInitialized();

        var sumResult = TryAdd(other);
        if (sumResult.IsFailure)
        {
            throw new DomainException(sumResult.Error.Description);
        }

        return sumResult.Value;
    }

    /// <inheritdoc/>
    public override string ToString() =>
        IsInitialized
            ? $"LC={LocalCurrency} / FC={ForeignCurrency} / SC={SystemCurrency}"
            : string.Empty;

    private static Money ReconstituteComponent(decimal amount, string currency, string label)
    {
        var currencyResult = CurrencyCode.Create(currency);
        if (currencyResult.IsFailure)
        {
            throw new DomainException($"Invalid {label} currency in TripleMoney.Reconstitute: {currencyResult.Error.Description}");
        }

        CurrencyCode code = currencyResult.Value;
        int scale = NumericValidation.GetEffectiveScale(amount, 7);
        if (scale > 6)
        {
            throw new DomainException($"Invalid {label} amount in TripleMoney.Reconstitute: Money amount supports at most 6 decimal places.");
        }

        int targetDecimals = Math.Max(code.DecimalPlaces, scale);
        var moneyResult = Money.Create(amount, code, targetDecimals);
        if (moneyResult.IsFailure)
        {
            throw new DomainException($"Invalid {label} amount in TripleMoney.Reconstitute: {moneyResult.Error.Description}");
        }

        return moneyResult.Value;
    }

    private void EnsureInitialized()
    {
        if (!IsInitialized)
        {
            throw new DomainException("Cannot operate on an uninitialized TripleMoney instance.");
        }
    }
}
