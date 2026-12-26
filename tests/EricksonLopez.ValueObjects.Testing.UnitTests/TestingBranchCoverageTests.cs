// Copyright © Erickson Lopez. MIT License.
using AwesomeAssertions;
using EricksonLopez.ValueObjects.Testing.Arbitraries;
using Xunit;

namespace EricksonLopez.ValueObjects.Testing.UnitTests;

public sealed class TestingBranchCoverageTests
{
    [Fact]
    public void Arbitraries_ShrinkEdgeCases_EmptyInvalidAndZero_CoverAllBranches()
    {
        var cedulaValid = CedulaArbitrary.GenerateValid();
        cedulaValid.Shrinker(string.Empty).Should().BeEmpty();
        cedulaValid.Shrinker("123").Should().BeEmpty();
        cedulaValid.Shrinker("00100000017").Should().BeEmpty();
        cedulaValid.Shrinker("01200005009").Should().NotBeEmpty();

        var cedulaInvalid = CedulaArbitrary.GenerateInvalid();
        cedulaInvalid.Shrinker(string.Empty).Should().BeEmpty();
        cedulaInvalid.Shrinker("00100000018").Should().BeEmpty();
        cedulaInvalid.Shrinker("40225131430").Should().NotBeEmpty();

        var rnc9 = RncArbitrary.GenerateValid();
        rnc9.Shrinker(string.Empty).Should().BeEmpty();
        rnc9.Shrinker("100000011").Should().NotBeNull();
        rnc9.Shrinker("131880738").Should().NotBeEmpty();

        var rncInvalid = RncArbitrary.GenerateInvalid();
        rncInvalid.Shrinker(string.Empty).Should().BeEmpty();
        rncInvalid.Shrinker("131880739").Should().NotBeEmpty();

        var moneyArb = MoneyArbitrary.Generate(CurrencyCode.USD, 2);
        moneyArb.Shrinker(default).Should().BeEmpty();
        moneyArb.Shrinker(Money.Zero(CurrencyCode.USD)).Should().BeEmpty();
        moneyArb.Shrinker(Money.Create(-125.75m, CurrencyCode.USD).Value).Should().NotBeEmpty();
        moneyArb.Shrinker(Money.Create(0.01m, CurrencyCode.USD).Value).Should().ContainSingle();

        var multiMoney = MoneyArbitrary.GenerateMultiCurrency();
        multiMoney.Shrinker(default).Should().BeEmpty();
        multiMoney.Shrinker(Money.Create(-500m, CurrencyCode.JPY, 0).Value).Should().NotBeEmpty();

        var pctArb = PercentageArbitrary.Generate(2);
        pctArb.Shrinker(default).Should().BeEmpty();
        pctArb.Shrinker(Percentage.Zero).Should().BeEmpty();
        pctArb.Shrinker(Percentage.Create(33.75m).Value).Should().NotBeEmpty();
        pctArb.Shrinker(Percentage.Create(0.01m).Value).Should().ContainSingle();
    }
}
