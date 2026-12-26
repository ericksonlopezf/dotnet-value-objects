// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.ValueObjects;
using Xunit;

namespace EricksonLopez.ValueObjects.UnitTests;

/// <summary>
/// Deterministically seeded property-based tests ensuring algebraic and conservation invariants of <see cref="Money"/>.
/// </summary>
public sealed class MoneyPropertyTests
{
    private const int Iterations = 5_000;
    private const int DeterministicSeed = 20260320;

    [Fact]
    public void Addition_IsCommutative()
    {
        var rng = new Random(DeterministicSeed);
        for (int i = 0; i < Iterations; i++)
        {
            var a = GenerateRandomMoney(rng);
            var b = GenerateRandomMoney(rng, a.Currency);

            if (IsOverflow(a.Amount, b.Amount, true)) continue;

            Assert.Equal(a + b, b + a);
        }
    }

    [Fact]
    public void Addition_And_Subtraction_Are_Inverses()
    {
        var rng = new Random(DeterministicSeed + 1);
        for (int i = 0; i < Iterations; i++)
        {
            var a = GenerateRandomMoney(rng);
            var b = GenerateRandomMoney(rng, a.Currency);

            if (IsOverflow(a.Amount, b.Amount, true)) continue;

            var sum = a + b;

            if (IsOverflow(sum.Amount, b.Amount, false)) continue;

            Assert.Equal(a, sum - b);
        }
    }

    [Fact]
    public void Multiplication_By_One_Is_Identity()
    {
        var rng = new Random(DeterministicSeed + 2);
        for (int i = 0; i < Iterations; i++)
        {
            var a = GenerateRandomMoney(rng);
            var result = a.TryMultiply(1m);

            Assert.True(result.IsSuccess);
            Assert.Equal(a, result.Value);
        }
    }

    [Fact]
    public void Multiplication_By_Zero_Is_Zero()
    {
        var rng = new Random(DeterministicSeed + 3);
        for (int i = 0; i < Iterations; i++)
        {
            var a = GenerateRandomMoney(rng);
            var result = a.TryMultiply(0m);

            Assert.True(result.IsSuccess);
            Assert.Equal(0m, result.Value.Amount);
        }
    }

    [Fact]
    public void Allocation_Conserves_TotalAmount_AcrossIsoAndSubCentScales()
    {
        var rng = new Random(DeterministicSeed + 4);
        for (int i = 0; i < 2_500; i++)
        {
            int? customDecimals = (i % 5 == 0) ? rng.Next(0, 7) : null;
            var total = GenerateRandomMoney(rng, customDecimals: customDecimals);

            int[] ratios = new int[rng.Next(1, 32)];
            long sum = 0;
            for (int j = 0; j < ratios.Length; j++)
            {
                ratios[j] = rng.Next(1, 1000);
                sum += ratios[j];
            }

            if (sum > int.MaxValue) continue;

            var allocated = total.Allocate(ratios);

            decimal allocatedSum = 0m;
            foreach (var m in allocated)
            {
                allocatedSum += m.Amount;
            }

            Assert.Equal(total.Amount, allocatedSum);
        }
    }

    private static bool IsOverflow(decimal a, decimal b, bool addition)
    {
        try
        {
            if (addition) _ = a + b;
            else _ = a - b;
            return false;
        }
        catch (OverflowException)
        {
            return true;
        }
    }

    private static Money GenerateRandomMoney(Random random, CurrencyCode? forceCurrency = null, int? customDecimals = null)
    {
        CurrencyCode[] currencies = [CurrencyCode.USD, CurrencyCode.EUR, CurrencyCode.GBP, CurrencyCode.DOP, CurrencyCode.JPY, CurrencyCode.BHD, CurrencyCode.CLF];
        CurrencyCode currency = forceCurrency ?? currencies[random.Next(currencies.Length)];

        int scale = customDecimals ?? currency.DecimalPlaces;
        decimal amount = Math.Round((decimal)(random.NextDouble() * 2_000_000.0 - 1_000_000.0), scale);

        return customDecimals.HasValue
            ? Money.Create(amount, currency, scale).Value
            : Money.Create(amount, currency).Value;
    }
}
