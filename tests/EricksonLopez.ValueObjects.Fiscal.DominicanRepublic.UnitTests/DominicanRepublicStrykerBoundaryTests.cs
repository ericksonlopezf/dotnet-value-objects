// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using AwesomeAssertions;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.UnitTests;

public sealed class DominicanRepublicStrykerBoundaryTests
{
    private const string ValidRnc = "131880738";
    private const string ValidCedula = "00112345673";

    [Fact]
    public void CurrencyToWordsConverter_AllScalesSpanishAndEnglish_KillsMutants()
    {
        CurrencyToWordsConverter.Convert(0m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false)
            .Should().Be("CERO PESOS CON 00/100 CENTAVOS");
        CurrencyToWordsConverter.Convert(-0.001m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false)
            .Should().Be("CERO PESOS CON 00/100 CENTAVOS");
        CurrencyToWordsConverter.Convert(-0.05m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false)
            .Should().Be("MENOS CERO PESOS CON 05/100 CENTAVOS");
        CurrencyToWordsConverter.Convert(0.999m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false)
            .Should().Be("UN PESO CON 00/100 CENTAVOS");
        CurrencyToWordsConverter.Convert(1m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: true)
            .Should().Be("*** UN PESO CON 00/100 CENTAVOS ***");
        CurrencyToWordsConverter.Convert(1_000_000m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false)
            .Should().Be("UN MILLON DE PESOS CON 00/100 CENTAVOS");
        CurrencyToWordsConverter.Convert(2_000_000m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false)
            .Should().Be("DOS MILLONES DE PESOS CON 00/100 CENTAVOS");
        CurrencyToWordsConverter.Convert(1_000_000_000_000m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false)
            .Should().Be("UN BILLON DE PESOS CON 00/100 CENTAVOS");
        CurrencyToWordsConverter.Convert(2_000_000_000_001m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false)
            .Should().Be("DOS BILLONES UN PESOS CON 00/100 CENTAVOS");
        CurrencyToWordsConverter.Convert(1_000_001m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false)
            .Should().Be("UN MILLON UN PESOS CON 00/100 CENTAVOS");
        CurrencyToWordsConverter.Convert(1_000m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false)
            .Should().Be("MIL PESOS CON 00/100 CENTAVOS");
        CurrencyToWordsConverter.Convert(2_345m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false)
            .Should().Be("DOS MIL TRESCIENTOS CUARENTA Y CINCO PESOS CON 00/100 CENTAVOS");
        CurrencyToWordsConverter.Convert(100m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false)
            .Should().Be("CIEN PESOS CON 00/100 CENTAVOS");
        CurrencyToWordsConverter.Convert(115.42m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false)
            .Should().Be("CIENTO QUINCE PESOS CON 42/100 CENTAVOS");
        CurrencyToWordsConverter.Convert(529m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false)
            .Should().Be("QUINIENTOS VEINTINUEVE PESOS CON 00/100 CENTAVOS");
        CurrencyToWordsConverter.Convert(920m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false)
            .Should().Be("NOVECIENTOS VEINTE PESOS CON 00/100 CENTAVOS");

        var spanishExpected = new[]
        {
            (2m, "DOS"), (3m, "TRES"), (4m, "CUATRO"), (5m, "CINCO"), (6m, "SEIS"), (7m, "SIETE"), (8m, "OCHO"), (9m, "NUEVE"),
            (10m, "DIEZ"), (11m, "ONCE"), (12m, "DOCE"), (13m, "TRECE"), (14m, "CATORCE"), (16m, "DIECISEIS"), (17m, "DIECISIETE"),
            (18m, "DIECIOCHO"), (19m, "DIECINUEVE"), (21m, "VEINTIUN"), (22m, "VEINTIDOS"), (23m, "VEINTITRES"), (24m, "VEINTICUATRO"),
            (25m, "VEINTICINCO"), (26m, "VEINTISEIS"), (27m, "VEINTISIETE"), (28m, "VEINTIOCHO"), (30m, "TREINTA"),
            (50m, "CINCUENTA"), (60m, "SESENTA"), (70m, "SETENTA"), (80m, "OCHENTA"), (90m, "NOVENTA"),
            (200m, "DOSCIENTOS"), (400m, "CUATROCIENTOS"), (600m, "SEISCIENTOS"), (700m, "SETECIENTOS"), (800m, "OCHOCIENTOS")
        };
        foreach (var (amt, word) in spanishExpected)
        {
            CurrencyToWordsConverter.Convert(amt, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false).Should().StartWith(word + " ");
        }

        // English paths
        CurrencyToWordsConverter.Convert(0m, CurrencyLanguage.English, bankFormatWithAsterisks: false)
            .Should().Be("ZERO US DOLLARS AND 00/100");
        CurrencyToWordsConverter.Convert(-1.00m, CurrencyLanguage.English, bankFormatWithAsterisks: false)
            .Should().Be("MINUS ONE US DOLLAR AND 00/100");
        CurrencyToWordsConverter.Convert(1_000_000_000_000m, CurrencyLanguage.English, bankFormatWithAsterisks: false)
            .Should().Be("ONE TRILLION US DOLLARS AND 00/100");
        CurrencyToWordsConverter.Convert(2_000_000_000_001m, CurrencyLanguage.English, bankFormatWithAsterisks: false)
            .Should().Be("TWO TRILLION ONE US DOLLARS AND 00/100");
        CurrencyToWordsConverter.Convert(1_000_000_000m, CurrencyLanguage.English, bankFormatWithAsterisks: false)
            .Should().Be("ONE BILLION US DOLLARS AND 00/100");
        CurrencyToWordsConverter.Convert(3_000_000_005m, CurrencyLanguage.English, bankFormatWithAsterisks: false)
            .Should().Be("THREE BILLION FIVE US DOLLARS AND 00/100");
        CurrencyToWordsConverter.Convert(1_000_000m, CurrencyLanguage.English, bankFormatWithAsterisks: false)
            .Should().Be("ONE MILLION US DOLLARS AND 00/100");
        CurrencyToWordsConverter.Convert(2_000_006m, CurrencyLanguage.English, bankFormatWithAsterisks: false)
            .Should().Be("TWO MILLION SIX US DOLLARS AND 00/100");
        CurrencyToWordsConverter.Convert(1_000m, CurrencyLanguage.English, bankFormatWithAsterisks: false)
            .Should().Be("ONE THOUSAND US DOLLARS AND 00/100");
        CurrencyToWordsConverter.Convert(4_119.50m, CurrencyLanguage.English, bankFormatWithAsterisks: false)
            .Should().Be("FOUR THOUSAND ONE HUNDRED AND NINETEEN US DOLLARS AND 50/100");
        CurrencyToWordsConverter.Convert(200m, CurrencyLanguage.English, bankFormatWithAsterisks: false)
            .Should().Be("TWO HUNDRED US DOLLARS AND 00/100");

        var englishExpected = new[]
        {
            (7m, "SEVEN"), (8m, "EIGHT"), (9m, "NINE"), (10m, "TEN"), (11m, "ELEVEN"), (12m, "TWELVE"),
            (13m, "THIRTEEN"), (14m, "FOURTEEN"), (15m, "FIFTEEN"), (16m, "SIXTEEN"), (17m, "SEVENTEEN"), (18m, "EIGHTEEN"),
            (20m, "TWENTY"), (21m, "TWENTY-ONE"), (30m, "THIRTY"), (40m, "FORTY"), (50m, "FIFTY"),
            (60m, "SIXTY"), (70m, "SEVENTY"), (80m, "EIGHTY"), (99m, "NINETY-NINE")
        };
        foreach (var (amt, word) in englishExpected)
        {
            CurrencyToWordsConverter.Convert(amt, CurrencyLanguage.English, bankFormatWithAsterisks: false).Should().StartWith(word + " ");
        }
    }

    [Fact]
    public void DgiiPrevalidador_AllFormatsAndValidationErrors_KillsMutants()
    {
        DgiiPrevalidador.Validate606(" ").Error.Code.Should().Be("DgiiPrevalidador.EmptyFile");
        DgiiPrevalidador.Validate607(null).Error.Code.Should().Be("DgiiPrevalidador.EmptyFile");
        DgiiPrevalidador.Validate608("").Error.Code.Should().Be("DgiiPrevalidador.EmptyFile");
        DgiiPrevalidador.Validate609("\n").Error.Code.Should().Be("DgiiPrevalidador.EmptyFile");
        DgiiPrevalidador.Validate623("").Error.Code.Should().Be("DgiiPrevalidador.EmptyFile");

        // Format 606 valid & invalid
        string row606 = $"{ValidCedula}|2|02|B0100000001||20261015|" + string.Join("|", Enumerable.Repeat("0", 17));
        string valid606 = $"606|{ValidRnc}|202610|1\n{row606}";
        var r606 = DgiiPrevalidador.Validate606(valid606, ValidRnc).Value;
        r606.IsValid.Should().BeTrue();
        r606.FormatCode.Should().Be("606");
        r606.IssuerTaxId.Should().Be(ValidRnc);
        r606.Period.Should().Be("202610");
        r606.ValidatedRowCount.Should().Be(1);

        var hdrBad = DgiiPrevalidador.Validate606($"607|bad|999999|99\n{row606}", ValidRnc).Value;
        hdrBad.Errors.Should().Contain(e => e.Contains("does not match expected '606'"));
        hdrBad.Errors.Should().Contain(e => e.Contains("Modulo-11 RNC"));
        hdrBad.Errors.Should().Contain(e => e.Contains("expected issuer"));
        hdrBad.Errors.Should().Contain(e => e.Contains("YYYYMM"));
        hdrBad.Errors.Should().Contain(e => e.Contains("does not match actual detail row count"));

        var badHdrCols = DgiiPrevalidador.Validate606("606|123\nbad|row").Value;
        badHdrCols.Errors.Should().Contain(e => e.Contains("exactly 4 pipe-delimited fields"));
        badHdrCols.Errors.Should().Contain(e => e.Contains("expected 23 columns for format 606"));

        string row606Bad = $"bad|1|12|BADNCF||20260915|" + string.Join("|", Enumerable.Repeat("0", 17));
        var r606Bad = DgiiPrevalidador.Validate606($"606|{ValidRnc}|202610|1\r\n{row606Bad}").Value;
        r606Bad.Errors.Should().Contain(e => e.Contains("Line 2:") && e.Contains("type '1'"));
        r606Bad.Errors.Should().Contain(e => e.Contains("invalid 606 expense classification"));
        r606Bad.Errors.Should().Contain(e => e.Contains("neither a valid Series B NCF nor a valid Series E e-NCF"));
        r606Bad.Errors.Should().Contain(e => e.Contains("does not belong to header period"));

        // Format 607 valid & invalid (passport + income types)
        string row607 = "AB12345|3|E310000000001||01|20261005|" + string.Join("|", Enumerable.Repeat("0", 17));
        DgiiPrevalidador.Validate607($"607|{ValidRnc}|202610|1\n{row607}").Value.IsValid.Should().BeTrue();
        string row607Bad = "ab|3|E310000000001||07|20261399|" + string.Join("|", Enumerable.Repeat("0", 17));
        var r607Bad = DgiiPrevalidador.Validate607($"607|{ValidRnc}|202610|1\n{row607Bad}").Value;
        r607Bad.Errors.Should().Contain(e => e.Contains("Passport/foreign ID is invalid"));
        r607Bad.Errors.Should().Contain(e => e.Contains("invalid 607 income type"));
        r607Bad.Errors.Should().Contain(e => e.Contains("YYYYMMDD calendar date"));

        // Format 608 valid & invalid
        DgiiPrevalidador.Validate608($"608|{ValidRnc}|202610|1\nB0100000001|20261001|01").Value.IsValid.Should().BeTrue();
        var r608Bad = DgiiPrevalidador.Validate608($"608|{ValidRnc}|202610|1\nB0100000001|20261001|11").Value;
        r608Bad.Errors.Should().Contain(e => e.Contains("invalid 608 annulment type"));
        DgiiPrevalidador.Validate608($"608|{ValidRnc}|202610|1\nB0100000001|20261001|00").Value.IsValid.Should().BeFalse();

        // Format 609 valid & invalid
        string row609 = "Foreign Corp||||||20261010|||100.50|||";
        DgiiPrevalidador.Validate609($"609|{ValidRnc}|202610|1\n{row609}").Value.IsValid.Should().BeTrue();
        var r609Bad = DgiiPrevalidador.Validate609($"609|{ValidRnc}|202610|1\n||||||20261010|||-1|||").Value;
        r609Bad.Errors.Should().Contain(e => e.Contains("foreign beneficiary name"));
        r609Bad.Errors.Should().Contain(e => e.Contains("invalid 609 ISR withheld amount"));

        // Format 623 valid & invalid
        DgiiPrevalidador.Validate623($"623|{ValidRnc}|202610|1\n{ValidRnc}|202610|||250.00||").Value.IsValid.Should().BeTrue();
        var r623Bad = DgiiPrevalidador.Validate623($"623|{ValidRnc}|202610|1\n{ValidCedula}|202609|||0||").Value;
        r623Bad.Errors.Should().Contain(e => e.Contains("9-digit state entity RNC"));
        r623Bad.Errors.Should().Contain(e => e.Contains("row retention period"));
        r623Bad.Errors.Should().Contain(e => e.Contains("must be strictly positive"));

        // Counterparty Cedula & default type failure
        var cedBad = DgiiPrevalidador.Validate606($"606|{ValidRnc}|202610|1\nbad|2|02|B0100000001||20261015|" + string.Join("|", Enumerable.Repeat("0", 17))).Value;
        cedBad.Errors.Should().Contain(e => e.Contains("JCE Luhn Cedula"));
        var typeBad = DgiiPrevalidador.Validate606($"606|{ValidRnc}|202610|1\n{ValidRnc}|9|02|B0100000001||20261015|" + string.Join("|", Enumerable.Repeat("0", 17))).Value;
        typeBad.Errors.Should().Contain(e => e.Contains("unsupported tax identification type '9'"));

        // .DES builder & XOR 0x05 zip verification
        DgiiPrevalidador.BuildDesPackage("", valid606).Error.Code.Should().Be("DgiiPrevalidador.EmptyEntryName");
        DgiiPrevalidador.BuildDesPackage("a.txt", " ").Error.Code.Should().Be("DgiiPrevalidador.EmptyContent");
        DgiiPrevalidador.BuildDesPackage("/", valid606).Error.Code.Should().Be("DgiiPrevalidador.InvalidEntryName");
        byte[] des = DgiiPrevalidador.BuildDesPackage("dir/test.txt", valid606).Value;
        byte[] zip = des.Select(b => (byte)(b ^ 0x05)).ToArray();
        using var ms = new MemoryStream(zip);
        using var arc = new ZipArchive(ms, ZipArchiveMode.Read);
        using var sr = new StreamReader(arc.GetEntry("test.txt")!.Open(), Encoding.UTF8);
        sr.ReadToEnd().Should().Be(valid606);
    }

    [Fact]
    public void DgiiNcfValidator_AllTypesErrorStringsAndThresholds_KillsMutants()
    {
        foreach (string bType in new[] { "01", "02", "03", "04", "11", "12", "13", "14", "15", "16", "17" })
        {
            DgiiNcfValidator.IsValid($"B{bType}00000001").Should().BeTrue();
            DgiiNcfValidator.GetDocumentTypeName(bType).Should().NotBe("Unknown");
            DgiiNcfValidator.IsValid($"A01001001{bType}00000001").Should().BeTrue();
            DgiiNcfValidator.IsValid($"P01001001{bType}00000001").Should().BeTrue();
            DgiiNcfValidator.IsValid($"Q01001001{bType}00000001").Should().BeTrue();
        }

        foreach (string eType in new[] { "31", "32", "33", "34", "41", "43", "44", "45", "46", "47" })
        {
            DgiiNcfValidator.IsValid($"E{eType}0000000001").Should().BeTrue();
            DgiiNcfValidator.GetDocumentTypeName(eType).Should().NotBe("Unknown");
        }

        DgiiNcfValidator.GetDocumentTypeName("99").Should().Be("Unknown");
        DgiiNcfValidator.Validate(null).Should().Be("Invalid NCF length.");
        DgiiNcfValidator.Validate(new string('B', 33)).Should().Be("Invalid NCF length.");
        DgiiNcfValidator.Validate("X0100000001").Should().Be("Invalid NCF series.");
        DgiiNcfValidator.Validate("B010000001").Should().Be("Invalid NCF length (Series B must have 11 characters).");
        DgiiNcfValidator.Validate("E31000000001").Should().Be("Invalid NCF length (Series E must have 13 characters).");
        DgiiNcfValidator.Validate("A01001001010000001").Should().Be("Invalid NCF length (Historical series must have 19 characters).");
        DgiiNcfValidator.Validate("B010000000A").Should().Be("Invalid NCF numeric sequence.");
        DgiiNcfValidator.Validate("E010000000001").Should().Be("Invalid NCF document type for Series E (must be e-CF 31-47).");
        DgiiNcfValidator.Validate("B3100000001").Should().Be("Invalid NCF document type for Series B (must be standard 01-17).");
        DgiiNcfValidator.Validate("A010010013100000001").Should().Be("Invalid NCF document type for historical series (must be standard 01-17).");
        DgiiNcfValidator.Validate("B0100000000").Should().Be("NCF sequence cannot be zero.");
        DgiiNcfValidator.Validate("E310000000000").Should().Be("NCF sequence cannot be zero.");

        // Modified NCF
        DgiiNcfValidator.ValidateModifiedNcf(null, null).Should().BeNull();
        DgiiNcfValidator.ValidateModifiedNcf("B1", null).Should().Be("Invalid document NCF.");
        DgiiNcfValidator.ValidateModifiedNcf("A01", null).Should().Be("Invalid document NCF.");
        DgiiNcfValidator.ValidateModifiedNcf("B0400000001", null).Should().Be("Document types 03, 04, 33, and 34 must modify another NCF.");
        DgiiNcfValidator.ValidateModifiedNcf("E330000000001", "BAD").Should().StartWith("Modified NCF is invalid:");
        DgiiNcfValidator.ValidateModifiedNcf("B0300000001", "B0100000001").Should().BeNull();
        DgiiNcfValidator.ValidateModifiedNcf("B0100000001", "B0100000002").Should().Be("This document type cannot modify another NCF.");
        DgiiNcfValidator.ValidateModifiedNcf("B0100000001", null).Should().BeNull();

        // ITBIS ceiling
        DgiiNcfValidator.ValidateItbisCeiling(-1m, 100m).Should().Be("Billed ITBIS cannot be negative.");
        DgiiNcfValidator.ValidateItbisCeiling(1m, -1m).Should().Be("Taxable amount cannot be negative.");
        DgiiNcfValidator.ValidateItbisCeiling(18.05m, 100m, 0m).Should().BeNull();
        DgiiNcfValidator.ValidateItbisCeiling(18.06m, 100m, 18m).Should().Be("Billed ITBIS cannot exceed 18% of the billed amount.");

        // Consumer anonymity
        DgiiNcfValidator.ValidateConsumerAnonymity(null, 300_000m, null).Should().BeNull();
        DgiiNcfValidator.ValidateConsumerAnonymity("B1", 300_000m, null).Should().BeNull();
        DgiiNcfValidator.ValidateConsumerAnonymity("B0200000001", 249_999.99m, null).Should().BeNull();
        DgiiNcfValidator.ValidateConsumerAnonymity("B0200000001", 250_000.00m, null).Should().Contain("require the buyer's RNC");
        DgiiNcfValidator.ValidateConsumerAnonymity("E320000000001", 250_000.00m, "bad").Should().Contain("is invalid");
        DgiiNcfValidator.ValidateConsumerAnonymity("E320000000001", 250_000.00m, ValidRnc).Should().BeNull();
    }

    [Fact]
    public void ProvinceMunicipality_All32ProvincesAndInvalidBounds_KillsMutants()
    {
        var expectedNames = new Dictionary<string, string>
        {
            ["01"] = "Distrito Nacional",
            ["02"] = "Azua",
            ["03"] = "Baoruco",
            ["04"] = "Barahona",
            ["05"] = "Dajabón",
            ["06"] = "Duarte",
            ["07"] = "Elías Piña",
            ["08"] = "El Seibo",
            ["09"] = "Espaillat",
            ["10"] = "Independencia",
            ["11"] = "La Altagracia",
            ["12"] = "La Romana",
            ["13"] = "La Vega",
            ["14"] = "María Trinidad Sánchez",
            ["15"] = "Monte Cristi",
            ["16"] = "Pedernales",
            ["17"] = "Peravia",
            ["18"] = "Puerto Plata",
            ["19"] = "Hermanas Mirabal",
            ["20"] = "Samaná",
            ["21"] = "San Cristóbal",
            ["22"] = "San Juan",
            ["23"] = "San Pedro de Macorís",
            ["24"] = "Sánchez Ramírez",
            ["25"] = "Santiago",
            ["26"] = "Santiago Rodríguez",
            ["27"] = "Valverde",
            ["28"] = "Monseñor Nouel",
            ["29"] = "Monte Plata",
            ["30"] = "Hato Mayor",
            ["31"] = "San José de Ocoa",
            ["32"] = "Santo Domingo"
        };

        foreach (var (code, name) in expectedNames)
        {
            var pm = ProvinceMunicipality.Create($"{code}001").Value;
            pm.ProvinceCode.Should().Be(code);
            pm.MunicipalityCode.Should().Be("001");
            pm.ProvinceName.Should().Be(name);
            pm.Code.Should().Be($"{code}001");
        }

        ProvinceMunicipality.Create("00001").IsFailure.Should().BeTrue();
        ProvinceMunicipality.Create("33001").IsFailure.Should().BeTrue();
        ProvinceMunicipality.Create("01000").IsFailure.Should().BeTrue();
        ProvinceMunicipality.Create("01999").IsSuccess.Should().BeTrue();
        ProvinceMunicipality.Create("0100A").IsFailure.Should().BeTrue();
        ProvinceMunicipality.Reconstitute("99001").ProvinceName.Should().Be("Unknown");
    }

    [Fact]
    public void HolidayCalendarService_Subtotal_Withholding_And_Checksums_KillsMutants()
    {
        // HolidayCalendarService year bounds & Ley 139-97 day-of-week shifts
        Action lowYear = () => _ = HolidayCalendarService.CalculateEaster(1582);
        lowYear.Should().Throw<ArgumentOutOfRangeException>();
        Action highYear = () => _ = HolidayCalendarService.CalculateEaster(10000);
        highYear.Should().Throw<ArgumentOutOfRangeException>();
        HolidayCalendarService.CalculateEaster(1583).Year.Should().Be(1583);
        HolidayCalendarService.CalculateEaster(9999).Year.Should().Be(9999);
        HolidayCalendarService.GetHolidays(2026).Count.Should().Be(12);
        Action getLow = () => _ = HolidayCalendarService.GetHolidays(1582);
        getLow.Should().Throw<ArgumentOutOfRangeException>();
        HolidayCalendarService.IsBusinessDay(new DateTime(2026, 1, 1)).Should().BeFalse();
        HolidayCalendarService.IsBusinessDay(new DateTime(2026, 1, 3)).Should().BeFalse(); // Saturday
        HolidayCalendarService.IsBusinessDay(new DateTime(2026, 1, 4)).Should().BeFalse(); // Sunday
        HolidayCalendarService.IsBusinessDay(new DateTime(2026, 1, 2)).Should().BeTrue();
        HolidayCalendarService.GetNextBusinessDay(new DateTime(2025, 12, 31)).Should().Be(new DateTime(2026, 1, 2));

        // 2026-01-06 is Tuesday -> Monday 2026-01-05
        HolidayCalendarService.ApplyLey13997Shift(new DateTime(2026, 1, 6)).Should().Be(new DateTime(2026, 1, 5));
        // 2025-11-06 is Thursday -> Monday 2025-11-10
        HolidayCalendarService.ApplyLey13997Shift(new DateTime(2025, 11, 6)).Should().Be(new DateTime(2025, 11, 10));
        // 2026-11-06 is Friday -> Monday 2026-11-09
        HolidayCalendarService.ApplyLey13997Shift(new DateTime(2026, 11, 6)).Should().Be(new DateTime(2026, 11, 9));
        // 2026-05-01 is Friday -> Monday 2026-05-04
        HolidayCalendarService.ApplyLaborDayShift(new DateTime(2026, 5, 1)).Should().Be(new DateTime(2026, 5, 4));
        // 2027-01-06 is Wednesday -> Monday 2027-01-04
        HolidayCalendarService.ApplyLey13997Shift(new DateTime(2027, 1, 6)).Should().Be(new DateTime(2027, 1, 4));

        // EcfInformationalSubtotal each parameter uninitialized, currency mismatch, negative, tolerance
        var m10 = Money.Create(10m, CurrencyCode.DOP).Value;
        var m0 = Money.Create(0m, CurrencyCode.DOP).Value;
        var mNeg = Money.Create(-1m, CurrencyCode.DOP).Value;
        var mUsd = Money.Create(0m, CurrencyCode.USD).Value;
        Money mDef = default;

        EcfInformationalSubtotal.Create(mDef, m0, m0, m0, m0, m0, m10, m0, m0, m0).Error.Code.Should().Be("EcfInformationalSubtotal.UninitializedMoney");
        EcfInformationalSubtotal.Create(m10, mDef, m0, m0, m0, m0, m10, m0, m0, m0).Error.Code.Should().Be("EcfInformationalSubtotal.UninitializedMoney");
        EcfInformationalSubtotal.Create(m10, m0, mDef, m0, m0, m0, m10, m0, m0, m0).Error.Code.Should().Be("EcfInformationalSubtotal.UninitializedMoney");
        EcfInformationalSubtotal.Create(m10, m0, m0, mDef, m0, m0, m10, m0, m0, m0).Error.Code.Should().Be("EcfInformationalSubtotal.UninitializedMoney");
        EcfInformationalSubtotal.Create(m10, m0, m0, m0, mDef, m0, m10, m0, m0, m0).Error.Code.Should().Be("EcfInformationalSubtotal.UninitializedMoney");
        EcfInformationalSubtotal.Create(m10, m0, m0, m0, m0, mDef, m10, m0, m0, m0).Error.Code.Should().Be("EcfInformationalSubtotal.UninitializedMoney");
        EcfInformationalSubtotal.Create(m10, m0, m0, m0, m0, m0, mDef, m0, m0, m0).Error.Code.Should().Be("EcfInformationalSubtotal.UninitializedMoney");
        EcfInformationalSubtotal.Create(m10, m0, m0, m0, m0, m0, m10, mDef, m0, m0).Error.Code.Should().Be("EcfInformationalSubtotal.UninitializedMoney");
        EcfInformationalSubtotal.Create(m10, m0, m0, m0, m0, m0, m10, m0, mDef, m0).Error.Code.Should().Be("EcfInformationalSubtotal.UninitializedMoney");
        EcfInformationalSubtotal.Create(m10, m0, m0, m0, m0, m0, m10, m0, m0, mDef).Error.Code.Should().Be("EcfInformationalSubtotal.UninitializedMoney");

        EcfInformationalSubtotal.Create(mUsd, m0, m0, m0, m0, m0, m10, m0, m0, m0).Error.Code.Should().Be("EcfInformationalSubtotal.CurrencyMismatch");
        EcfInformationalSubtotal.Create(m10, mUsd, m0, m0, m0, m0, m10, m0, m0, m0).Error.Code.Should().Be("EcfInformationalSubtotal.CurrencyMismatch");
        EcfInformationalSubtotal.Create(m10, m0, mUsd, m0, m0, m0, m10, m0, m0, m0).Error.Code.Should().Be("EcfInformationalSubtotal.CurrencyMismatch");
        EcfInformationalSubtotal.Create(m10, m0, m0, mUsd, m0, m0, m10, m0, m0, m0).Error.Code.Should().Be("EcfInformationalSubtotal.CurrencyMismatch");
        EcfInformationalSubtotal.Create(m10, m0, m0, m0, mUsd, m0, m10, m0, m0, m0).Error.Code.Should().Be("EcfInformationalSubtotal.CurrencyMismatch");
        EcfInformationalSubtotal.Create(m10, m0, m0, m0, m0, mUsd, m10, m0, m0, m0).Error.Code.Should().Be("EcfInformationalSubtotal.CurrencyMismatch");
        EcfInformationalSubtotal.Create(m10, m0, m0, m0, m0, m0, m10, mUsd, m0, m0).Error.Code.Should().Be("EcfInformationalSubtotal.CurrencyMismatch");
        EcfInformationalSubtotal.Create(m10, m0, m0, m0, m0, m0, m10, m0, mUsd, m0).Error.Code.Should().Be("EcfInformationalSubtotal.CurrencyMismatch");
        EcfInformationalSubtotal.Create(m10, m0, m0, m0, m0, m0, m10, m0, m0, mUsd).Error.Code.Should().Be("EcfInformationalSubtotal.CurrencyMismatch");

        EcfInformationalSubtotal.Create(mNeg, m0, m0, m0, m0, m0, m10, m0, m0, m0).Error.Code.Should().Be("EcfInformationalSubtotal.NegativeAmount");
        EcfInformationalSubtotal.Create(m10, mNeg, m0, m0, m0, m0, m10, m0, m0, m0).Error.Code.Should().Be("EcfInformationalSubtotal.NegativeAmount");
        EcfInformationalSubtotal.Create(m10, m0, mNeg, m0, m0, m0, m10, m0, m0, m0).Error.Code.Should().Be("EcfInformationalSubtotal.NegativeAmount");
        EcfInformationalSubtotal.Create(m10, m0, m0, mNeg, m0, m0, m10, m0, m0, m0).Error.Code.Should().Be("EcfInformationalSubtotal.NegativeAmount");
        EcfInformationalSubtotal.Create(m10, m0, m0, m0, mNeg, m0, m10, m0, m0, m0).Error.Code.Should().Be("EcfInformationalSubtotal.NegativeAmount");
        EcfInformationalSubtotal.Create(m10, m0, m0, m0, m0, m0, m10, mNeg, m0, m0).Error.Code.Should().Be("EcfInformationalSubtotal.NegativeAmount");
        EcfInformationalSubtotal.Create(m10, m0, m0, m0, m0, m0, m10, m0, mNeg, m0).Error.Code.Should().Be("EcfInformationalSubtotal.NegativeAmount");
        EcfInformationalSubtotal.Create(m10, m0, m0, m0, m0, m0, m10, m0, m0, mNeg).Error.Code.Should().Be("EcfInformationalSubtotal.NegativeAmount");
        EcfInformationalSubtotal.Create(m10, m0, m0, m0, m0, m0, mNeg, m0, m0, m0).Error.Code.Should().Be("EcfInformationalSubtotal.NegativeAmount");

        EcfInformationalSubtotal.Create(m10, m0, m0, m0, m0, m0, Money.Create(10.51m, CurrencyCode.DOP).Value, m0, m0, m0).Error.Code
            .Should().Be("EcfInformationalSubtotal.BalanceMismatch");
        EcfInformationalSubtotal.Create(m10, m0, m0, m0, m0, m0, Money.Create(10.50m, CurrencyCode.DOP).Value, m0, m0, m0).IsSuccess
            .Should().BeTrue();

        // Checksums & TaxPenaltyCalculator
        DgiiChecksum.CalculateCheckDigit("10101010").Should().BeInRange(0, 9);
        Action badDgiiLen = () => _ = DgiiChecksum.CalculateCheckDigit("123");
        badDgiiLen.Should().Throw<ArgumentException>();
        CedulaChecksum.CalculateCheckDigit("0011234567").Should().Be(3);
        Action badCedLen = () => _ = CedulaChecksum.CalculateCheckDigit("123");
        badCedLen.Should().Throw<ArgumentException>();
        CedulaChecksum.ValidateSeries("00100000000").Should().BeTrue();
        CedulaChecksum.ValidateSeries("15500000000").Should().BeTrue();
        CedulaChecksum.ValidateSeries("15600000000").Should().BeFalse();
        CedulaChecksum.ValidateSeries("22300000000").Should().BeTrue();
        CedulaChecksum.ValidateSeries("22900000000").Should().BeTrue();
        CedulaChecksum.ValidateSeries("23000000000").Should().BeFalse();
        CedulaChecksum.ValidateSeries("40200000000").Should().BeTrue();

        var p0 = TaxPenaltyCalculator.Calculate(1000m, new DateOnly(2026, 1, 10), new DateOnly(2026, 1, 10));
        p0.LateMonths.Should().Be(0);
        var p1 = TaxPenaltyCalculator.Calculate(1000m, new DateOnly(2026, 1, 10), new DateOnly(2026, 1, 11));
        p1.LateMonths.Should().Be(1);
        p1.SurchargeRate.Should().Be(0.10m);
        p1.SurchargeAmount.Should().Be(100m);
        p1.InterestAmount.Should().Be(11m);
        p1.TotalAmount.Should().Be(1111m);
        var p2 = TaxPenaltyCalculator.Calculate(1000m, new DateOnly(2026, 1, 10), new DateOnly(2026, 2, 11));
        p2.LateMonths.Should().Be(2);
        p2.SurchargeRate.Should().Be(0.14m);
        Action negRate = () => _ = TaxPenaltyCalculator.Calculate(1000m, DateTime.Today, DateTime.Today.AddDays(1), -0.01m);
        negRate.Should().Throw<ArgumentOutOfRangeException>();

        // FiscalPeriod deadlines & boundaries
        FiscalPeriod.Create(2026, 12).Value.FilingDeadline.Should().Be(new DateOnly(2027, 1, 20));
        FiscalPeriod.Create(2026, 1).Value.FilingDeadline.Should().Be(new DateOnly(2026, 2, 20));
        default(FiscalPeriod).FilingDeadline.Should().Be(default(DateOnly));
        FiscalPeriod.Create(1999, 1).Error.Code.Should().Be("FiscalPeriod.InvalidYear");
        FiscalPeriod.Create(2101, 1).Error.Code.Should().Be("FiscalPeriod.InvalidYear");
        FiscalPeriod.Create(2026, 0).Error.Code.Should().Be("FiscalPeriod.InvalidMonth");
        FiscalPeriod.Create(2026, 13).Error.Code.Should().Be("FiscalPeriod.InvalidMonth");

        // DgiiPrevalidationReport equality & SecurityCode & EcfAuthSeed
        var repErrors = new List<string> { "e1" };
        var rep1 = new DgiiPrevalidationReport("606", ValidRnc, "202610", 1, repErrors);
        var rep2 = new DgiiPrevalidationReport("606", ValidRnc, "202610", 1, repErrors);
        rep1.Equals(rep2).Should().BeTrue();
        SecurityCode.Empty.IsEmpty.Should().BeTrue();
        SecurityCode.Create("A1+b/=").Value.Value.Should().Be("A1+b/=");
        var seedRes = EcfAuthSeed.Create("12345678", ValidRnc, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddMinutes(5)).Value;
        seedRes.IsExpiredAt(seedRes.ExpiresAt.AddSeconds(1)).Should().BeTrue();
        seedRes.IsExpiredAsOf(seedRes.ExpiresAt).Should().BeFalse();
        seedRes.TaxpayerRnc.Should().Be(ValidRnc);
        seedRes.RNC.Should().Be(ValidRnc);

        // NcfExpirationDate
        NcfExpirationDate.Create(DateOnly.MinValue).IsFailure.Should().BeTrue();
        NcfExpirationDate.Create(DateOnly.MaxValue).IsFailure.Should().BeTrue();
        NcfExpirationDate.Create((string?)null).Error.Code.Should().Be("NcfExpirationDate.Required");
    }

    [Fact]
    public void WithholdingRates_CalendarDetails_ReportInequality_And_BoundaryGuards_KillsMutants()
    {
        // DgiiNcfValidator exact Spanish GetDocumentTypeName coverage + zero-edge ITBIS + historical sequence
        var expectedTypes = new Dictionary<string, string>
        {
            ["01"] = "Factura de Crédito Fiscal",
            ["02"] = "Factura de Consumo",
            ["03"] = "Nota de Débito",
            ["04"] = "Nota de Crédito",
            ["11"] = "Comprobante de Compras (Proveedores Informales)",
            ["12"] = "Registro Único de Ingresos",
            ["13"] = "Gastos Menores",
            ["14"] = "Regímenes Especiales de Tributación",
            ["15"] = "Comprobante Gubernamental",
            ["16"] = "Comprobante para Exportaciones",
            ["17"] = "Pagos al Exterior",
            ["31"] = "Factura de Crédito Fiscal Electrónica (e-CF)",
            ["32"] = "Factura de Consumo Electrónica (e-CF)",
            ["33"] = "Nota de Débito Electrónica (e-CF)",
            ["34"] = "Nota de Crédito Electrónica (e-CF)",
            ["41"] = "Comprobante Electrónico de Compras (e-CF)",
            ["43"] = "Gastos Menores Electrónico (e-CF)",
            ["44"] = "Regímenes Especiales Electrónico (e-CF)",
            ["45"] = "Comprobante Gubernamental Electrónico (e-CF)",
            ["46"] = "Comprobante para Exportaciones Electrónico (e-CF)",
            ["47"] = "Comprobante para Pagos al Exterior Electrónico (e-CF)"
        };
        foreach (var (k, v) in expectedTypes)
        {
            DgiiNcfValidator.GetDocumentTypeName(k).Should().Be(v);
        }
        DgiiNcfValidator.Validate("A010010010100000000").Should().Be("NCF sequence cannot be zero.");
        DgiiNcfValidator.ValidateItbisCeiling(0m, 0m).Should().BeNull();

        // DgiiPrevalidador exact row boundaries (606 exp 1 & 11, 607 inc 1 & 6, 608 ann 01 & 10, 609 0m, 623 state RNC, passport 4 & 30)
        string r606Valid1 = $"606|{ValidRnc}|202610|2\n{ValidRnc}|1|01|B0100000001||20261015|" + string.Join("|", Enumerable.Repeat("0", 17))
            + $"\n{ValidRnc}|1|11|B0100000002||20261015|" + string.Join("|", Enumerable.Repeat("0", 17));
        DgiiPrevalidador.Validate606(r606Valid1).Value.IsValid.Should().BeTrue();
        string r607Valid = $"607|{ValidRnc}|202610|3\nPASS|3|E310000000001||01|20261005|" + string.Join("|", Enumerable.Repeat("0", 17))
            + $"\n{new string('P', 30)}|3|E310000000002||06|20261005|" + string.Join("|", Enumerable.Repeat("0", 17))
            + $"\n{new string('P', 31)}|3|E310000000003||01|20261005|" + string.Join("|", Enumerable.Repeat("0", 17));
        var res607 = DgiiPrevalidador.Validate607(r607Valid).Value;
        res607.Errors.Should().ContainSingle(e => e.Contains("Line 4:") && e.Contains("Passport"));
        DgiiPrevalidador.Validate608($"608|{ValidRnc}|202610|1\nB0100000001|20261001|10").Value.IsValid.Should().BeTrue();
        DgiiPrevalidador.Validate609($"609|{ValidRnc}|202610|1\nCorp||||||20261001|||0|||").Value.IsValid.Should().BeTrue();

        // HolidayCalendarService exact Easter dates + all 12 holidays & names for 2026 & 2022 May 1 Sunday
        HolidayCalendarService.CalculateEaster(2024).Should().Be(new DateTime(2024, 3, 31));
        HolidayCalendarService.CalculateEaster(2025).Should().Be(new DateTime(2025, 4, 20));
        HolidayCalendarService.CalculateEaster(2026).Should().Be(new DateTime(2026, 4, 5));
        HolidayCalendarService.GetHolidays(1583).Count.Should().Be(12);
        HolidayCalendarService.GetHolidays(9999).Count.Should().Be(12);
        Action getHigh = () => _ = HolidayCalendarService.GetHolidays(10000);
        getHigh.Should().Throw<ArgumentOutOfRangeException>();

        var h2026 = HolidayCalendarService.GetHolidays(2026);
        h2026[new DateTime(2026, 1, 1)].Should().Be("Año Nuevo");
        h2026[new DateTime(2026, 1, 5)].Should().Be("Día de los Santos Reyes");
        h2026[new DateTime(2026, 1, 21)].Should().Be("Día de Nuestra Señora de la Altagracia");
        h2026[new DateTime(2026, 1, 26)].Should().Be("Día de Duarte");
        h2026[new DateTime(2026, 2, 27)].Should().Be("Día de la Independencia");
        h2026[new DateTime(2026, 4, 3)].Should().Be("Viernes Santo");
        h2026[new DateTime(2026, 5, 4)].Should().Be("Día del Trabajo");
        h2026[new DateTime(2026, 6, 4)].Should().Be("Corpus Christi");
        h2026[new DateTime(2026, 8, 16)].Should().Be("Día de la Restauración");
        h2026[new DateTime(2026, 9, 24)].Should().Be("Día de las Mercedes");
        h2026[new DateTime(2026, 11, 9)].Should().Be("Día de la Constitución");
        h2026[new DateTime(2026, 12, 25)].Should().Be("Navidad");
        HolidayCalendarService.IsHoliday(new DateTime(2022, 5, 2), out string? may2Name).Should().BeTrue();
        may2Name.Should().Be("Día del Trabajo");

        // DgiiPrevalidationReport inequality across each field & null/empty errors & GetHashCode
        var baseRep = new DgiiPrevalidationReport("606", ValidRnc, "202610", 1, new List<string> { "e1" });
        baseRep.Equals(new DgiiPrevalidationReport("607", ValidRnc, "202610", 1, new List<string> { "e1" })).Should().BeFalse();
        baseRep.Equals(new DgiiPrevalidationReport("606", ValidCedula, "202610", 1, new List<string> { "e1" })).Should().BeFalse();
        baseRep.Equals(new DgiiPrevalidationReport("606", ValidRnc, "202611", 1, new List<string> { "e1" })).Should().BeFalse();
        baseRep.Equals(new DgiiPrevalidationReport("606", ValidRnc, "202610", 2, new List<string> { "e1" })).Should().BeFalse();
        baseRep.Equals(new DgiiPrevalidationReport("606", ValidRnc, "202610", 1, new List<string> { "e2" })).Should().BeFalse();
        baseRep.GetHashCode().Should().NotBe(new DgiiPrevalidationReport("607", ValidRnc, "202610", 1, new List<string> { "e1" }).GetHashCode());
        new DgiiPrevalidationReport(null!, null!, null!, 0, null!).FormatCode.Should().BeEmpty();

        // WithholdingRate & DgiiWithholdingRate operators, boundaries & DomainException exact messages
        var wr0 = WithholdingRate.FromFraction(0m).Value;
        var wr10 = WithholdingRate.FromFraction(0.10m).Value;
        var wr100 = WithholdingRate.FromFraction(1m).Value;
        wr10.Percentage.Should().Be(10m);
        wr0.ComputeWithholding(0m).Value.Should().Be(0m);
        wr10.ComputeWithholding(100m, 0).Value.Should().Be(10m);
        wr10.ComputeWithholding(100m, 28).Value.Should().Be(10m);
        wr10.CalculateWithholding(Money.DOP(0m)).Amount.Should().Be(0m);
        WithholdingRate defWr = default;
        var wr0b = WithholdingRate.FromFraction(0m).Value;
        var wr100b = WithholdingRate.FromFraction(1m).Value;
        (defWr < wr0).Should().BeTrue();
        (wr0 < wr100).Should().BeTrue();
        (wr0 <= wr0b).Should().BeTrue();
        (wr100 > wr10).Should().BeTrue();
        (wr100 >= wr100b).Should().BeTrue();
        ((IComparable)wr10).CompareTo(wr10).Should().Be(0);
        Action badWrCmp = () => _ = ((IComparable)wr10).CompareTo("bad");
        badWrCmp.Should().Throw<ArgumentException>().Which.Message.Should().Contain("WithholdingRate");
        Action uninitWrCalc = () => _ = defWr.CalculateWithholding(Money.DOP(10m));
        uninitWrCalc.Should().Throw<DomainException>().Which.Message.Should().Contain("uninitialized WithholdingRate");
        Action wrBadMoney = () => _ = wr10.CalculateWithholding(default);
        wrBadMoney.Should().Throw<DomainException>().Which.Message.Should().Contain("uninitialized Money");
        Action wrNegMoney = () => _ = wr10.CalculateWithholding(Money.DOP(-1m));
        wrNegMoney.Should().Throw<DomainException>().Which.Message.Should().Contain("cannot be negative");
        Action wrParseNull = () => _ = WithholdingRate.Parse((string)null!, CultureInfo.InvariantCulture);
        wrParseNull.Should().Throw<ArgumentNullException>();
        Action wrParseBad = () => _ = WithholdingRate.Parse("bad", CultureInfo.InvariantCulture);
        wrParseBad.Should().Throw<FormatException>();

        var dwr0 = DgiiWithholdingRate.FromFraction(0m).Value;
        var dwr10 = DgiiWithholdingRate.Create(10m, requireStatutoryRate: true).Value;
        var dwr100 = DgiiWithholdingRate.Create(100m, requireStatutoryRate: true).Value;
        dwr10.Percentage.Should().Be(10m);
        dwr10.IsStatutory.Should().BeTrue();
        DgiiWithholdingRate.Create(3m).Value.IsStatutory.Should().BeFalse();
        DgiiWithholdingRate.Create(0m).Value.IsStatutory.Should().BeFalse();
        DgiiWithholdingRate defDwr = default;
        defDwr.IsStatutory.Should().BeFalse();
        defDwr.ToString().Should().BeEmpty();
        dwr10.ToString().Should().Be("10%");
        DgiiWithholdingRate.Create(-1m).IsFailure.Should().BeTrue();
        DgiiWithholdingRate.Create(101m).IsFailure.Should().BeTrue();
        dwr10.ComputeWithholding(0m).Value.Should().Be(0m);
        dwr10.ComputeWithholding(100m, 0).Value.Should().Be(10m);
        dwr10.ComputeWithholding(100m, 28).Value.Should().Be(10m);
        dwr10.ComputeWithholding(-1m).IsFailure.Should().BeTrue();
        dwr10.ComputeWithholding(100m, -1).IsFailure.Should().BeTrue();
        dwr10.ComputeWithholding(100m, 29).IsFailure.Should().BeTrue();
        dwr10.CalculateWithholding(Money.DOP(0m)).Amount.Should().Be(0m);
        var dwr10b = DgiiWithholdingRate.Create(10m, requireStatutoryRate: true).Value;
        var dwr100b = DgiiWithholdingRate.Create(100m, requireStatutoryRate: true).Value;
        (defDwr < dwr0).Should().BeTrue();
        (dwr0 < dwr10).Should().BeTrue();
        (dwr10 <= dwr10b).Should().BeTrue();
        (dwr100 > dwr10).Should().BeTrue();
        (dwr100 >= dwr100b).Should().BeTrue();
        Action badDwrCmp = () => _ = ((IComparable)dwr10).CompareTo("bad");
        badDwrCmp.Should().Throw<ArgumentException>().Which.Message.Should().Contain("DgiiWithholdingRate");
        Action uninitDwrCalc = () => _ = defDwr.CalculateWithholding(Money.DOP(10m));
        uninitDwrCalc.Should().Throw<DomainException>().Which.Message.Should().Contain("uninitialized DgiiWithholdingRate");
        Action dwrBadMoney = () => _ = dwr10.CalculateWithholding(default);
        dwrBadMoney.Should().Throw<DomainException>().Which.Message.Should().Contain("uninitialized Money");
        Action dwrNegMoney = () => _ = dwr10.CalculateWithholding(Money.DOP(-1m));
        dwrNegMoney.Should().Throw<DomainException>().Which.Message.Should().Contain("cannot be negative");

        // EcfAuthSeed Generate, ValidateExpiration, Reconstitute, Equals, ToString boundaries
        var t0 = new DateTimeOffset(2026, 10, 1, 12, 0, 0, TimeSpan.Zero);
        EcfAuthSeed.Create(new string('a', 2048), ValidRnc, t0, t0.AddMinutes(1)).IsSuccess.Should().BeTrue();
        EcfAuthSeed.Create(new string('a', 2049), ValidRnc, t0, t0.AddMinutes(1)).Error.Code.Should().Be("EcfAuthSeed.TooLong");
        EcfAuthSeed.Create(new string('a', 4097), ValidRnc, t0, t0.AddMinutes(1)).Error.Code.Should().Be("EcfAuthSeed.TooLong");
        EcfAuthSeed.Create("12345678", ValidRnc, t0, t0).Error.Code.Should().Be("EcfAuthSeed.InvalidExpiration");
        EcfAuthSeed.Create("12345678\uD800", ValidRnc, t0, t0.AddMinutes(1)).Error.Code.Should().Be("EcfAuthSeed.InvalidCharacters");
        var genSeed = EcfAuthSeed.Generate(ValidRnc, 5);
        var genSeed2 = EcfAuthSeed.Generate(ValidRnc, 5);
        genSeed.SeedValue.Should().NotBe(genSeed2.SeedValue);
        genSeed.Equals(genSeed).Should().BeTrue();
        EcfAuthSeed? nullSeed = null;
        genSeed.Equals(nullSeed).Should().BeFalse();
        genSeed.ToString().Should().Contain("*****0738");
        EcfAuthSeed.Reconstitute("12345678", "1234", t0, t0.AddMinutes(1)).ToString().Should().Contain("RNC:****");
        EcfAuthSeed.Reconstitute(null!, null!, t0, t0.AddMinutes(1)).SeedValue.Should().BeEmpty();
        Action genEmptyRnc = () => _ = EcfAuthSeed.Generate("", 5);
        genEmptyRnc.Should().Throw<ArgumentException>().Which.Message.Should().Contain("Receiver RNC is required");
        Action genZeroMin = () => _ = EcfAuthSeed.Generate(ValidRnc, 0);
        genZeroMin.Should().Throw<ArgumentOutOfRangeException>().Which.Message.Should().Contain("must be positive");
        Action genBadRnc = () => _ = EcfAuthSeed.Generate("123456789", 5);
        genBadRnc.Should().Throw<ArgumentException>().Which.Message.Should().Contain("not a valid Dominican");
        var expiredSeed = EcfAuthSeed.Create("12345678", ValidRnc, t0.AddHours(-2), t0.AddHours(-1)).Value;
        expiredSeed.RemainingTime.Should().Be(TimeSpan.Zero);
        Action valExp = () => expiredSeed.ValidateExpiration();
        valExp.Should().Throw<InvalidOperationException>().Which.Message.Should().Be("SEED_EXPIRED");

        // EcfDocumentReference operators, codes "3"/"4", future date & compare
        var today = new DateOnly(2026, 10, 15);
        EcfDocumentReference.Create("B0100000001", today, "3", today).Value.ModificationCode.Should().Be("03");
        EcfDocumentReference.Create("E310000000001", today, "4", today).Value.ModificationCode.Should().Be("04");
        EcfDocumentReference.Create("B0100000001", today.AddDays(1), "01", today).IsFailure.Should().BeTrue();
        var drA = EcfDocumentReference.Create("B0100000001", today, "01", today).Value;
        var drAb = EcfDocumentReference.Create("B0100000001", today, "01", today).Value;
        var drB = EcfDocumentReference.Create("B0100000002", today, "01", today).Value;
        var drBb = EcfDocumentReference.Create("B0100000002", today, "01", today).Value;
        (drA < drB).Should().BeTrue();
        (drA <= drAb).Should().BeTrue();
        (drB > drA).Should().BeTrue();
        (drB >= drBb).Should().BeTrue();
        Action drCmp = () => _ = ((IComparable)drA).CompareTo("bad");
        drCmp.Should().Throw<ArgumentException>().Which.Message.Should().Contain("EcfDocumentReference");

        // SecurityCode operators & extraction short signature
        SecurityCode.FromSignatureValue("A1").Error.Code.Should().Be("SecurityCode.InsufficientChars");
        SecurityCode.FromSignatureValue("").Error.Code.Should().Be("SecurityCode.SignatureEmpty");
        var sc1 = SecurityCode.Create("AAAAAA").Value;
        var sc1b = SecurityCode.Create("AAAAAA").Value;
        var sc2 = SecurityCode.Create("BBBBBB").Value;
        var sc2b = SecurityCode.Create("BBBBBB").Value;
        (sc1 < sc2).Should().BeTrue();
        (sc1 <= sc1b).Should().BeTrue();
        (sc2 > sc1).Should().BeTrue();
        (sc2 >= sc2b).Should().BeTrue();
        Action scCmp = () => _ = ((IComparable)sc1).CompareTo("bad");
        scCmp.Should().Throw<ArgumentException>().Which.Message.Should().Contain("SecurityCode");
        Action scParseNull = () => _ = SecurityCode.Parse((string)null!, CultureInfo.InvariantCulture);
        scParseNull.Should().Throw<ArgumentNullException>();

        // FiscalPeriod uninitialized & Next/Previous bounds + TryParse
        Action fpUninitDeadline = () => _ = default(FiscalPeriod).IsDue(new DateOnly(2026, 1, 1));
        fpUninitDeadline.Should().Throw<DomainException>().Which.Message.Should().Contain("uninitialized FiscalPeriod");
        Action fpMaxNext = () => _ = FiscalPeriod.Create(2100, 12).Value.Next();
        fpMaxNext.Should().Throw<DomainException>();
        Action fpMinPrev = () => _ = FiscalPeriod.Create(2000, 1).Value.Previous();
        fpMinPrev.Should().Throw<DomainException>();
        FiscalPeriod.Create(2026, 5).Value.Next().Month.Should().Be(6);
        FiscalPeriod.Create(2026, 5).Value.Previous().Month.Should().Be(4);
        Action fpParseNull = () => _ = FiscalPeriod.Parse((string)null!, CultureInfo.InvariantCulture);
        fpParseNull.Should().Throw<ArgumentNullException>();
        Action fpParseBad = () => _ = FiscalPeriod.Parse("bad", CultureInfo.InvariantCulture);
        fpParseBad.Should().Throw<FormatException>();

        // NssChecksum ValidateMod10 > 9 product digit folding & all-zeros guard
        NssChecksum.ValidateTssMod9("000000000").Should().BeFalse();
        NssChecksum.ValidateMod10("000000000").Should().BeFalse();
        NssChecksum.ValidateMod10("000000059").Should().BeTrue();
        NssChecksum.ValidateMod10("000000050").Should().BeFalse();

        // Cedula/Rnc/Nss/EncfStruct/RncStruct boundary length 32 vs 33 + null parse + formats
        Cedula.Create(new string('0', 33)).Error.Code.Should().Be("Cedula.InvalidLength");
        Cedula.Create(ValidCedula).Value.Formatted.Should().Be("001-1234567-3");
        Action cedNull = () => _ = Cedula.Parse((string)null!, CultureInfo.InvariantCulture);
        cedNull.Should().Throw<ArgumentNullException>();
        Rnc.Hydrate(ValidRnc).Value.Should().Be(ValidRnc);
        Action rncHydLong = () => _ = Rnc.Hydrate(new string('1', 33));
        rncHydLong.Should().Throw<ArgumentException>().Which.Message.Should().Contain("maximum allowed length");
        Action rncHydChar = () => _ = Rnc.Hydrate("13188073A");
        rncHydChar.Should().Throw<ArgumentException>().Which.Message.Should().Contain("invalid characters");
        Action rncFromEmptyStruct = () => _ = Rnc.FromStruct(default);
        rncFromEmptyStruct.Should().Throw<ArgumentException>().Which.Message.Should().Contain("empty or uninitialized RncStruct");
        Nss.Create(new string('1', 33)).IsFailure.Should().BeTrue();
        Action nssNull = () => _ = Nss.Parse((string)null!, CultureInfo.InvariantCulture);
        nssNull.Should().Throw<ArgumentNullException>();
        Action ncfNull = () => _ = Ncf.Parse((string)null!, CultureInfo.InvariantCulture);
        ncfNull.Should().Throw<ArgumentNullException>();
        NcfType.Create("XX").Error.Description.Should().Contain("Unknown NCF Type");
        Action ntNull = () => _ = NcfType.Parse((string)null!, CultureInfo.InvariantCulture);
        ntNull.Should().Throw<ArgumentNullException>();
        Action ntBad = () => _ = NcfType.Parse("99", CultureInfo.InvariantCulture);
        ntBad.Should().Throw<FormatException>();
        EcfType.Create("XX").Error.Description.Should().Contain("Unknown e-CF Type");
        Action etNull = () => _ = EcfType.Parse((string)null!, CultureInfo.InvariantCulture);
        etNull.Should().Throw<ArgumentNullException>();
        Action etBad = () => _ = EcfType.Parse("99", CultureInfo.InvariantCulture);
        etBad.Should().Throw<FormatException>();

        // EncfStruct & RncStruct operators & Unsafe
        var e1 = EncfStruct.Create("E310000000001").Value;
        var e1b = EncfStruct.Create("E310000000001").Value;
        var e2 = EncfStruct.Create("E310000000002").Value;
        var e2b = EncfStruct.Create("E310000000002").Value;
        (e1 < e2).Should().BeTrue();
        (e1 <= e1b).Should().BeTrue();
        (e2 > e1).Should().BeTrue();
        (e2 >= e2b).Should().BeTrue();
        Action encfHydLong = () => _ = EncfStruct.Unsafe(new string('E', 65));
        encfHydLong.Should().Throw<ArgumentException>().Which.Message.Should().Contain("maximum allowed length");
        Action encfNull = () => _ = EncfStruct.Parse((string)null!, CultureInfo.InvariantCulture);
        encfNull.Should().Throw<ArgumentNullException>();
        Action encfCmp = () => _ = ((IComparable)e1).CompareTo("bad");
        encfCmp.Should().Throw<ArgumentException>().Which.Message.Should().Contain("EncfStruct");

        var rs1 = RncStruct.Create(ValidRnc).Value;
        var rs1b = RncStruct.Create(ValidRnc).Value;
        var rs2 = RncStruct.Create(ValidCedula).Value;
        (rs2 < rs1).Should().BeTrue();
        (rs1 <= rs1b).Should().BeTrue();
        (rs1 > rs2).Should().BeTrue();
        (rs1 >= rs1b).Should().BeTrue();
        Action rsHydLong = () => _ = RncStruct.Unsafe(new string('1', 33));
        rsHydLong.Should().Throw<ArgumentException>().Which.Message.Should().Contain("maximum allowed length");
        Action rsNull = () => _ = RncStruct.Parse((string)null!, CultureInfo.InvariantCulture);
        rsNull.Should().Throw<ArgumentNullException>();
        Action rsCmp = () => _ = ((IComparable)rs1).CompareTo("bad");
        rsCmp.Should().Throw<ArgumentException>().Which.Message.Should().Contain("RncStruct");
    }

    [Fact]
    public void CurrencyWords_CalendarEaster_ComparisonSymmetry_Prevalidador_And_Boundaries_KillsMutants()
    {
        // Full 3-way comparison symmetry (<, ==, >) for <=, <, >, >= (kills <=/<, >=/> mutants)
        var wr0 = WithholdingRate.FromFraction(0m).Value;
        var wr0b = WithholdingRate.FromFraction(0m).Value;
        var wr10 = WithholdingRate.FromFraction(0.10m).Value;
        (wr0 < wr0b).Should().BeFalse();
        (wr10 < wr0).Should().BeFalse();
        (wr0 <= wr10).Should().BeTrue();
        (wr10 <= wr0).Should().BeFalse();
        (wr0 > wr0b).Should().BeFalse();
        (wr0 > wr10).Should().BeFalse();
        (wr10 >= wr0).Should().BeTrue();
        (wr0 >= wr10).Should().BeFalse();
        WithholdingRate.FromFraction(-0.0001m).IsFailure.Should().BeTrue();
        WithholdingRate.FromFraction(1.0001m).IsFailure.Should().BeTrue();
        WithholdingRate.FromFraction(1m).Value.Fraction.Should().Be(1m);
        WithholdingRate.Create(0m).Value.Fraction.Should().Be(0m);
        WithholdingRate.Create(100m).Value.Fraction.Should().Be(1m);
        WithholdingRate.Create(100.01m).IsFailure.Should().BeTrue();
        WithholdingRate.Parse("10,5", new CultureInfo("es-ES")).Percentage.Should().Be(10.5m);
        WithholdingRate.TryParse("10,5".AsSpan(), new CultureInfo("es-ES"), out var wrEsSpan).Should().BeTrue();
        wrEsSpan.Percentage.Should().Be(10.5m);
        Action wrEsDot = () => _ = WithholdingRate.Parse("10.5", new CultureInfo("es-ES"));
        wrEsDot.Should().Throw<FormatException>();

        var dwr0 = DgiiWithholdingRate.FromFraction(0m).Value;
        var dwr0b = DgiiWithholdingRate.FromFraction(0m).Value;
        var dwr10 = DgiiWithholdingRate.Create(10m, requireStatutoryRate: true).Value;
        (dwr0 < dwr0b).Should().BeFalse();
        (dwr10 < dwr0).Should().BeFalse();
        (dwr0 <= dwr10).Should().BeTrue();
        (dwr10 <= dwr0).Should().BeFalse();
        (dwr0 > dwr0b).Should().BeFalse();
        (dwr0 > dwr10).Should().BeFalse();
        (dwr10 >= dwr0).Should().BeTrue();
        (dwr0 >= dwr10).Should().BeFalse();

        var today = new DateOnly(2026, 10, 15);
        var drA = EcfDocumentReference.Create("B0100000001", today, "01", today).Value;
        var drAb = EcfDocumentReference.Create("B0100000001", today, "01", today).Value;
        var drB = EcfDocumentReference.Create("B0100000002", today, "01", today).Value;
        (drA < drAb).Should().BeFalse();
        (drB < drA).Should().BeFalse();
        (drA <= drB).Should().BeTrue();
        (drB <= drA).Should().BeFalse();
        (drA > drAb).Should().BeFalse();
        (drA > drB).Should().BeFalse();
        (drB >= drA).Should().BeTrue();
        (drA >= drB).Should().BeFalse();

        var sc1 = SecurityCode.Create("AAAAAA").Value;
        var sc1b = SecurityCode.Create("AAAAAA").Value;
        var sc2 = SecurityCode.Create("BBBBBB").Value;
        (sc1 < sc1b).Should().BeFalse();
        (sc2 < sc1).Should().BeFalse();
        (sc1 <= sc2).Should().BeTrue();
        (sc2 <= sc1).Should().BeFalse();
        (sc1 > sc1b).Should().BeFalse();
        (sc1 > sc2).Should().BeFalse();
        (sc2 >= sc1).Should().BeTrue();
        (sc1 >= sc2).Should().BeFalse();

        var e1 = EncfStruct.Create("E310000000001").Value;
        var e1b = EncfStruct.Create("E310000000001").Value;
        var e2 = EncfStruct.Create("E310000000002").Value;
        (e1 < e1b).Should().BeFalse();
        (e2 < e1).Should().BeFalse();
        (e1 <= e2).Should().BeTrue();
        (e2 <= e1).Should().BeFalse();
        (e1 > e1b).Should().BeFalse();
        (e1 > e2).Should().BeFalse();
        (e2 >= e1).Should().BeTrue();
        (e1 >= e2).Should().BeFalse();
        default(EncfStruct).TypeCode.Should().BeEmpty();
        EncfStruct.Create(EcfType.Create("31").Value, 9_999_999_999L).IsSuccess.Should().BeTrue();
        EncfStruct.Create(EcfType.Create("31").Value, 10_000_000_000L).IsFailure.Should().BeTrue();
        EncfStruct.Create(new string('E', 64)).IsFailure.Should().BeTrue();
        EncfStruct.Create(new string('E', 65)).IsFailure.Should().BeTrue();

        var rs1 = RncStruct.Create(ValidRnc).Value;
        var rs1b = RncStruct.Create(ValidRnc).Value;
        var rs2 = RncStruct.Create(ValidCedula).Value;
        (rs1 < rs1b).Should().BeFalse();
        (rs1 < rs2).Should().BeFalse();
        (rs2 <= rs1).Should().BeTrue();
        (rs1 <= rs2).Should().BeFalse();
        (rs1 > rs1b).Should().BeFalse();
        (rs2 > rs1).Should().BeFalse();
        (rs1 >= rs2).Should().BeTrue();
        (rs2 >= rs1).Should().BeFalse();
        RncStruct.Create(new string('1', 32)).IsFailure.Should().BeTrue();
        RncStruct.Create(new string('1', 33)).IsFailure.Should().BeTrue();
        default(RncStruct).ToString("M").Should().BeEmpty();
        RncStruct.Parse(ValidRnc, CultureInfo.InvariantCulture).Value.Should().Be(ValidRnc);

        // CurrencyToWordsConverter Spanish + English scales (1..9, 21..29, 30..90, 100, 101..900)
        CurrencyToWordsConverter.Convert(100m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false)
            .Should().Be("CIEN PESOS CON 00/100 CENTAVOS");
        CurrencyToWordsConverter.Convert(121m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false)
            .Should().Be("CIENTO VEINTIUN PESOS CON 00/100 CENTAVOS");
        CurrencyToWordsConverter.Convert(234m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false)
            .Should().Contain("DOSCIENTOS TREINTA Y CUATRO");
        CurrencyToWordsConverter.Convert(345m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false)
            .Should().Contain("TRESCIENTOS CUARENTA Y CINCO");
        CurrencyToWordsConverter.Convert(456m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false)
            .Should().Contain("CUATROCIENTOS CINCUENTA Y SEIS");
        CurrencyToWordsConverter.Convert(567m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false)
            .Should().Contain("QUINIENTOS SESENTA Y SIETE");
        CurrencyToWordsConverter.Convert(678m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false)
            .Should().Contain("SEISCIENTOS SETENTA Y OCHO");
        CurrencyToWordsConverter.Convert(789m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false)
            .Should().Contain("SETECIENTOS OCHENTA Y NUEVE");
        CurrencyToWordsConverter.Convert(892m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false)
            .Should().Contain("OCHOCIENTOS NOVENTA Y DOS");
        CurrencyToWordsConverter.Convert(903m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false)
            .Should().Contain("NOVECIENTOS TRES");
        foreach (var (amt, word) in new[] { (122m, "VEINTIDOS"), (123m, "VEINTITRES"), (124m, "VEINTICUATRO"), (125m, "VEINTICINCO"), (126m, "VEINTISEIS"), (127m, "VEINTISIETE"), (128m, "VEINTIOCHO"), (129m, "VEINTINUEVE") })
        {
            CurrencyToWordsConverter.Convert(amt, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false).Should().Contain(word);
        }

        CurrencyToWordsConverter.Convert(100m, CurrencyLanguage.English, bankFormatWithAsterisks: false)
            .Should().Contain("ONE HUNDRED");
        CurrencyToWordsConverter.Convert(234m, CurrencyLanguage.English, bankFormatWithAsterisks: false)
            .Should().Contain("TWO HUNDRED AND THIRTY-FOUR");
        CurrencyToWordsConverter.Convert(567m, CurrencyLanguage.English, bankFormatWithAsterisks: false)
            .Should().Contain("FIVE HUNDRED AND SIXTY-SEVEN");
        CurrencyToWordsConverter.Convert(891m, CurrencyLanguage.English, bankFormatWithAsterisks: false)
            .Should().Contain("EIGHT HUNDRED AND NINETY-ONE");
        CurrencyToWordsConverter.Convert(458m, CurrencyLanguage.English, bankFormatWithAsterisks: false)
            .Should().Contain("FIFTY-EIGHT").And.Contain("FOUR HUNDRED");
        CurrencyToWordsConverter.Convert(729m, CurrencyLanguage.English, bankFormatWithAsterisks: false)
            .Should().Contain("TWENTY-NINE");

        // HolidayCalendarService additional Easter years (covers Gauss formula mutations across centuries)
        HolidayCalendarService.CalculateEaster(1583).Should().Be(new DateTime(1583, 4, 10));
        HolidayCalendarService.CalculateEaster(1900).Should().Be(new DateTime(1900, 4, 15));
        HolidayCalendarService.CalculateEaster(2000).Should().Be(new DateTime(2000, 4, 23));
        HolidayCalendarService.CalculateEaster(2023).Should().Be(new DateTime(2023, 4, 9));
        HolidayCalendarService.CalculateEaster(2027).Should().Be(new DateTime(2027, 3, 28));
        HolidayCalendarService.CalculateEaster(2099).Should().Be(new DateTime(2099, 4, 12));
        HolidayCalendarService.GetHolidays(1583).Keys.Should().Contain(new DateTime(1583, 1, 1));
        HolidayCalendarService.GetHolidays(9999).Keys.Should().Contain(new DateTime(9999, 12, 25));
        Action easterLow = () => _ = HolidayCalendarService.CalculateEaster(1582);
        easterLow.Should().Throw<ArgumentOutOfRangeException>().Which.Message.Should().Contain("1583 and 9999");

        // DgiiPrevalidador exact row & format validation errors
        DgiiPrevalidador.Validate606("  ").Error.Code.Should().Be("DgiiPrevalidador.EmptyFile");
        var hOnly = DgiiPrevalidador.Validate606($"606|{ValidRnc}|202610|1").Value;
        hOnly.Errors.Should().ContainSingle(e => e.Contains("actual detail row count (0)"));
        var badCols = DgiiPrevalidador.Validate606($"606|{ValidRnc}|202610|1\nbad|row").Value;
        badCols.Errors.Should().Contain(e => e.Contains("Line 2: expected 23 columns"));
        var badExp0 = DgiiPrevalidador.Validate606($"606|{ValidRnc}|202610|1\r\n{ValidRnc}|1|00|B0100000001||20260915|" + string.Join("|", Enumerable.Repeat("0", 17))).Value;
        badExp0.Errors.Should().Contain(e => e.Contains("InvoiceDate") && e.Contains("period"));
        var badExp12 = DgiiPrevalidador.Validate606($"606|{ValidRnc}|202610|1\n{ValidRnc}|1|12|B0100000001||20261015|" + string.Join("|", Enumerable.Repeat("0", 17))).Value;
        badExp12.IsValid.Should().BeFalse();
        var badInc = DgiiPrevalidador.Validate607($"607|{ValidRnc}|202610|2\n{ValidRnc}|1|E310000000001||00|20260905|" + string.Join("|", Enumerable.Repeat("0", 17))
            + $"\n{ValidRnc}|1|E310000000002||07|20261005|" + string.Join("|", Enumerable.Repeat("0", 17))).Value;
        badInc.Errors.Should().Contain(e => e.Contains("InvoiceDate"));
        var bad608 = DgiiPrevalidador.Validate608($"608|{ValidRnc}|202610|3\nBAD|20260901|00\nB0100000001|20261001|11\nB0100000002|20261001|1").Value;
        bad608.Errors.Should().Contain(e => e.Contains("CancellationDate"));
        var bad609 = DgiiPrevalidador.Validate609($"609|{ValidRnc}|202610|1\nCorp||||||20260901|||-1|||").Value;
        bad609.Errors.Should().Contain(e => e.Contains("WithholdingDate"));

        // TaxpayerId invalid enum, 32 vs 33 length, ToString('M'), Cedula & Nss & EcfType & NcfType
        TaxpayerId.Create(ValidRnc, (TaxpayerIdType)99).IsFailure.Should().BeTrue();
        Action badTpCtor = () => _ = Activator.CreateInstance(
            typeof(TaxpayerId),
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance,
            null,
            new object?[] { ValidRnc, (TaxpayerIdType)99, ValidRnc, null, null },
            null);
        badTpCtor.Should().Throw<System.Reflection.TargetInvocationException>()
            .WithInnerException<ArgumentOutOfRangeException>().Which.Message.Should().Contain("not defined");
        TaxpayerId.Create(new string('1', 32)).IsFailure.Should().BeTrue();
        TaxpayerId.Create(new string('1', 33)).IsFailure.Should().BeTrue();
        TaxpayerId.Create(ValidRnc).Value.ToString("M").Should().Be("*-**-**073-8");
        TaxpayerId.Create(ValidCedula).Value.ToString("M").Should().Be("***-****567-3");
        var tpFlags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        ((TaxpayerId)Activator.CreateInstance(typeof(TaxpayerId), tpFlags, null, new object?[] { ValidRnc, TaxpayerIdType.Rnc, ValidRnc, null, null }, null)!).ToMaskedString().Should().Be("*-**-**073-8");
        ((TaxpayerId)Activator.CreateInstance(typeof(TaxpayerId), tpFlags, null, new object?[] { ValidCedula, TaxpayerIdType.Cedula, ValidCedula, null, null }, null)!).ToMaskedString().Should().Be("***-****567-3");
        ((TaxpayerId)Activator.CreateInstance(typeof(TaxpayerId), tpFlags, null, new object?[] { string.Empty, TaxpayerIdType.Rnc, string.Empty, null, null }, null)!).ToMaskedString().Should().BeEmpty();
        ((TaxpayerId)Activator.CreateInstance(typeof(TaxpayerId), tpFlags, null, new object?[] { "12345", TaxpayerIdType.Rnc, "12345", null, null }, null)!).ToMaskedString().Should().Be("***");
        Action tpBadFmt = () => _ = TaxpayerId.Create(ValidRnc).Value.ToString("Z", null);
        tpBadFmt.Should().Throw<FormatException>();
        Action tpNull = () => _ = TaxpayerId.Parse((string)null!, CultureInfo.InvariantCulture);
        tpNull.Should().Throw<ArgumentNullException>();

        Cedula.Create(new string('0', 32)).IsFailure.Should().BeTrue();
        ((Cedula)Activator.CreateInstance(typeof(Cedula), tpFlags, null, new object?[] { string.Empty }, null)!).ToMaskedString().Should().BeEmpty();
        var cedShort = (Cedula)Activator.CreateInstance(typeof(Cedula), tpFlags, null, new object?[] { "12345" }, null)!;
        cedShort.ToMaskedString().Should().Be("***");
        cedShort.Formatted.Should().Be("12345");
        Nss.Create(new string('1', 32)).IsFailure.Should().BeTrue();
        ((Nss)Activator.CreateInstance(typeof(Nss), tpFlags, null, new object?[] { "12345" }, null)!).Formatted.Should().Be("12345");
        EcfType.Create("").Error.Code.Should().Be("EcfType.Required");
        EcfType.Create(new string('X', 17)).Error.Description.Should().Be("Unknown e-CF Type code. Valid e-CF types are: 31, 32, 33, 34, 41, 43, 44, 45, 46, 47.");
        default(EcfType).Name.Should().BeEmpty();
        default(EcfType).Description.Should().BeEmpty();
        NcfType.Create("").Error.Code.Should().Be("NcfType.Required");
        NcfType.Create(new string('X', 17)).Error.Description.Should().Be("Unknown NCF Type code. Valid types are: 01, 02, 03, 04, 11, 12, 13, 14, 15, 16, 17.");
        default(NcfType).Name.Should().BeEmpty();
        default(NcfType).Description.Should().BeEmpty();

        // TaxPenaltyCalculator zero amount boundary + exact 1 month
        TaxPenaltyCalculator.Calculate(0m, new DateOnly(2026, 1, 10), new DateOnly(2026, 2, 10)).TotalAmount.Should().Be(0m);
        TaxPenaltyCalculator.Calculate(1000m, new DateOnly(2026, 1, 10), new DateOnly(2026, 2, 10)).LateMonths.Should().Be(1);

        // EcfInformationalSubtotal exact zero amounts
        var m0 = Money.Create(0m, CurrencyCode.DOP).Value;
        EcfInformationalSubtotal.Create(m0, m0, m0, m0, m0, m0, m0, m0, m0, m0).IsSuccess.Should().BeTrue();

        // DgiiChecksum 000000000 guard + long input
        DgiiChecksum.ValidateRnc("000000000").Should().BeFalse();
        DgiiChecksum.CalculateCheckDigit("13188073").Should().Be(8);
    }

    [Fact]
    public void SpacePaddedExactLengths_FullCurrencyWords_ScaleNormalizer_And_SeedSigner_KillsMutants()
    {
        // Space-padded exact MaxInputLength checks (kills >= MaxInputLength -> > MaxInputLength across 8 classes!)
        Cedula.Create(new string(' ', 21) + ValidCedula).IsSuccess.Should().BeTrue();
        Action cedBadFmt = () => _ = Cedula.Create(ValidCedula).Value.ToString("Z", null);
        cedBadFmt.Should().Throw<FormatException>().Which.Message.Should().Contain("'Z'");

        Rnc.Create(new string(' ', 23) + ValidRnc).IsSuccess.Should().BeTrue();
        Action rncBadFmt = () => _ = Rnc.Create(ValidRnc).Value.ToString("Z", null);
        rncBadFmt.Should().Throw<FormatException>().Which.Message.Should().Contain("'Z'");
        Rnc.Hydrate(new string(' ', 23) + ValidRnc).Value.Should().Be(ValidRnc);

        Nss.Create(new string(' ', 23) + "000000059").IsSuccess.Should().BeTrue();
        Action nssBadFmt = () => _ = Nss.Create("000000059").Value.ToString("Z", null);
        nssBadFmt.Should().Throw<FormatException>().Which.Message.Should().Contain("'Z'");

        TaxpayerId.Create(new string(' ', 23) + ValidRnc).IsSuccess.Should().BeTrue();
        Action tpFmt = () => _ = TaxpayerId.Create(ValidRnc).Value.ToString("Z", null);
        tpFmt.Should().Throw<FormatException>().Which.Message.Should().Contain("'Z'");

        DgiiNcfValidator.Validate(new string(' ', 21) + "B0100000001").Should().BeNull();
        DgiiNcfValidator.ValidateItbisCeiling(100m, 100m, itbisRate: 1.0m).Should().BeNull();
        DgiiNcfValidator.ValidateItbisCeiling(2m, 100m, itbisRate: 1.01m).Should().NotBeNull();
        DgiiNcfValidator.GetDocumentTypeName("31").Should().Contain("Crédito Fiscal Electrónica");
        DgiiNcfValidator.GetDocumentTypeName("E").Should().Be("Unknown");
        DgiiNcfValidator.ValidateConsumerAnonymity("", 300_000m, null).Should().BeNull();
        DgiiNcfValidator.ValidateConsumerAnonymity("E2", 300_000m, null).Should().BeNull();
        DgiiNcfValidator.ValidateConsumerAnonymity("E32", 300_000m, null).Should().NotBeNull();
        DgiiNcfValidator.ValidateConsumerAnonymity("A0100100101", 300_000m, null).Should().BeNull();

        EncfStruct.Create(new string(' ', 51) + "E310000000001").IsSuccess.Should().BeTrue();
        EncfStruct.TryParse("E310000000001".AsSpan(), null, out _).Should().BeTrue();
        EncfStruct.Parse("E310000000001".AsSpan(), null).Value.Should().Be("E310000000001");
        RncStruct.Create(new string(' ', 23) + ValidRnc).IsSuccess.Should().BeTrue();
        RncStruct.Unsafe(new string(' ', 23) + ValidRnc).Value.Should().Be(ValidRnc);
        RncStruct.Unsafe("").ToMaskedString().Should().BeEmpty();
        RncStruct.Unsafe("123").ToMaskedString().Should().Be("***");
        Action rsInvalidChar = () => _ = RncStruct.Unsafe("13188073A");
        rsInvalidChar.Should().Throw<ArgumentException>().Which.Message.Should().Contain("invalid characters");
        Action rsBadFmt = () => _ = RncStruct.Create(ValidRnc).Value.ToString("Z", null);
        rsBadFmt.Should().Throw<FormatException>().Which.Message.Should().Contain("'Z'");

        // Full 1..99 and 100..900 Spanish & English CurrencyToWordsConverter loops + negative fraction
        CurrencyToWordsConverter.Convert(-0.01m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false)
            .Should().Be("MENOS CERO PESOS CON 01/100 CENTAVOS");
        for (int n = 1; n <= 99; n++)
        {
            string es = CurrencyToWordsConverter.Convert(n, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false);
            es.Should().NotBeNullOrWhiteSpace().And.NotContain("Stryker");
            string en = CurrencyToWordsConverter.Convert(n, CurrencyLanguage.English, bankFormatWithAsterisks: false);
            en.Should().NotBeNullOrWhiteSpace().And.NotContain("Stryker");
        }
        for (int c = 100; c <= 900; c += 100)
        {
            CurrencyToWordsConverter.Convert(c, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false).Should().NotContain("Stryker");
            CurrencyToWordsConverter.Convert(c + 1, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false).Should().NotContain("Stryker");
            CurrencyToWordsConverter.Convert(c, CurrencyLanguage.English, bankFormatWithAsterisks: false).Should().NotContain("Stryker");
        }

        // CedulaChecksum & DgiiChecksum formatting + error messages + ValidateSeries branches
        CedulaChecksum.Normalize("001-1234567-3").Should().Be(ValidCedula);
        CedulaChecksum.Normalize(new string('-', 125) + "001 1234567-3").Should().Be(ValidCedula);
        CedulaChecksum.ValidateSeries("X0100000000").Should().BeFalse();
        CedulaChecksum.ValidateSeries("0X100000000").Should().BeFalse();
        CedulaChecksum.ValidateSeries("00X00000000").Should().BeFalse();
        Action ced10Bad = () => _ = CedulaChecksum.CalculateCheckDigit("123");
        ced10Bad.Should().Throw<ArgumentException>().Which.Message.Should().Contain("10 numeric digits");
        Action rnc8Bad = () => _ = DgiiChecksum.CalculateCheckDigit("123");
        rnc8Bad.Should().Throw<ArgumentException>().Which.Message.Should().Contain("8 numeric digits");
        DgiiChecksum.Normalize("1-31-88073-8").Should().Be(ValidRnc);
        DgiiChecksum.Normalize(new string('-', 125) + "1 31 88073-8").Should().Be(ValidRnc);
        DgiiChecksum.ValidateRnc("000000000").Should().BeFalse();

        // WithholdingRate & DgiiWithholdingRate trailing zero normalizer (0.1000m -> 10% exact, not 1000000000000000000000000000!)
        var wrScaled = WithholdingRate.FromFraction(0.1000m).Value;
        wrScaled.Fraction.Should().Be(0.10m);
        wrScaled.Percentage.Should().Be(10m);
        wrScaled.ToString().Should().Be("10%");
        wrScaled.IsStatutory.Should().BeTrue();
        default(WithholdingRate).IsStatutory.Should().BeFalse();
        Action wrParseBad = () => _ = WithholdingRate.Parse("bad", CultureInfo.InvariantCulture);
        wrParseBad.Should().Throw<FormatException>().Which.Message.Should().Be("Cannot parse input as WithholdingRate.");
        Action wrParseRange = () => _ = WithholdingRate.Parse("101", CultureInfo.InvariantCulture);
        wrParseRange.Should().Throw<FormatException>().Which.Message.Should().Contain("between 0 and 100");

        var dwrScaled = DgiiWithholdingRate.FromFraction(0.1000m).Value;
        dwrScaled.Fraction.Should().Be(0.10m);
        dwrScaled.Percentage.Should().Be(10m);
        dwrScaled.ToString().Should().Be("10%");
        DgiiWithholdingRate.Create(10.00m).Value.Fraction.Should().Be(0.10m);
        DgiiWithholdingRate.FromFraction(0.02m).Value.IsStatutory.Should().BeTrue();
        DgiiWithholdingRate.FromFraction(0.05m).Value.IsStatutory.Should().BeTrue();
        DgiiWithholdingRate.FromFraction(0.27m).Value.IsStatutory.Should().BeTrue();
        DgiiWithholdingRate.FromFraction(0.30m).Value.IsStatutory.Should().BeTrue();
        DgiiWithholdingRate.FromFraction(1.00m).Value.IsStatutory.Should().BeTrue();

        // TaxPenaltyCalculator boundaries & exact exception messages
        TaxPenaltyCalculator.Calculate(1000m, new DateOnly(2026, 1, 10), new DateOnly(2026, 1, 11), 0m).InterestAmount.Should().Be(0m);
        Action negInt = () => _ = TaxPenaltyCalculator.Calculate(1000m, new DateOnly(2026, 1, 10), new DateOnly(2026, 1, 11), -0.01m);
        negInt.Should().Throw<ArgumentOutOfRangeException>().Which.Message.Should().Contain("cannot be negative");
        TaxPenaltyCalculator.Calculate(1000m, new DateOnly(2026, 1, 10), new DateOnly(2026, 1, 11)).SurchargeRate.Should().Be(0.10m);

        // DgiiPrevalidationReport hash sensitivity across EVERY single property
        var rBase = new DgiiPrevalidationReport("606", ValidRnc, "202610", 1, new List<string> { "e1" });
        new HashSet<int>
        {
            rBase.GetHashCode(),
            new DgiiPrevalidationReport("607", ValidRnc, "202610", 1, new List<string> { "e1" }).GetHashCode(),
            new DgiiPrevalidationReport("606", ValidCedula, "202610", 1, new List<string> { "e1" }).GetHashCode(),
            new DgiiPrevalidationReport("606", ValidRnc, "202611", 1, new List<string> { "e1" }).GetHashCode(),
            new DgiiPrevalidationReport("606", ValidRnc, "202610", 2, new List<string> { "e1" }).GetHashCode(),
            new DgiiPrevalidationReport("606", ValidRnc, "202610", 1, new List<string> { "e2" }).GetHashCode(),
        }.Count.Should().Be(6);
        new DgiiPrevalidationReport(null!, null!, null!, 0, null!).IssuerTaxId.Should().BeEmpty();
        new DgiiPrevalidationReport(null!, null!, null!, 0, null!).Period.Should().BeEmpty();

        // FiscalPeriod Parse error message + NcfExpirationDate boundaries + EcfType/NcfType Parse msgs + SecurityCode
        Action fpBad = () => _ = FiscalPeriod.Parse("bad", CultureInfo.InvariantCulture);
        fpBad.Should().Throw<FormatException>().Which.Message.Should().Be("Invalid FiscalPeriod.");
        Action ncfExpNull = () => _ = NcfExpirationDate.Parse((string)null!, CultureInfo.InvariantCulture);
        ncfExpNull.Should().Throw<ArgumentNullException>();
        Action ncfExpBad = () => _ = NcfExpirationDate.Parse("bad", CultureInfo.InvariantCulture);
        ncfExpBad.Should().Throw<FormatException>().Which.Message.Should().Be("Invalid NcfExpirationDate.");
        NcfExpirationDate.FromAuthorizationYear(1).Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture).Should().Be("31/12/0002");
        NcfExpirationDate.FromAuthorizationYear(9997).Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture).Should().Be("31/12/9998");
        Action ncfExpYr0 = () => _ = NcfExpirationDate.FromAuthorizationYear(0);
        ncfExpYr0.Should().Throw<ArgumentOutOfRangeException>().Which.Message.Should().Contain("between 1 and 9997");
        Action ncfExpYr9998 = () => _ = NcfExpirationDate.FromAuthorizationYear(9998);
        ncfExpYr9998.Should().Throw<ArgumentOutOfRangeException>().Which.Message.Should().Contain("between 1 and 9997");
        Action etBad = () => _ = EcfType.Parse("99", CultureInfo.InvariantCulture);
        etBad.Should().Throw<FormatException>().Which.Message.Should().Be("Invalid EcfType.");
        Action ntBad = () => _ = NcfType.Parse("99", CultureInfo.InvariantCulture);
        ntBad.Should().Throw<FormatException>().Which.Message.Should().Be("Invalid NcfType.");
        EcfType.Create("").Error.Code.Should().Be("EcfType.Required");
        EcfType.Create("").Error.Description.Should().Be("e-CF Type code is required.");
        NcfType.Create("").Error.Code.Should().Be("NcfType.Required");
        NcfType.Create("").Error.Description.Should().Be("NCF Type code is required.");

        // NssChecksum Mod10 product > 9 (digit 5 * 2 = 10 -> 1 + 0 = 1) vs == 9 (digit 9 * 1 = 9) + allZero && checkChar == '0'
        NssChecksum.ValidateTssMod9("000000001").Should().BeFalse();
        NssChecksum.ValidateMod10("000000059").Should().BeTrue();
        NssChecksum.ValidateMod10("000000001").Should().BeFalse();

        // TaxObligationResolution legal basis & DominicanTaxObligationResolver 609 & EcfAuthSeed boundary
        default(TaxObligationResolution).LegalBasis.Should().BeEmpty();
        DominicanTaxObligationResolver.Resolve(DominicanTaxRegime.Ordinary, DominicanDeclarationType.Format609, FiscalPeriod.Create(2026, 10).Value)
            .Value.Status.Should().Be(TaxObligationStatus.Conditional);
        var tNow = new DateTimeOffset(2026, 10, 1, 12, 0, 0, TimeSpan.Zero);
        var sBound = EcfAuthSeed.Create("12345678", ValidRnc, tNow, tNow.AddSeconds(10)).Value;
        sBound.IsExpiredAt(sBound.ExpiresAt).Should().BeFalse();
        sBound.RemainingTime.Should().BeGreaterThanOrEqualTo(TimeSpan.Zero);
        EcfAuthSeed.Create(new string('a', 4096), ValidRnc, tNow, tNow.AddMinutes(1)).IsFailure.Should().BeTrue();

        // DgiiEcfSeedSigner exact NotBefore / NotAfter boundaries + ECDsa cert without RSA key
        using var rsa = RSA.Create(2048);
        var certReq = new CertificateRequest("CN=SeedBound", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var cert = certReq.CreateSelfSigned(tNow, tNow.AddDays(1));
        var boundSeed = EcfAuthSeed.Create("12345678", ValidRnc, tNow, tNow.AddMinutes(10)).Value;
        DgiiEcfSeedSigner.ValidateSigningCertificate(cert, new DateTimeOffset(cert.NotBefore.ToUniversalTime(), TimeSpan.Zero)).Value.Should().BeTrue();
        DgiiEcfSeedSigner.ValidateSigningCertificate(cert, new DateTimeOffset(cert.NotAfter.ToUniversalTime(), TimeSpan.Zero)).Value.Should().BeTrue();
        var signOk = DgiiEcfSeedSigner.SignSeed(boundSeed, cert, boundSeed.ExpiresAt);
        signOk.IsSuccess.Should().BeTrue();
        using var ecdsa = ECDsa.Create();
        var ecReq = new CertificateRequest("CN=EcSeed", ecdsa, HashAlgorithmName.SHA256);
        using var ecCert = ecReq.CreateSelfSigned(tNow, tNow.AddDays(1));
        DgiiEcfSeedSigner.SignSeed(boundSeed, ecCert, boundSeed.ExpiresAt).Error.Code.Should().Be("DgiiEcfSeedSigner.RsaPrivateKeyUnavailable");
        DgiiEcfSeedSigner.SignSeed(boundSeed, ecCert, boundSeed.ExpiresAt).Error.Description.Should().Be("Could not extract an RSA private key from the X.509 certificate.");
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    [Fact]
    public void DominicanRepublic_StrykerRound5_KillsHolidayPrevalidadorSeedAndChecksumMutants()
    {
        // 1. HolidayCalendarService CalculateEaster arithmetic (36 years) + GetHolidays out of range msg + Sunday May 1
        var knownEasters = new (int Year, int Month, int Day)[]
        {
            (2000, 4, 23), (2001, 4, 15), (2002, 3, 31), (2003, 4, 20), (2004, 4, 11),
            (2005, 3, 27), (2006, 4, 16), (2007, 4, 8),  (2008, 3, 23), (2009, 4, 12),
            (2010, 4, 4),  (2011, 4, 24), (2012, 4, 8),  (2013, 3, 31), (2014, 4, 20),
            (2015, 4, 5),  (2016, 3, 27), (2017, 4, 16), (2018, 4, 1),  (2019, 4, 21),
            (2020, 4, 12), (2021, 4, 4),  (2022, 4, 17), (2023, 4, 9),  (2024, 3, 31),
            (2025, 4, 20), (2026, 4, 5),  (2027, 3, 28), (2028, 4, 16), (2029, 4, 1),
            (2030, 4, 21), (2031, 4, 13), (2032, 3, 28), (2033, 4, 17), (2034, 4, 9),
            (2035, 3, 25),
        };
        foreach (var (y, m, d) in knownEasters)
        {
            HolidayCalendarService.CalculateEaster(y).Should().Be(new DateTime(y, m, d));
        }

        Action holBadYear = () => _ = HolidayCalendarService.GetHolidays(1582);
        holBadYear.Should().Throw<ArgumentOutOfRangeException>().Which.Message.Should().Contain("1583 and 9999");
        HolidayCalendarService.ApplyLaborDayShift(new DateTime(2033, 5, 1)).Should().Be(new DateTime(2033, 5, 2));

        // 2. DgiiNcfValidator all B-series (01..17) & E-series (31..47) codes + length 32 vs 33 + ValidateModifiedNcf 03/04/33/34
        foreach (string bCode in new[] { "01", "02", "03", "04", "11", "12", "13", "14", "15", "16", "17" })
        {
            DgiiNcfValidator.IsValid($"B{bCode}00000001").Should().BeTrue();
        }
        foreach (string eCode in new[] { "31", "32", "33", "34", "41", "43", "44", "45", "46", "47" })
        {
            DgiiNcfValidator.IsValid($"E{eCode}0000000001").Should().BeTrue();
        }
        DgiiNcfValidator.Validate(new string('X', 32)).Should().Be("Invalid NCF series.");
        DgiiNcfValidator.Validate(new string('X', 33)).Should().Be("Invalid NCF length.");
        DgiiNcfValidator.ValidateModifiedNcf("B0300000001", null).Should().NotBeNull();
        DgiiNcfValidator.ValidateModifiedNcf("B0400000001", null).Should().NotBeNull();
        DgiiNcfValidator.ValidateModifiedNcf("E330000000001", null).Should().NotBeNull();
        DgiiNcfValidator.ValidateModifiedNcf("E340000000001", null).Should().NotBeNull();

        // 3. DgiiPrevalidador empty lines, CRLF, header len 1/2, passport in 606/607, 607 bad NCF & bounds 1..6, 608 bad NCF & non-digit
        var empty606 = DgiiPrevalidador.Validate606("\r\n\r\n");
        empty606.IsFailure.Should().BeTrue();
        empty606.Error.Code.Should().Be("DgiiPrevalidador.EmptyFile");
        empty606.Error.Description.Should().Be("Format 606 content cannot be null or empty.");

        var hdrSingle606 = DgiiPrevalidador.Validate606("606\r\n" + $"{ValidRnc}|1|01|B0100000001||20261001|20261001|100|0|0|100|0|0|0|0|0|0|0|0|0|0|0|0", ValidRnc);
        hdrSingle606.Value.IsValid.Should().BeFalse();
        hdrSingle606.Value.IssuerTaxId.Should().BeEmpty();
        hdrSingle606.Value.Period.Should().BeEmpty();
        hdrSingle606.Value.Errors.Should().Contain(e => e.Contains("found 1", StringComparison.OrdinalIgnoreCase));
        var hdrTwo606 = DgiiPrevalidador.Validate606($"606|{ValidRnc}\r\n" + $"{ValidRnc}|1|01|B0100000001||20261001|20261001|100|0|0|100|0|0|0|0|0|0|0|0|0|0|0|0");
        hdrTwo606.Value.IssuerTaxId.Should().Be(ValidRnc);
        hdrTwo606.Value.Period.Should().BeEmpty();

        var passport606 = DgiiPrevalidador.Validate606($"606|{ValidRnc}|202610|1\nAB12345|3|01|B0100000001||20261001|20261001|100|0|0|100|0|0|0|0|0|0|0|0|0|0|0|0");
        passport606.Value.Errors.Should().Contain(e => e.Contains("unsupported tax identification type", StringComparison.OrdinalIgnoreCase));

        var bad607NcfAndBounds = DgiiPrevalidador.Validate607(
            $"607|{ValidRnc}|202610|3\n" +
            $"AB1|3|B0100000001||01|20261001|100|0|0|0|0|0|0|0|0|0|0|0|0|0|0|0|0\n" +
            $"AB12|3|BADNCF||06|20261001|100|0|0|0|0|0|0|0|0|0|0|0|0|0|0|0|0\n" +
            $"{new string('P', 30)}|3|B0100000002||07|20261001|100|0|0|0|0|0|0|0|0|0|0|0|0|0|0|0|0\n" +
            $"{new string('P', 31)}|3|B0100000003||01|20261001|100|0|0|0|0|0|0|0|0|0|0|0|0|0|0|0|0");
        bad607NcfAndBounds.Value.Errors.Count(e => e.Contains("passport", StringComparison.OrdinalIgnoreCase)).Should().Be(2);
        bad607NcfAndBounds.Value.Errors.Should().Contain(e => e.Contains("Line 3", StringComparison.Ordinal) && e.Contains("NCF", StringComparison.OrdinalIgnoreCase));
        bad607NcfAndBounds.Value.Errors.Should().Contain(e => e.Contains("Line 4", StringComparison.Ordinal) && e.Contains("income type", StringComparison.OrdinalIgnoreCase));
        bad607NcfAndBounds.Value.Errors.Should().NotContain(e => e.Contains("Line 3", StringComparison.Ordinal) && e.Contains("income type", StringComparison.OrdinalIgnoreCase));

        var bad608 = DgiiPrevalidador.Validate608($"608|{ValidRnc}|202610|1\nBADNCF|20261001|1A");
        bad608.Value.Errors.Should().Contain(e => e.Contains("NCF", StringComparison.OrdinalIgnoreCase));
        bad608.Value.Errors.Should().Contain(e => e.Contains("annulment type", StringComparison.OrdinalIgnoreCase));

        // 4. CurrencyToWordsConverter negative zero + full ES & EN arrays
        CurrencyToWordsConverter.Convert(-0.00m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false).Should().StartWith("CERO PESOS");
        CurrencyToWordsConverter.Convert(-0.00m, CurrencyLanguage.English, bankFormatWithAsterisks: false).Should().StartWith("ZERO US DOLLARS");
        CurrencyToWordsConverter.Convert(100m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false).Should().StartWith("CIEN PESOS");
        CurrencyToWordsConverter.Convert(101m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false).Should().StartWith("CIENTO UN PESOS");
        var esPairs = new (decimal Amt, string Prefix)[]
        {
            (200m, "DOSCIENTOS"), (300m, "TRESCIENTOS"), (400m, "CUATROCIENTOS"), (500m, "QUINIENTOS"),
            (600m, "SEISCIENTOS"), (700m, "SETECIENTOS"), (800m, "OCHOCIENTOS"), (900m, "NOVECIENTOS"),
            (21m, "VEINTIUN"), (22m, "VEINTIDOS"), (23m, "VEINTITRES"), (24m, "VEINTICUATRO"), (25m, "VEINTICINCO"),
            (26m, "VEINTISEIS"), (27m, "VEINTISIETE"), (28m, "VEINTIOCHO"), (29m, "VEINTINUEVE"),
            (20m, "VEINTE"), (30m, "TREINTA"), (40m, "CUARENTA"), (50m, "CINCUENTA"), (60m, "SESENTA"),
            (70m, "SETENTA"), (80m, "OCHENTA"), (90m, "NOVENTA"),
            (2m, "DOS"), (3m, "TRES"), (4m, "CUATRO"), (5m, "CINCO"), (6m, "SEIS"), (7m, "SIETE"), (8m, "OCHO"), (9m, "NUEVE"),
        };
        foreach (var (amt, prefix) in esPairs)
        {
            CurrencyToWordsConverter.Convert(amt, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false).Should().StartWith(prefix + " ");
        }
        var enPairs = new (decimal Amt, string Prefix)[]
        {
            (20m, "TWENTY"), (30m, "THIRTY"), (40m, "FORTY"), (50m, "FIFTY"),
            (60m, "SIXTY"), (70m, "SEVENTY"), (80m, "EIGHTY"), (90m, "NINETY"),
            (2m, "TWO"), (3m, "THREE"), (4m, "FOUR"), (5m, "FIVE"), (6m, "SIX"), (7m, "SEVEN"), (8m, "EIGHT"), (9m, "NINE"),
        };
        foreach (var (amt, prefix) in enPairs)
        {
            CurrencyToWordsConverter.Convert(amt, CurrencyLanguage.English, bankFormatWithAsterisks: false).Should().StartWith(prefix + " ");
        }

        // 5. EcfAuthSeed AmbientTimeProvider, IsExpired/RemainingTime boundaries, 4096 padding, masking, Reconstitute
        var fixedAt = new DateTimeOffset(2026, 10, 1, 12, 0, 0, TimeSpan.Zero);
        var prevProvider = EcfAuthSeed.AmbientTimeProvider;
        try
        {
            EcfAuthSeed.AmbientTimeProvider = new FixedTimeProvider(fixedAt);
            var genSeed = EcfAuthSeed.Generate(ValidRnc, 5);
            genSeed.ExpiresAt.Should().Be(fixedAt.AddMinutes(5));
            genSeed.IsExpired.Should().BeFalse();
            genSeed.RemainingTime.Should().Be(TimeSpan.FromMinutes(5));

            EcfAuthSeed.AmbientTimeProvider = new FixedTimeProvider(genSeed.ExpiresAt);
            genSeed.IsExpired.Should().BeFalse();
            genSeed.RemainingTime.Should().Be(TimeSpan.Zero);

            EcfAuthSeed.AmbientTimeProvider = new FixedTimeProvider(genSeed.ExpiresAt.AddTicks(1));
            genSeed.IsExpired.Should().BeTrue();
            genSeed.RemainingTime.Should().Be(TimeSpan.Zero);
            genSeed.ToString().Should().Contain("*****");
        }
        finally
        {
            EcfAuthSeed.AmbientTimeProvider = prevProvider;
        }
        EcfAuthSeed.Create(new string(' ', 4088) + "12345678", ValidRnc, fixedAt, fixedAt.AddMinutes(5)).IsSuccess.Should().BeTrue();
        EcfAuthSeed.Create(new string(' ', 4089) + "12345678", ValidRnc, fixedAt, fixedAt.AddMinutes(5)).IsFailure.Should().BeTrue();
        var reNull = EcfAuthSeed.Reconstitute(null!, null!, fixedAt, fixedAt.AddMinutes(5));
        reNull.SeedValue.Should().BeEmpty();
        reNull.ReceiverRnc.Should().BeEmpty();

        // 6. Checksums (Cedula, Dgii, Nss) + ProvinceMunicipality/Rnc Parse(null)
        CedulaChecksum.Normalize("001" + new string('-', 117) + "00000018").Should().Be("00100000018");
        CedulaChecksum.Normalize("001" + new string('-', 118) + "00000018").Should().Be("00100000018");
        CedulaChecksum.ValidateSeries("A0100000018").Should().BeFalse();
        CedulaChecksum.ValidateSeries("0A100000018").Should().BeFalse();
        CedulaChecksum.ValidateSeries("00A00000018").Should().BeFalse();
        Action cedCalcBad = () => _ = CedulaChecksum.CalculateCheckDigit("001000000A");
        cedCalcBad.Should().Throw<ArgumentException>().Which.Message.Should().Contain("10 numeric digits");

        DgiiChecksum.Normalize("130" + new string('-', 119) + "000001").Should().Be("130000001");
        DgiiChecksum.Normalize("130" + new string('-', 120) + "000001").Should().Be("130000001");
        RncStruct.Create("000000000").IsFailure.Should().BeTrue();
        Action dgiiCalcBad = () => _ = DgiiChecksum.CalculateCheckDigit("1300000A");
        dgiiCalcBad.Should().Throw<ArgumentException>().Which.Message.Should().Contain("8 numeric digits");

        NssChecksum.ValidateTssMod9("999999990").Should().BeTrue();
        NssChecksum.ValidateTssMod9("000000000").Should().BeFalse();
        NssChecksum.ValidateMod10("000000190").Should().BeTrue();
        NssChecksum.ValidateMod10("000000000").Should().BeFalse();

        Action provNull = () => _ = ProvinceMunicipality.Parse((string)null!, CultureInfo.InvariantCulture);
        provNull.Should().Throw<ArgumentNullException>();
        Action rncNull = () => _ = Rnc.Parse((string)null!, CultureInfo.InvariantCulture);
        rncNull.Should().Throw<ArgumentNullException>();

        // 7. Rates, TaxpayerId, RncStruct, EncfStruct, ElectronicNcf, EcfType, FiscalPeriod, EcfDocumentReference, TaxPenaltyCalculator
        var wRate = DgiiWithholdingRate.Create(10m).Value;
        wRate.Percentage.Should().Be(10m);
        wRate.Fraction.ToString(CultureInfo.InvariantCulture).Should().Be("0.1");
        wRate.ToString().Should().Be("10%");
        default(DgiiWithholdingRate).ToString().Should().BeEmpty();
        var stdRate = WithholdingRate.Create(10m).Value;
        stdRate.Percentage.Should().Be(10m);
        stdRate.Fraction.ToString(CultureInfo.InvariantCulture).Should().Be("0.1");
        stdRate.IsStatutory.Should().BeTrue();
        default(WithholdingRate).IsStatutory.Should().BeFalse();
        default(WithholdingRate).ToString().Should().BeEmpty();

        EcfType.Create("1234567890123456").Error.Description.Should().Contain("'1234567890123456'");
        EcfType.Create("12345678901234567").Error.Description.Should().NotContain("12345678901234567");

        FiscalPeriod.Create(2100, 12).Value.IsInitialized.Should().BeTrue();
        default(FiscalPeriod).IsInitialized.Should().BeFalse();
        FiscalPeriod.Parse("202610", CultureInfo.InvariantCulture).Month.Should().Be(10);

        default(EcfDocumentReference).ReferencedNcf.Should().BeEmpty();
        default(EcfDocumentReference).ModificationCode.Should().BeEmpty();
        default(EcfDocumentReference).IsInitialized.Should().BeFalse();
        EcfDocumentReference.Create("B0100000001", new DateOnly(2026, 10, 1), "05").IsFailure.Should().BeTrue();
        EcfDocumentReference.Create("X310000000001", new DateOnly(2026, 10, 1), "01").IsFailure.Should().BeTrue();

        default(EncfStruct).TypeCode.Should().BeEmpty();
        EncfStruct.Parse("E310000000001".AsSpan()).TypeCode.Should().Be("31");
        Action encfLen14 = () => _ = EncfStruct.Parse("E3100000000012".AsSpan());
        encfLen14.Should().Throw<FormatException>();
        default(EncfStruct).ToClass().Should().BeNull();
        EncfStruct.Parse("E310000000001".AsSpan()).ToClass().Should().NotBeNull();

        new RncStruct(string.Empty).IsInitialized.Should().BeFalse();
        new RncStruct("1").Formatted.Should().Be("1");
        new RncStruct("1").ToMaskedString().Should().Be("***");
        default(RncStruct).ToMaskedString().Should().BeEmpty();
        default(RncStruct).ToString().Should().BeEmpty();
        RncStruct.Parse(ValidRnc.AsSpan()).ToString().Should().Be(ValidRnc);
        Action encfNullParse = () => _ = ElectronicNcf.Parse((string)null!, CultureInfo.InvariantCulture);
        encfNullParse.Should().Throw<ArgumentNullException>();

        Action tpBadRnc = () => _ = TaxpayerId.FromRnc(null!);
        tpBadRnc.Should().Throw<ArgumentException>();
        TaxpayerId.Create(new string('1', 64)).IsFailure.Should().BeTrue();

        TaxPenaltyCalculator.Calculate(0m, new DateOnly(2026, 1, 1), new DateOnly(2026, 3, 1)).TotalAmount.Should().Be(0m);
        TaxPenaltyCalculator.Calculate(1000m, new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 15)).SurchargeAmount.Should().Be(100m);
    }

    [Fact]
    public void DominicanRepublic_StrykerRound6_KillsHolidayCacheNcfSwitchAndStructEdgeMutants()
    {
        // 1. HolidayCalendarService.ClearCache() + full 12 statutory holidays + m=1 Easter years + out-of-range msg
        HolidayCalendarService.ClearCache();
        var hol2026 = HolidayCalendarService.GetHolidays(2026);
        hol2026[new DateTime(2026, 1, 1)].Should().Be("Año Nuevo");
        hol2026[new DateTime(2026, 1, 21)].Should().Be("Día de Nuestra Señora de la Altagracia");
        hol2026[new DateTime(2026, 2, 27)].Should().Be("Día de la Independencia");
        hol2026[new DateTime(2026, 8, 16)].Should().Be("Día de la Restauración");
        hol2026[new DateTime(2026, 9, 24)].Should().Be("Día de las Mercedes");
        hol2026[new DateTime(2026, 12, 25)].Should().Be("Navidad");
        hol2026[new DateTime(2026, 1, 5)].Should().Be("Día de los Santos Reyes");
        hol2026[new DateTime(2026, 1, 26)].Should().Be("Día de Duarte");
        hol2026[new DateTime(2026, 5, 4)].Should().Be("Día del Trabajo");
        hol2026[new DateTime(2026, 11, 9)].Should().Be("Día de la Constitución");
        hol2026[new DateTime(2026, 4, 3)].Should().Be("Viernes Santo");
        hol2026[new DateTime(2026, 6, 4)].Should().Be("Corpus Christi");
        HolidayCalendarService.GetHolidays(2022).Should().ContainKey(new DateTime(2022, 5, 2));

        var highEasters = new (int Year, int Month, int Day)[]
        {
            (1943, 4, 25), (1954, 4, 18), (1981, 4, 19), (2038, 4, 25), (2049, 4, 18), (2076, 4, 19)
        };
        foreach (var (y, m, d) in highEasters)
        {
            HolidayCalendarService.CalculateEaster(y).Should().Be(new DateTime(y, m, d));
        }

        Action holBad = () => _ = HolidayCalendarService.GetHolidays(1582);
        holBad.Should().Throw<ArgumentOutOfRangeException>().Which.Message.Should().StartWith("Year must be between");

        // 2. CedulaChecksum non-digit ':' series trap + CurrencyToWords negative fractional zero + Prevalidador 608 3-digit annulment
        CedulaChecksum.ValidateSeries("0:100000018").Should().BeFalse();
        CurrencyToWordsConverter.Convert(-0.001m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: false).Should().StartWith("CERO PESOS");
        var bad608ThreeDigit = DgiiPrevalidador.Validate608($"608|{ValidRnc}|202610|1\nB0100000001|20261001|001");
        bad608ThreeDigit.Value.Errors.Should().Contain(e => e.Contains("annulment type", StringComparison.OrdinalIgnoreCase));

        // 3. Rates fractional rounding/scale + ToString 6 decimals
        var wFrac = DgiiWithholdingRate.Create(10.1234560m).Value;
        wFrac.ToString().Should().Be("10.123456%");
        DgiiWithholdingRate.Create(10m).Value.Percentage.ToString(CultureInfo.InvariantCulture).Should().Be("10");
        WithholdingRate.Create(10.1234560m).Value.ToString().Should().Be("10.123456%");
        WithholdingRate.Create(10m).Value.Percentage.ToString(CultureInfo.InvariantCulture).Should().Be("10");
        WithholdingRate.FromFraction(0.10m).Value.Percentage.Should().Be(10m);
        WithholdingRate.FromFraction(0.101234567m).Error.Code.Should().Be("WithholdingRate.TooManyDecimals");
        DgiiWithholdingRate.FromFraction(0.101234567m).Error.Code.Should().Be("DgiiWithholdingRate.TooManyDecimals");

        // 4. EcfAuthSeed non-null timeProvider + exact 5 stars for 9-digit RNC
        var tCustom = new DateTimeOffset(2027, 1, 2, 3, 4, 5, TimeSpan.Zero);
        var seedCustomTp = EcfAuthSeed.Generate(ValidRnc, 5, new FixedTimeProvider(tCustom));
        seedCustomTp.GeneratedAt.Should().Be(tCustom);
        seedCustomTp.ToString().Should().Contain(" RNC:*****").And.NotContain("******");

        // 5. EcfDocumentReference CompareTo + ElectronicNcf WithSecurityCode/FromStruct/CompareTo
        var docRef = EcfDocumentReference.Create("E310000000001", new DateOnly(2026, 10, 1), "01").Value;
        docRef.CompareTo(default).Should().BePositive();
        default(EcfDocumentReference).CompareTo(docRef).Should().BeNegative();

        var encf1 = ElectronicNcf.Create("E310000000001").Value;
        var encf2 = ElectronicNcf.Create("E310000000002").Value;
        encf1.CompareTo(encf2).Should().BeNegative();
        Action encfBadSec = () => _ = encf1.WithSecurityCode(default);
        encfBadSec.Should().Throw<ArgumentException>().Which.Message.Should().Contain("Security code");
        Action encfFromDefault = () => _ = ElectronicNcf.FromStruct(default);
        encfFromDefault.Should().Throw<InvalidOperationException>();

        // 6. NcfExpirationDate null Error & dd/MM/yyyy & invalid yyyy/MM/dd + NcfType bounds + SecurityCode empty/len 5/6
        var ncfExpNull = NcfExpirationDate.Create((string)null!);
        ncfExpNull.Error.Code.Should().Be("NcfExpirationDate.Required");
        ncfExpNull.Error.Description.Should().Be("Expiration date is required.");
        NcfExpirationDate.Create("31/12/2026").Value.Value.Should().Be(new DateOnly(2026, 12, 31));
        NcfExpirationDate.Create("2026/12/31").IsFailure.Should().BeTrue();
        NcfType.Create("1234567890123456").Error.Description.Should().Contain("'1234567890123456'");
        NcfType.Create("12345678901234567").Error.Description.Should().NotContain("12345678901234567");
        SecurityCode.FromSignatureValue("   ".AsSpan()).Error.Code.Should().Be("SecurityCode.SignatureEmpty");
        SecurityCode.FromSignatureValue("ABCDE".AsSpan()).IsFailure.Should().BeTrue();
        SecurityCode.FromSignatureValue("ABCDEF".AsSpan()).IsSuccess.Should().BeTrue();

        // 7. EncfStruct Unsafe edges + RncStruct invalid Parse & ToClass + TaxpayerId exceededMaxDigits + ToMaskedString + TaxPenaltyCalculator LateMonths
        EncfStruct.Unsafe("E3").TypeCode.Should().BeEmpty();
        EncfStruct.Unsafe("E3").Type.Should().BeNull();
        EncfStruct.Unsafe("e310000000001a").Value.Should().Be("E310000000001a");
        EncfStruct.Unsafe("BAD").ToClass().Should().BeNull();
        Action hydTooLong = () => _ = EncfStruct.Unsafe(new string('E', 65));
        hydTooLong.Should().Throw<ArgumentException>();
        EncfStruct.Unsafe(new string('E', 64)).Value.Should().HaveLength(64);

        Action rncBadSpan = () => _ = RncStruct.Parse("130000000".AsSpan());
        rncBadSpan.Should().Throw<FormatException>();
        Action rncBadToClass = () => _ = new RncStruct("BAD").ToClass();
        rncBadToClass.Should().Throw<InvalidOperationException>();

        TaxpayerId.Create($"{ValidCedula}9").Error.Code.Should().Be("TaxpayerId.InvalidLength");
        TaxpayerId.FromRnc(Rnc.Create(ValidRnc).Value).ToMaskedString().Should().StartWith("*-**-**");
        TaxpayerId.FromCedula(Cedula.Create(ValidCedula).Value).ToMaskedString().Should().StartWith("***-****");

        TaxPenaltyCalculator.Calculate(0m, new DateOnly(2026, 1, 1), new DateOnly(2026, 3, 1)).LateMonths.Should().Be(0);
    }
}
