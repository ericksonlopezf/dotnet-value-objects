// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwesomeAssertions;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;
using EricksonLopez.ValueObjects.Testing.Arbitraries;
using FsCheck;
using FsCheck.Fluent;
using Xunit;

namespace EricksonLopez.ValueObjects.Testing.UnitTests;

/// <summary>
/// Exhaustive contract, distribution, boundary, and shrinking verification for <c>EricksonLopez.ValueObjects.Testing</c> FsCheck Arbitraries.
/// </summary>
public sealed class ArbitrariesContractTests
{
    [Fact]
    public void AssemblyMetadata_StrongNameSigned_HasCanonicalPublicKeyToken()
    {
        byte[]? token = typeof(MoneyArbitrary).Assembly.GetName().GetPublicKeyToken();
        token.Should().NotBeNull();
        Convert.ToHexString(token!).ToLowerInvariant().Should().Be("f3a287785b2818a1");
    }

    [Fact]
    public void CedulaArbitrary_CoversAllSeries_LuhnWeights_CorruptionWrapAround_AndExactShrinking()
    {
        Arbitrary<string> validArb = CedulaArbitrary.GenerateValid();
        Arbitrary<string> invalidArb = CedulaArbitrary.GenerateInvalid();

        IReadOnlyList<string> validSamples = validArb.Generator.Sample(300, 100);
        validSamples.Should().HaveCount(300);
        bool sawMunicipalLow = false;
        bool sawMunicipal223To229 = false;
        bool sawSpecial402 = false;
        bool sawCheckDigitZero = false;

        foreach (string sample in validSamples)
        {
            sample.Should().HaveLength(11);
            Cedula.Create(sample).IsSuccess.Should().BeTrue($"generated Cédula '{sample}' must pass JCE series and Luhn validation");
            Rnc.Create(sample).IsSuccess.Should().BeTrue();
            RncStruct.Create(sample).IsSuccess.Should().BeTrue();

            int series = int.Parse(sample.AsSpan(0, 3), CultureInfo.InvariantCulture);
            int seq = int.Parse(sample.AsSpan(3, 7), CultureInfo.InvariantCulture);
            seq.Should().BeInRange(1, 9_999_999);
            if (series is >= 1 and <= 155) sawMunicipalLow = true;
            else if (series is >= 223 and <= 229) sawMunicipal223To229 = true;
            else if (series == 402) sawSpecial402 = true;

            if (sample[10] == '0') sawCheckDigitZero = true;
        }

        sawMunicipalLow.Should().BeTrue();
        sawMunicipal223To229.Should().BeTrue();
        sawSpecial402.Should().BeTrue();
        sawCheckDigitZero.Should().BeTrue();

        IReadOnlyList<string> invalidSamples = invalidArb.Generator.Sample(300, 100);
        invalidSamples.Should().HaveCount(300);
        bool sawCorruptedZero = false;
        foreach (string bad in invalidSamples)
        {
            bad.Should().HaveLength(11);
            var res = Cedula.Create(bad);
            res.IsFailure.Should().BeTrue($"corrupted Cédula '{bad}' must be rejected");
            res.Error.Code.Should().Be("Cedula.InvalidCheckDigit");
            if (bad[10] == '0') sawCorruptedZero = true;
        }

        sawCorruptedZero.Should().BeTrue("check digit 9 must wrap around modulo 10 to 0");

        // Exact Luhn weight & prod >= 10 verification across all 10 positions
        Cedula.Create("00100000017").IsSuccess.Should().BeTrue();
        validArb.Shrinker(null!).Should().BeEmpty();
        validArb.Shrinker(string.Empty).Should().BeEmpty();
        validArb.Shrinker("1234567890").Should().BeEmpty();
        validArb.Shrinker("123456789012").Should().BeEmpty();
        validArb.Shrinker("00100000017").Should().BeEmpty();

        validArb.Shrinker("ABC00000010").Should().Equal("00100000017");
        validArb.Shrinker("002ABCDEFG0").Should().Equal("00100000017");
        validArb.Shrinker("00200000008").Should().Equal("00100000017");

        // series == 1, seq == 5 -> Math.Max(1, 5/10) == 1 -> yields canonical + BuildValidCedula(1, 1)
        validArb.Shrinker("00100000058").Should().Equal("00100000017", "00100000017");
        // series == 1, seq == 50 -> 50/10 == 5 -> BuildValidCedula(1, 5) == "00100000059"
        string[] s1Seq50 = validArb.Shrinker("00100000505").ToArray();
        s1Seq50.Should().HaveCount(2);
        s1Seq50[0].Should().Be("00100000017");
        s1Seq50[1].Should().StartWith("0010000005");
        Cedula.Create(s1Seq50[1]).IsSuccess.Should().BeTrue();

        // series == 2, seq == 1 -> series > 1 && seq > 0 true, seq > 1 false
        validArb.Shrinker("00200000016").Should().Equal("00100000017", "00100000017");

        // series == 2, seq == 50 -> 3 shrunk items: canonical, series=1 seq=50, series=2 seq=5
        string[] s2Seq50 = validArb.Shrinker("00200000504").ToArray();
        s2Seq50.Should().HaveCount(3);
        s2Seq50[0].Should().Be("00100000017");
        s2Seq50[1].Should().StartWith("0010000050");
        s2Seq50[2].Should().StartWith("0020000005");
        s2Seq50.All(static c => Cedula.Create(c).IsSuccess).Should().BeTrue();

        invalidArb.Shrinker(null!).Should().BeEmpty();
        invalidArb.Shrinker(string.Empty).Should().BeEmpty();
        invalidArb.Shrinker("1234567890").Should().BeEmpty();
        invalidArb.Shrinker("123456789012").Should().BeEmpty();
        invalidArb.Shrinker("00100000018").Should().BeEmpty();
        invalidArb.Shrinker("22312345679").Should().Equal("00100000018");
    }

    [Fact]
    public void RncArbitrary_CoversAllFirstDigits_Mod11Remainders_CorruptionWrapAround_AndExactShrinking()
    {
        Arbitrary<string> validArb = RncArbitrary.GenerateValid();
        Arbitrary<string> invalidArb = RncArbitrary.GenerateInvalid();

        IReadOnlyList<string> validSamples = validArb.Generator.Sample(300, 100);
        validSamples.Should().HaveCount(300);
        bool saw1 = false, saw4 = false, saw5 = false;
        bool sawDv1 = false, sawDv2 = false, sawDv9 = false;

        foreach (string sample in validSamples)
        {
            sample.Should().HaveLength(9);
            Rnc.Create(sample).IsSuccess.Should().BeTrue($"generated RNC '{sample}' must pass DGII Mod-11");
            RncStruct.Create(sample).IsSuccess.Should().BeTrue();
            int seq = int.Parse(sample.AsSpan(1, 7), CultureInfo.InvariantCulture);
            seq.Should().BeInRange(1, 9_999_999);

            if (sample[0] == '1') saw1 = true;
            else if (sample[0] == '4') saw4 = true;
            else if (sample[0] == '5') saw5 = true;

            if (sample[8] == '1') sawDv1 = true;
            else if (sample[8] == '2') sawDv2 = true;
            else if (sample[8] == '9') sawDv9 = true;
        }

        saw1.Should().BeTrue();
        saw4.Should().BeTrue();
        saw5.Should().BeTrue();
        sawDv1.Should().BeTrue();
        sawDv2.Should().BeTrue();
        sawDv9.Should().BeTrue();

        IReadOnlyList<string> invalidSamples = invalidArb.Generator.Sample(300, 100);
        invalidSamples.Should().HaveCount(300);
        bool sawInvalidZero = false;
        foreach (string bad in invalidSamples)
        {
            bad.Should().HaveLength(9);
            var res = Rnc.Create(bad);
            res.IsFailure.Should().BeTrue($"corrupted RNC '{bad}' must be rejected");
            res.Error.Code.Should().Be("Rnc.InvalidCheckDigit");
            if (bad[8] == '0') sawInvalidZero = true;
        }

        sawInvalidZero.Should().BeTrue();

        string[] fromCorp = validArb.Shrinker("131880738").ToArray();
        string minimalRnc = fromCorp[0];
        minimalRnc.Should().StartWith("10000001");
        Rnc.Create(minimalRnc).IsSuccess.Should().BeTrue();

        validArb.Shrinker(null!).Should().BeEmpty();
        validArb.Shrinker(string.Empty).Should().BeEmpty();
        validArb.Shrinker("12345678").Should().BeEmpty();
        validArb.Shrinker("1234567890").Should().BeEmpty();
        validArb.Shrinker(minimalRnc).Should().BeEmpty();

        validArb.Shrinker("1ABCDEFG0").Should().Equal(minimalRnc);
        // first='1', seq=5 -> Math.Max(1, 0) == 1 -> candidate == minimalRnc -> deduplicated!
        validArb.Shrinker("100000050").Should().Equal(minimalRnc);
        // first='4', seq=1 -> seq > 1 false -> only minimalRnc
        validArb.Shrinker("400000010").Should().Equal(minimalRnc);
        // first='4', seq=5 -> Math.Max(1, 0) == 1 -> minimalRnc + "40000001..."
        string[] f4Seq5 = validArb.Shrinker("400000050").ToArray();
        f4Seq5.Should().HaveCount(2);
        f4Seq5[0].Should().Be(minimalRnc);
        f4Seq5[1].Should().StartWith("40000001");
        Rnc.Create(f4Seq5[1]).IsSuccess.Should().BeTrue();

        // first='4', seq=50 -> 50/10 == 5 -> minimalRnc + "40000005..."
        string[] f4Seq50 = validArb.Shrinker("400000500").ToArray();
        f4Seq50.Should().HaveCount(2);
        f4Seq50[0].Should().Be(minimalRnc);
        f4Seq50[1].Should().StartWith("40000005");
        Rnc.Create(f4Seq50[1]).IsSuccess.Should().BeTrue();

        string[] invalidShrinks = invalidArb.Shrinker("131880739").ToArray();
        invalidShrinks.Should().Equal("100000013");
        Rnc.Create(invalidShrinks[0]).IsFailure.Should().BeTrue();
        invalidArb.Shrinker(invalidShrinks[0]).Should().BeEmpty();
        invalidArb.Shrinker(null!).Should().BeEmpty();
        invalidArb.Shrinker(string.Empty).Should().BeEmpty();
        invalidArb.Shrinker("12345678").Should().BeEmpty();
        invalidArb.Shrinker("1234567890").Should().BeEmpty();
    }

    [Fact]
    public void DominicanTaxIdArbitrary_And_TaxIdArbitrary_CoverBothLengths_ValidAndInvalid_AndExactShrinking()
    {
        Arbitrary<string> domValid = DominicanTaxIdArbitrary.GenerateValid();
        Arbitrary<string> domInvalid = DominicanTaxIdArbitrary.GenerateInvalid();
        Arbitrary<string> aliasValid = TaxIdArbitrary.GenerateValid();
        Arbitrary<string> aliasInvalid = TaxIdArbitrary.GenerateInvalid();

        foreach (Arbitrary<string> vArb in new[] { domValid, aliasValid })
        {
            IReadOnlyList<string> samples = vArb.Generator.Sample(100, 200);
            samples.Any(static s => s.Length == 9).Should().BeTrue();
            samples.Any(static s => s.Length == 11).Should().BeTrue();
            samples.All(static s => TaxpayerId.Create(s).IsSuccess).Should().BeTrue();
        }

        foreach (Arbitrary<string> iArb in new[] { domInvalid, aliasInvalid })
        {
            IReadOnlyList<string> samples = iArb.Generator.Sample(100, 200);
            samples.Any(static s => s.Length == 9).Should().BeTrue();
            samples.Any(static s => s.Length == 11).Should().BeTrue();
            samples.All(static s => TaxpayerId.Create(s).IsFailure).Should().BeTrue();
        }

        Arbitrary<string> rncValid = RncArbitrary.GenerateValid();
        Arbitrary<string> cedValid = CedulaArbitrary.GenerateValid();
        domValid.Shrinker("131880738").Should().Equal(rncValid.Shrinker("131880738"));
        domValid.Shrinker("00200000504").Should().Equal(cedValid.Shrinker("00200000504"));
        domValid.Shrinker(null!).Should().BeEmpty();
        domValid.Shrinker(string.Empty).Should().BeEmpty();
        domValid.Shrinker("1234567890").Should().BeEmpty();

        Arbitrary<string> rncInv = RncArbitrary.GenerateInvalid();
        Arbitrary<string> cedInv = CedulaArbitrary.GenerateInvalid();
        domInvalid.Shrinker("131880739").Should().Equal(rncInv.Shrinker("131880739"));
        domInvalid.Shrinker("22312345679").Should().Equal(cedInv.Shrinker("22312345679"));
        domInvalid.Shrinker(null!).Should().BeEmpty();
        domInvalid.Shrinker(string.Empty).Should().BeEmpty();
        domInvalid.Shrinker("1234567890").Should().BeEmpty();
    }

    [Fact]
    public void MoneyArbitrary_CoversAllScales_Signs_SubUnits_All11Currencies_AndExactShrinking()
    {
        // Default DOP (2 decimals)
        Arbitrary<Money> dopArb = MoneyArbitrary.Generate();
        IReadOnlyList<Money> dopSamples = dopArb.Generator.Sample(200, 500);
        dopSamples.All(static m => m.IsInitialized && m.Currency == CurrencyCode.DOP).Should().BeTrue();
        dopSamples.Any(static m => m.Amount == 0m).Should().BeTrue();
        dopSamples.Any(static m => m.Amount > -1m && m.Amount < 0m).Should().BeTrue();
        dopSamples.Any(static m => m.Amount > 0m && m.Amount < 1m).Should().BeTrue();
        dopSamples.Any(static m => m.Amount <= -1m).Should().BeTrue();
        dopSamples.Any(static m => m.Amount >= 1m).Should().BeTrue();

        // 0-decimal ISO currency (JPY)
        Arbitrary<Money> jpyArb = MoneyArbitrary.Generate(CurrencyCode.JPY);
        IReadOnlyList<Money> jpySamples = jpyArb.Generator.Sample(300, 100);
        jpySamples.All(static m => m.Currency == CurrencyCode.JPY && decimal.Truncate(m.Amount) == m.Amount).Should().BeTrue();
        jpySamples.Any(static m => m.Amount == 0m).Should().BeTrue();
        jpySamples.Any(static m => m.Amount is >= -99m and <= -1m).Should().BeTrue();
        jpySamples.Any(static m => m.Amount is >= 1m and <= 99m).Should().BeTrue();
        jpySamples.Any(static m => m.Amount <= -100m).Should().BeTrue();
        jpySamples.Any(static m => m.Amount >= 100m).Should().BeTrue();

        // Explicit 0 decimals on 2-decimal currency (tests decimals < 0 vs <= 0 boundary!)
        Arbitrary<Money> usd0Arb = MoneyArbitrary.Generate(CurrencyCode.USD, 0);
        usd0Arb.Generator.Sample(100, 150).All(static m => m.Currency == CurrencyCode.USD && decimal.Truncate(m.Amount) == m.Amount).Should().BeTrue();

        // Upper clamp > 6 -> clamped to 6 decimals
        Arbitrary<Money> usdClamped6Arb = MoneyArbitrary.Generate(CurrencyCode.USD, 10);
        IReadOnlyList<Money> usd6Samples = usdClamped6Arb.Generator.Sample(200, 300);
        usd6Samples.All(static m => m.Currency == CurrencyCode.USD && m.IsInitialized).Should().BeTrue();
        usd6Samples.Any(static m => (m.Amount * 100_000m) != decimal.Truncate(m.Amount * 100_000m)).Should().BeTrue();

        // Multi-currency: all 11 representative currencies must appear and match their ISO 4217 scale
        Arbitrary<Money> multiArb = MoneyArbitrary.GenerateMultiCurrency();
        IReadOnlyList<Money> multiSamples = multiArb.Generator.Sample(200, 600);
        string[] expectedCurrencies = ["DOP", "USD", "EUR", "JPY", "CLP", "BHD", "CLF", "MXN", "COP", "PEN", "ARS"];
        multiSamples.Select(static m => m.Currency.Value).Distinct().Should().BeEquivalentTo(expectedCurrencies);
        multiSamples.Where(static m => m.Currency == CurrencyCode.JPY || m.Currency == CurrencyCode.CLP)
            .All(static m => decimal.Truncate(m.Amount) == m.Amount).Should().BeTrue();

        // Exact Shrinker assertions (including MidpointRounding.AwayFromZero 0.025 -> 0.03)
        dopArb.Shrinker(default).Should().BeEmpty();
        dopArb.Shrinker(Money.Zero(CurrencyCode.DOP)).Should().BeEmpty();
        dopArb.Shrinker(Money.DOP(-100.50m)).Should().Equal(
            Money.Zero(CurrencyCode.DOP),
            Money.DOP(100.50m),
            Money.DOP(-100m),
            Money.DOP(-50.25m));
        dopArb.Shrinker(Money.DOP(100m)).Should().Equal(
            Money.Zero(CurrencyCode.DOP),
            Money.DOP(50m));
        dopArb.Shrinker(Money.DOP(0.05m)).Should().Equal(
            Money.Zero(CurrencyCode.DOP),
            Money.DOP(0.03m));
        dopArb.Shrinker(Money.DOP(0.01m)).Should().Equal(
            Money.Zero(CurrencyCode.DOP));
        usd0Arb.Shrinker(Money.USD(0.50m)).Should().Equal(Money.Zero(CurrencyCode.USD));
        jpyArb.Shrinker(Money.Create(1m, CurrencyCode.JPY).Value).Should().Equal(
            Money.Zero(CurrencyCode.JPY));
        usdClamped6Arb.Shrinker(Money.Create(0.000005m, CurrencyCode.USD, 6).Value).Should().Equal(
            Money.Zero(CurrencyCode.USD),
            Money.Create(0.000003m, CurrencyCode.USD, 6).Value);

        multiArb.Shrinker(default).Should().BeEmpty();
        multiArb.Shrinker(Money.Create(0.0005m, CurrencyCode.CLF, 4).Value).Should().Equal(
            Money.Zero(CurrencyCode.CLF),
            Money.Create(0.0003m, CurrencyCode.CLF, 4).Value);
    }

    [Fact]
    public void PercentageArbitrary_CoversAllScales_Boundaries_AndExactShrinking()
    {
        // Default mixed 0..6 decimals (decimals = -1)
        Arbitrary<Percentage> pctArb = PercentageArbitrary.Generate();
        IReadOnlyList<Percentage> samples = pctArb.Generator.Sample(200, 600);
        samples.All(static p => p.IsInitialized && p.Value >= 0m && p.Value <= 100m).Should().BeTrue();
        samples.Should().Contain(Percentage.Zero);
        samples.Should().Contain(Percentage.Create(50m).Value);
        samples.Should().Contain(Percentage.Hundred);
        samples.Any(static p => (p.Value * 10_000m) != decimal.Truncate(p.Value * 10_000m)).Should().BeTrue();

        // Explicit 0 decimals (clamped == 0)
        Arbitrary<Percentage> pct0Arb = PercentageArbitrary.Generate(0);
        IReadOnlyList<Percentage> s0 = pct0Arb.Generator.Sample(100, 300);
        s0.All(static p => decimal.Truncate(p.Value) == p.Value && p.Value >= 0m && p.Value <= 100m).Should().BeTrue();
        s0.Should().Contain(Percentage.Zero);
        s0.Should().Contain(Percentage.Create(50m).Value);
        s0.Should().Contain(Percentage.Hundred);
        s0.Any(static p => p.Value > 0m && p.Value < 100m && p.Value != 50m).Should().BeTrue();

        // Explicit 2 decimals
        Arbitrary<Percentage> pct2Arb = PercentageArbitrary.Generate(2);
        IReadOnlyList<Percentage> s2 = pct2Arb.Generator.Sample(100, 300);
        s2.All(static p => p.IsInitialized && (p.Value * 100m) == decimal.Truncate(p.Value * 100m)).Should().BeTrue();
        s2.Should().Contain(Percentage.Zero);
        s2.Should().Contain(Percentage.Create(50m).Value);
        s2.Should().Contain(Percentage.Hundred);
        s2.Any(static p => decimal.Truncate(p.Value) != p.Value).Should().BeTrue();

        // Upper clamp > 6 -> clamped to 6 decimals
        Arbitrary<Percentage> pctClamped6 = PercentageArbitrary.Generate(10);
        IReadOnlyList<Percentage> s6 = pctClamped6.Generator.Sample(100, 300);
        s6.Any(static p => (p.Value * 100_000m) != decimal.Truncate(p.Value * 100_000m)).Should().BeTrue();

        // Exact Shrinker assertions (including MidpointRounding.AwayFromZero)
        pct2Arb.Shrinker(default).Should().BeEmpty();
        pct2Arb.Shrinker(Percentage.Zero).Should().BeEmpty();
        pct2Arb.Shrinker(Percentage.Create(45.50m).Value).Should().Equal(
            Percentage.Zero,
            Percentage.Create(45m).Value,
            Percentage.Create(22.75m).Value);
        pct2Arb.Shrinker(Percentage.Create(10m).Value).Should().Equal(
            Percentage.Zero,
            Percentage.Create(5m).Value);
        pct2Arb.Shrinker(Percentage.Create(0.05m).Value).Should().Equal(
            Percentage.Zero,
            Percentage.Create(0.03m).Value);
        pct2Arb.Shrinker(Percentage.Create(0.01m).Value).Should().Equal(
            Percentage.Zero);
        pct0Arb.Shrinker(Percentage.Create(0.4m).Value).Should().Equal(
            Percentage.Zero);
        pct0Arb.Shrinker(Percentage.Create(5m).Value).Should().Equal(
            Percentage.Zero,
            Percentage.Create(3m).Value);
        pctArb.Shrinker(Percentage.Create(0.0005m).Value).Should().Equal(
            Percentage.Zero,
            Percentage.Create(0.0003m).Value);
        pctClamped6.Shrinker(Percentage.Create(0.000005m).Value).Should().Equal(
            Percentage.Zero,
            Percentage.Create(0.000003m).Value);
    }
}
