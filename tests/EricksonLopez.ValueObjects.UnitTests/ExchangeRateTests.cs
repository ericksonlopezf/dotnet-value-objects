// Copyright © Erickson Lopez. MIT License.
using System;
using System.Reflection;
using AwesomeAssertions;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.UnitTests;
using Xunit;

namespace EricksonLopez.ValueObjects.UnitTests;

/// <summary>
/// Unit tests for the <see cref="ExchangeRate"/> Value Object.
/// </summary>
public sealed class ExchangeRateTests
{
    [Fact]
    public void ConvertAndInverse_WhenValidExchangeRate_ConvertsAndInvertsAccurately()
    {
        var rate = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 60m).Value;
        var usd = Money.Create(100m, CurrencyCode.USD).Value;

        var dop = rate.Convert(usd).Value;
        dop.Amount.Should().Be(6000m);
        dop.Currency.Should().Be(CurrencyCode.DOP);

        var mismatch = rate.Convert(Money.Create(100m, CurrencyCode.EUR).Value);
        mismatch.IsFailure.Should().BeTrue();
        mismatch.Error.Code.Should().Be("ExchangeRate.CurrencyMismatch");

        var inverse = rate.Inverse().Value;
        inverse.FromCurrency.Should().Be(CurrencyCode.DOP);
        inverse.ToCurrency.Should().Be(CurrencyCode.USD);
        inverse.Rate.Should().Be(Math.Round(1m / 60m, 12));
    }

    [Fact]
    public void Create_WhenFromAndToCurrenciesAreEqual_ReturnsSameCurrencyError()
    {
        var result = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.USD, 1m);
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ExchangeRate.SameCurrency");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_WhenRateIsZeroOrNegative_ReturnsNonPositiveError(decimal invalidRate)
    {
        var result = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, invalidRate);
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ExchangeRate.NonPositive");
    }

    [Fact]
    public void Convert_WhenSourceCurrencyMismatchesFromCurrency_ReturnsCurrencyMismatchError()
    {
        var rate = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 60m).Value;
        var eur = Money.Create(100m, CurrencyCode.EUR).Value;

        var result = rate.Convert(eur);
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ExchangeRate.CurrencyMismatch");
    }

    [Fact]
    public void Create_WhenRateExceedsDecimalScale_ReturnsTooManyDecimalsError()
    {
        var result = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 1.123456789012345m);
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ExchangeRate.TooManyDecimals");

        var rate = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 60.5m).Value;
        rate.ToString().Should().Be("USD/DOP = 60.5");
    }

    [Fact]
    public void EqualityContract_WhenValidRates_SatisfiesEquality()
    {
        var rate1 = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 60m).Value;
        var rate1Copy = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 60m).Value;
        var rate2 = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 61m).Value;

        rate1.ShouldSatisfyEqualityContract(rate1Copy, rate2, (a, b) => a == b, (a, b) => a != b);
    }

    [Fact]
    public void Convert_WhenRateHasHighPrecisionDecimals_RoundsToTargetCurrencyWithoutTooManyDecimalsError()
    {
        // 8 decimal places rate
        var rate = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.EUR, 0.92345678m).Value;
        var usd = Money.Create(10.50m, CurrencyCode.USD).Value;

        var eurResult = rate.Convert(usd);
        eurResult.IsSuccess.Should().BeTrue();
        eurResult.Value.Currency.Should().Be(CurrencyCode.EUR);
        // 10.50 * 0.92345678 = 9.69629619 -> rounded to 2 decimals (EUR) = 9.70
        eurResult.Value.Amount.Should().Be(9.70m);
    }

    // ── Round 2 Remediation Regression Tests (VO-API-002, VO-DOM-004) ──

    [Fact]
    public void Convert_MethodSignatures_PreserveBinaryCompatibility()
    {
        // Assert: 1-parameter overload Convert(Money) exists and has no optional parameters
        var method1 = typeof(ExchangeRate).GetMethod("Convert", new[] { typeof(Money) });
        method1.Should().NotBeNull("Binary compatibility requires exact Convert(Money) method signature");
        method1!.ReturnType.Should().Be<Result<Money>>();
        var p1 = method1.GetParameters();
        p1.Length.Should().Be(1);
        p1[0].IsOptional.Should().BeFalse();
        p1[0].DefaultValue.Should().Be(DBNull.Value);

        // Assert: 2-parameter overload Convert(Money, int) exists and has no optional parameters
        var method2 = typeof(ExchangeRate).GetMethod("Convert", new[] { typeof(Money), typeof(int) });
        method2.Should().NotBeNull("Overload Convert(Money, int) must be present for decimal override");
        method2!.ReturnType.Should().Be<Result<Money>>();
        var p2 = method2.GetParameters();
        p2.Length.Should().Be(2);
        p2[0].IsOptional.Should().BeFalse();
        p2[1].IsOptional.Should().BeFalse();
        p2[1].DefaultValue.Should().Be(DBNull.Value);
    }

    [Fact]
    public void Convert_WhenExchangeRateIsDefault_ReturnsUninitializedError()
    {
        var defRate = default(ExchangeRate);
        var usd = Money.Create(100m, CurrencyCode.USD).Value;

        var result1 = defRate.Convert(usd);
        result1.IsFailure.Should().BeTrue();
        result1.Error.Code.Should().Be("ExchangeRate.Uninitialized");

        var result2 = defRate.Convert(usd, 2);
        result2.IsFailure.Should().BeTrue();
        result2.Error.Code.Should().Be("ExchangeRate.Uninitialized");
    }

    [Fact]
    public void Convert_WhenBothExchangeRateAndMoneyAreDefault_ReturnsUninitializedError()
    {
        var defRate = default(ExchangeRate);
        var defMoney = default(Money);

        // Crucial test: Ensure default(ExchangeRate) does NOT bypass currency mismatch check
        // when amount is default(Money)
        var result1 = defRate.Convert(defMoney);
        result1.IsFailure.Should().BeTrue();
        result1.Error.Code.Should().Be("ExchangeRate.Uninitialized");

        var result2 = defRate.Convert(defMoney, 2);
        result2.IsFailure.Should().BeTrue();
        result2.Error.Code.Should().Be("ExchangeRate.Uninitialized");
    }

    [Fact]
    public void Convert_WhenMoneyIsDefault_ReturnsUninitializedCurrencyError()
    {
        var rate = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.EUR, 0.9m).Value;
        var defMoney = default(Money);

        var result1 = rate.Convert(defMoney);
        result1.IsFailure.Should().BeTrue();
        result1.Error.Code.Should().Be("Money.UninitializedCurrency");

        var result2 = rate.Convert(defMoney, 2);
        result2.IsFailure.Should().BeTrue();
        result2.Error.Code.Should().Be("Money.UninitializedCurrency");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-10)]
    [InlineData(29)]
    [InlineData(50)]
    public void Convert_WhenDecimalsIsOutOfRange_ReturnsInvalidDecimalsErrorWithoutThrowing(int invalidDecimals)
    {
        var rate = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.EUR, 0.9m).Value;
        var usd = Money.Create(100m, CurrencyCode.USD).Value;

        // Must not throw ArgumentOutOfRangeException
        var result = rate.Convert(usd, invalidDecimals);
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ExchangeRate.InvalidDecimals");
    }

    [Fact]
    public void Convert_WithDecimals_Boundary0_RoundsToZeroDecimals()
    {
        var rate = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.JPY, 150.5m).Value;
        var usd = Money.Create(10m, CurrencyCode.USD).Value;

        var result = rate.Convert(usd, 0);
        result.IsSuccess.Should().BeTrue();
        result.Value.Amount.Should().Be(1505m);
        result.Value.Currency.Should().Be(CurrencyCode.JPY);
    }

    [Fact]
    public void Convert_WithDecimals_Boundary28_DoesNotThrowArgumentOutOfRangeException()
    {
        var rate = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.EUR, 0.9m).Value;
        var usd = Money.Create(10m, CurrencyCode.USD).Value;

        // Decimals 28 is the maximum supported scale for Math.Round; must not crash
        Action act = () => rate.Convert(usd, 28);
        act.Should().NotThrow<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Inverse_WhenExchangeRateIsDefault_ReturnsUninitializedError()
    {
        var defRate = default(ExchangeRate);
        var result = defRate.Inverse();
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ExchangeRate.Uninitialized");
    }

    [Fact]
    public void Convert_WhenArithmeticOverflows_ReturnsFailureResult()
    {
        var rate = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.EUR, 100_000_000_000_000_000m).Value;
        var money = Money.Create(1_000_000_000_000m, CurrencyCode.USD).Value;

        var result = rate.Convert(money);
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Money.AmountOutOfRange");
    }
}




