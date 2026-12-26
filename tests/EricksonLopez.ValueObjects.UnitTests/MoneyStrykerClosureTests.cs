// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using Xunit;

namespace EricksonLopez.ValueObjects.UnitTests;

public sealed class MoneyStrykerClosureTests
{
    [Fact]
    public void MoneyArithmetic_NegativeZeroAndMaxBoundaries_NormalizeAndEnforceRange()
    {
        decimal negZero = new decimal(0, 0, 0, isNegative: true, scale: 2);
        decimal.GetBits(negZero)[3].Should().NotBe(0);

        // 1. Canonical +0m normalization across Create, Add, Subtract, TryMultiply, Divide, ApplyDiscount, CalculateTax, WithTax
        var createdZero = Money.Create(negZero, CurrencyCode.USD).Value;
        decimal.GetBits(createdZero.Amount)[3].Should().Be(0);

        var roundedNegZero = Money.Create(-0.001m, CurrencyCode.USD).Value;
        decimal.GetBits(roundedNegZero.Amount)[3].Should().Be(0);

        var posFive = Money.Create(5.00m, CurrencyCode.USD).Value;
        var negFive = Money.Create(-5.00m, CurrencyCode.USD).Value;

        var addedZero = negFive.Add(posFive).Value;
        decimal.GetBits(addedZero.Amount)[3].Should().Be(0);

        var subtractedZero = negFive.Subtract(negFive).Value;
        decimal.GetBits(subtractedZero.Amount)[3].Should().Be(0);

        var multipliedZero = negFive.TryMultiply(0m).Value;
        decimal.GetBits(multipliedZero.Amount)[3].Should().Be(0);

        var tinyNeg = Money.Create(-0.01m, CurrencyCode.USD).Value;
        var dividedZero = tinyNeg.Divide(100m).Value;
        decimal.GetBits(dividedZero.Amount)[3].Should().Be(0);

        var discountedZero = negFive.ApplyDiscount(100m);
        decimal.GetBits(discountedZero.Amount)[3].Should().Be(0);

        var zeroTax = negFive.CalculateTax(0m);
        decimal.GetBits(zeroTax.Amount)[3].Should().Be(0);

        var withMinus100Tax = negFive.WithTax(-100m);
        decimal.GetBits(withMinus100Tax.Amount)[3].Should().Be(0);

        // 2. Exact MaxAbsoluteAmount boundary (999_999_999_999_999.999999m with 6 custom decimals vs > MaxAbsoluteAmount)
        const decimal exactMax = 999_999_999_999_999.999999m;
        var maxSix = Money.Create(exactMax, CurrencyCode.USD, decimals: 6).Value;
        maxSix.Amount.Should().Be(exactMax);

        const decimal exactUsdMax = 999_999_999_999_999.99m;
        var maxUsd = Money.Create(exactUsdMax, CurrencyCode.USD).Value;

        maxUsd.TryMultiply(1m).IsSuccess.Should().BeTrue();
        maxUsd.TryMultiply(1.0001m).IsFailure.Should().BeTrue();

        maxUsd.Divide(1m).IsSuccess.Should().BeTrue();
        maxUsd.Divide(0.5m).IsFailure.Should().BeTrue();

        maxUsd.ApplyDiscount(0m).Amount.Should().Be(exactUsdMax);
        Action discountOverflow = () => maxUsd.ApplyDiscount(-100m);
        discountOverflow.Should().Throw<DomainException>().WithMessage("Money amount is outside the supported range.");

        maxUsd.CalculateTax(100m).Amount.Should().Be(exactUsdMax);
        Action taxOverflow = () => maxUsd.CalculateTax(200m);
        taxOverflow.Should().Throw<DomainException>().WithMessage("Money amount is outside the supported range.");

        maxUsd.WithTax(0m).Amount.Should().Be(exactUsdMax);
        Action withTaxDomainOverflow = () => maxUsd.WithTax(50m);
        withTaxDomainOverflow.Should().Throw<DomainException>().WithMessage("Money amount is outside the supported range.");

        // 3. Arithmetic decimal OverflowException catch blocks in Add, Subtract, WithTax
        var halfDecimalMax = new Money(decimal.MaxValue, CurrencyCode.USD);
        halfDecimalMax.Add(halfDecimalMax).IsFailure.Should().BeTrue();
        new Money(decimal.MinValue, CurrencyCode.USD).Subtract(halfDecimalMax).IsFailure.Should().BeTrue();
        Action withTaxDecimalOverflow = () => new Money(600_000_000_000_000m, CurrencyCode.USD).WithTax(100m);
        withTaxDecimalOverflow.Should().Throw<DomainException>().WithMessage("Money amount is outside the supported range.");

        // 4. Allocate with 6-decimal precision preserves exact total
        var customSix = Money.Create(1.000001m, CurrencyCode.USD, decimals: 6).Value;
        var shares = customSix.Allocate(1, 1);
        (shares[0].Amount + shares[1].Amount).Should().Be(1.000001m);
    }

    [Fact]
    public void CoreValueObjects_EdgeCasesAndBoundaries_KillSurvivingMutants()
    {
        // Money Distribute heap (>128) vs stackalloc (<=128) & TryMultiply/Divide MaxAbsoluteAmount
        Money.Create(100m, CurrencyCode.USD).Value.Distribute(128).Length.Should().Be(128);
        Money.Create(100m, CurrencyCode.USD).Value.Distribute(129).Length.Should().Be(129);
        new Money(500_000_000_000_000m, CurrencyCode.USD).TryMultiply(2m).IsFailure.Should().BeTrue();
        new Money(500_000_000_000_000m, CurrencyCode.USD).Divide(0.5m).IsFailure.Should().BeTrue();

        // Email blind-index null factory return, invalid chars/delimiters, default ToString/Domain
        Email.CreateWithBlindIndex("user@example.com", _ => null!).Value.BlindIndex.Should().Be(string.Empty);
        Email.Create("user\r@example.com").IsFailure.Should().BeTrue();
        Email.Create("user\n@example.com").IsFailure.Should().BeTrue();
        Email.Create("user<@example.com").IsFailure.Should().BeTrue();
        Email.Create("user>@example.com").IsFailure.Should().BeTrue();
        Email.Create("user\uD800@example.com").IsFailure.Should().BeTrue();
        Email.Create("@example.com").IsFailure.Should().BeTrue();
        Email.Create("user@").IsFailure.Should().BeTrue();
        Email.Create("userexample.com").IsFailure.Should().BeTrue();
        Email.Create("\"@example.com").IsFailure.Should().BeTrue();
        Email.Create(".abc@example.com").IsFailure.Should().BeTrue();
        Email.Create("abc.@example.com").IsFailure.Should().BeTrue();
        Email.Create("a..b@example.com").IsFailure.Should().BeTrue();
        Email.Create("user@.example.com").IsFailure.Should().BeTrue();
        Email.Create("user@example.com.").IsFailure.Should().BeTrue();
        Email.Create("user@a..b.com").IsFailure.Should().BeTrue();
        default(Email).Domain.Should().Be(string.Empty);
        default(Email).LocalPart.Should().Be(string.Empty);
        default(Email).ToString().Should().Be(string.Empty);
        default(Email).ToString("G").Should().Be(string.Empty);
        Email.Create("john.doe@example.com").Value.ToString("M").Should().Be("j***@example.com");
        Email.Create("john.doe@example.com").Value.ToString("G").Should().Be("john.doe@example.com");

        // CurrencyCode static shortcuts, preview truncation, control/surrogate & ASCII letter bounds
        CurrencyCode.ARS.Value.Should().Be("ARS");
        CurrencyCode.CLP.Value.Should().Be("CLP");
        CurrencyCode.Create("US").IsFailure.Should().BeTrue();
        CurrencyCode.Create("USDD").IsFailure.Should().BeTrue();
        CurrencyCode.Create("123").IsFailure.Should().BeTrue();
        CurrencyCode.Create("abcdefghijklmnop").Error.Description.Should().Contain("'abcdefghijklmnop'");
        CurrencyCode.Create("abcdefghijklmnopq").Error.Description.Should().Contain("'abcdefghijklmnop'");
        CurrencyCode.Create("  ab\0c  ").Error.Description.Should().Contain("'ab\0c'");
        CurrencyCode.Create("  ab\uD800c  ").Error.Description.Should().Contain("'ab\uD800c'");
        CurrencyCode.Create("aza").Error.Description.Should().Be("Currency code is not a recognized ISO 4217 currency code.");
        CurrencyCode.Create("ZAZ").Error.Description.Should().Be("Currency code is not a recognized ISO 4217 currency code.");
        CurrencyCode.Create("`AA").Error.Description.Should().StartWith("Currency code must be exactly 3 uppercase letters");
        CurrencyCode.Create("{AA").Error.Description.Should().StartWith("Currency code must be exactly 3 uppercase letters");
        CurrencyCode.Create("A`A").Error.Description.Should().StartWith("Currency code must be exactly 3 uppercase letters");
        CurrencyCode.Create("AA`").Error.Description.Should().StartWith("Currency code must be exactly 3 uppercase letters");
        CurrencyCode.Parse("usd".AsSpan()).Should().Be(CurrencyCode.USD);

        // ExchangeRate IsEmpty, CompareTo, and Inverse underflow
        default(ExchangeRate).IsEmpty.Should().BeTrue();
        var usdToEur = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.EUR, 0.9m).Value;
        usdToEur.IsEmpty.Should().BeFalse();
        usdToEur.CompareTo((object?)null).Should().Be(1);
        usdToEur.CompareTo(usdToEur).Should().Be(0);
        usdToEur.CompareTo((object)usdToEur).Should().Be(0);
        Action badRateCmp = () => usdToEur.CompareTo("not-rate");
        badRateCmp.Should().Throw<ArgumentException>();
        default(ExchangeRate).CompareTo(usdToEur).Should().Be(-1);
        usdToEur.CompareTo(default(ExchangeRate)).Should().Be(1);
        default(ExchangeRate).CompareTo(default(ExchangeRate)).Should().Be(0);
        ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.EUR, 1_000_000_000_000_000m).Value.Inverse().IsFailure.Should().BeTrue();

        // TimeRange Overlaps, separator edge cases, fast invariant parser digit bounds
        var tr = TimeRange.Parse("08:00:00..17:00:00");
        tr.CrossesMidnight.Should().BeFalse();
        default(TimeRange).Overlaps(tr).Should().BeFalse();
        tr.Overlaps(default(TimeRange)).Should().BeFalse();
        TimeRange.TryParse("[", null, out _).Should().BeFalse();
        TimeRange.TryParse("..12:00:00", null, out _).Should().BeFalse();
        TimeRange.TryParse("/12:00:00", null, out _).Should().BeFalse();
        TimeRange.TryParse("09:09:09..19:19:19", System.Globalization.CultureInfo.InvariantCulture, out var trDigits).Should().BeTrue();
        trDigits.CrossesMidnight.Should().BeFalse();
        TimeRange.TryParse("22:00:00..06:00:00", System.Globalization.CultureInfo.InvariantCulture, out var trNight).Should().BeTrue();
        trNight.CrossesMidnight.Should().BeTrue();
        TimeRange.TryParse("99:00:00..10:00:00", System.Globalization.CultureInfo.InvariantCulture, out _).Should().BeFalse();
        TimeRange.TryParse("00:99:00..10:00:00", System.Globalization.CultureInfo.InvariantCulture, out _).Should().BeFalse();
        TimeRange.TryParse("00:00:99..10:00:00", System.Globalization.CultureInfo.InvariantCulture, out _).Should().BeFalse();

        // WebsiteUrl bare host:port heuristics
        WebsiteUrl.Create("://example.com").IsFailure.Should().BeTrue();
        WebsiteUrl.Create("/example.com:8080").IsFailure.Should().BeTrue();
        WebsiteUrl.Create(":8080").IsFailure.Should().BeTrue();
        WebsiteUrl.Create("example.com/path:8080").IsFailure.Should().BeTrue();
        WebsiteUrl.Create("example.com:65535").IsSuccess.Should().BeTrue();
        WebsiteUrl.Create("example.com:123456").IsFailure.Should().BeTrue();
    }

    [Fact]
    public void CoreTypes_AdditionalMutationBoundaries_KillNonEquivalentMutants()
    {
        // Email length=512 with embedded \r, 63-char DNS label, and 1-char label + 63-char label
        Email.Create(new string('a', 510) + "\r" + "a").Error.Code.Should().Be("Email.InvalidFormat");
        Email.Create("user@" + new string('a', 63) + ".com").IsSuccess.Should().BeTrue();
        Email.Create("user@a." + new string('b', 63) + ".com").IsSuccess.Should().BeTrue();

        // CurrencyCode untrimmed 16-char preview and lowercase 'a' at positions 0, 1, 2
        CurrencyCode.Create("  abcdefghijkl  ").Error.Description.Should().Contain("'  abcdefghijkl  '");
        CurrencyCode.Create("aoa").Value.Should().Be(CurrencyCode.Create("AOA").Value);
        CurrencyCode.Create("cad").Value.Should().Be(CurrencyCode.Create("CAD").Value);

        // TimeRange fast parser direct '9' digit check and non-invariant culture fallback
        TimeRange.TryParseInvariantFast("09:09:09".AsSpan(), out var fastNine).Should().BeTrue();
        fastNine.Should().Be(new TimeOnly(9, 9, 9));
        TimeRange.TryParse("08.00..17.00", System.Globalization.CultureInfo.GetCultureInfo("fi-FI"), out var trFi).Should().BeTrue();
        trFi.Start.Should().Be(new TimeOnly(8, 0));

        // DateRange Overlaps, unbalanced bracket check, and culture-specific parsing
        var drValid = DateRange.Create(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 10)).Value;
        default(DateRange).Overlaps(drValid).Should().BeFalse();
        drValid.Overlaps(default).Should().BeFalse();
        DateRange.TryParse("x2026-01-01..2026-01-10]", null, out _).Should().BeFalse();
        DateRange.TryParse("25/12/2026..31/12/2026", System.Globalization.CultureInfo.GetCultureInfo("en-GB"), out var drGb).Should().BeTrue();
        drGb.Start.Should().Be(new DateOnly(2026, 12, 25));

        // FileName 1024 control-char precedence and 4-char non-COM/LPT stems
        FileName.Create(new string('a', 1023) + "\0").Error.Code.Should().Be("FileName.ControlCharacters");
        FileName.Create("ABC1.txt").IsSuccess.Should().BeTrue();
        FileName.Create("COMX.txt").IsSuccess.Should().BeTrue();

        // GeoCoordinate culture fallback and NaN/Infinity error variants
        GeoCoordinate.TryParse("18.5, -69.9", System.Globalization.CultureInfo.GetCultureInfo("fr-FR"), out var geoFr).Should().BeTrue();
        geoFr.Latitude.Should().Be(18.5);
        GeoCoordinate.Create(double.NaN, 0.0).Error.Description.Should().Contain("-90.0 and 90.0");
        GeoCoordinate.Create(0.0, double.NaN).Error.Description.Should().Contain("-180.0 and 180.0");
        GeoCoordinate.Create(double.PositiveInfinity, 0.0).Error.Code.Should().Be("GeoCoordinate.InvalidLatitude");
        GeoCoordinate.Create(0.0, double.NegativeInfinity).Error.Code.Should().Be("GeoCoordinate.InvalidLongitude");

        // Note, MessageBody, Comment PreAllocationCeiling + FormC NFD normalization
        Note.Create(new string('a', 19_999) + "\0").Error.Code.Should().Be("Note.ControlCharacters");
        Note.Create("e\u0301").Value.Value.Should().Be("\u00e9");
        MessageBody.Create(new string('a', 39_999) + "\0").Error.Code.Should().Be("MessageBody.ControlCharacters");
        MessageBody.Create("e\u0301").Value.Value.Should().Be("\u00e9");
        Comment.Create(new string('a', 19_999) + "\0").Error.Code.Should().Be("Comment.ControlCharacters");
        Comment.Create("e\u0301").Value.Value.Should().Be("\u00e9");

        // SwiftBic lowercase 'z' normalization
        SwiftBic.Create("zzutdeff").Value.Value.Should().Be("ZZUTDEFF");

        // SKU IsAutoGenerated numeric vs non-numeric suffix
        SKU.Create("ABCDEF").Value.IsAutoGenerated.Should().BeFalse();
        SKU.Create("ABC-DEF").Value.IsAutoGenerated.Should().BeFalse();
        SKU.Create("ABC-123").Value.IsAutoGenerated.Should().BeTrue();

        // DiscountRate, TaxRate, Percentage negative-zero canonicalization
        decimal.GetBits(DiscountRate.Create(-0m).Value.Value)[3].Should().Be(0);
        decimal.GetBits(DiscountRate.Create(0m).Value.CalculateDiscount(-10m))[3].Should().Be(0);
        decimal.GetBits(DiscountRate.Create(100m).Value.ApplyTo(-10m))[3].Should().Be(0);
        decimal.GetBits(TaxRate.Create(-0m).Value.Value)[3].Should().Be(0);
        decimal.GetBits(TaxRate.Create(0m).Value.CalculateTax(-10m))[3].Should().Be(0);
        decimal.GetBits(Percentage.Create(-0m).Value.Value)[3].Should().Be(0);
        decimal.GetBits(Percentage.Create(0m).Value.ApplyTo(-10m))[3].Should().Be(0);

        // NumericValidation direct scale and negative-zero checks
        decimal.GetBits(NumericValidation.NormalizeZero(-0m))[3].Should().Be(0);
        NumericValidation.GetEffectiveScale(0m, 6).Should().Be(0);
        NumericValidation.GetEffectiveScale(1.23m, 0).Should().Be(0);
        NumericValidation.GetEffectiveScale(1.23m, -1).Should().Be(0);
        NumericValidation.GetEffectiveScale(1.23m, 6).Should().Be(2);
        NumericValidation.GetEffectiveScale(1.234567m, 6).Should().Be(6);
        NumericValidation.GetEffectiveScale(1.234567m, 4).Should().Be(4);
        NumericValidation.GetEffectiveScale(12.00m, 6).Should().Be(0);
    }
}
