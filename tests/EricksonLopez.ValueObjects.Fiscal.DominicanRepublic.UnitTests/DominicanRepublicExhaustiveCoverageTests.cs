// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using AwesomeAssertions;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.UnitTests;

public sealed class DominicanRepublicExhaustiveCoverageTests
{
    [Fact]
    public void WithholdingRate_And_DgiiWithholdingRate_CoverAllFactories_Arithmetic_Parsing_And_Ordering()
    {
        // WithholdingRate
        WithholdingRate defWr = default;
        defWr.IsEmpty.Should().BeTrue();
        defWr.IsStatutory.Should().BeFalse();
        defWr.ToString().Should().BeEmpty();
        defWr.ComputeWithholding(100m).IsFailure.Should().BeTrue();

        WithholdingRate.Zero.Percentage.Should().Be(0m);
        WithholdingRate.Create(-1m).IsFailure.Should().BeTrue();
        WithholdingRate.Create(101m).IsFailure.Should().BeTrue();
        WithholdingRate.Create(10.1234567m).IsFailure.Should().BeTrue();
        WithholdingRate.FromFraction(-0.1m).IsFailure.Should().BeTrue();
        WithholdingRate.FromFraction(1.1m).IsFailure.Should().BeTrue();
        WithholdingRate.FromFraction(0.123456789m).IsFailure.Should().BeTrue();

        foreach (decimal pct in new[] { 2m, 5m, 10m, 27m, 30m, 100m })
        {
            var wr = WithholdingRate.Create(pct).Value;
            wr.IsStatutory.Should().BeTrue();
            wr.IsEmpty.Should().BeFalse();
            wr.ToString().Should().EndWith("%");
        }

        var wr10 = WithholdingRate.FromFraction(0.10m).Value;
        wr10.ComputeWithholding(-10m).IsFailure.Should().BeTrue();
        wr10.ComputeWithholding(100m, -1).IsFailure.Should().BeTrue();
        wr10.ComputeWithholding(100m, 29).IsFailure.Should().BeTrue();
        wr10.ComputeWithholding(1000m).Value.Should().Be(100m);

        var dop1000 = Money.Create(1000m, CurrencyCode.DOP).Value;
        wr10.CalculateWithholding(dop1000).Amount.Should().Be(100m);
        Action wrUninitCalc = () => defWr.CalculateWithholding(dop1000);
        wrUninitCalc.Should().Throw<DomainException>();
        Action wrMoneyUninit = () => wr10.CalculateWithholding(default);
        wrMoneyUninit.Should().Throw<DomainException>();
        Action wrMoneyNeg = () => wr10.CalculateWithholding(Money.Create(-50m, CurrencyCode.DOP).Value);
        wrMoneyNeg.Should().Throw<DomainException>();

        WithholdingRate.Parse("10%", CultureInfo.InvariantCulture).Should().Be(wr10);
        WithholdingRate.TryParse((string?)null, null, out _).Should().BeFalse();
        WithholdingRate.TryParse("10%", null, out var parsedWr).Should().BeTrue();
        parsedWr.Should().Be(wr10);
        WithholdingRate.TryParse("150%", null, out _).Should().BeFalse();
        WithholdingRate.TryParse("abc", null, out _).Should().BeFalse();
        Action badWrParse1 = () => WithholdingRate.Parse("150%");
        badWrParse1.Should().Throw<FormatException>();
        Action badWrParse2 = () => WithholdingRate.Parse("abc");
        badWrParse2.Should().Throw<FormatException>();

        AssertStructOrderingAndDefaults(WithholdingRate.Create(2m).Value, wr10);

        // DgiiWithholdingRate
        DgiiWithholdingRate defDwr = default;
        defDwr.IsStatutory.Should().BeFalse();
        defDwr.ToString().Should().BeEmpty();
        defDwr.ComputeWithholding(100m).IsFailure.Should().BeTrue();

        DgiiWithholdingRate[] presets =
        [
            DgiiWithholdingRate.Zero,
            DgiiWithholdingRate.IsrTwoPercent,
            DgiiWithholdingRate.IsrStateFivePercent,
            DgiiWithholdingRate.IsrProfessionalTenPercent,
            DgiiWithholdingRate.IsrNonResidentTwentySevenPercent,
            DgiiWithholdingRate.ItbisThirtyPercent,
            DgiiWithholdingRate.ItbisOneHundredPercent
        ];

        foreach (var p in presets)
        {
            p.IsInitialized.Should().BeTrue();
            p.ToString().Should().EndWith("%");
        }

        DgiiWithholdingRate.IsrProfessionalTenPercent.IsStatutory.Should().BeTrue();
        DgiiWithholdingRate.FromFraction(-0.1m).IsFailure.Should().BeTrue();
        DgiiWithholdingRate.FromFraction(0.123456789m).IsFailure.Should().BeTrue();
        DgiiWithholdingRate.FromFraction(0.15m, requireStatutoryRate: true).IsFailure.Should().BeTrue();
        DgiiWithholdingRate.Create(-1m).IsFailure.Should().BeTrue();
        DgiiWithholdingRate.Create(10.1234567m).IsFailure.Should().BeTrue();
        DgiiWithholdingRate.Create(10m, requireStatutoryRate: true).IsSuccess.Should().BeTrue();

        var dwr10 = DgiiWithholdingRate.IsrProfessionalTenPercent;
        dwr10.ComputeWithholding(-10m).IsFailure.Should().BeTrue();
        dwr10.ComputeWithholding(100m, -1).IsFailure.Should().BeTrue();
        dwr10.ComputeWithholding(1000m).Value.Should().Be(100m);
        dwr10.CalculateWithholding(dop1000).Amount.Should().Be(100m);

        Action dwrUninitCalc = () => defDwr.CalculateWithholding(dop1000);
        dwrUninitCalc.Should().Throw<DomainException>();
        Action dwrMoneyUninit = () => dwr10.CalculateWithholding(default);
        dwrMoneyUninit.Should().Throw<DomainException>();
        Action dwrMoneyNeg = () => dwr10.CalculateWithholding(Money.Create(-50m, CurrencyCode.DOP).Value);
        dwrMoneyNeg.Should().Throw<DomainException>();

        AssertStructOrderingAndDefaults(DgiiWithholdingRate.IsrTwoPercent, dwr10);
    }

    [Fact]
    public void DgiiPrevalidador_DgiiPrevalidationReport_DgiiNcfValidator_And_CurrencyToWords_CoverAllBranches()
    {
        // BuildDesPackage errors & valid
        DgiiPrevalidador.BuildDesPackage(null, "content").IsFailure.Should().BeTrue();
        DgiiPrevalidador.BuildDesPackage("file.txt", "").IsFailure.Should().BeTrue();
        DgiiPrevalidador.BuildDesPackage("C:\\", "content").IsFailure.Should().BeTrue();
        DgiiPrevalidador.BuildDesPackage("DGII_F_608.TXT", "608|131880738|202610|0").IsSuccess.Should().BeTrue();

        // Empty / bad headers / wrong column counts across 606, 607, 608, 609, 623
        DgiiPrevalidador.Validate606("").IsFailure.Should().BeTrue();
        DgiiPrevalidador.Validate606("\r\n").IsFailure.Should().BeTrue();

        var badHeaderReport = DgiiPrevalidador.Validate608("608|BAD\nB0100000001|20261015|01").Value;
        badHeaderReport.IsValid.Should().BeFalse();

        var mismatchHeader = DgiiPrevalidador.Validate608(
            "999|999999999|202699|5\nB0100000001|202610",
            expectedIssuerTaxId: "131880738").Value;
        mismatchHeader.Errors.Count.Should().BeGreaterThanOrEqualTo(4);

        // 606 row errors (type 1 bad RNC, type 2 bad Cedula, type 3 disallowed passport, bad expense type, bad NCF, bad date, out-of-period date)
        string row606Bad1 = "999999999|1|99|BADNCF||20269999|" + string.Join("|", new string[17]);
        string row606Bad2 = "00000000000|2|02|B0100000001||20250915|" + string.Join("|", new string[17]);
        string row606Bad3 = "PASS1234|3|02|B0100000001||20261015|" + string.Join("|", new string[17]);
        var rep606 = DgiiPrevalidador.Validate606($"606|131880738|202610|3\n{row606Bad1}\n{row606Bad2}\n{row606Bad3}").Value;
        rep606.IsValid.Should().BeFalse();

        // 607 row with passport type 3 (valid & invalid), unknown type 9, bad income type
        string row607PassOk = "AB123456|3|E320000000001||01|20261015|" + string.Join("|", new string[17]);
        string row607PassBad = "A|3|E320000000001||99|20261015|" + string.Join("|", new string[17]);
        var rep607 = DgiiPrevalidador.Validate607($"607|131880738|202610|2\n{row607PassOk}\n{row607PassBad}").Value;
        rep607.IsValid.Should().BeFalse();

        // 608 bad annulment type
        var rep608 = DgiiPrevalidador.Validate608("608|131880738|202610|1\nB0100000001|20261015|99").Value;
        rep608.IsValid.Should().BeFalse();

        // 609 row errors & valid
        string row609Bad = "|1|01|DOC|1|20261015|20261015|100|100|-5|0|0|0";
        var rep609 = DgiiPrevalidador.Validate609($"609|131880738|202610|1\n{row609Bad}").Value;
        rep609.IsValid.Should().BeFalse();

        // 623 row errors
        var rep623 = DgiiPrevalidador.Validate623("623|131880738|202610|1\n999999999|202501|20261015|CHK|0|1|01").Value;
        rep623.IsValid.Should().BeFalse();

        // DgiiPrevalidationReport equality & GetHashCode
        rep623.FormatCode.Should().Be("623");
        rep623.IssuerTaxId.Should().Be("131880738");
        rep623.Period.Should().Be("202610");
        var rep623Clone = DgiiPrevalidador.Validate623("623|131880738|202610|1\n999999999|202501|20261015|CHK|0|1|01").Value;
        rep623.Equals(rep623).Should().BeTrue();
        rep623.Equals(rep623Clone).Should().BeTrue();
        rep623.GetHashCode().Should().Be(rep623Clone.GetHashCode());
        rep623.Equals(null).Should().BeFalse();

        // DgiiNcfValidator: all 21 GetDocumentTypeName codes + unknown, legacy A/P/Q 19-char NCF, ITBIS ceiling, consumer anonymity
        foreach (string dt in new[] { "01", "02", "03", "04", "11", "12", "13", "14", "15", "16", "17", "31", "32", "33", "34", "41", "43", "44", "45", "46", "47" })
        {
            DgiiNcfValidator.GetDocumentTypeName(dt).Should().NotBe("Unknown");
        }

        DgiiNcfValidator.GetDocumentTypeName("99").Should().Be("Unknown");
        DgiiNcfValidator.ValidateModifiedNcf("X", null).Should().NotBeNull();
        DgiiNcfValidator.ValidateModifiedNcf("A01", null).Should().NotBeNull();
        DgiiNcfValidator.ValidateModifiedNcf("A010010010400000001", "B0100000001").Should().BeNull();
        DgiiNcfValidator.ValidateModifiedNcf("B0400000001", "BAD").Should().NotBeNull();
        DgiiNcfValidator.ValidateItbisCeiling(-1m, 100m).Should().NotBeNull();
        DgiiNcfValidator.ValidateItbisCeiling(18m, -100m).Should().NotBeNull();
        DgiiNcfValidator.ValidateItbisCeiling(18m, 100m, 0m).Should().BeNull();
        DgiiNcfValidator.ValidateItbisCeiling(18m, 100m, 18m).Should().BeNull();
        DgiiNcfValidator.ValidateConsumerAnonymity("", 300_000m, null).Should().BeNull();
        DgiiNcfValidator.ValidateConsumerAnonymity("A1", 300_000m, null).Should().BeNull();
        DgiiNcfValidator.ValidateConsumerAnonymity("B0200000001", 300_000m, "INVALID").Should().NotBeNull();

        // CurrencyToWordsConverter Spanish & English (negative, zero, 1, teens, 21..29, hundreds, thousands, millions, trillions)
        CurrencyToWordsConverter.Convert(0m, CurrencyLanguage.Spanish, false).Should().StartWith("CERO ");
        CurrencyToWordsConverter.Convert(-1m, CurrencyLanguage.Spanish, true).Should().Contain("MENOS UN PESO");
        CurrencyToWordsConverter.Convert(15m, CurrencyLanguage.Spanish, false).Should().StartWith("QUINCE ");
        CurrencyToWordsConverter.Convert(25m, CurrencyLanguage.Spanish, false).Should().StartWith("VEINTICINCO ");
        CurrencyToWordsConverter.Convert(100m, CurrencyLanguage.Spanish, false).Should().StartWith("CIEN ");
        CurrencyToWordsConverter.Convert(1_000m, CurrencyLanguage.Spanish, false).Should().StartWith("MIL ");
        CurrencyToWordsConverter.Convert(1_000_000m, CurrencyLanguage.Spanish, false).Should().Contain("DE PESOS");
        CurrencyToWordsConverter.Convert(1_000_000_000_000m, CurrencyLanguage.Spanish, false).Should().StartWith("UN BILLON ");

        CurrencyToWordsConverter.Convert(0m, CurrencyLanguage.English, false).Should().StartWith("ZERO ");
        CurrencyToWordsConverter.Convert(-1m, CurrencyLanguage.English, false).Should().StartWith("MINUS ONE US DOLLAR ");
        CurrencyToWordsConverter.Convert(15m, CurrencyLanguage.English, false).Should().StartWith("FIFTEEN ");
        CurrencyToWordsConverter.Convert(42m, CurrencyLanguage.English, false).Should().StartWith("FORTY-TWO ");
        CurrencyToWordsConverter.Convert(250m, CurrencyLanguage.English, false).Should().Contain("HUNDRED AND FIFTY");
        CurrencyToWordsConverter.Convert(2_500_000_000_000m, CurrencyLanguage.English, false).Should().Contain("TRILLION").And.Contain("BILLION");
    }

    [Fact]
    public void DgiiEcfSeedSigner_DominicanTaxObligationResolver_EcfDocumentReference_And_DominicanIdentifiers_CoverAllBranches()
    {
        // DominicanTaxObligationResolver across all 3 regimes x all 11 declaration types + error guards
        var period = FiscalPeriod.Create(2026, 10).Value;
        DominicanTaxObligationResolver.Resolve(DominicanTaxRegime.Ordinary, DominicanDeclarationType.It1, null).IsFailure.Should().BeTrue();
        DominicanTaxObligationResolver.Resolve((DominicanTaxRegime)99, DominicanDeclarationType.It1, period).IsFailure.Should().BeTrue();
        DominicanTaxObligationResolver.Resolve(DominicanTaxRegime.Ordinary, (DominicanDeclarationType)99, period).IsFailure.Should().BeTrue();

        default(TaxObligationResolution).IsInitialized.Should().BeFalse();
        default(TaxObligationResolution).ToString().Should().BeEmpty();
        foreach (DominicanTaxRegime regime in Enum.GetValues<DominicanTaxRegime>())
        {
            foreach (DominicanDeclarationType decl in Enum.GetValues<DominicanDeclarationType>())
            {
                var res = DominicanTaxObligationResolver.Resolve(regime, decl, period);
                res.IsSuccess.Should().BeTrue();
                res.Value.IsInitialized.Should().BeTrue();
                res.Value.ToString().Should().NotBeEmpty();
            }
        }

        // EcfDocumentReference
        default(EcfDocumentReference).IsEmpty.Should().BeTrue();
        default(EcfDocumentReference).ToString().Should().BeEmpty();

        var refDate = new DateOnly(2026, 5, 1);
        EcfDocumentReference.Create(null, refDate, "01").IsFailure.Should().BeTrue();
        EcfDocumentReference.Create("SHORT", refDate, "01").IsFailure.Should().BeTrue();
        EcfDocumentReference.Create("B9900000001", refDate, "01").IsFailure.Should().BeTrue();
        EcfDocumentReference.Create("B0100000001", DateOnly.MinValue, "01").IsFailure.Should().BeTrue();
        EcfDocumentReference.Create("B0100000001", refDate, "").IsFailure.Should().BeTrue();
        EcfDocumentReference.Create("B0100000001", refDate, "99").IsFailure.Should().BeTrue();
        EcfDocumentReference.Create("B0100000001", refDate, "05").IsFailure.Should().BeTrue();
        EcfDocumentReference.Create("E320000000001", refDate, "5").Value.ModificationCode.Should().Be("05");
        EcfDocumentReference.Create("B0100000001", refDate, "01", new DateOnly(2026, 4, 1)).IsFailure.Should().BeTrue();

        foreach (string mod in new[] { "1", "2", "3", "4" })
        {
            EcfDocumentReference.Create("E310000000001", refDate, mod).IsSuccess.Should().BeTrue();
        }

        var refA = EcfDocumentReference.Create("B0100000001", refDate, "01").Value;
        var refB = EcfDocumentReference.Create("B0100000001", refDate.AddDays(1), "01").Value;
        var refC = EcfDocumentReference.Create("B0100000001", refDate, "02").Value;
        refA.ToString().Should().Contain("Mod=01");
        refA.CompareTo(refB).Should().BeNegative();
        refA.CompareTo(refC).Should().BeNegative();
        AssertStructOrderingAndDefaults(refA, EcfDocumentReference.Create("E310000000001", refDate, "01").Value);

        // DgiiEcfSeedSigner (null cert, no private key, weak key, expired, missing KeyUsage, valid sign & verify, bad base64)
        DgiiEcfSeedSigner.ValidateSigningCertificate(null).IsFailure.Should().BeTrue();
        DgiiEcfSeedSigner.SignSeed(null, null).IsFailure.Should().BeTrue();
        DgiiEcfSeedSigner.SignRawSeed("", null).IsFailure.Should().BeTrue();
        DgiiEcfSeedSigner.VerifySeedSignature("", "sig", null).Value.Should().BeFalse();

        var now = new DateTimeOffset(2026, 10, 15, 12, 0, 0, TimeSpan.Zero);
        using var rsa2048 = RSA.Create(2048);
        var reqValid = new CertificateRequest("CN=TestDGII", rsa2048, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        reqValid.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, critical: true));
        using var validCert = reqValid.CreateSelfSigned(now.AddDays(-1), now.AddDays(30));
        using var pubOnlyCert = X509Certificate2.CreateFromPem(validCert.ExportCertificatePem());

        DgiiEcfSeedSigner.ValidateSigningCertificate(pubOnlyCert, now).IsFailure.Should().BeTrue();
        DgiiEcfSeedSigner.ValidateSigningCertificate(validCert, now.AddYears(5)).IsFailure.Should().BeTrue();

        var reqWrongKu = new CertificateRequest("CN=NoDigSig", rsa2048, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        reqWrongKu.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyEncipherment, critical: true));
        using var wrongKuCert = reqWrongKu.CreateSelfSigned(now.AddDays(-1), now.AddDays(30));
        DgiiEcfSeedSigner.ValidateSigningCertificate(wrongKuCert, now).IsFailure.Should().BeTrue();

        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var ecReq = new CertificateRequest("CN=EcCert", ecdsa, HashAlgorithmName.SHA256);
        using var ecCert = ecReq.CreateSelfSigned(now.AddDays(-1), now.AddDays(30));
        DgiiEcfSeedSigner.ValidateSigningCertificate(ecCert, now).IsFailure.Should().BeTrue();
        DgiiEcfSeedSigner.VerifySeedSignature("seed", "AAAA", ecCert).IsFailure.Should().BeTrue();

        var sigRes = DgiiEcfSeedSigner.SignRawSeed("challenge-seed-123", validCert, now);
        sigRes.IsSuccess.Should().BeTrue();
        DgiiEcfSeedSigner.VerifySeedSignature("challenge-seed-123", sigRes.Value, pubOnlyCert).Value.Should().BeTrue();
        DgiiEcfSeedSigner.VerifySeedSignature("challenge-seed-123", "%%%not-base64%%%", pubOnlyCert).Value.Should().BeFalse();

        // Dominican Tier-2 PII formatting ("M", "G", invalid "X") on Cedula, Rnc, RncStruct, TaxpayerId, Nss, EncfStruct
        var ced = Cedula.Create("00112345673").Value;
        ced.ToString("M", CultureInfo.InvariantCulture).Should().Contain("*");
        ced.ToString("G", CultureInfo.InvariantCulture).Should().Be("00112345673");
        Action badCedFmt = () => _ = ced.ToString("X", CultureInfo.InvariantCulture);
        badCedFmt.Should().Throw<FormatException>();

        var rnc = Rnc.Create("131880738").Value;
        rnc.ToString("M", CultureInfo.InvariantCulture).Should().Contain("*");
        Action badRncFmt = () => _ = rnc.ToString("X", CultureInfo.InvariantCulture);
        badRncFmt.Should().Throw<FormatException>();

        var rncS = RncStruct.Create("131880738").Value;
        rncS.ToString("M", CultureInfo.InvariantCulture).Should().Contain("*");
        default(RncStruct).ToString("M", CultureInfo.InvariantCulture).Should().BeEmpty();
        Action badRncSFmt = () => _ = rncS.ToString("X", CultureInfo.InvariantCulture);
        badRncSFmt.Should().Throw<FormatException>();

        var taxId = TaxpayerId.Create("131880738").Value;
        taxId.ToString("M", CultureInfo.InvariantCulture).Should().Contain("*");
        Action badTaxFmt = () => _ = taxId.ToString("X", CultureInfo.InvariantCulture);
        badTaxFmt.Should().Throw<FormatException>();

        var nss = Nss.Create("123456782").Value;
        nss.ToString("M", CultureInfo.InvariantCulture).Should().Contain("*");
        Action badNssFmt = () => _ = nss.ToString("X", CultureInfo.InvariantCulture);
        badNssFmt.Should().Throw<FormatException>();

        // HolidayCalendarService May 1 on Sunday (2022-05-01 was Sunday -> shifts to Monday May 2)
        HolidayCalendarService.IsHoliday(new DateTime(2022, 5, 2)).Should().BeTrue();
    }

    [Fact]
    public void DominicanRepublic_Parsable_Hydrate_StructConversions_And_Formatting_CoverRemainingBranches()
    {
        // ElectronicNcf & EncfStruct exhaustive branches
        ElectronicNcf.TryParse("   ".AsSpan(), CultureInfo.InvariantCulture, out _).Should().BeFalse();
        ElectronicNcf.Create("E310000000001", default(SecurityCode)).IsFailure.Should().BeTrue();
        ElectronicNcf.Create("E310000000001$$$$$$").IsFailure.Should().BeTrue();
        var secA = SecurityCode.Create("A1B2C3").Value;
        var secB = SecurityCode.Create("X9Y8Z7").Value;
        ElectronicNcf.Create("E310000000001A1B2C3", secB).IsFailure.Should().BeTrue();
        var encf19 = ElectronicNcf.Create("E310000000001A1B2C3", secA).Value;
        encf19.SecurityCode.Should().Be(secA);

        ElectronicNcf.Create(default(EcfType), 1).IsFailure.Should().BeTrue();
        ElectronicNcf.Create(EcfType.Create("31").Value, 1, default(SecurityCode)).IsFailure.Should().BeTrue();

        EncfStruct implicitEncfStruct = encf19;
        implicitEncfStruct.Value.Should().Be("E310000000001A1B2C3");
        EncfStruct defaultImplicitStruct = (ElectronicNcf?)null;
        defaultImplicitStruct.IsEmpty.Should().BeTrue();
        var explicitClassBack = (ElectronicNcf?)implicitEncfStruct;
        explicitClassBack.Should().Be(encf19);
        explicitClassBack!.SecurityCode.Should().Be(secA);
        ((ElectronicNcf?)default(EncfStruct)).Should().BeNull();
        string implicitEncfStr = implicitEncfStruct;
        implicitEncfStr.Should().Be("E310000000001A1B2C3");

        AssertClassSpanParsable<ElectronicNcf>("E310000000001", "BAD");
        AssertStructSpanParsable<EncfStruct>("E310000000001", "BAD");

        // RS-005 & RS-011 regressions: ElectronicNcf CompareTo/ToString with SecurityCode & EcfAuthSeed FromXml validation + constant-time Equals
        var encfNoSec = ElectronicNcf.Create("E310000000001").Value;
        var encfSecB = ElectronicNcf.Create("E310000000001", secB).Value;
        encfNoSec.Equals(encf19).Should().BeFalse();
        encfNoSec.CompareTo(encf19).Should().BeNegative();
        encf19.CompareTo(encfNoSec).Should().BePositive();
        encf19.CompareTo(encfSecB).Should().BeNegative();
        encf19.ToString().Should().Be("E310000000001A1B2C3");
        ElectronicNcf.Parse(encf19.ToString()).Should().Be(encf19);

        var seedTs = DateTimeOffset.UtcNow;
        Action badXmlSeed = () => EcfAuthSeed.FromXml("", "101000015", seedTs, seedTs.AddMinutes(5));
        badXmlSeed.Should().Throw<ArgumentException>();
        EcfAuthSeed.Create("SEED1234\u00075678", "101000015", seedTs, seedTs.AddMinutes(5)).IsFailure.Should().BeTrue();
        EcfAuthSeed.Create("SEED1234\uD8005678", "101000015", seedTs, seedTs.AddMinutes(5)).IsFailure.Should().BeTrue();
        EcfAuthSeed.Create("SEED1234\uDC005678", "101000015", seedTs, seedTs.AddMinutes(5)).IsFailure.Should().BeTrue();
        var validEmojiSeed = EcfAuthSeed.Create("SEED1234\U0001F5125678", "101000015", seedTs, seedTs.AddMinutes(5));
        validEmojiSeed.IsSuccess.Should().BeTrue();
        var seedA = EcfAuthSeed.FromXml("SEED123456789", "101000015", seedTs, seedTs.AddMinutes(5));
        var seedACopy = EcfAuthSeed.FromXml("SEED123456789", "101000015", seedTs, seedTs.AddMinutes(5));
        var seedDiff = EcfAuthSeed.FromXml("SEED987654321", "101000015", seedTs, seedTs.AddMinutes(5));
        seedA.Equals(seedACopy).Should().BeTrue();
        seedA.GetHashCode().Should().Be(seedACopy.GetHashCode());
        seedA.Equals(seedDiff).Should().BeFalse();
        seedA.Equals((EcfAuthSeed?)null).Should().BeFalse();

        // Rnc, RncStruct, TaxpayerId, Cedula, Nss, Ncf, ProvinceMunicipality, SecurityCode
        Rnc.Hydrate(null).Value.Should().BeEmpty();
        Rnc.Hydrate("").Value.Should().BeEmpty();
        Rnc.Hydrate("   ").Value.Should().BeEmpty();
        Rnc.Hydrate("1-01-85004-3").Value.Should().Be("101850043");
        Action rncHydLong = () => Rnc.Hydrate(new string('1', 40));
        rncHydLong.Should().Throw<ArgumentException>();
        Action rncHydBad = () => Rnc.Hydrate("10185$043");
        rncHydBad.Should().Throw<ArgumentException>();

        Rnc.Create(new string('1', 40)).IsFailure.Should().BeTrue();
        Rnc.Create("10185$043").IsFailure.Should().BeTrue();
        Action rncFromEmpty = () => Rnc.FromStruct(default);
        rncFromEmpty.Should().Throw<ArgumentException>();

        var rncCed = Rnc.Create("00113022263").Value;
        rncCed.ToMaskedString().Should().StartWith("***-****");
        rncCed.ToString("G", CultureInfo.InvariantCulture).Should().Be("00113022263");
        TaxpayerId.FromRnc(rncCed).Type.Should().Be(TaxpayerIdType.Cedula);

        TaxpayerId.Create(new string('1', 40)).IsFailure.Should().BeTrue();
        TaxpayerId.Create("101850043", (TaxpayerIdType)99).IsFailure.Should().BeTrue();
        TaxpayerId.Create("bad", TaxpayerIdType.Rnc).IsFailure.Should().BeTrue();
        TaxpayerId.Create("00113022263", TaxpayerIdType.Rnc).IsFailure.Should().BeTrue();
        TaxpayerId.Create("101850043", TaxpayerIdType.Rnc).Value.ToString("G", CultureInfo.InvariantCulture).Should().Be("101850043");

        AssertClassSpanParsable<Rnc>("101850043", "123");
        AssertStructSpanParsable<RncStruct>("101850043", "123");
        AssertClassSpanParsable<TaxpayerId>("101850043", "123");
        AssertClassSpanParsable<Cedula>("00113022263", "123");
        AssertClassSpanParsable<Nss>("123456782", "123");
        AssertClassSpanParsable<Ncf>("B0100000001", "BAD");
        AssertClassSpanParsable<ProvinceMunicipality>("01001", "99999");
        AssertStructSpanParsable<SecurityCode>("A1B2C3", "!");

        var sec2 = SecurityCode.Create("Z9Y8X7").Value;
        string secImplicit = secA;
        secImplicit.Should().Be("A1B2C3");
        SecurityCode.FromSignatureValue("   ").IsFailure.Should().BeTrue();
        AssertStructOrderingAndDefaults(secA, sec2);

        // WithholdingRate & DgiiWithholdingRate statutory tier branches
        foreach (decimal tier in new[] { 2m, 5m, 10m, 27m, 30m, 75m, 100m, 15m })
        {
            _ = DgiiWithholdingRate.FromFraction(tier / 100m).Value.IsStatutory;
            _ = WithholdingRate.Create(tier).Value.IsStatutory;
        }
        AssertStructSpanParsable<WithholdingRate>("10", "999");

        // EncfStruct & RncStruct Unsafe, TryParse(string?, out), conversions, ordering & formatting
        EncfStruct.Unsafe(null).IsEmpty.Should().BeTrue();
        EncfStruct.Unsafe("   ").IsEmpty.Should().BeTrue();
        EncfStruct.Unsafe("e310000000001").Value.Should().Be("E310000000001");
        EncfStruct.Unsafe("e310000000001a1B2c3").Value.Should().Be("E310000000001a1B2c3");
        Action encfUnsafeLong = () => EncfStruct.Unsafe(new string('E', 70));
        encfUnsafeLong.Should().Throw<ArgumentException>();
        EncfStruct.Create(default(EcfType), 1).IsFailure.Should().BeTrue();
        EncfStruct.Create(EcfType.Create("31").Value, 0).IsFailure.Should().BeTrue();
        EncfStruct.TryParse(null, out _).Should().BeFalse();
        EncfStruct.TryParse("E310000000001", out var parsedEncfStruct).Should().BeTrue();
        string encfImplicitStr = parsedEncfStruct;
        encfImplicitStr.Should().Be("E310000000001");
        default(EncfStruct).ToClass().Should().BeNull();
        AssertStructOrderingAndDefaults(parsedEncfStruct, EncfStruct.Create("E320000000002").Value);

        RncStruct.Unsafe(null).IsEmpty.Should().BeTrue();
        RncStruct.Unsafe("").IsEmpty.Should().BeTrue();
        RncStruct.Unsafe("   ").IsEmpty.Should().BeTrue();
        RncStruct.Unsafe("---").IsEmpty.Should().BeTrue();
        RncStruct.Unsafe("1-01-85004-3").Value.Should().Be("101850043");
        Action rncUnsafeLong = () => RncStruct.Unsafe(new string('1', 40));
        rncUnsafeLong.Should().Throw<ArgumentException>();
        Action rncUnsafeBad = () => RncStruct.Unsafe("101$50043");
        rncUnsafeBad.Should().Throw<ArgumentException>();
        RncStruct.TryParse(null, out _).Should().BeFalse();
        RncStruct.TryParse("101850043", out var parsedRncStruct).Should().BeTrue();
        default(RncStruct).ToClass().Should().BeNull();
        parsedRncStruct.ToClass()!.Value.Should().Be("101850043");
        string rncImplicitStr = parsedRncStruct;
        rncImplicitStr.Should().Be("101850043");
        RncStruct fromNullRnc = (Rnc?)null;
        fromNullRnc.IsEmpty.Should().BeTrue();
        Rnc backToRnc = parsedRncStruct;
        backToRnc.Value.Should().Be("101850043");
        parsedRncStruct.ToString("G", CultureInfo.InvariantCulture).Should().Be("101850043");
        parsedRncStruct.ToString("M", CultureInfo.InvariantCulture).Should().Contain("*");
        Action badRncStructFmt = () => _ = parsedRncStruct.ToString("X", CultureInfo.InvariantCulture);
        badRncStructFmt.Should().Throw<FormatException>();
        AssertStructOrderingAndDefaults(parsedRncStruct, RncStruct.Create("130000006").IsSuccess ? RncStruct.Create("130000006").Value : RncStruct.Unsafe("999999999"));

        // DgiiNcfValidator branches (historical 19-char A/P/Q, Series B/E mismatches, modified NCF rules)
        DgiiNcfValidator.Validate(null).Should().NotBeNull();
        DgiiNcfValidator.Validate(new string('B', 40)).Should().NotBeNull();
        DgiiNcfValidator.Validate("X0100000001").Should().NotBeNull();
        DgiiNcfValidator.Validate("B010001").Should().NotBeNull();
        DgiiNcfValidator.Validate("E310001").Should().NotBeNull();
        DgiiNcfValidator.Validate("A0100100101").Should().NotBeNull();
        DgiiNcfValidator.Validate("B010000000A").Should().NotBeNull();
        DgiiNcfValidator.Validate("E990000000001").Should().NotBeNull();
        DgiiNcfValidator.Validate("B9900000001").Should().NotBeNull();
        DgiiNcfValidator.Validate("A010010019900000001").Should().NotBeNull();
        DgiiNcfValidator.Validate("B0100000000").Should().NotBeNull();
        DgiiNcfValidator.Validate("A010010010100000001").Should().BeNull();
        DgiiNcfValidator.ValidateModifiedNcf(null, null).Should().BeNull();
        DgiiNcfValidator.ValidateModifiedNcf("B0100000001", null).Should().BeNull();
        DgiiNcfValidator.ValidateModifiedNcf("B0100000001", "B0200000001").Should().NotBeNull();
        DgiiNcfValidator.ValidateModifiedNcf("B0400000001", null).Should().NotBeNull();
        DgiiNcfValidator.ValidateModifiedNcf("B0400000001", "BAD").Should().NotBeNull();
        DgiiNcfValidator.ValidateModifiedNcf("B0400000001", "B0100000001").Should().BeNull();

        // Cedula, Nss, Ncf, ProvinceMunicipality Hydrate & ToString("G")
        Cedula.Create(new string('0', 45)).IsFailure.Should().BeTrue();
        Cedula.Create("00113022263").Value.ToString("G", CultureInfo.InvariantCulture).Should().Be("00113022263");
        Nss.Create(new string('1', 45)).IsFailure.Should().BeTrue();
        Nss.Create("123456782").Value.ToString("G", CultureInfo.InvariantCulture).Should().Be("123456782");
        Ncf.Create(new string('B', 45)).IsFailure.Should().BeTrue();
        ProvinceMunicipality.Create(new string('0', 45)).IsFailure.Should().BeTrue();

        // EcfDocumentReference all modification codes ("1".."5", "01".."05", invalid)
        foreach (string mod in new[] { "1", "01", "2", "02", "3", "03", "4", "04", "5", "05" })
        {
            EcfDocumentReference.Create("E320000000001", new DateOnly(2026, 3, 1), mod).IsSuccess.Should().BeTrue();
        }
        EcfDocumentReference.Create("E320000000001", new DateOnly(2026, 3, 1), "99").IsFailure.Should().BeTrue();

        // DgiiWithholdingRate FromFraction error branches
        DgiiWithholdingRate.FromFraction(-0.1m).IsFailure.Should().BeTrue();
        DgiiWithholdingRate.FromFraction(1.1m).IsFailure.Should().BeTrue();
        DgiiWithholdingRate.FromFraction(0.123456789m).IsFailure.Should().BeTrue();
        DgiiWithholdingRate.FromFraction(0.15m, requireStatutoryRate: true).IsFailure.Should().BeTrue();

        // DgiiEcfSeedSigner weak RSA 1024-bit & null guard branches
        using var weakRsa = System.Security.Cryptography.RSA.Create(1024);
        var weakReq = new System.Security.Cryptography.X509Certificates.CertificateRequest(
            "CN=WeakTest",
            weakRsa,
            System.Security.Cryptography.HashAlgorithmName.SHA256,
            System.Security.Cryptography.RSASignaturePadding.Pkcs1);
        using var weakCert = weakReq.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        DgiiEcfSeedSigner.ValidateSigningCertificate(weakCert).IsFailure.Should().BeTrue();
        DgiiEcfSeedSigner.SignRawSeed("seed-123", weakCert).IsFailure.Should().BeTrue();
        DgiiEcfSeedSigner.VerifySeedSignature("seed-123", "AAAA", weakCert).IsFailure.Should().BeTrue();
        DgiiEcfSeedSigner.VerifySeedSignature(null, "AAAA", weakCert).Value.Should().BeFalse();
        DgiiEcfSeedSigner.VerifySeedSignature("seed", null, weakCert).Value.Should().BeFalse();
        DgiiEcfSeedSigner.VerifySeedSignature("seed", "AAAA", null).Value.Should().BeFalse();

        var t0 = DateTimeOffset.UtcNow.AddHours(-2);
        var t1 = DateTimeOffset.UtcNow.AddHours(-1);
        EcfAuthSeed.Create(new string('A', 9000), "101850043", t0, t1).IsFailure.Should().BeTrue();
        EcfAuthSeed.Create(new string('A', 4100), "101850043", t0, t1).IsFailure.Should().BeTrue();
        EcfAuthSeed.Create("abc123XYZ000111222", "123", t0, t1).IsFailure.Should().BeTrue();
        var expiredSeed = EcfAuthSeed.Create("abc123XYZ000111222", "101850043", t0, t1).Value;
        DgiiEcfSeedSigner.SignSeed(expiredSeed, weakCert, DateTimeOffset.UtcNow).IsFailure.Should().BeTrue();

        // DgiiChecksum & CedulaChecksum edge branches (Cedula/Nss CreateFromSpan > MaxInputLength covered by AssertClassSpanParsable)
        Nss.Hydrate("123456782").Value.Should().Be("123456782");

        DgiiChecksum.Normalize(null).Should().BeEmpty();
        DgiiChecksum.Normalize("   ").Should().BeEmpty();
        DgiiChecksum.Normalize(new string('1', 80) + "-2").Should().HaveLength(81);
        Action dgiiLen = () => DgiiChecksum.CalculateCheckDigit("123");
        dgiiLen.Should().Throw<ArgumentException>();
        Action dgiiChar = () => DgiiChecksum.CalculateCheckDigit("1018500A");
        dgiiChar.Should().Throw<ArgumentException>();
        for (int s = 0; s < 25; s++)
        {
            DgiiChecksum.CalculateCheckDigit($"101850{s:D2}").Should().BeInRange(1, 9);
        }

        CedulaChecksum.Normalize(null).Should().BeEmpty();
        CedulaChecksum.Normalize("   ").Should().BeEmpty();
        CedulaChecksum.Normalize(new string('0', 80) + "-1").Should().HaveLength(81);
        Action cedChkLen = () => CedulaChecksum.CalculateCheckDigit("123");
        cedChkLen.Should().Throw<ArgumentException>();
        Action cedChkChar = () => CedulaChecksum.CalculateCheckDigit("001130222A");
        cedChkChar.Should().Throw<ArgumentException>();

        // FiscalPeriod uninitialized navigation/deadline & span parsing
        FiscalPeriod.TryParse("   ".AsSpan(), CultureInfo.InvariantCulture, out _).Should().BeFalse();
        FiscalPeriod.Create("2026-03").Value.Year.Should().Be(2026);
        Action fpDueUninit = () => _ = default(FiscalPeriod).IsDue(new DateOnly(2026, 4, 1));
        fpDueUninit.Should().Throw<DomainException>();
        default(FiscalPeriod).TryNext().IsFailure.Should().BeTrue();
        default(FiscalPeriod).TryPrevious().IsFailure.Should().BeTrue();
        FiscalPeriod.Create(2026, 3).Value.CompareTo((object?)null).Should().BePositive();

        // EcfInformationalSubtotal uninitialized, mismatch & negative branches
        var dop0 = Money.Zero(CurrencyCode.DOP);
        var usd0 = Money.Zero(CurrencyCode.USD);
        var dopNeg = Money.Create(-10m, CurrencyCode.DOP).Value;
        EcfInformationalSubtotal.Create(default, dop0, dop0, dop0, dop0, dop0, dop0, dop0, dop0, dop0).IsFailure.Should().BeTrue();
        EcfInformationalSubtotal.Create(usd0, dop0, dop0, dop0, dop0, dop0, dop0, dop0, dop0, dop0).IsFailure.Should().BeTrue();
        EcfInformationalSubtotal.Create(dopNeg, dop0, dop0, dop0, dop0, dop0, dop0, dop0, dop0, dop0).IsFailure.Should().BeTrue();

        // EncfStruct properties & 19-char validation branches
        default(EncfStruct).Type.HasValue.Should().BeFalse();
        default(EncfStruct).Sequence.Should().Be(0);
        default(EncfStruct).SecurityCode.Should().BeEmpty();
        EncfStruct.Create("E310000000001A1B2C3").Value.SecurityCode.Should().Be("A1B2C3");
        EncfStruct.Create("E310000000001$$$$$$").IsFailure.Should().BeTrue();
        EncfStruct.Create("E310000000000").IsFailure.Should().BeTrue();

        // CurrencyToWordsConverter extra branches (cents rounding >= 100, negative, millions, English)
        CurrencyToWordsConverter.Convert(0m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false).Should().Contain("CERO");
        CurrencyToWordsConverter.Convert(1.999m).Should().Contain("DOS PESOS");
        CurrencyToWordsConverter.Convert(1_000_000m).Should().Contain("DE PESOS");
        CurrencyToWordsConverter.Convert(-2_345_678.50m, CurrencyLanguage.English).Should().Contain("MINUS");
        CurrencyToWordsConverter.Convert(-1m, CurrencyLanguage.Spanish).Should().Contain("MENOS UN PESO");

        // TaxpayerId, RncStruct, EncfStruct, EcfAuthSeed, HolidayCalendarService, TaxPenaltyCalculator, DgiiPrevalidador & EcfInformationalSubtotal all positions
        var rncFromCedula = Rnc.Create("00113022263").Value;
        var tidFromCedulaRnc = TaxpayerId.FromRnc(rncFromCedula);
        tidFromCedulaRnc.Type.Should().Be(TaxpayerIdType.Cedula);
        tidFromCedulaRnc.ToMaskedString().Should().Contain("*");
        tidFromCedulaRnc.ToString("G", CultureInfo.InvariantCulture).Should().Be("00113022263");
        tidFromCedulaRnc.ToString("M", CultureInfo.InvariantCulture).Should().Contain("*");
        TaxpayerId.Create("101850043999999").IsFailure.Should().BeTrue();
        AssertIParsableOnly<TaxpayerId>("101850043", "000");

        RncStruct.Create("00113022263").Value.ToMaskedString().Should().Contain("*");
        RncStruct.Unsafe("123").Formatted.Should().Be("123");
        RncStruct.Unsafe("123").ToMaskedString().Should().Be("***");
        default(RncStruct).Formatted.Should().BeEmpty();
        default(RncStruct).ToMaskedString().Should().BeEmpty();

        EncfStruct.Empty.HasSecurityCode.Should().BeFalse();
        EncfStruct.Create("E310000000001A1B2C3").Value.HasSecurityCode.Should().BeTrue();
        EncfStruct.Create("E310000000001").Value.HasSecurityCode.Should().BeFalse();

        var now = DateTimeOffset.UtcNow;
        EcfAuthSeed.Create(new string('A', 4500), "101850043", now, now.AddMinutes(5)).IsFailure.Should().BeTrue();
        Action genEmpty = () => EcfAuthSeed.Generate(" ");
        genEmpty.Should().Throw<ArgumentException>();
        Action genZeroExp = () => EcfAuthSeed.Generate("101850043", 0);
        genZeroExp.Should().Throw<ArgumentOutOfRangeException>();
        Action genBadRnc = () => EcfAuthSeed.Generate("invalid");
        genBadRnc.Should().Throw<ArgumentException>();
        EcfAuthSeed.Reconstitute("seed", "12", now, now.AddMinutes(5)).ToString().Should().Contain("****");

        Action badEaster = () => HolidayCalendarService.CalculateEaster(1500);
        badEaster.Should().Throw<ArgumentOutOfRangeException>();
        Action badHol = () => HolidayCalendarService.GetHolidays(10000);
        badHol.Should().Throw<ArgumentOutOfRangeException>();
        HolidayCalendarService.IsBusinessDay(new DateTime(2026, 3, 7)).Should().BeFalse();
        HolidayCalendarService.GetNextBusinessDay(new DateTime(2026, 3, 6)).DayOfWeek.Should().Be(DayOfWeek.Monday);

        Action negRate = () => TaxPenaltyCalculator.Calculate(100m, DateTime.Today, DateTime.Today.AddDays(5), -0.01m);
        negRate.Should().Throw<ArgumentOutOfRangeException>();

        // EcfInformationalSubtotal all 10 positions for default, currency mismatch, and negative
        for (int pos = 0; pos < 10; pos++)
        {
            var argsUninit = new[] { dop0, dop0, dop0, dop0, dop0, dop0, dop0, dop0, dop0, dop0 };
            argsUninit[pos] = default;
            EcfInformationalSubtotal.Create(argsUninit[0], argsUninit[1], argsUninit[2], argsUninit[3], argsUninit[4], argsUninit[5], argsUninit[6], argsUninit[7], argsUninit[8], argsUninit[9]).IsFailure.Should().BeTrue();

            var argsCurr = new[] { dop0, dop0, dop0, dop0, dop0, dop0, dop0, dop0, dop0, dop0 };
            argsCurr[pos] = usd0;
            EcfInformationalSubtotal.Create(argsCurr[0], argsCurr[1], argsCurr[2], argsCurr[3], argsCurr[4], argsCurr[5], argsCurr[6], argsCurr[7], argsCurr[8], argsCurr[9]).IsFailure.Should().BeTrue();

            if (pos != 5)
            {
                var argsNeg = new[] { dop0, dop0, dop0, dop0, dop0, dop0, dop0, dop0, dop0, dop0 };
                argsNeg[pos] = dopNeg;
                EcfInformationalSubtotal.Create(argsNeg[0], argsNeg[1], argsNeg[2], argsNeg[3], argsNeg[4], argsNeg[5], argsNeg[6], argsNeg[7], argsNeg[8], argsNeg[9]).IsFailure.Should().BeTrue();
            }
        }

        // DgiiPrevalidador header & detail error branches across 606/607/608/609/623
        DgiiPrevalidador.Validate606("606|101850043").Value.IsValid.Should().BeFalse();
        DgiiPrevalidador.Validate606("999|000000000|202699|X\nshort|row", "101850043").Value.IsValid.Should().BeFalse();
        DgiiPrevalidador.Validate606("606|101850043|202603|2\n00113022263|1|99|INVALID|B0100000001|20260401|20260315|100|18|0|0|0|0|0|0|0|0|0|0|0|0|0|01").Value.IsValid.Should().BeFalse();
        DgiiPrevalidador.Validate606("606|101850043|202603|1\n00000000000|2|XX|B0100000001|B0100000001|BADDATE|20260315|100|18|0|0|0|0|0|0|0|0|0|0|0|0|0|01").Value.IsValid.Should().BeFalse();
        DgiiPrevalidador.Validate607("607|101850043|202603|3\n|1|E320000000001||01|20260310||100|18|0|0|0|0|0|0|0|100|0|0|0|0|0|0\nAB|3|E320000000002||99|20260310||100|18|0|0|0|0|0|0|0|100|0|0|0|0|0|0\nPASS1234|9|E320000000003||XX|20260310||100|18|0|0|0|0|0|0|0|100|0|0|0|0|0|0").Value.IsValid.Should().BeFalse();
        DgiiPrevalidador.Validate608("608|101850043|202603|2\nE310000000001|20260310|99\nE310000000002|20260310|XX").Value.IsValid.Should().BeFalse();
        DgiiPrevalidador.Validate609("609|101850043|202603|1\n   |1|01|US|INV1|20260310|20260310|100|10|-5|01|01").Value.IsValid.Should().BeFalse();
        DgiiPrevalidador.Validate623("623|101850043|202603|1\n00113022263|202601|20260310|CK1|0|01|REF").Value.IsValid.Should().BeFalse();

        // Final micro-gap lines across DR checksums, signer public-only cert, EcfAuthSeed lengths, types & SecurityCode
        CedulaChecksum.Normalize(new string('0', 300) + "-1 ").Should().NotBeEmpty();
        DgiiChecksum.Normalize(new string('1', 300) + "-2 ").Should().NotBeEmpty();
        using var rsa2048 = System.Security.Cryptography.RSA.Create(2048);
        var certReq2048 = new System.Security.Cryptography.X509Certificates.CertificateRequest(
            "CN=PubOnlyTest",
            rsa2048,
            System.Security.Cryptography.HashAlgorithmName.SHA256,
            System.Security.Cryptography.RSASignaturePadding.Pkcs1);
        certReq2048.CertificateExtensions.Add(new System.Security.Cryptography.X509Certificates.X509KeyUsageExtension(
            System.Security.Cryptography.X509Certificates.X509KeyUsageFlags.DigitalSignature, critical: true));
        using var fullCert2048 = certReq2048.CreateSelfSigned(now.AddDays(-1), now.AddDays(1));
        using var pubOnlyCert2048 = System.Security.Cryptography.X509Certificates.X509Certificate2.CreateFromPem(
            fullCert2048.ExportCertificatePem());
        DgiiEcfSeedSigner.SignRawSeed("seed-1234567890123456", pubOnlyCert2048).IsFailure.Should().BeTrue();

        foreach (int len in new[] { 520, 1030, 2060 })
        {
            EcfAuthSeed.Create(new string('A', len), "101850043", now, now.AddMinutes(5));
        }

        EcfType.Create("31").Value.CompareTo((object?)null).Should().BePositive();
        NcfType.Create("01").Value.CompareTo((object?)null).Should().BePositive();
        NcfExpirationDate.FromAuthorizationYear(2026).CompareTo((object?)null).Should().BePositive();
        Action badAuthYr = () => NcfExpirationDate.FromAuthorizationYear(0);
        badAuthYr.Should().Throw<ArgumentOutOfRangeException>();
        Ncf.Create(default(NcfType), 1).IsFailure.Should().BeTrue();
        NssChecksum.ValidateNss("12345678A").Should().BeFalse();
        ProvinceMunicipality.Create("01000").IsFailure.Should().BeTrue();
        Action badRncFromStruct = () => Rnc.FromStruct(RncStruct.Unsafe("123"));
        badRncFromStruct.Should().Throw<ArgumentException>();
        SecurityCode.Empty.IsEmpty.Should().BeTrue();
        SecurityCode.FromSignatureValue("   \r\n  ").IsFailure.Should().BeTrue();

        Rnc.Reconstitute("123").Formatted.Should().Be("123");
        Rnc.Reconstitute("123").ToMaskedString().Should().Be("***");
        Rnc.Reconstitute(string.Empty).ToMaskedString().Should().BeEmpty();
        Action badTidFromRnc = () => TaxpayerId.FromRnc(Rnc.Reconstitute("123"));
        badTidFromRnc.Should().Throw<ArgumentException>();
        Nss.Hydrate(string.Empty).ToMaskedString().Should().BeEmpty();
        Nss.Hydrate("123").ToMaskedString().Should().Be("***");
    }

    private static void AssertIParsableOnly<T>(string valid, string invalid)
        where T : IParsable<T>
    {
        T.Parse(valid, CultureInfo.InvariantCulture).Should().NotBeNull();
        T.TryParse(valid, CultureInfo.InvariantCulture, out _).Should().BeTrue();
        T.TryParse(null, CultureInfo.InvariantCulture, out _).Should().BeFalse();
        T.TryParse(invalid, CultureInfo.InvariantCulture, out _).Should().BeFalse();
        Action bad = () => T.Parse(invalid, CultureInfo.InvariantCulture);
        bad.Should().Throw<FormatException>();
    }

    private static void AssertClassSpanParsable<T>(string valid, string invalid)
        where T : class, IParsable<T>, ISpanParsable<T>
    {
        AssertIParsableOnly<T>(valid, invalid);
        T.Parse(valid, CultureInfo.InvariantCulture).Should().Be(T.Parse(valid.AsSpan(), CultureInfo.InvariantCulture));
        T.TryParse(valid, CultureInfo.InvariantCulture, out _).Should().BeTrue();
        T.TryParse(valid.AsSpan(), CultureInfo.InvariantCulture, out _).Should().BeTrue();
        T.TryParse((string?)null, CultureInfo.InvariantCulture, out _).Should().BeFalse();
        T.TryParse(invalid, CultureInfo.InvariantCulture, out _).Should().BeFalse();
        T.TryParse(invalid.AsSpan(), CultureInfo.InvariantCulture, out _).Should().BeFalse();
        T.TryParse(new string('1', 65).AsSpan(), CultureInfo.InvariantCulture, out _).Should().BeFalse();

        Action badStr = () => T.Parse(invalid, CultureInfo.InvariantCulture);
        badStr.Should().Throw<FormatException>();
        Action badSpan = () => T.Parse(invalid.AsSpan(), CultureInfo.InvariantCulture);
        badSpan.Should().Throw<FormatException>();
    }

    private static void AssertStructSpanParsable<T>(string valid, string invalid)
        where T : struct, IParsable<T>, ISpanParsable<T>
    {
        AssertIParsableOnly<T>(valid, invalid);
        T.Parse(valid, CultureInfo.InvariantCulture).Should().Be(T.Parse(valid.AsSpan(), CultureInfo.InvariantCulture));
        T.TryParse(valid, CultureInfo.InvariantCulture, out _).Should().BeTrue();
        T.TryParse(valid.AsSpan(), CultureInfo.InvariantCulture, out _).Should().BeTrue();
        T.TryParse((string?)null, CultureInfo.InvariantCulture, out _).Should().BeFalse();
        T.TryParse(invalid, CultureInfo.InvariantCulture, out _).Should().BeFalse();
        T.TryParse(invalid.AsSpan(), CultureInfo.InvariantCulture, out _).Should().BeFalse();
        T.TryParse(new string('1', 65).AsSpan(), CultureInfo.InvariantCulture, out _).Should().BeFalse();

        Action badStr = () => T.Parse(invalid, CultureInfo.InvariantCulture);
        badStr.Should().Throw<FormatException>();
        Action badSpan = () => T.Parse(invalid.AsSpan(), CultureInfo.InvariantCulture);
        badSpan.Should().Throw<FormatException>();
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
