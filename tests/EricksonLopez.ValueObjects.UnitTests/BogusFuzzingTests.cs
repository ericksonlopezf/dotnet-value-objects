// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using System.Linq;
using AwesomeAssertions;
using Bogus;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;
using Xunit;

namespace EricksonLopez.ValueObjects.UnitTests;

/// <summary>
/// Empirical Fuzzing and Algebraic Law Test Suite using Bogus.
/// Validates crash resilience across hostile inputs (Unicode, control chars, boundaries)
/// and verifies formal mathematical laws: Reflexivity, Symmetry, Transitivity, Roundtrip, and Allocation Conservation.
/// </summary>
public sealed class BogusFuzzingTests
{
    private readonly Faker _faker = new("en") { Random = new Randomizer(20260320) };

    [Fact]
    public void Email_BogusFuzzing_CrashResilienceAgainstHostileInputs()
    {
        // Generate hostile payload inputs: ultra-long, nulls, random Unicode, control codes, homoglyphs
        for (int i = 0; i < 1000; i++)
        {
            string hostileInput = i switch
            {
                0 => string.Empty,
                1 => "   ",
                2 => "\0\t\r\n",
                3 => new string('a', 5000), // LOH / buffer boundary
                4 => "user@\u200Bdomain.com", // Zero-width space
                5 => "user\uFEFF@test.com", // Byte order mark
                6 => "admin\u202E@moc.elpmaxe", // Right-to-left override
                7 => "\uD83D\uDE00@smile.com", // Emoji surrogate pair
                _ => _faker.Random.AlphaNumeric(_faker.Random.Int(0, 300))
            };

            // Evaluation: Method must never throw unhandled runtime panics (NullReference, IndexOutOfRange, StackOverflow)
            Action act = () =>
            {
                var result = Email.Create(hostileInput);
                if (result.IsSuccess)
                {
                    result.Value.Value.Should().NotBeNullOrWhiteSpace();
                }
            };

            act.Should().NotThrow<NullReferenceException>();
            act.Should().NotThrow<IndexOutOfRangeException>();
            act.Should().NotThrow<StackOverflowException>();
        }
    }

    [Fact]
    public void Money_AlgebraicLaws_ReflexivitySymmetryTransitivityAndAllocation()
    {
        var testCurrencies = new[] { CurrencyCode.USD, CurrencyCode.EUR, CurrencyCode.GBP, CurrencyCode.DOP };

        for (int i = 0; i < 500; i++)
        {
            decimal amtA = Math.Round(_faker.Random.Decimal(0.01m, 100_000m), 2);
            decimal amtB = Math.Round(_faker.Random.Decimal(0.01m, 100_000m), 2);
            decimal amtC = Math.Round(_faker.Random.Decimal(0.01m, 100_000m), 2);

            var curr = _faker.PickRandom(testCurrencies);

            var a = Money.Create(amtA, curr).Value;
            var aTwin = Money.Create(amtA, curr).Value;
            var b = Money.Create(amtB, curr).Value;
            var c = Money.Create(amtC, curr).Value;

            // 1. Reflexivity: x == x
            var copyOfA = a;
            (a == copyOfA).Should().BeTrue();
            a.Equals(a).Should().BeTrue();

            // 2. Symmetry: (x == y) == (y == x)
            (a == aTwin).Should().Be(aTwin == a);
            (a == b).Should().Be(b == a);

            // 3. Transitivity: (x == y && y == z) => x == z
            var aTriplet = Money.Create(amtA, curr).Value;
            if (a == aTwin && aTwin == aTriplet)
            {
                (a == aTriplet).Should().BeTrue();
            }

            // 4. Fowler Allocation Conservation: Sum(Allocate(n)) == OriginalAmount
            int ratioCount = _faker.Random.Int(2, 12);
            int[] ratios = Enumerable.Range(0, ratioCount).Select(_ => _faker.Random.Int(1, 50)).ToArray();
            var allocated = a.Allocate(ratios);
            allocated.Sum(p => p.Amount).Should().Be(a.Amount, "sum of allocated shares must strictly conserve original amount without penny loss");

            // 5. Monoid identity: a + 0 == a
            var zero = Money.Zero(curr);
            (a + zero).Should().Be(a);
            (a - zero).Should().Be(a);
        }
    }

    [Fact]
    public void ValueObjects_RoundtripParsing_ToStringThenParse_YieldsIdenticalValue()
    {
        for (int i = 0; i < 300; i++)
        {
            // Percentage roundtrip
            decimal pctVal = Math.Round(_faker.Random.Decimal(0m, 100m), 2);
            var pct = Percentage.Create(pctVal).Value;
            string pctStr = pct.ToString();
            var parsedPct = Percentage.Parse(pctStr, CultureInfo.InvariantCulture);
            parsedPct.Should().Be(pct);

            // Quantity roundtrip
            int qtyVal = _faker.Random.Int(1, 1_000_000);
            var qty = Quantity.Create(qtyVal).Value;
            string qtyStr = qty.ToString();
            var parsedQty = Quantity.Parse(qtyStr, CultureInfo.InvariantCulture);
            parsedQty.Should().Be(qty);

            // GeoCoordinate roundtrip
            double lat = Math.Round(_faker.Random.Double(-80.0, 80.0), 4);
            double lon = Math.Round(_faker.Random.Double(-170.0, 170.0), 4);
            var coord = GeoCoordinate.Create(lat, lon).Value;
            string coordStr = coord.ToString();
            var parsedCoord = GeoCoordinate.Parse(coordStr, CultureInfo.InvariantCulture);
            parsedCoord.Should().Be(coord);

            // DiscountRate roundtrip
            decimal discVal = Math.Round(_faker.Random.Decimal(0m, 100m), 2);
            var disc = DiscountRate.Create(discVal).Value;
            string discStr = disc.ToString();
            var parsedDisc = DiscountRate.Parse(discStr, CultureInfo.InvariantCulture);
            parsedDisc.Should().Be(disc);
        }
    }

    [Fact]
    public void BoundaryFuzzing_NumericValueObjects_BoundaryValuesDoNotCrash()
    {
        // Boundaries: 0, -1, 1, MinValue, MaxValue, scale boundaries
        decimal[] testDecimals = [
            0m, -0.01m, 0.01m, -1m, 1m, 99.99m, 100.00m, 100.01m,
            decimal.MinValue, decimal.MaxValue, 0.0000000000000000000000000001m
        ];

        foreach (var val in testDecimals)
        {
            // Percentage (valid range [0, 100])
            var pctRes = Percentage.Create(val);
            if (val >= 0m && val <= 100m && (decimal.GetBits(val)[3] >> 16 & 0xFF) <= 4)
            {
                pctRes.IsSuccess.Should().BeTrue();
            }
            else
            {
                pctRes.IsFailure.Should().BeTrue();
            }

            // TaxRate (valid range [0, 100])
            var taxRes = TaxRate.Create(val);
            if (val >= 0m && val <= 100m && (decimal.GetBits(val)[3] >> 16 & 0xFF) <= 4)
            {
                taxRes.IsSuccess.Should().BeTrue();
            }
            else
            {
                taxRes.IsFailure.Should().BeTrue();
            }
        }
    }
}
