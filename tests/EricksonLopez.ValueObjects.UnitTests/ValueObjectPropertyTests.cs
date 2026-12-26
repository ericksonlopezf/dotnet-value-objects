// Copyright © Erickson Lopez. MIT License.
using System;
using System.Linq;
using AwesomeAssertions;
using FsCheck;
using FsCheck.Fluent;
using Xunit;

namespace EricksonLopez.ValueObjects.UnitTests;

/// <summary>
/// Property-based tests verifying algebraic laws, invariants, and mathematical guarantees across Value Objects.
/// </summary>
public sealed class ValueObjectPropertyTests
{
    private static readonly CurrencyCode Usd = CurrencyCode.USD;

    [Fact]
    public void Money_Addition_IsCommutative()
    {
        // For all a, b where sum does not overflow MaxAbsoluteAmount: a + b == b + a
        // Constructive decimal generation: scale <= 2 and bounded within 400T to prevent overflow on sum
        var moneyGen = ArbMap.Default.GeneratorFor<decimal>()
            .Select(x => Math.Round(x % 400_000_000_000_000m, 2))
            .ToArbitrary();

        var prop = Prop.ForAll(
            moneyGen,
            moneyGen,
            (a, b) =>
            {
                var m1 = Money.Create(a, Usd).Value;
                var m2 = Money.Create(b, Usd).Value;
                return (m1 + m2) == (m2 + m1);
            });

        Check.QuickThrowOnFailure(prop);
    }

    [Fact]
    public void Money_AdditiveIdentity_PreservesAmount()
    {
        // a + 0 == a and a - 0 == a
        var zero = Money.Zero(Usd);
        var moneyGen = ArbMap.Default.GeneratorFor<decimal>()
            .Select(x => Math.Round(x % 900_000_000_000_000m, 2))
            .ToArbitrary();

        var prop = Prop.ForAll(
            moneyGen,
            a =>
            {
                var m = Money.Create(a, Usd).Value;
                return (m + zero) == m && (m - zero) == m;
            });

        Check.QuickThrowOnFailure(prop);
    }

    [Fact]
    public void Money_AdditiveInverse_YieldsZero()
    {
        // a + (-a) == 0
        var zero = Money.Zero(Usd);
        var moneyGen = ArbMap.Default.GeneratorFor<decimal>()
            .Select(x => Math.Round(x % 900_000_000_000_000m, 2))
            .ToArbitrary();

        var prop = Prop.ForAll(
            moneyGen,
            a =>
            {
                var m = Money.Create(a, Usd).Value;
                var neg = m.Negate();
                return (m + neg) == zero;
            });

        Check.QuickThrowOnFailure(prop);
    }

    [Fact]
    public void Money_ProportionalAllocation_ConservesTotalSum()
    {
        // Sum of shares == original total amount (zero penny loss)
        // Constructive positive amount with scale <= 2 (0.02 to 99,999.99)
        var amountGen = Gen.Choose(2, 9_999_999)
            .Select(cents => (decimal)cents / 100m)
            .ToArbitrary();

        // Constructive non-empty ratio array of length 1..10 with values 1..100
        var ratiosGen = Gen.Choose(1, 10)
            .SelectMany(len => Gen.Choose(1, 100).ArrayOf(len))
            .ToArbitrary();

        var prop = Prop.ForAll(
            amountGen,
            ratiosGen,
            (amount, ratios) =>
            {
                var m = Money.Create(amount, Usd).Value;
                var shares = m.Allocate(ratios);
                decimal sumShares = shares.Sum(s => s.Amount);
                return sumShares == m.Amount;
            });

        Check.QuickThrowOnFailure(prop);
    }

    [Fact]
    public void Percentage_RoundTrip_PreservesValue()
    {
        // For all valid percentages, ToString -> Parse produces identical percentage
        // Constructive percentage generation: scale <= 4 between 0.0000% and 100.0000%
        var percentGen = Gen.Choose(0, 1_000_000)
            .Select(v => (decimal)v / 10_000m)
            .ToArbitrary();

        var prop = Prop.ForAll(
            percentGen,
            p =>
            {
                var original = Percentage.Create(p).Value;
                var parsed = Percentage.Parse(original.ToString());
                return original == parsed && original.Fraction == (p / 100m);
            });

        Check.QuickThrowOnFailure(prop);
    }

    [Fact]
    public void GeoCoordinate_Distance_IsSymmetricAndZeroForSelf()
    {
        // Distance(A, B) == Distance(B, A) and Distance(A, A) == 0
        // Constructive bounded coordinates without NaN or out-of-range discards
        var latGen = Gen.Choose(-850_000, 850_000).Select(x => (double)x / 10_000.0);
        var lonGen = Gen.Choose(-1_750_000, 1_750_000).Select(y => (double)y / 10_000.0);
        var coordGen = Gen.Zip(latGen, lonGen, (lat, lon) => Tuple.Create(lat, lon)).ToArbitrary();

        var prop = Prop.ForAll(coordGen, coordGen, (t1, t2) =>
        {
            var c1 = GeoCoordinate.Create(Math.Round(t1.Item1, 5), Math.Round(t1.Item2, 5)).Value;
            var c2 = GeoCoordinate.Create(Math.Round(t2.Item1, 5), Math.Round(t2.Item2, 5)).Value;

            double d1 = c1.DistanceToKilometers(c2);
            double d2 = c2.DistanceToKilometers(c1);
            double selfDist = c1.DistanceToKilometers(c1);

            return Math.Abs(d1 - d2) < 0.0001 && selfDist == 0.0;
        });

        Check.QuickThrowOnFailure(prop);
    }

    [Fact]
    public void StringPipeline_UnicodeFormC_IsIdempotent()
    {
        // f(f(s)) == f(s)
        // Constructive non-control string generation of length 1..40 including international characters
        var charGen = Gen.Elements(
            "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 -_.,áéíóúñÁÉÍÓÚÑüÜçÇ"
            .ToCharArray());

        var stringGen = Gen.Choose(1, 40)
            .SelectMany(len => charGen.ArrayOf(len))
            .Select(chars => new string(chars))
            .ToArbitrary();

        var prop = Prop.ForAll(stringGen, s =>
        {
            var r1 = StringPipeline.RequiredString(s, "TestField", 1, 100);
            if (r1.IsFailure) return true;

            var r2 = StringPipeline.RequiredString(r1.Value, "TestField", 1, 100);
            return r2.IsSuccess && r1.Value == r2.Value;
        });

        Check.QuickThrowOnFailure(prop);
    }
}
