// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using Xunit;

namespace EricksonLopez.ValueObjects.UnitTests;

public sealed class MoneyBoundaryAndNegativeZeroMutationTests
{
    private static void AssertCanonicalPositiveZero(Money money)
    {
        money.Amount.Should().Be(0m);
        int flags = decimal.GetBits(money.Amount)[3];
        (flags & unchecked((int)0x80000000)).Should().Be(0, "negative zero sign bit must be canonicalized to +0m");
    }

    [Fact]
    public void MoneyOperations_NegativeZeroAndMaxBoundaries_CanonicalizeAndEnforceLimits()
    {
        decimal negZero = new decimal(0, 0, 0, isNegative: true, scale: 2);

        var createdZero = Money.Create(negZero, CurrencyCode.USD).Value;
        AssertCanonicalPositiveZero(createdZero);

        var createdRoundedNegZero = Money.Create(-0.001m, CurrencyCode.USD, decimals: 2).Value;
        AssertCanonicalPositiveZero(createdRoundedNegZero);

        var negInternal = new Money(negZero, CurrencyCode.USD);
        AssertCanonicalPositiveZero(negInternal);

        var posZero = Money.Zero(CurrencyCode.USD);
        AssertCanonicalPositiveZero(negInternal.Add(posZero).Value);
        AssertCanonicalPositiveZero(posZero.Subtract(posZero).Value);
        AssertCanonicalPositiveZero(Money.Create(-10m, CurrencyCode.USD).Value.TryMultiply(0m).Value);
        AssertCanonicalPositiveZero(Money.Create(-0.001m, CurrencyCode.USD, decimals: 4).Value.Divide(1000m).Value);
        AssertCanonicalPositiveZero(Money.Create(-10m, CurrencyCode.USD).Value.ApplyDiscount(100m));
        AssertCanonicalPositiveZero(Money.Create(-10m, CurrencyCode.USD).Value.CalculateTax(0m));
        AssertCanonicalPositiveZero(Money.Create(-10m, CurrencyCode.USD).Value.WithTax(-100m));

        // Exact MaxAbsoluteAmount boundary (999_999_999_999_999.999999m with 6-decimal precision)
        const decimal maxAbs = Money.MaxAbsoluteAmount;
        var maxMoney = new Money(maxAbs, CurrencyCode.USD);

        maxMoney.Add(posZero).IsSuccess.Should().BeTrue();
        maxMoney.Subtract(posZero).IsSuccess.Should().BeTrue();

        var maxTwoDec = Money.Create(999_999_999_999_999.99m, CurrencyCode.USD).Value;
        maxTwoDec.TryMultiply(1m).IsSuccess.Should().BeTrue();
        maxTwoDec.Divide(1m).IsSuccess.Should().BeTrue();
        maxTwoDec.ApplyDiscount(0m).Amount.Should().Be(999_999_999_999_999.99m);
        maxTwoDec.CalculateTax(100m).Amount.Should().Be(999_999_999_999_999.99m);
        maxTwoDec.WithTax(0m).Amount.Should().Be(999_999_999_999_999.99m);

        // Overflow catch blocks in Add, Subtract, and WithTax
        var hugeRaw = new Money(decimal.MaxValue, CurrencyCode.USD);
        var addOverflow = hugeRaw.Add(hugeRaw);
        addOverflow.IsFailure.Should().BeTrue();
        addOverflow.Error.Code.Should().Be("Money.AmountOutOfRange");
        addOverflow.Error.Description.Should().Be("Money amount is outside the supported range.");

        var negHugeRaw = new Money(decimal.MinValue, CurrencyCode.USD);
        var subOverflow = negHugeRaw.Subtract(hugeRaw);
        subOverflow.IsFailure.Should().BeTrue();
        subOverflow.Error.Code.Should().Be("Money.AmountOutOfRange");
        subOverflow.Error.Description.Should().Be("Money amount is outside the supported range.");

        Action withTaxOverflow = () => maxTwoDec.WithTax(100m);
        withTaxOverflow.Should().Throw<DomainException>()
            .WithMessage("Money amount is outside the supported range.");

        var halfDecimalMax = new Money(decimal.MaxValue / 2m + 10m, CurrencyCode.USD);
        Action withTaxRawOverflow = () => halfDecimalMax.WithTax(100m);
        withTaxRawOverflow.Should().Throw<DomainException>()
            .WithMessage("Money amount is outside the supported range.");

        // Allocate with negative amount and multiple ratios
        var negAlloc = Money.Create(-1.00m, CurrencyCode.USD).Value.Allocate(1, 2);
        (negAlloc[0].Amount + negAlloc[1].Amount).Should().Be(-1.00m);
    }
}
