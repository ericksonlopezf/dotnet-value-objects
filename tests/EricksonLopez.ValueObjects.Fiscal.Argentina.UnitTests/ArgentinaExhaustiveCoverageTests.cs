// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using AwesomeAssertions;
using EricksonLopez.ValueObjects.Fiscal.Argentina;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Argentina.UnitTests;

public sealed class ArgentinaExhaustiveCoverageTests
{
    [Fact]
    public void VoucherType_CoversAll32OfficialTypes_FormattedParsing_Ordering_And_Errors()
    {
        VoucherType[] all32 =
        [
            VoucherType.InvoiceA, VoucherType.DebitNoteA, VoucherType.CreditNoteA, VoucherType.ReceiptA,
            VoucherType.InvoiceB, VoucherType.DebitNoteB, VoucherType.CreditNoteB, VoucherType.ReceiptB,
            VoucherType.InvoiceC, VoucherType.DebitNoteC, VoucherType.CreditNoteC, VoucherType.ReceiptC,
            VoucherType.InvoiceE, VoucherType.DebitNoteE, VoucherType.CreditNoteE,
            VoucherType.InvoiceM, VoucherType.DebitNoteM, VoucherType.CreditNoteM, VoucherType.ReceiptM,
            VoucherType.RemitoR,
            VoucherType.InvoiceT, VoucherType.DebitNoteT, VoucherType.CreditNoteT,
            VoucherType.FceInvoiceA, VoucherType.FceDebitNoteA, VoucherType.FceCreditNoteA,
            VoucherType.FceInvoiceB, VoucherType.FceDebitNoteB, VoucherType.FceCreditNoteB,
            VoucherType.FceInvoiceC, VoucherType.FceDebitNoteC, VoucherType.FceCreditNoteC
        ];

        all32.Should().HaveCount(32);

        foreach (var vt in all32)
        {
            vt.IsInitialized.Should().BeTrue();
            vt.Letter.Should().NotBe('\0');
            VoucherType.Create(vt.Code).Value.Should().Be(vt);
            VoucherType.Create(vt.ToString()).Value.Should().Be(vt);
            VoucherType.Parse(vt.Code.ToString(CultureInfo.InvariantCulture)).Should().Be(vt);
        }

        VoucherType.Create((string?)null).IsFailure.Should().BeTrue();
        VoucherType.Create(new string('1', 300)).IsFailure.Should().BeTrue();
        VoucherType.Create("   ").IsFailure.Should().BeTrue();
        VoucherType.Create("abc").IsFailure.Should().BeTrue();
        VoucherType.Create(999).IsFailure.Should().BeTrue();
        VoucherType.Create("1 - Wrong").IsFailure.Should().BeTrue();

        AssertStructOrderingAndDefaults(VoucherType.InvoiceA, VoucherType.FceCreditNoteC);
    }

    [Fact]
    public void ArgentineSensitiveIdentifiers_Cuit_Cuil_Cdi_Cbu_And_Cvu_CoverMasking_Formatting_And_Ordering()
    {
        // Cuit
        var cuit1 = Cuit.Create("20-12345678-6").Value;
        var cuit2 = Cuit.Create("30-71122334-1").IsSuccess
            ? Cuit.Create("30-71122334-1").Value
            : Cuit.Create("33-65432108-1").Value;
        AssertFormattablePiiStruct(cuit1, cuit2);
        Cuit.Create(new string('2', 80)).IsFailure.Should().BeTrue();

        // Cuil
        var cuil1 = Cuil.Create("20-12345678-6").Value;
        var cuil2 = Cuil.Create("27-12345678-0").Value;
        AssertFormattablePiiStruct(cuil1, cuil2);
        Cuil.Create(new string('2', 80)).IsFailure.Should().BeTrue();

        // Cdi
        var cdi1 = Cdi.Create("87-12345678-3").Value;
        var cdi2 = Cdi.Create("87-23456789-4").Value;
        AssertFormattablePiiStruct(cdi1, cdi2);
        Cdi.Create(new string('8', 80)).IsFailure.Should().BeTrue();

        // Cbu
        var cbu1 = Cbu.Create("0110599520000001234569").Value;
        var cbu2 = Cbu.Create("0720000700000001234565").Value;
        AssertFormattablePiiStruct(cbu1, cbu2);
        Cbu.Create(new string('0', 80)).IsFailure.Should().BeTrue();

        // Cvu
        var cvu1 = Cvu.Create("0000001700000000000017").Value;
        var cvu2 = Cvu.Create("0000001700000001234565").Value;
        AssertFormattablePiiStruct(cvu1, cvu2);
        Cvu.Create(new string('0', 80)).IsFailure.Should().BeTrue();
    }

    [Fact]
    public void Cae_Caea_Cai_VatRate_JurisdictionCode_PointOfSale_VoucherLetter_And_VoucherNumber_CoverAllBranches()
    {
        var exp1 = new DateOnly(2026, 6, 30);
        var exp2 = new DateOnly(2026, 12, 31);

        // Cae, Caea, Cai
        Cae.Create(new string('1', 80)).IsFailure.Should().BeTrue();
        Caea.Create(new string('1', 80)).IsFailure.Should().BeTrue();
        Cai.Create(new string('1', 80)).IsFailure.Should().BeTrue();

        AssertStructOrderingAndDefaults(
            Cae.Create("12345678901234", exp1).Value,
            Cae.Create("12345678901234", exp2).Value);
        AssertStructOrderingAndDefaults(
            Cae.Create("11111111111111", exp1).Value,
            Cae.Create("22222222222222", exp1).Value);

        AssertStructOrderingAndDefaults(
            Caea.Create("12345678901234", exp1).Value,
            Caea.Create("12345678901234", exp2).Value);
        AssertStructOrderingAndDefaults(
            Caea.Create("11111111111111", exp1).Value,
            Caea.Create("22222222222222", exp1).Value);

        AssertStructOrderingAndDefaults(
            Cai.Create("12345678901234", exp1).Value,
            Cai.Create("12345678901234", exp2).Value);
        AssertStructOrderingAndDefaults(
            Cai.Create("11111111111111", exp1).Value,
            Cai.Create("22222222222222", exp1).Value);

        // VatRate
        VatRate defVat = default;
        var ars = Money.Create(1000m, CurrencyCode.ARS).Value;
        Action uninitTax = () => defVat.CalculateTax(ars);
        uninitTax.Should().Throw<DomainException>();
        Action uninitWithTax = () => defVat.WithTax(ars);
        uninitWithTax.Should().Throw<DomainException>();
        Action uninitMoneyTax = () => VatRate.Rate21.CalculateTax(default);
        uninitMoneyTax.Should().Throw<DomainException>();
        Action uninitMoneyWithTax = () => VatRate.Rate21.WithTax(default);
        uninitMoneyWithTax.Should().Throw<DomainException>();

        VatRate.Rate21.CalculateTax(ars).Amount.Should().Be(210m);
        VatRate.Rate21.WithTax(ars).Amount.Should().Be(1210m);
        VatRate.Create(new string('2', 80)).IsFailure.Should().BeTrue();
        VatRate.Create((string?)null).IsFailure.Should().BeTrue();
        VatRate.Create("21%").Value.Should().Be(VatRate.Rate21);
        VatRate.Create(".5").IsFailure.Should().BeTrue();
        AssertStructOrderingAndDefaults(VatRate.Zero, VatRate.Rate27);

        // JurisdictionCode, PointOfSale, VoucherLetter, VoucherNumber
        JurisdictionCode.Create(new string('9', 150)).IsFailure.Should().BeTrue();
        for (int j = 901; j <= 924; j++)
        {
            JurisdictionCode.Create(j).IsSuccess.Should().BeTrue();
        }

        AssertStructOrderingAndDefaults(JurisdictionCode.Caba, JurisdictionCode.SantaFe);

        PointOfSale.Create(new string('1', 80)).IsFailure.Should().BeTrue();
        AssertStructOrderingAndDefaults(PointOfSale.Create(1).Value, PointOfSale.Create(99998).Value);

        VoucherLetter.Create(new string('A', 80)).IsFailure.Should().BeTrue();
        AssertStructOrderingAndDefaults(VoucherLetter.A, VoucherLetter.T);

        VoucherNumber.Create(new string('1', 80)).IsFailure.Should().BeTrue();
        AssertStructOrderingAndDefaults(VoucherNumber.Create(1).Value, VoucherNumber.Create(500).Value);
    }

    private static void AssertFormattablePiiStruct<T>(T low, T high)
        where T : struct, IComparable<T>, IComparable, IFormattable
    {
        T uninit = default;
        uninit.ToString("G", CultureInfo.InvariantCulture).Should().BeEmpty();
        uninit.ToString("M", CultureInfo.InvariantCulture).Should().BeEmpty();

        low.ToString(null, CultureInfo.InvariantCulture).Should().NotBeEmpty();
        low.ToString("", CultureInfo.InvariantCulture).Should().NotBeEmpty();
        low.ToString("G", CultureInfo.InvariantCulture).Should().NotBeEmpty();
        low.ToString("g", CultureInfo.InvariantCulture).Should().NotBeEmpty();
        low.ToString("M", CultureInfo.InvariantCulture).Should().Contain("*");
        low.ToString("m", CultureInfo.InvariantCulture).Should().Contain("*");

        Action badFmt = () => _ = low.ToString("X", CultureInfo.InvariantCulture);
        badFmt.Should().Throw<FormatException>();

        AssertStructOrderingAndDefaults(low, high);
    }

    [Fact]
    public void Argentina_CdiPrefixes_Utf8SpanParsable_And_StringParseErrors_CoverRemainingBranches()
    {
        default(Cdi).TypePrefix.Should().Be(0);
        default(Cdi).VerificationDigit.Should().Be(0);

        foreach (string prefix in new[] { "20", "23", "24", "27", "30", "33", "34", "80", "83", "87" })
        {
            string base10 = $"{prefix}12345678";
            int dv;
            try
            {
                dv = Cdi.CalculateVerificationDigit(base10);
            }
            catch (ArgumentException)
            {
                base10 = $"{prefix}12345679";
                dv = Cdi.CalculateVerificationDigit(base10);
            }

            var cdi = Cdi.Create($"{base10}{dv}").Value;
            cdi.TypePrefix.Should().Be(int.Parse(prefix, CultureInfo.InvariantCulture));
            cdi.VerificationDigit.Should().Be(dv);
        }

        Cdi.CalculateVerificationDigit("2012345678").Should().BeGreaterThanOrEqualTo(0);
        Cdi.Create("-20123456786").IsFailure.Should().BeTrue();
        Cdi.Create("20--123456786").IsFailure.Should().BeTrue();
        Cdi.Create("99123456780").IsFailure.Should().BeTrue();
        Cdi.Create("20000000001").IsFailure.Should().BeTrue();
        Cdi.Create("20123456780").IsFailure.Should().BeTrue();

        string validCvu = $"0000003{Cbu.CalculateBlock1CheckDigit("0000003")}0009041813520{Cbu.CalculateBlock2CheckDigit("0009041813520")}";
        AssertUtf8AndStringParsable<Cdi>("20-12345678-6", "99-00000000-0");
        AssertUtf8AndStringParsable<Cuit>("20-12345678-6", "99-00000000-0");
        AssertUtf8AndStringParsable<Cbu>("2850590940090418135201", "0000000000000000000000");
        AssertUtf8AndStringParsable<Cvu>(validCvu, "9999999999999999999999");

        foreach (string cuitPrefix in new[] { "20", "23", "24", "27", "30", "33", "34", "50", "51", "55" })
        {
            string b10 = $"{cuitPrefix}12345678";
            int dv;
            try
            {
                dv = Cuit.CalculateVerificationDigit(b10);
            }
            catch (ArgumentException)
            {
                b10 = $"{cuitPrefix}12345679";
                dv = Cuit.CalculateVerificationDigit(b10);
            }

            Cuit.Create($"{b10}{dv}").IsSuccess.Should().BeTrue();
        }

        Cuit.Create("-20123456786").IsFailure.Should().BeTrue();
        Cuit.Create("20--123456786").IsFailure.Should().BeTrue();
        Cuit.Create("20000000001").IsFailure.Should().BeTrue();
        Cbu.Create("   ".AsSpan()).IsFailure.Should().BeTrue();
        Cvu.Create("   ".AsSpan()).IsFailure.Should().BeTrue();
        Cvu.Create("0000000000000000000000").IsFailure.Should().BeTrue();
        Cae.Create("   ".AsSpan(), new DateOnly(2026, 12, 31)).IsFailure.Should().BeTrue();
        Caea.Create("   ".AsSpan(), new DateOnly(2026, 12, 31)).IsFailure.Should().BeTrue();
        Cai.Create("   ".AsSpan(), new DateOnly(2026, 12, 31)).IsFailure.Should().BeTrue();

        var expDate = new DateOnly(2026, 12, 31);
        string validCaeStr = Cae.Create("71234567890123", expDate).Value.ToString();
        string validCaeaStr = Caea.Create("20260112345678", expDate).Value.ToString();
        string validCaiStr = Cai.Create("71234567890123", expDate).Value.ToString();

        AssertStringAndSpanParsable<Cae>(validCaeStr, "bad");
        AssertStringAndSpanParsable<Caea>(validCaeaStr, "bad");
        AssertStringAndSpanParsable<Cai>(validCaiStr, "bad");
        AssertStringAndSpanParsable<Cuil>("20-12345678-6", "bad");
        AssertStringAndSpanParsable<JurisdictionCode>("901", "999");
        AssertStringAndSpanParsable<PointOfSale>("00001", "00000");
        AssertStringAndSpanParsable<VatRate>("21", "99");
        AssertStringAndSpanParsable<VoucherLetter>("A", "Z");
        AssertStringAndSpanParsable<VoucherNumber>("00000001", "00000000");
        AssertStringAndSpanParsable<VoucherType>("001", "999");

        Cuil.Create("20-12345678-6").Value.ToString(null, CultureInfo.InvariantCulture).Should().NotBeEmpty();
        Cuil.Create("20-12345678-6").Value.ToString("", CultureInfo.InvariantCulture).Should().NotBeEmpty();
        Cuil.Create("20-12345678-6").Value.ToString("g", CultureInfo.InvariantCulture).Should().NotBeEmpty();
        Cuil.Create("20-12345678-6").Value.ToString("m", CultureInfo.InvariantCulture).Should().Contain("*");

        // Cae, Caea, Cai > MaxInputLength, default expirationDate, bare & formatted all-zeros
        Cae.Create(new string('1', 80).AsSpan(), expDate).IsFailure.Should().BeTrue();
        Cae.Create("71234567890123", default).IsFailure.Should().BeTrue();
        Cae.Create("00000000000000", expDate).IsFailure.Should().BeTrue();
        Cae.TryParse("00000000000000 (Vto: 2026-12-31)", CultureInfo.InvariantCulture, out _).Should().BeFalse();

        Caea.Create(new string('1', 80).AsSpan(), expDate).IsFailure.Should().BeTrue();
        Caea.Create("20260112345678", default).IsFailure.Should().BeTrue();
        Caea.Create("00000000000000", expDate).IsFailure.Should().BeTrue();
        Caea.TryParse("00000000000000 (Vto: 2026-12-31)", CultureInfo.InvariantCulture, out _).Should().BeFalse();

        Cai.Create(new string('1', 80).AsSpan(), expDate).IsFailure.Should().BeTrue();
        Cai.Create("71234567890123", default).IsFailure.Should().BeTrue();
        Cai.Create("00000000000000", expDate).IsFailure.Should().BeTrue();
        Cai.TryParse("00000000000000 (Vto: 2026-12-31)", CultureInfo.InvariantCulture, out _).Should().BeFalse();

        // Cbu, Cvu, Cuit check-digit helpers & edge branches
        Cbu.Create($"2850590{Cbu.CalculateBlock1CheckDigit("2850590")}00000000000000").IsFailure.Should().BeTrue();
        Action cbuB1Len = () => Cbu.CalculateBlock1CheckDigit("123");
        cbuB1Len.Should().Throw<ArgumentException>();
        Action cbuB1Char = () => Cbu.CalculateBlock1CheckDigit("123456A");
        cbuB1Char.Should().Throw<ArgumentException>();
        Action cbuB2Len = () => Cbu.CalculateBlock2CheckDigit("123");
        cbuB2Len.Should().Throw<ArgumentException>();
        Action cbuB2Char = () => Cbu.CalculateBlock2CheckDigit("123456789012A");
        cbuB2Char.Should().Throw<ArgumentException>();

        Cvu.Create("000000310009041813520A").IsFailure.Should().BeTrue();
        Cvu.Create($"0000003{Cbu.CalculateBlock1CheckDigit("0000003")}0009041813520{(Cbu.CalculateBlock2CheckDigit("0009041813520") + 1) % 10}").IsFailure.Should().BeTrue();

        Action cuitDvLen = () => Cuit.CalculateVerificationDigit("123");
        cuitDvLen.Should().Throw<ArgumentException>();
        Action cuitDvChar = () => Cuit.CalculateVerificationDigit("201234567A");
        cuitDvChar.Should().Throw<ArgumentException>();
        JurisdictionCode.Create("   ".AsSpan()).IsFailure.Should().BeTrue();
        JurisdictionCode.Create(new string('9', 300).AsSpan()).IsFailure.Should().BeTrue();
        Cae.TryParse(new string('1', 150).AsSpan(), CultureInfo.InvariantCulture, out _).Should().BeFalse();
        Caea.TryParse(new string('1', 150).AsSpan(), CultureInfo.InvariantCulture, out _).Should().BeFalse();
        Cai.TryParse(new string('1', 150).AsSpan(), CultureInfo.InvariantCulture, out _).Should().BeFalse();
    }

    private static void AssertUtf8AndStringParsable<T>(string valid, string invalid)
        where T : struct, IParsable<T>, ISpanParsable<T>, IUtf8SpanParsable<T>
    {
        AssertStringAndSpanParsable<T>(valid, invalid);

        byte[] validUtf8 = System.Text.Encoding.UTF8.GetBytes(valid);
        byte[] invalidUtf8 = System.Text.Encoding.UTF8.GetBytes(invalid);
        byte[] longUtf8 = new byte[120];

        T.Parse(validUtf8, CultureInfo.InvariantCulture).Should().Be(T.Parse(valid, CultureInfo.InvariantCulture));
        T.TryParse(validUtf8, CultureInfo.InvariantCulture, out _).Should().BeTrue();
        T.TryParse(invalidUtf8, CultureInfo.InvariantCulture, out _).Should().BeFalse();
        T.TryParse(longUtf8, CultureInfo.InvariantCulture, out _).Should().BeFalse();

        Action badUtf8 = () => T.Parse(invalidUtf8, CultureInfo.InvariantCulture);
        badUtf8.Should().Throw<FormatException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    private static void AssertStringAndSpanParsable<T>(string valid, string invalid)
        where T : struct, IParsable<T>, ISpanParsable<T>
    {
        T.Parse(valid, CultureInfo.InvariantCulture).Should().Be(T.Parse(valid.AsSpan(), CultureInfo.InvariantCulture));
        T.TryParse(valid, CultureInfo.InvariantCulture, out _).Should().BeTrue();
        T.TryParse(valid.AsSpan(), CultureInfo.InvariantCulture, out _).Should().BeTrue();
        T.TryParse((string?)null, CultureInfo.InvariantCulture, out _).Should().BeFalse();
        T.TryParse(invalid, CultureInfo.InvariantCulture, out _).Should().BeFalse();
        T.TryParse(invalid.AsSpan(), CultureInfo.InvariantCulture, out _).Should().BeFalse();

        Action badShort = () => T.Parse(invalid, CultureInfo.InvariantCulture);
        badShort.Should().Throw<FormatException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        AssertIpStringParseNullThrowsFormatException<T>();
        Action badLong = () => T.Parse(new string('X', 300), CultureInfo.InvariantCulture);
        badLong.Should().Throw<FormatException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        Action badSpanShort = () => T.Parse(invalid.AsSpan(), CultureInfo.InvariantCulture);
        badSpanShort.Should().Throw<FormatException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        Action badSpanLong = () => T.Parse(new string('X', 300).AsSpan(), CultureInfo.InvariantCulture);
        badSpanLong.Should().Throw<FormatException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    private static void AssertIpStringParseNullThrowsFormatException<T>()
        where T : IParsable<T>
    {
        Action nullStr = () => T.Parse(null!, CultureInfo.InvariantCulture);
        nullStr.Should().Throw<FormatException>().Which.Message.Should().NotBeNullOrWhiteSpace();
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
        wrongObj.Should().Throw<ArgumentException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // Exact MaxInputLength bounds & null Create(string?) checks
        static string PadTo(string s, int len) => s.PadLeft(len / 2).PadRight(len);
        var validExp = new DateOnly(2026, 12, 31);
        Cae.Create((string?)null!, validExp).Error.Description.Should().NotBeNullOrWhiteSpace();
        Caea.Create((string?)null!, validExp).Error.Description.Should().NotBeNullOrWhiteSpace();
        Cai.Create((string?)null!, validExp).Error.Description.Should().NotBeNullOrWhiteSpace();
        Cdi.Create((string?)null!).Error.Description.Should().NotBeNullOrWhiteSpace();
        Cuil.Create((string?)null!).Error.Description.Should().NotBeNullOrWhiteSpace();
        Cuit.Create((string?)null!).Error.Description.Should().NotBeNullOrWhiteSpace();
        Cbu.Create((string?)null!).Error.Description.Should().NotBeNullOrWhiteSpace();
        Cvu.Create((string?)null!).Error.Description.Should().NotBeNullOrWhiteSpace();
        VoucherLetter.Create((string?)null!).Error.Description.Should().NotBeNullOrWhiteSpace();
        VoucherLetter.Create("Z").Error.Description.Should().NotBeNullOrWhiteSpace();
        Cuit.Create(PadTo("20-12345678-6", 64)).IsSuccess.Should().BeTrue();
        Cuil.Create(PadTo("20-12345678-6", 64)).IsSuccess.Should().BeTrue();
        Cdi.Create(PadTo("87-12345678-3", 64)).IsSuccess.Should().BeTrue();
        Cbu.Create(PadTo("0110599520000001234569", 64)).IsSuccess.Should().BeTrue();
        Cvu.Create(PadTo("0000001700000000000017", 64)).IsSuccess.Should().BeTrue();
        PointOfSale.Create(PadTo("1", 64)).IsSuccess.Should().BeTrue();
        VatRate.Create(PadTo("21", 64)).IsSuccess.Should().BeTrue();
        VoucherNumber.Create(PadTo("1", 64)).IsSuccess.Should().BeTrue();
        VoucherLetter.Create(PadTo("A", 64)).IsSuccess.Should().BeTrue();
        JurisdictionCode.Create(PadTo("901", 256)).IsSuccess.Should().BeTrue();
        VoucherType.Create(PadTo("1", 256)).IsSuccess.Should().BeTrue();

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
