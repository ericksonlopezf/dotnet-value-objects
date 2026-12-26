// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using FsCheck;
using FsCheck.Fluent;

namespace EricksonLopez.ValueObjects.Testing.Arbitraries;

/// <summary>
/// Provides non-exhausting FsCheck <see cref="Arbitrary{Money}"/> generators and deterministic shrinkers
/// covering zero, negative sub-unit values, positive sub-unit values, and full 0–6 decimal scales across ISO 4217 currencies.
/// </summary>
public static class MoneyArbitrary
{
    private static readonly CurrencyCode[] RepresentativeCurrencies =
    [
        CurrencyCode.DOP,
        CurrencyCode.USD,
        CurrencyCode.EUR,
        CurrencyCode.JPY,
        CurrencyCode.CLP,
        CurrencyCode.BHD,
        CurrencyCode.CLF,
        CurrencyCode.MXN,
        CurrencyCode.COP,
        CurrencyCode.PEN,
        CurrencyCode.ARS
    ];

    private static readonly long[] PowersOfTen =
    [
        1L,
        10L,
        100L,
        1_000L,
        10_000L,
        100_000L,
        1_000_000L
    ];

    /// <summary>
    /// Generates valid <see cref="Money"/> values in the specified currency (defaults to <see cref="CurrencyCode.DOP"/>)
    /// and decimal precision (defaults to the currency's ISO 4217 minor unit scale when <paramref name="decimals"/> is negative).
    /// </summary>
    /// <param name="currency">Target ISO 4217 currency (defaults to <see cref="CurrencyCode.DOP"/> when uninitialized).</param>
    /// <param name="decimals">Decimal rounding places (0–6, or <c>-1</c> to use <paramref name="currency"/>'s <see cref="CurrencyCode.DecimalPlaces"/>).</param>
    /// <returns>An FsCheck <see cref="Arbitrary{Money}"/> generator with shrinking support.</returns>
    public static Arbitrary<Money> Generate(CurrencyCode currency = default, int decimals = -1)
    {
        CurrencyCode effectiveCurrency = currency.IsInitialized ? currency : CurrencyCode.DOP;
        int effectiveDecimals = decimals < 0 ? effectiveCurrency.DecimalPlaces : Math.Clamp(decimals, 0, 6);
        long scaleFactor = PowersOfTen[effectiveDecimals];

        Gen<Money> zeroGen = Gen.Constant(Money.Zero(effectiveCurrency));

        Gen<Money> subUnitGen = Gen.Choose(1, 99)
            .Zip(Gen.Elements(-1m, 1m))
            .Select(tuple =>
            {
                decimal amount = tuple.Item2 * (tuple.Item1 / (decimal)scaleFactor);
                return Money.Create(amount, effectiveCurrency, effectiveDecimals).Value;
            });

        Gen<Money> standardGen = Gen.Choose(100, 1_000_000_000)
            .Zip(Gen.Elements(-1m, 1m))
            .Select(tuple =>
            {
                decimal amount = tuple.Item2 * (tuple.Item1 / (decimal)scaleFactor);
                return Money.Create(amount, effectiveCurrency, effectiveDecimals).Value;
            });

        Gen<Money> gen = Gen.Frequency(
            (10, zeroGen),
            (15, subUnitGen),
            (75, standardGen));

        return Arb.From(gen, value => ShrinkMoney(value, effectiveDecimals));
    }

    /// <summary>
    /// Generates valid <see cref="Money"/> instances across representative 0-, 2-, 3-, and 4-decimal ISO 4217 currencies.
    /// </summary>
    /// <returns>An FsCheck <see cref="Arbitrary{Money}"/> spanning multiple currencies.</returns>
    public static Arbitrary<Money> GenerateMultiCurrency()
    {
        Gen<Money> gen = Gen.Elements(RepresentativeCurrencies)
            .SelectMany(static c => Generate(c, c.DecimalPlaces).Generator);

        return Arb.From(gen, static value => ShrinkMoney(value, value.Currency.DecimalPlaces));
    }

    private static IEnumerable<Money> ShrinkMoney(Money current, int decimals)
    {
        if (!current.IsInitialized || current.Amount == 0m)
        {
            yield break;
        }

        yield return Money.Zero(current.Currency);

        if (decimal.IsNegative(current.Amount))
        {
            yield return Money.Create(-current.Amount, current.Currency, decimals).Value;
        }

        decimal truncated = Math.Truncate(current.Amount);
        if (truncated != current.Amount && truncated != 0m)
        {
            yield return Money.Create(truncated, current.Currency, decimals).Value;
        }

        decimal halved = Math.Round(current.Amount / 2m, decimals, MidpointRounding.AwayFromZero);
        if (halved != current.Amount && halved != 0m)
        {
            yield return Money.Create(halved, current.Currency, decimals).Value;
        }
    }
}
