// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using AwesomeAssertions;
using EricksonLopez.ValueObjects.Fiscal.Chile;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Chile.UnitTests;

public sealed class ChileExhaustiveCoverageTests
{
    [Fact]
    public void DteTypeCode_CoversAll12OfficialCodes_FormattedParsing_Ordering_And_Errors()
    {
        DteTypeCode[] all12 =
        [
            DteTypeCode.ElectronicInvoice, DteTypeCode.ExemptInvoice,
            DteTypeCode.ElectronicReceipt, DteTypeCode.ExemptReceipt,
            DteTypeCode.SettlementInvoice, DteTypeCode.PurchaseInvoice,
            DteTypeCode.DispatchGuide, DteTypeCode.DebitNote,
            DteTypeCode.CreditNote, DteTypeCode.ExportInvoice,
            DteTypeCode.ExportDebitNote, DteTypeCode.ExportCreditNote
        ];

        all12.Should().HaveCount(12);

        foreach (var dte in all12)
        {
            dte.IsInitialized.Should().BeTrue();
            DteTypeCode.Create(dte.Code).Value.Should().Be(dte);
            DteTypeCode.Create(dte.ToString()).Value.Should().Be(dte);
            DteTypeCode.Parse(dte.Code.ToString(CultureInfo.InvariantCulture)).Should().Be(dte);
        }

        DteTypeCode.Create((string?)null).IsFailure.Should().BeTrue();
        DteTypeCode.Create(new string('3', 150)).IsFailure.Should().BeTrue();
        DteTypeCode.Create("   ").IsFailure.Should().BeTrue();
        DteTypeCode.Create("abc").IsFailure.Should().BeTrue();
        DteTypeCode.Create(999).IsFailure.Should().BeTrue();
        DteTypeCode.Create("33 - Wrong").IsFailure.Should().BeTrue();

        AssertStructOrderingAndDefaults(DteTypeCode.ElectronicInvoice, DteTypeCode.ExportCreditNote);
    }

    [Fact]
    public void Rut_DocumentReference_FiscalFolio_TaxRateVat_And_WithholdingRate_CoverAllBranches()
    {
        // Rut
        Rut defRut = default;
        defRut.ToMaskedString().Should().BeEmpty();
        defRut.ToString("G", CultureInfo.InvariantCulture).Should().BeEmpty();
        defRut.ToString("M", CultureInfo.InvariantCulture).Should().BeEmpty();

        var rut1 = Rut.Create("11.111.111-1").IsSuccess
            ? Rut.Create("11.111.111-1").Value
            : Rut.Create("12.345.678-5").Value;
        var rut2 = Rut.Create("76.123.456-" + Rut.CalculateVerificationDigit(76123456)).Value;

        rut1.ToMaskedString().Should().Contain("*");
        rut1.ToString(null, CultureInfo.InvariantCulture).Should().NotBeEmpty();
        rut1.ToString("M", CultureInfo.InvariantCulture).Should().Be(rut1.ToMaskedString());
        Action badRutFmt = () => _ = rut1.ToString("Z", CultureInfo.InvariantCulture);
        badRutFmt.Should().Throw<FormatException>();
        Rut.Create(new string('1', 80)).IsFailure.Should().BeTrue();
        AssertStructOrderingAndDefaults(rut1, rut2);

        // FiscalFolio
        FiscalFolio.Create(new string('1', 80)).IsFailure.Should().BeTrue();
        var f1 = FiscalFolio.Create(1).Value;
        var f2 = FiscalFolio.Create(999).Value;
        AssertStructOrderingAndDefaults(f1, f2);

        // DocumentReference
        default(DocumentReference).IsInitialized.Should().BeFalse();
        default(DocumentReference).ToString().Should().BeEmpty();
        var refDate = new DateOnly(2026, 4, 15);
        DocumentReference.Create(default, f1, refDate, 1).IsFailure.Should().BeTrue();
        DocumentReference.Create(DteTypeCode.ElectronicInvoice, default, refDate, 1).IsFailure.Should().BeTrue();
        DocumentReference.Create(DteTypeCode.ElectronicInvoice, f1, default, 1).IsFailure.Should().BeTrue();
        DocumentReference.Create(DteTypeCode.ElectronicInvoice, f1, refDate, 0).IsFailure.Should().BeTrue();
        DocumentReference.Create(DteTypeCode.ElectronicInvoice, f1, refDate, 1, new string('x', 600)).IsFailure.Should().BeTrue();
        DocumentReference.Create(DteTypeCode.ElectronicInvoice, f1, refDate, 1, "   ").IsFailure.Should().BeTrue();
        DocumentReference.Create(DteTypeCode.ElectronicInvoice, f1, refDate, 1, "Bad\0Reason").IsFailure.Should().BeTrue();
        DocumentReference.Create(DteTypeCode.ElectronicInvoice, f1, refDate, 2, "Corrige giro").Value.ToString().Should().NotBeEmpty();

        // TaxRateVat
        var clp = Money.Create(10000m, CurrencyCode.CLP, 0).Value;
        Action uninitVat = () => default(TaxRateVat).CalculateTax(clp);
        uninitVat.Should().Throw<DomainException>();
        Action uninitVatMoney = () => TaxRateVat.General19.CalculateTax(default);
        uninitVatMoney.Should().Throw<DomainException>();
        TaxRateVat.General19.CalculateTax(clp).Amount.Should().Be(1900m);
        TaxRateVat.Create(new string('1', 80)).IsFailure.Should().BeTrue();
        TaxRateVat.Create((string?)null).IsFailure.Should().BeTrue();
        TaxRateVat.Create(".5").IsFailure.Should().BeTrue();
        TaxRateVat.Create("19%").Value.Should().Be(TaxRateVat.General19);
        AssertStructOrderingAndDefaults(TaxRateVat.Exempt0, TaxRateVat.General19);

        // WithholdingRate
        Action uninitWh = () => default(WithholdingRate).CalculateWithholding(clp);
        uninitWh.Should().Throw<DomainException>();
        Action uninitWhMoney = () => WithholdingRate.Create(13.75m).Value.CalculateWithholding(default);
        uninitWhMoney.Should().Throw<DomainException>();
        WithholdingRate.Create(new string('1', 80)).IsFailure.Should().BeTrue();
        WithholdingRate.Create((string?)null).IsFailure.Should().BeTrue();
        WithholdingRate.Create(".5").IsFailure.Should().BeTrue();
        WithholdingRate.Create("13.75%").Value.CalculateWithholding(clp).Amount.Should().Be(1375m);
        AssertStructOrderingAndDefaults(WithholdingRate.Create(10m).Value, WithholdingRate.Create(17m).Value);

        // Rut ToMaskedString short bodies & IFormattable specifiers
        var rut1Digit = Rut.Create($"1-{Rut.CalculateVerificationDigit(1)}").Value;
        var rut2Digit = Rut.Create($"12-{Rut.CalculateVerificationDigit(12)}").Value;
        rut1Digit.ToMaskedString().Should().StartWith("*-");
        rut2Digit.ToMaskedString().Should().StartWith("*");
        foreach (string? fmt in new string?[] { null, "", "G", "g" })
        {
            rut1Digit.ToString(fmt, CultureInfo.InvariantCulture).Should().Be(rut1Digit.ToString());
        }

        foreach (string fmt in new[] { "M", "m" })
        {
            rut1Digit.ToString(fmt, CultureInfo.InvariantCulture).Should().Be(rut1Digit.ToMaskedString());
        }

        Action badRutFmtShort = () => _ = rut1Digit.ToString("X", CultureInfo.InvariantCulture);
        badRutFmtShort.Should().Throw<FormatException>();

        Rut.Create("-12345678-5").IsFailure.Should().BeTrue();
        Rut.Create("12..345.678-5").IsFailure.Should().BeTrue();
        FiscalFolio.Create(new string('1', 80)).IsFailure.Should().BeTrue();
        FiscalFolio.Create("   ".AsSpan()).IsFailure.Should().BeTrue();
        FiscalFolio.Create("-").IsFailure.Should().BeTrue();
        FiscalFolio.Create("999999999999999").IsFailure.Should().BeTrue();
        Rut.Create("9999999999-9").IsFailure.Should().BeTrue();
        Action badRutBodyZero = () => Rut.CalculateVerificationDigit(0);
        badRutBodyZero.Should().Throw<ArgumentOutOfRangeException>();

        // RS-010 regression: DocumentReference rejects unpaired UTF-16 surrogates while accepting valid astral pairs
        var validDte = DteTypeCode.Create(33).Value;
        var validFolio = FiscalFolio.Create(12345).Value;
        var validDate = new DateOnly(2026, 5, 1);
        DocumentReference.Create(validDte, validFolio, validDate, 1, "Anula \uD800").IsFailure.Should().BeTrue();
        DocumentReference.Create(validDte, validFolio, validDate, 1, "Anula \uDC00").IsFailure.Should().BeTrue();
        DocumentReference.Create(validDte, validFolio, validDate, 1, "Anula \U0001F4C4 ok").IsSuccess.Should().BeTrue();

        // Exact MaxInputLength / MaxReasonLength bounds, leading/trailing dots in Rut, null strings & FormatException message checks
        static string PadTo(string s, int len) => s.PadLeft(len / 2).PadRight(len);
        DteTypeCode.Create(PadTo("33", 128)).IsSuccess.Should().BeTrue();
        DteTypeCode.Create("-33").IsFailure.Should().BeTrue();
        FiscalFolio.Create(PadTo("100", 64)).IsSuccess.Should().BeTrue();
        FiscalFolio.Create((string?)null!).Error.Description.Should().NotBeNullOrWhiteSpace();
        Rut.Create(PadTo("12345678-5", 64)).IsSuccess.Should().BeTrue();
        Rut.Create((string?)null!).Error.Description.Should().NotBeNullOrWhiteSpace();
        Rut.Create(".12345678-5").IsFailure.Should().BeTrue();
        Rut.Create("12345678.-5").IsFailure.Should().BeTrue();
        TaxRateVat.Create(PadTo("19", 64)).IsSuccess.Should().BeTrue();
        TaxRateVat.Create((string?)null!).Error.Description.Should().NotBeNullOrWhiteSpace();
        WithholdingRate.Create(PadTo("14.5", 64)).IsSuccess.Should().BeTrue();
        WithholdingRate.Create((string?)null!).Error.Description.Should().NotBeNullOrWhiteSpace();
        DocumentReference.Create(validDte, validFolio, validDate, 1, new string('A', 512)).IsSuccess.Should().BeTrue();
        DocumentReference.Create(validDte, validFolio, validDate, 1, new string('A', 513)).IsFailure.Should().BeTrue();

        Action badDteParse = () => DteTypeCode.Parse("bad");
        badDteParse.Should().Throw<FormatException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        Action badVatParse = () => TaxRateVat.Parse("bad");
        badVatParse.Should().Throw<FormatException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        Action badWhParse = () => WithholdingRate.Parse("bad");
        badWhParse.Should().Throw<FormatException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    private static void AssertStructOrderingAndDefaults<T>(T low, T high)
        where T : struct, IComparable<T>, IComparable
    {
        T uninit = default;
        uninit.ToString().Should().BeEmpty();
        uninit.GetHashCode();

        uninit.CompareTo(default).Should().Be(0);
        uninit.CompareTo(low).Should().BeNegative();
        low.CompareTo(uninit).Should().BePositive();
        low.CompareTo(low).Should().Be(0);
        low.CompareTo(high).Should().BeNegative();
        high.CompareTo(low).Should().BePositive();

        low.CompareTo(null).Should().BePositive();
        low.CompareTo((object)low).Should().Be(0);
        Action wrongObj = () => low.CompareTo("wrong-type");
        wrongObj.Should().Throw<ArgumentException>();

        var type = typeof(T);
        foreach (string op in new[] { "op_LessThan", "op_LessThanOrEqual", "op_GreaterThan", "op_GreaterThanOrEqual" })
        {
            var m = type.GetMethod(op);
            if (m is not null)
            {
                m.Invoke(null, [low, high]);
                m.Invoke(null, [high, low]);
            }
        }
    }
}
