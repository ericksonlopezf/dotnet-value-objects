// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using AwesomeAssertions;
using EricksonLopez.ValueObjects.Fiscal.Peru;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Peru.UnitTests;

public sealed class PeruExhaustiveCoverageTests
{
    [Fact]
    public void CpeTypeCode_CoversAll23OfficialCodes_FormattedParsing_Ordering_And_Errors()
    {
        CpeTypeCode[] all23 =
        [
            CpeTypeCode.Invoice, CpeTypeCode.Receipt, CpeTypeCode.PurchaseSettlement,
            CpeTypeCode.CreditNote, CpeTypeCode.DebitNote, CpeTypeCode.SenderDispatchGuide,
            CpeTypeCode.CashRegisterTicket, CpeTypeCode.FinancialSystemDocument, CpeTypeCode.PublicUtilityReceipt,
            CpeTypeCode.UrbanTransportTicket, CpeTypeCode.InterprovincialTransportTicket, CpeTypeCode.AfpDocument,
            CpeTypeCode.WithholdingReceipt, CpeTypeCode.CarrierDispatchGuide, CpeTypeCode.PerceptionReceipt,
            CpeTypeCode.InternalSalePerceptionReceipt, CpeTypeCode.NonScheduledAviationTicket,
            CpeTypeCode.EducationalInstitutionDocument, CpeTypeCode.SeaePaymentReceipt,
            CpeTypeCode.ComplementarySenderDispatchGuide, CpeTypeCode.ComplementaryCarrierDispatchGuide,
            CpeTypeCode.SpecialCreditNote, CpeTypeCode.SpecialDebitNote
        ];

        all23.Should().HaveCount(23);

        foreach (var cpe in all23)
        {
            cpe.IsInitialized.Should().BeTrue();
            CpeTypeCode.Create(cpe.Code).Value.Should().Be(cpe);
            CpeTypeCode.Create(cpe.ToString()).Value.Should().Be(cpe);
            CpeTypeCode.Parse(cpe.Code).Should().Be(cpe);
        }

        CpeTypeCode.Create((string?)null).IsFailure.Should().BeTrue();
        CpeTypeCode.Create(new string('0', 150)).IsFailure.Should().BeTrue();
        CpeTypeCode.Create("   ").IsFailure.Should().BeTrue();
        CpeTypeCode.Create("99").IsFailure.Should().BeTrue();
        CpeTypeCode.Create("01 - Wrong").IsFailure.Should().BeTrue();

        AssertStructOrderingAndDefaults(CpeTypeCode.Invoice, CpeTypeCode.SpecialDebitNote);
    }

    [Fact]
    public void AffectationTypeCode_CoversAll19OfficialCodes_Flags_IsFreeOperation_Ordering_And_Errors()
    {
        AffectationTypeCode[] all19 =
        [
            AffectationTypeCode.TaxedOnerous, AffectationTypeCode.TaxedWithdrawalPrize,
            AffectationTypeCode.TaxedWithdrawalDonation, AffectationTypeCode.TaxedWithdrawal,
            AffectationTypeCode.TaxedWithdrawalAdvertising, AffectationTypeCode.TaxedBonus,
            AffectationTypeCode.TaxedWithdrawalEmployees, AffectationTypeCode.TaxedIvap,
            AffectationTypeCode.ExemptOnerous, AffectationTypeCode.ExemptFreeTransfer,
            AffectationTypeCode.UnaffectedOnerous, AffectationTypeCode.UnaffectedWithdrawalBonus,
            AffectationTypeCode.UnaffectedWithdrawal, AffectationTypeCode.UnaffectedMedicalSamples,
            AffectationTypeCode.UnaffectedCollectiveAgreement, AffectationTypeCode.UnaffectedWithdrawalPrize,
            AffectationTypeCode.UnaffectedWithdrawalAdvertising, AffectationTypeCode.UnaffectedFreeTransfer,
            AffectationTypeCode.Export
        ];

        all19.Should().HaveCount(19);

        foreach (var aff in all19)
        {
            aff.IsInitialized.Should().BeTrue();
            bool expectedFree = aff.Code is not ("10" or "17" or "20" or "30" or "40");
            aff.IsTaxable.Should().Be(aff.Code.StartsWith('1'));
            aff.IsExempt.Should().Be(aff.Code.StartsWith('2'));
            aff.IsUnaffected.Should().Be(aff.Code.StartsWith('3'));
            aff.IsExportation.Should().Be(aff.Code == "40");
            aff.IsFreeOperation.Should().Be(expectedFree);
            AffectationTypeCode.Create(aff.Code).Value.Should().Be(aff);
            AffectationTypeCode.Create(aff.ToString()).Value.Should().Be(aff);
            AffectationTypeCode.Parse(aff.Code).Should().Be(aff);
        }

        default(AffectationTypeCode).IsFreeOperation.Should().BeFalse();
        AffectationTypeCode.Create((string?)null).IsFailure.Should().BeTrue();
        AffectationTypeCode.Create(new string('1', 150)).IsFailure.Should().BeTrue();
        AffectationTypeCode.Create("   ").IsFailure.Should().BeTrue();
        AffectationTypeCode.Create("99").IsFailure.Should().BeTrue();
        AffectationTypeCode.Create("10 - Wrong").IsFailure.Should().BeTrue();

        AssertStructOrderingAndDefaults(AffectationTypeCode.TaxedOnerous, AffectationTypeCode.Export);
    }

    [Fact]
    public void CpeIdentifier_Ruc_DetractionAccount_SunatProductCode_TaxPeriod_And_UbigeoCode_CoverAllBranches()
    {
        // CpeIdentifier across all series prefix rules
        (string Type, string ValidSeries, string InvalidSeries)[] seriesMatrix =
        [
            ("01", "f001", "B001"),
            ("03", "B001", "F001"),
            ("04", "L001", "F001"),
            ("07", "S001", "Z001"),
            ("08", "L001", "Z001"),
            ("09", "T001", "F001"),
            ("71", "E001", "F001"),
            ("14", "S001", "F001"),
            ("20", "R001", "F001"),
            ("31", "V001", "F001"),
            ("72", "E001", "F001"),
            ("40", "P001", "F001"),
            ("41", "E001", "F001"),
            ("87", "S001", "Z001"),
            ("88", "F001", "Z001"),
            ("12", "X001", "1001"),
        ];

        foreach (var (typeCode, validSeries, invalidSeries) in seriesMatrix)
        {
            CpeIdentifier.Create($"{typeCode}-{validSeries}-1").IsSuccess.Should().BeTrue($"Type {typeCode} + {validSeries}");
            CpeIdentifier.Create($"{typeCode}-{invalidSeries}-1").IsFailure.Should().BeTrue($"Type {typeCode} + {invalidSeries}");
        }

        CpeIdentifier.Create((string?)null).IsFailure.Should().BeTrue();
        CpeIdentifier.Create(new string('A', 200)).IsFailure.Should().BeTrue();
        CpeIdentifier.Create("01F001001").IsFailure.Should().BeTrue();
        CpeIdentifier.Create("ABC-F001-1").IsFailure.Should().BeTrue();
        CpeIdentifier.Create("99-F001-1").IsFailure.Should().BeTrue();
        CpeIdentifier.Create("01-F001").IsFailure.Should().BeTrue();
        CpeIdentifier.Create("01-F001-1-2").IsFailure.Should().BeTrue();
        CpeIdentifier.Create("01-F001-").IsFailure.Should().BeTrue();
        CpeIdentifier.Create("01-F001-12A").IsFailure.Should().BeTrue();
        CpeIdentifier.Create("01-F001-999999999999").IsFailure.Should().BeTrue();
        CpeIdentifier.Create("01-F0$1-1").IsFailure.Should().BeTrue();
        CpeIdentifier.Create("01-F01-1").IsFailure.Should().BeTrue();
        CpeIdentifier.Create("01-F001-0").IsFailure.Should().BeTrue();

        default(CpeIdentifier).Canonical.Should().BeEmpty();
        AssertStructOrderingAndDefaults(
            CpeIdentifier.Create("01-F001-1").Value,
            CpeIdentifier.Create("03-B001-2").Value);

        // Ruc & DetractionAccount (Tier-2 PII formatting & masking)
        Ruc defRuc = default;
        defRuc.ToMaskedString().Should().BeEmpty();
        defRuc.ToString("M", CultureInfo.InvariantCulture).Should().BeEmpty();
        var ruc1 = Ruc.Create("10123456781").Value;
        var ruc2 = Ruc.Create("20456789014").Value;
        ruc1.ToMaskedString().Should().StartWith("*");
        foreach (string? fmt in new string?[] { null, "", "G", "g" })
        {
            ruc1.ToString(fmt, CultureInfo.InvariantCulture).Should().Be("10123456781");
        }

        foreach (string fmt in new[] { "M", "m" })
        {
            ruc1.ToString(fmt, CultureInfo.InvariantCulture).Should().Be(ruc1.ToMaskedString());
        }

        Action badRucFmt = () => _ = ruc1.ToString("X", CultureInfo.InvariantCulture);
        badRucFmt.Should().Throw<FormatException>();
        Ruc.Create(new string('2', 80)).IsFailure.Should().BeTrue();
        Ruc.Create("   ".AsSpan()).IsFailure.Should().BeTrue();
        AssertUtf8SpanParsable<Ruc>("10123456781", "10123456789");
        AssertStructOrderingAndDefaults(ruc1, ruc2);

        DetractionAccount defDet = default;
        defDet.ToMaskedString().Should().BeEmpty();
        defDet.ToString("M", CultureInfo.InvariantCulture).Should().BeEmpty();
        var det1 = DetractionAccount.Create("00051123456").Value;
        var det2 = DetractionAccount.Create("00099654321").Value;
        det1.ToMaskedString().Should().StartWith("*");
        foreach (string? fmt in new string?[] { null, "", "G", "g" })
        {
            det1.ToString(fmt, CultureInfo.InvariantCulture).Should().Be("00051123456");
        }

        foreach (string fmt in new[] { "M", "m" })
        {
            det1.ToString(fmt, CultureInfo.InvariantCulture).Should().Be(det1.ToMaskedString());
        }

        Action badDetFmt = () => _ = det1.ToString("X", CultureInfo.InvariantCulture);
        badDetFmt.Should().Throw<FormatException>();
        DetractionAccount.Create(new string('0', 80)).IsFailure.Should().BeTrue();
        DetractionAccount.Create("   ".AsSpan()).IsFailure.Should().BeTrue();
        DetractionAccount.Create("00000000000").IsFailure.Should().BeTrue();
        DetractionAccount.Create("99051123456").IsFailure.Should().BeTrue();
        DetractionAccount.Create("0005112345A").IsFailure.Should().BeTrue();
        AssertSpanParsable<DetractionAccount>("00051123456", "99999999999");
        AssertStructOrderingAndDefaults(det1, det2);

        // CpeIdentifier series prefix matrix across all SUNAT Catálogo 01 document types
        (string TypeCode, string ValidSeries, string InvalidSeries)[] cpeSeriesMatrix =
        [
            ("01", "F001", "B001"),
            ("01", "E001", "T001"),
            ("03", "B001", "F001"),
            ("03", "E001", "T001"),
            ("04", "L001", "F001"),
            ("04", "E001", "B001"),
            ("07", "F001", "T001"),
            ("07", "B001", "R001"),
            ("07", "E001", "P001"),
            ("07", "L001", "V001"),
            ("07", "S001", "Z001"),
            ("08", "F001", "T001"),
            ("09", "T001", "F001"),
            ("09", "E001", "B001"),
            ("14", "S001", "F001"),
            ("14", "E001", "B001"),
            ("20", "R001", "F001"),
            ("20", "E001", "B001"),
            ("31", "V001", "F001"),
            ("31", "E001", "B001"),
            ("40", "P001", "F001"),
            ("40", "E001", "B001"),
            ("71", "T001", "F001"),
            ("72", "V001", "F001"),
            ("87", "S001", "T001"),
            ("87", "F001", "R001"),
            ("87", "B001", "P001"),
            ("88", "E001", "V001"),
            ("12", "X001", "1001"),
        ];

        foreach (var (tc, okSer, badSer) in cpeSeriesMatrix)
        {
            if (CpeTypeCode.Create(tc).IsSuccess)
            {
                CpeIdentifier.Create($"{tc}-{okSer}-1").IsSuccess.Should().BeTrue();
                CpeIdentifier.Create($"{tc}-{badSer}-1").IsFailure.Should().BeTrue();
            }
        }

        // SunatProductCode, TaxPeriod, UbigeoCode
        SunatProductCode.Create(new string('1', 80)).IsFailure.Should().BeTrue();
        SunatProductCode.Create(new string('1', 80).AsSpan(), new DateOnly(2026, 6, 1)).IsFailure.Should().BeTrue();
        SunatProductCode.Create("00000000", new DateOnly(2026, 6, 1)).IsFailure.Should().BeTrue();
        CpeIdentifier.Create(CpeTypeCode.Create("01").Value, new string('F', 60), 1).IsFailure.Should().BeTrue();
        CpeIdentifier.Create("ABC-F001-1").IsFailure.Should().BeTrue();
        Action rucShort10 = () => Ruc.CalculateVerificationDigit("123");
        rucShort10.Should().Throw<ArgumentException>();
        Action rucAlpha10 = () => Ruc.CalculateVerificationDigit("201234567A");
        rucAlpha10.Should().Throw<ArgumentException>();
        SunatProductCode.Create("   ".AsSpan()).IsFailure.Should().BeTrue();
        SunatProductCode.Create("10101599").IsSuccess.Should().BeTrue();
        AssertSpanParsable<SunatProductCode>("10101500", "00000000");
        AssertStructOrderingAndDefaults(
            SunatProductCode.Create("10101500").Value,
            SunatProductCode.Create("25101501").Value);

        TaxPeriod.Create(new string('2', 80)).IsFailure.Should().BeTrue();
        TaxPeriod.Create("   ".AsSpan()).IsFailure.Should().BeTrue();
        AssertSpanParsable<TaxPeriod>("202501", "202513");
        AssertStructOrderingAndDefaults(
            TaxPeriod.Create(2025, 1).Value,
            TaxPeriod.Create(2026, 12).Value);

        UbigeoCode.Create(new string('1', 80)).IsFailure.Should().BeTrue();
        UbigeoCode.Create("   ".AsSpan()).IsFailure.Should().BeTrue();
        UbigeoCode.Create("000101").IsFailure.Should().BeTrue();
        UbigeoCode.Create("150001").IsFailure.Should().BeTrue();
        UbigeoCode.Create("150100").IsFailure.Should().BeTrue();
        AssertSpanParsable<UbigeoCode>("150101", "990101");
        AssertStructOrderingAndDefaults(
            UbigeoCode.Create("010101").Value,
            UbigeoCode.Create("150101").Value);

        CpeIdentifier.Create(default, "F001", 1).IsFailure.Should().BeTrue();
        CpeIdentifier.Create(CpeTypeCode.Create("01").Value, "   ", 1).IsFailure.Should().BeTrue();
        Ruc.Create("20000000000").IsFailure.Should().BeTrue();
        SunatProductCode.Create("1010150A").IsFailure.Should().BeTrue();
        AssertSpanParsable<CpeIdentifier>("01-F001-1", "99-X001-0");
    }

    private static void AssertSpanParsable<T>(string valid, string invalid)
        where T : struct, IParsable<T>, ISpanParsable<T>
    {
        T.Parse(valid, CultureInfo.InvariantCulture).Should().Be(T.Parse(valid.AsSpan(), CultureInfo.InvariantCulture));
        T.TryParse(valid, CultureInfo.InvariantCulture, out _).Should().BeTrue();
        T.TryParse(valid.AsSpan(), CultureInfo.InvariantCulture, out _).Should().BeTrue();
        T.TryParse((string?)null, CultureInfo.InvariantCulture, out _).Should().BeFalse();
        T.TryParse(invalid, CultureInfo.InvariantCulture, out _).Should().BeFalse();
        T.TryParse(invalid.AsSpan(), CultureInfo.InvariantCulture, out _).Should().BeFalse();

        Action badStr = () => T.Parse(invalid, CultureInfo.InvariantCulture);
        badStr.Should().Throw<FormatException>();
        Action badLong = () => T.Parse(new string('X', 80), CultureInfo.InvariantCulture);
        badLong.Should().Throw<FormatException>();
        Action badSpan = () => T.Parse(invalid.AsSpan(), CultureInfo.InvariantCulture);
        badSpan.Should().Throw<FormatException>();
    }

    private static void AssertUtf8SpanParsable<T>(string valid, string invalid)
        where T : struct, IParsable<T>, ISpanParsable<T>, IUtf8SpanParsable<T>
    {
        AssertSpanParsable<T>(valid, invalid);

        byte[] validUtf8 = System.Text.Encoding.UTF8.GetBytes(valid);
        byte[] invalidUtf8 = System.Text.Encoding.UTF8.GetBytes(invalid);
        byte[] longUtf8 = new byte[120];

        T.Parse(validUtf8, CultureInfo.InvariantCulture).Should().Be(T.Parse(valid, CultureInfo.InvariantCulture));
        T.TryParse(validUtf8, CultureInfo.InvariantCulture, out _).Should().BeTrue();
        T.TryParse(invalidUtf8, CultureInfo.InvariantCulture, out _).Should().BeFalse();
        T.TryParse(longUtf8, CultureInfo.InvariantCulture, out _).Should().BeFalse();

        Action badUtf8 = () => T.Parse(invalidUtf8, CultureInfo.InvariantCulture);
        badUtf8.Should().Throw<FormatException>();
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
