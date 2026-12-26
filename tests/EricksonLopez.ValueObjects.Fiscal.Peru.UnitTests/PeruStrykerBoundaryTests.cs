// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using AwesomeAssertions;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Peru.UnitTests;

public sealed class PeruStrykerBoundaryTests
{
    private delegate T SpanParser<out T>(ReadOnlySpan<char> s, IFormatProvider? p);

    [Fact]
    public void CpeIdentifier_BoundariesCaseInsensitiveSeriesEqualsAndParseMessages_KillsMutants()
    {
        default(CpeIdentifier).Series.Should().BeEmpty();
        default(CpeIdentifier).IsInitialized.Should().BeFalse();

        CpeIdentifier.Create(CpeTypeCode.Invoice, "F001" + new string(' ', 60), 1).IsSuccess.Should().BeTrue();
        CpeIdentifier.Create(CpeTypeCode.Invoice, "F001" + new string(' ', 61), 1).IsFailure.Should().BeTrue();

        var c1 = CpeIdentifier.Create("01-f0z1-1").Value;
        c1.Series.Should().Be("F0Z1");
        CpeIdentifier.Create("12-a0z1-1").Value.Series.Should().Be("A0Z1");

        var cDiffType = CpeIdentifier.Create("03-B001-1").Value;
        var cDiffSeries = CpeIdentifier.Create("01-F002-1").Value;
        var cDiffNumber = CpeIdentifier.Create("01-F0Z1-2").Value;
        c1.Equals(cDiffType).Should().BeFalse();
        c1.Equals(cDiffSeries).Should().BeFalse();
        c1.Equals(cDiffNumber).Should().BeFalse();

        CpeIdentifier.Create(new string(' ', 55) + "01-F001-1").IsSuccess.Should().BeTrue();
        CpeIdentifier.Create(new string(' ', 56) + "01-F001-1").IsFailure.Should().BeTrue();
        CpeIdentifier.Create("-F001-1").IsFailure.Should().BeTrue();
        CpeIdentifier.Create("A1-F001-1").Error.Code.Should().Be("CpeTypeCode.InvalidCode");
        CpeIdentifier.Create("01 - Factura-F001-1").Error.Code.Should().Be("CpeIdentifier.InvalidFormat");
        CpeIdentifier.Create("1A-F001-1").IsFailure.Should().BeTrue();
        CpeIdentifier.Create("99-F001-1").Error.Code.Should().Be("CpeTypeCode.InvalidCode");
        CpeIdentifier.Create("01-F001--1").IsFailure.Should().BeTrue();
        CpeIdentifier.Create("01-F001-1-").IsFailure.Should().BeTrue();

        AssertParseAndCompare(c1, CpeIdentifier.Parse, CpeIdentifier.Parse, "CpeIdentifier");
    }

    [Fact]
    public void SunatProductCodeUbigeoTaxPeriodCpeTypeAffectationRucDetraction_KillsMutants()
    {
        // SunatProductCode
        var enforcDate = new DateOnly(2027, 1, 1);
        SunatProductCode.Create((string?)null, enforcDate).Error.Code.Should().Be("SunatProductCode.InvalidLength");
        SunatProductCode.Create((string?)null, enforcDate.AddDays(-1)).Error.Code.Should().Be("SunatProductCode.Required");
        SunatProductCode.Create(new string('A', 30), enforcDate.AddDays(-1)).IsSuccess.Should().BeTrue();
        SunatProductCode.Create(new string('A', 31), enforcDate.AddDays(-1)).IsFailure.Should().BeTrue();
        SunatProductCode.Create(new string(' ', 34) + new string('A', 30), enforcDate.AddDays(-1)).IsSuccess.Should().BeTrue();
        SunatProductCode.Create(new string(' ', 35) + new string('A', 30), enforcDate.AddDays(-1)).IsFailure.Should().BeTrue();
        SunatProductCode.Create(new string(' ', 56) + "10101501").IsSuccess.Should().BeTrue();
        SunatProductCode.Create(new string(' ', 57) + "10101501").IsFailure.Should().BeTrue();
        SunatProductCode.Create("00000000").IsFailure.Should().BeTrue();
        SunatProductCode.Create("00123456").IsFailure.Should().BeTrue();
        var prod = SunatProductCode.Create("10101501").Value;
        AssertParseAndCompare(prod, SunatProductCode.Parse, SunatProductCode.Parse, "SunatProductCode");

        // UbigeoCode
        default(UbigeoCode).DepartmentCode.Should().BeEmpty();
        default(UbigeoCode).ProvinceCode.Should().BeEmpty();
        default(UbigeoCode).DistrictCode.Should().BeEmpty();
        UbigeoCode.Create("000101").IsFailure.Should().BeTrue();
        UbigeoCode.Create("010101").IsSuccess.Should().BeTrue();
        UbigeoCode.Create("250101").IsSuccess.Should().BeTrue();
        UbigeoCode.Create("260101").IsFailure.Should().BeTrue();
        UbigeoCode.Create(new string(' ', 58) + "150101").IsSuccess.Should().BeTrue();
        UbigeoCode.Create(new string(' ', 59) + "150101").IsFailure.Should().BeTrue();
        AssertParseAndCompare(UbigeoCode.Create("150101").Value, UbigeoCode.Parse, UbigeoCode.Parse, "UbigeoCode");

        // TaxPeriod
        TaxPeriod.Create("199912").IsFailure.Should().BeTrue();
        TaxPeriod.Create("200001").Value.ToString().Should().Be("200001");
        TaxPeriod.Create("210012").Value.ToString().Should().Be("210012");
        TaxPeriod.Create("210101").IsFailure.Should().BeTrue();
        TaxPeriod.Create("202600").IsFailure.Should().BeTrue();
        TaxPeriod.Create("202613").IsFailure.Should().BeTrue();
        TaxPeriod.Create(new string(' ', 58) + "202604").IsSuccess.Should().BeTrue();
        TaxPeriod.Create(new string(' ', 59) + "202604").IsFailure.Should().BeTrue();
        AssertParseAndCompare(TaxPeriod.Create("202604").Value, TaxPeriod.Parse, TaxPeriod.Parse, "TaxPeriod");

        // CpeTypeCode & AffectationTypeCode
        default(CpeTypeCode).Code.Should().BeEmpty();
        default(CpeTypeCode).Name.Should().BeEmpty();
        CpeTypeCode.Create(" - Factura").IsFailure.Should().BeTrue();
        CpeTypeCode.Create(new string(' ', 126) + "01").IsSuccess.Should().BeTrue();
        CpeTypeCode.Create(new string(' ', 127) + "01").IsFailure.Should().BeTrue();
        AssertParseAndCompare(CpeTypeCode.Invoice, CpeTypeCode.Parse, CpeTypeCode.Parse, "CpeTypeCode");

        default(AffectationTypeCode).Code.Should().BeEmpty();
        default(AffectationTypeCode).Description.Should().BeEmpty();
        AffectationTypeCode.Create(" - Gravado").IsFailure.Should().BeTrue();
        AffectationTypeCode.Create(new string(' ', 126) + "10").IsSuccess.Should().BeTrue();
        AffectationTypeCode.Create(new string(' ', 127) + "10").IsFailure.Should().BeTrue();
        AssertParseAndCompare(AffectationTypeCode.TaxedOnerous, AffectationTypeCode.Parse, AffectationTypeCode.Parse, "AffectationTypeCode");

        // Ruc & DetractionAccount
        var ruc = Ruc.Create("20456789014").Value;
        ruc.Prefix.Should().Be(20);
        ruc.ToMaskedString().Should().Be("*******9014");
        Ruc.Create(new string('2', 64)).IsFailure.Should().BeTrue();
        Ruc.Create(new string('2', 65)).IsFailure.Should().BeTrue();
        Ruc.TryParse(new byte[64], null, out _).Should().BeFalse();
        Ruc.TryParse(new byte[65], null, out _).Should().BeFalse();
        Ruc.Create("20000000001").IsFailure.Should().BeTrue();
        Action rucLen = () => _ = Ruc.CalculateVerificationDigit("12345");
        Action rucChar = () => _ = Ruc.CalculateVerificationDigit("123456789A");
        rucLen.Should().Throw<ArgumentException>().Which.Message.Should().Contain("10 ASCII numeric digits");
        rucChar.Should().Throw<ArgumentException>().Which.Message.Should().Contain("only ASCII numeric digits");
        Action rucFmt = () => _ = ruc.ToString("Z", CultureInfo.InvariantCulture);
        rucFmt.Should().Throw<FormatException>().Which.Message.Should().Be("The 'Z' format string is not supported.");
        Action rucCmp = () => _ = ((IComparable)ruc).CompareTo("bad");
        rucCmp.Should().Throw<ArgumentException>().Which.Message.Should().Contain("Object must be of type Ruc.");
        Action rucNull = () => _ = Ruc.Parse((string)null!, CultureInfo.InvariantCulture);
        rucNull.Should().Throw<ArgumentNullException>();

        var det = DetractionAccount.Create("00123456789").Value;
        det.ToMaskedString().Should().Be("*******6789");
        DetractionAccount.Create(new string('0', 64)).IsFailure.Should().BeTrue();
        DetractionAccount.Create(new string('0', 65)).IsFailure.Should().BeTrue();
        Action detFmt = () => _ = det.ToString("Z", CultureInfo.InvariantCulture);
        detFmt.Should().Throw<FormatException>().Which.Message.Should().Be("The 'Z' format string is not supported.");
        Action detCmp = () => _ = ((IComparable)det).CompareTo("bad");
        detCmp.Should().Throw<ArgumentException>().Which.Message.Should().Contain("Object must be of type DetractionAccount.");
        Action detNull = () => _ = DetractionAccount.Parse((string)null!, CultureInfo.InvariantCulture);
        detNull.Should().Throw<ArgumentNullException>();
    }

    private static void AssertParseAndCompare<T>(
        T sample,
        Func<string, IFormatProvider?, T> parseStr,
        SpanParser<T> parseSpan,
        string label)
        where T : struct, IComparable
    {
        Action pNull = () => _ = parseStr(null!, CultureInfo.InvariantCulture);
        pNull.Should().Throw<ArgumentNullException>();

        string bad32 = new string('x', 32);
        string bad33 = new string('x', 33);
        Action p32 = () => _ = parseStr(bad32, CultureInfo.InvariantCulture);
        Action p33 = () => _ = parseStr(bad33, CultureInfo.InvariantCulture);
        Action ps32 = () => _ = parseSpan(bad32.AsSpan(), CultureInfo.InvariantCulture);
        Action ps33 = () => _ = parseSpan(bad33.AsSpan(), CultureInfo.InvariantCulture);

        p32.Should().Throw<FormatException>().Which.Message.Should().Be($"Invalid {label}: '{bad32}'.");
        p33.Should().Throw<FormatException>().Which.Message.Should().Be($"Invalid {label}.");
        ps32.Should().Throw<FormatException>().Which.Message.Should().Be($"Invalid {label}: '{bad32}'.");
        ps33.Should().Throw<FormatException>().Which.Message.Should().Be($"Invalid {label}.");

        Action cmpBad = () => _ = sample.CompareTo("bad");
        cmpBad.Should().Throw<ArgumentException>().Which.Message.Should().Contain($"Object must be of type {typeof(T).Name}.");
    }
}
