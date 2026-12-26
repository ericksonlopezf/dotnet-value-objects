// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.UnitTests;

public sealed class StatutoryFiscalServicesTests
{
    [Fact]
    public void TaxPenaltyCalculator_WhenPaidOnOrBeforeDueDate_ReturnsZeroPenalties()
    {
        var dueDate = new DateTime(2026, 2, 20);
        var paymentDate = new DateTime(2026, 2, 20);

        var result = TaxPenaltyCalculator.Calculate(10_000m, dueDate, paymentDate);

        result.BaseTaxAmount.Should().Be(10_000m);
        result.LateMonths.Should().Be(0);
        result.SurchargeRate.Should().Be(0m);
        result.SurchargeAmount.Should().Be(0m);
        result.InterestAmount.Should().Be(0m);
        result.TotalAmount.Should().Be(10_000m);
    }

    [Fact]
    public void TaxPenaltyCalculator_WhenPaidOneMonthLate_AppliesFirstMonthSurchargeAndInterest()
    {
        var dueDate = new DateOnly(2026, 2, 20);
        var paymentDate = new DateOnly(2026, 2, 25);

        var result = TaxPenaltyCalculator.Calculate(10_000m, dueDate, paymentDate);

        result.LateMonths.Should().Be(1);
        result.SurchargeRate.Should().Be(0.10m);
        result.SurchargeAmount.Should().Be(1_000.00m);
        result.InterestAmount.Should().Be(110.00m);
        result.TotalAmount.Should().Be(11_110.00m);
    }

    [Fact]
    public void TaxPenaltyCalculator_WhenPaidThreeMonthsLate_AppliesProgressiveSurchargeAndInterest()
    {
        var dueDate = new DateTime(2026, 1, 20);
        var paymentDate = new DateTime(2026, 4, 15);

        var result = TaxPenaltyCalculator.Calculate(10_000m, dueDate, paymentDate);

        result.LateMonths.Should().Be(3);
        result.SurchargeRate.Should().Be(0.18m); // 10% + 4% + 4%
        result.SurchargeAmount.Should().Be(1_800.00m);
        result.InterestAmount.Should().Be(330.00m); // 3 * 1.10%
        result.TotalAmount.Should().Be(12_130.00m);
    }

    [Theory]
    [InlineData(2024, 3, 31)]
    [InlineData(2025, 4, 20)]
    [InlineData(2026, 4, 5)]
    public void HolidayCalendarService_CalculateEaster_ReturnsCorrectGregorianDate(int year, int month, int day)
    {
        var easter = HolidayCalendarService.CalculateEaster(year);
        easter.Should().Be(new DateTime(year, month, day));
    }

    [Fact]
    public void HolidayCalendarService_GetHolidays_ReturnsAllTwelveDominicanStatutoryHolidays()
    {
        var holidays = HolidayCalendarService.GetHolidays(2026);
        holidays.Count.Should().Be(12);
        HolidayCalendarService.IsHoliday(new DateTime(2026, 1, 1), out var name).Should().BeTrue();
        name.Should().Be("Año Nuevo");
        HolidayCalendarService.IsBusinessDay(new DateTime(2026, 1, 1)).Should().BeFalse();
        HolidayCalendarService.GetNextBusinessDay(new DateTime(2026, 1, 1)).Should().Be(new DateTime(2026, 1, 2));
    }

    [Fact]
    public void CurrencyToWordsConverter_SpanishAndEnglish_FormatsCorrectly()
    {
        string es = CurrencyToWordsConverter.Convert(1_250.50m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: true);
        es.Should().Be("*** MIL DOSCIENTOS CINCUENTA PESOS CON 50/100 CENTAVOS ***");

        string en = CurrencyToWordsConverter.Convert(1_250.50m, CurrencyLanguage.English, bankFormatWithAsterisks: false);
        en.Should().Be("ONE THOUSAND TWO HUNDRED AND FIFTY US DOLLARS AND 50/100");
    }

    [Fact]
    public void DgiiNcfValidator_ValidatesAllRules()
    {
        DgiiNcfValidator.IsValid("B0100000001").Should().BeTrue();
        DgiiNcfValidator.IsValid("E310000000001").Should().BeTrue();
        DgiiNcfValidator.IsValid("X0100000001").Should().BeFalse();

        DgiiNcfValidator.ValidateModifiedNcf("B0400000001", null).Should().NotBeNull();
        DgiiNcfValidator.ValidateModifiedNcf("B0400000001", "B0100000001").Should().BeNull();
        DgiiNcfValidator.ValidateModifiedNcf("B0100000001", "B0200000001").Should().NotBeNull();

        DgiiNcfValidator.ValidateItbisCeiling(180m, 1000m).Should().BeNull();
        DgiiNcfValidator.ValidateItbisCeiling(200m, 1000m).Should().NotBeNull();

        DgiiNcfValidator.ValidateConsumerAnonymity("B0200000001", 250_000m, null).Should().NotBeNull();
        DgiiNcfValidator.ValidateConsumerAnonymity("B0200000001", 250_000m, "101000015").Should().BeNull();
        DgiiNcfValidator.GetDocumentTypeName("01").Should().Be("Factura de Crédito Fiscal");
    }

    [Fact]
    public void DgiiAndCedulaChecksum_NormalizeAndCalculateCheckDigit_WorkCorrectly()
    {
        string normRnc = DgiiChecksum.Normalize(" 1-01-00001-5 ");
        normRnc.Should().Be("101000015");
        DgiiChecksum.CalculateCheckDigit(normRnc.AsSpan(0, 8)).Should().Be(5);

        string normCed = CedulaChecksum.Normalize(" 001-0000001-7 ");
        normCed.Should().Be("00100000017");
        CedulaChecksum.CalculateCheckDigit(normCed.AsSpan(0, 10)).Should().Be(7);
    }
}
