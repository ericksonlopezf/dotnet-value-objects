// Copyright © Erickson Lopez. MIT License.
using AwesomeAssertions;
using EricksonLopez.Result;
using Xunit;

namespace EricksonLopez.ValueObjects.UnitTests;

public sealed class MoneyRetailExtensionsTests
{
    [Fact]
    public void CurrencyFactories_ShouldCreateExpectedCurrencyAndAmount()
    {
        var dop = Money.DOP(1500.50m);
        dop.Currency.Value.Should().Be("DOP");
        dop.Amount.Should().Be(1500.50m);

        var usd = Money.USD(250.75m);
        usd.Currency.Value.Should().Be("USD");
        usd.Amount.Should().Be(250.75m);

        var eur = Money.EUR(100.20m);
        eur.Currency.Value.Should().Be("EUR");
        eur.Amount.Should().Be(100.20m);
    }

    [Fact]
    public void RoundCommercial_WithDefaultDecimals_ShouldRoundAwayFromZero()
    {
        var m = Money.DOP(100.455m);
        var rounded = m.RoundCommercial();
        rounded.Amount.Should().Be(100.46m);

        var mNegative = Money.DOP(-100.455m);
        var roundedNegative = mNegative.RoundCommercial();
        roundedNegative.Amount.Should().Be(-100.46m);
    }

    [Fact]
    public void RoundCommercial_WithExplicitDecimals_ShouldRoundToGivenDecimals()
    {
        var m = Money.Create(100.4555m, CurrencyCode.DOP, 4).Value;
        var rounded3 = m.RoundCommercial(3);
        rounded3.Amount.Should().Be(100.456m);

        var rounded1 = m.RoundCommercial(1);
        rounded1.Amount.Should().Be(100.5m);
    }

    [Fact]
    public void ApplyDiscount_ShouldApplyPercentageDiscountWithCommercialRounding()
    {
        var original = Money.DOP(1000m);
        var discounted = original.ApplyDiscount(15m); // 15% discount -> 150 off
        discounted.Amount.Should().Be(850m);
        discounted.Currency.Should().Be(original.Currency);

        // Edge case: fractional discount with AwayFromZero rounding
        var fractional = Money.DOP(105.55m);
        // 10% discount -> 10.555 -> rounds to 10.56 -> 105.55 - 10.56 = 94.99
        var discountedFractional = fractional.ApplyDiscount(10m);
        discountedFractional.Amount.Should().Be(94.99m);
    }

    [Fact]
    public void CalculateTax_ShouldCalculateTaxWithCommercialRounding()
    {
        var baseAmount = Money.DOP(1000m);
        var tax = baseAmount.CalculateTax(18m); // 18% ITBIS -> 180
        tax.Amount.Should().Be(180m);
        tax.Currency.Should().Be(baseAmount.Currency);

        // Fractional: 105.55 * 0.18 = 18.999 -> rounds to 19.00
        var fractional = Money.DOP(105.55m);
        var taxFractional = fractional.CalculateTax(18m);
        taxFractional.Amount.Should().Be(19.00m);
    }

    [Fact]
    public void WithTax_ShouldReturnBasePlusTax()
    {
        var baseAmount = Money.DOP(1000m);
        var total = baseAmount.WithTax(18m);
        total.Amount.Should().Be(1180m);
        total.Currency.Should().Be(baseAmount.Currency);

        var fractional = Money.DOP(105.55m);
        var totalFractional = fractional.WithTax(18m);
        // 105.55 + 19.00 = 124.55
        totalFractional.Amount.Should().Be(124.55m);
    }

    [Fact]
    public void Divide_WithValidDivisor_ShouldReturnSuccess()
    {
        var m = Money.DOP(100m);
        var result = m.Divide(4m);

        result.IsSuccess.Should().BeTrue();
        result.Value.Amount.Should().Be(25m);
        result.Value.Currency.Should().Be(m.Currency);
    }

    [Fact]
    public void Divide_ByZero_ShouldReturnValidationFailure()
    {
        var m = Money.DOP(100m);
        var result = m.Divide(0m);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Money.DivisionByZero");
    }

    [Fact]
    public void StateHelpers_ShouldCorrectlyReflectAmountSign()
    {
        var zero = Money.DOP(0m);
        zero.IsZero.Should().BeTrue();
        zero.IsPositive.Should().BeFalse();
        zero.IsNegative.Should().BeFalse();

        var positive = Money.DOP(50m);
        positive.IsZero.Should().BeFalse();
        positive.IsPositive.Should().BeTrue();
        positive.IsNegative.Should().BeFalse();

        var negative = Money.DOP(-50m);
        negative.IsZero.Should().BeFalse();
        negative.IsPositive.Should().BeFalse();
        negative.IsNegative.Should().BeTrue();
    }

    [Fact]
    public void ToFormattedString_ShouldFormatWithDominicanAndInternationalSymbols()
    {
        var dop = Money.DOP(1500.50m);
        dop.ToFormattedString().Should().Be("RD$ 1,500.50");

        var usd = Money.USD(2500m);
        usd.ToFormattedString().Should().Be("US$ 2,500.00");

        var eur = Money.EUR(99.99m);
        eur.ToFormattedString().Should().Be("€ 99.99");
    }
}
