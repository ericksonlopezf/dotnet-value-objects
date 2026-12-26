// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text;
using System.Threading;
using AwesomeAssertions;
using EricksonLopez.ValueObjects.Commercial;
using EricksonLopez.ValueObjects.Formatting;
using Xunit;

namespace EricksonLopez.ValueObjects.UnitTests;

public sealed class CoreStrykerCatalogAndDomainTests
{
    private static readonly string[] AllIso4217CurrencyCodes =
    [
        "AED", "AFN", "ALL", "AMD", "ANG", "AOA", "ARS", "AUD", "AWG", "AZN",
        "BAM", "BBD", "BDT", "BGN", "BHD", "BIF", "BMD", "BND", "BOB", "BOV", "BRL", "BSD", "BTN", "BWP", "BYN", "BZD",
        "CAD", "CDF", "CHE", "CHF", "CHW", "CLF", "CLP", "CNY", "COP", "COU", "CRC", "CUP", "CVE", "CZK",
        "DJF", "DKK", "DOP", "DZD",
        "EGP", "ERN", "ETB", "EUR",
        "FJD", "FKP",
        "GBP", "GEL", "GHS", "GIP", "GMD", "GNF", "GTQ", "GYD",
        "HKD", "HNL", "HTG", "HUF",
        "IDR", "ILS", "INR", "IQD", "IRR", "ISK",
        "JMD", "JOD", "JPY",
        "KES", "KGS", "KHR", "KMF", "KPW", "KRW", "KWD", "KYD", "KZT",
        "LAK", "LBP", "LKR", "LRD", "LSL", "LYD",
        "MAD", "MDL", "MGA", "MKD", "MMK", "MNT", "MOP", "MRU", "MUR", "MVR", "MWK", "MXN", "MXV", "MYR", "MZN",
        "NAD", "NGN", "NIO", "NOK", "NPR", "NZD",
        "OMR",
        "PAB", "PEN", "PGK", "PHP", "PKR", "PLN", "PYG",
        "QAR",
        "RON", "RSD", "RUB", "RWF",
        "SAR", "SBD", "SCR", "SDG", "SEK", "SGD", "SHP", "SLE", "SLL", "SOS", "SRD", "SSP", "STN", "SVC", "SYP", "SZL",
        "THB", "TJS", "TMT", "TND", "TOP", "TRY", "TTD", "TWD", "TZS",
        "UAH", "UGX", "USD", "USN", "UYI", "UYU", "UYW", "UZS",
        "VED", "VES", "VND", "VUV",
        "WST",
        "XAF", "XAG", "XAU", "XBA", "XBB", "XBC", "XBD", "XCD", "XCG", "XDR", "XOF", "XPD", "XPF", "XPT", "XSU", "XTS", "XUA", "XXX",
        "YER",
        "ZAR", "ZMW", "ZWG", "ZWL"
    ];

    private static readonly string[] AllSwiftCountryCodes =
    [
        "AD", "AE", "AF", "AG", "AI", "AL", "AM", "AO", "AQ", "AR", "AS", "AT", "AU", "AW", "AX", "AZ",
        "BA", "BB", "BD", "BE", "BF", "BG", "BH", "BI", "BJ", "BL", "BM", "BN", "BO", "BQ", "BR", "BS", "BT", "BV", "BW", "BY", "BZ",
        "CA", "CC", "CD", "CF", "CG", "CH", "CI", "CK", "CL", "CM", "CN", "CO", "CR", "CU", "CV", "CW", "CX", "CY", "CZ",
        "DE", "DJ", "DK", "DM", "DO", "DZ",
        "EC", "EE", "EG", "EH", "ER", "ES", "ET",
        "FI", "FJ", "FK", "FM", "FO", "FR",
        "GA", "GB", "GD", "GE", "GF", "GG", "GH", "GI", "GL", "GM", "GN", "GP", "GQ", "GR", "GS", "GT", "GU", "GW", "GY",
        "HK", "HM", "HN", "HR", "HT", "HU",
        "ID", "IE", "IL", "IM", "IN", "IO", "IQ", "IR", "IS", "IT",
        "JE", "JM", "JO", "JP",
        "KE", "KG", "KH", "KI", "KM", "KN", "KP", "KR", "KW", "KY", "KZ",
        "LA", "LB", "LC", "LI", "LK", "LR", "LS", "LT", "LU", "LV", "LY",
        "MA", "MC", "MD", "ME", "MF", "MG", "MH", "MK", "ML", "MM", "MN", "MO", "MP", "MQ", "MR", "MS", "MT", "MU", "MV", "MW", "MX", "MY", "MZ",
        "NA", "NC", "NE", "NF", "NG", "NI", "NL", "NO", "NP", "NR", "NU", "NZ",
        "OM",
        "PA", "PE", "PF", "PG", "PH", "PK", "PL", "PM", "PN", "PR", "PS", "PT", "PW", "PY",
        "QA",
        "RE", "RO", "RS", "RU", "RW",
        "SA", "SB", "SC", "SD", "SE", "SG", "SH", "SI", "SJ", "SK", "SL", "SM", "SN", "SO", "SR", "SS", "ST", "SV", "SX", "SY", "SZ",
        "TC", "TD", "TF", "TG", "TH", "TJ", "TK", "TL", "TM", "TN", "TO", "TR", "TT", "TV", "TW", "TZ",
        "UA", "UG", "UM", "US", "UY", "UZ",
        "VA", "VC", "VE", "VG", "VI", "VN", "VU",
        "WF", "WS",
        "XK",
        "YE", "YT",
        "ZA", "ZM", "ZW"
    ];

    [Fact]
    public void IsoCountry_All249EntriesAliasesAndLookups_KillsCatalogMutants()
    {
        IsoCountry.All.Should().HaveCount(249);
        var seenA2 = new HashSet<string>(StringComparer.Ordinal);
        var seenA3 = new HashSet<string>(StringComparer.Ordinal);
        var seenNum = new HashSet<string>(StringComparer.Ordinal);
        var seenEng = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var c in IsoCountry.All)
        {
            c.Alpha2.Length.Should().Be(2);
            c.Alpha3.Length.Should().Be(3);
            c.NumericCode.Length.Should().Be(3);
            c.DgiiCode.Length.Should().Be(3);
            c.EnglishName.Should().NotBeNullOrWhiteSpace();
            c.SpanishName.Should().NotBeNullOrWhiteSpace();
            c.CallingCode.Should().StartWith("+");
            c.CurrencyCode.Length.Should().Be(3);
            CurrencyCode.Create(c.CurrencyCode).IsSuccess.Should().BeTrue();

            seenA2.Add(c.Alpha2).Should().BeTrue();
            seenA3.Add(c.Alpha3).Should().BeTrue();
            seenNum.Add(c.NumericCode).Should().BeTrue();
            seenEng.Add(c.EnglishName).Should().BeTrue();

            IsoCountry.FromCode(c.Alpha2).Value.Should().BeSameAs(c);
            IsoCountry.FromCode(c.Alpha3).Value.Should().BeSameAs(c);
            IsoCountry.FromCode(c.EnglishName).Value.Should().BeSameAs(c);
            IsoCountry.FromCode(c.SpanishName).Value.Should().BeSameAs(c);

            IsoCountry.TryGetByAlpha2(c.Alpha2.ToLowerInvariant().AsSpan(), out var spanRes).Should().BeTrue();
            spanRes.Should().BeSameAs(c);
            IsoCountry.TryGetByDgiiCode(c.DgiiCode, out var dgiiRes).Should().BeTrue();
            dgiiRes.Should().NotBeNull();
        }

        string[] aliases =
        [
            "Estados Unidos de America", "Estados Unidos de América", "USA",
            "Espana", "Mexico", "Panama", "Peru", "Haiti", "Canada", "Japon", "Belgica", "Paises Bajos"
        ];
        foreach (string alias in aliases)
        {
            IsoCountry.TryGetByName(alias, out var aliasCountry).Should().BeTrue($"alias '{alias}' must resolve");
            aliasCountry.Should().NotBeNull();
        }

        IsoCountry.TryGetByDgiiCode("4", out var afgShort).Should().BeTrue();
        afgShort!.Alpha2.Should().Be("AF");
        IsoCountry.TryGetByDgiiCode("0", out _).Should().BeFalse();
        IsoCountry.TryGetByDgiiCode("00", out _).Should().BeFalse();
        IsoCountry.TryGetByDgiiCode((string?)null, out _).Should().BeFalse();
        IsoCountry.TryGetByAlpha2((string?)null, out _).Should().BeFalse();
        IsoCountry.TryGetByAlpha3((string?)null, out _).Should().BeFalse();
        IsoCountry.TryGetByName((string?)null, out _).Should().BeFalse();
        IsoCountry.TryGetByAlpha2("a".AsSpan(), out _).Should().BeFalse();
        IsoCountry.TryGetByAlpha2("a1".AsSpan(), out _).Should().BeFalse();
        IsoCountry.TryGetByAlpha2("1a".AsSpan(), out _).Should().BeFalse();
        IsoCountry.TryGetByAlpha2("AZ".ToUpperInvariant().AsSpan(), out var azRes).Should().BeTrue();
        azRes!.Alpha2.Should().Be("AZ");

        IsoCountry.FromCode((string?)null).IsFailure.Should().BeTrue();
        IsoCountry.FromCode(new string('A', 128)).Error.Code.Should().Be("IsoCountry.NotFound");
        IsoCountry.FromCode(new string('A', 129)).Error.Code.Should().Be("IsoCountry.TooLong");
        IsoCountry.FromCode("ZZ").Error.Code.Should().Be("IsoCountry.NotFound");
    }

    [Fact]
    public void CurrencyCode_And_SwiftBic_AllCatalogCodes_KillsCatalogMutants()
    {
        foreach (string code in AllIso4217CurrencyCodes)
        {
            var res = CurrencyCode.Create(code);
            res.IsSuccess.Should().BeTrue($"ISO 4217 code '{code}' must succeed");
            res.Value.Value.Should().Be(code);
        }

        CurrencyCode.Create((string?)null).Error.Code.Should().Be("CurrencyCode.Required");
        CurrencyCode.Create("   ").Error.Code.Should().Be("CurrencyCode.Required");
        CurrencyCode.Create("AAA").Error.Code.Should().Be("CurrencyCode.InvalidFormat");
        CurrencyCode.Create("123").Error.Code.Should().Be("CurrencyCode.InvalidFormat");
        CurrencyCode.Create("USDX").Error.Code.Should().Be("CurrencyCode.InvalidFormat");

        foreach (string cc in AllSwiftCountryCodes)
        {
            var res = SwiftBic.Create($"BANK{cc}XX");
            res.IsSuccess.Should().BeTrue($"SWIFT/BIC country '{cc}' must succeed");
            res.Value.CountryCode.Should().Be(cc);
        }

        SwiftBic.Create("BANKXXYY").Error.Code.Should().NotBeEmpty();
        SwiftBic.Create("BANK00YY").IsFailure.Should().BeTrue();
    }

    [Fact]
    public void Money_NegativeZeroOverflowAndExactErrorMessages_KillsMutants()
    {
        Action zeroUninit = () => _ = Money.Zero(default);
        zeroUninit.Should().Throw<DomainException>().Which.Message.Should().Be("Cannot create Money with uninitialized currency.");

        var negZero = Money.Create(-0.0m, CurrencyCode.USD).Value;
        decimal.GetBits(negZero.Amount)[3].Should().Be(0);

        var maxMoney = Money.Create(999_999_999_999_999.99m, CurrencyCode.USD).Value;
        var oneUsd = Money.USD(1m);

        maxMoney.Add(Money.Create(-999_999_999_999_999.99m, CurrencyCode.USD).Value).Value.Amount.Should().Be(0m);
        decimal.GetBits(maxMoney.Add(Money.Create(-999_999_999_999_999.99m, CurrencyCode.USD).Value).Value.Amount)[3].Should().Be(0);
        maxMoney.Add(oneUsd).Error.Code.Should().Be("Money.AmountOutOfRange");
        maxMoney.Add(maxMoney).Error.Code.Should().Be("Money.AmountOutOfRange");

        maxMoney.Subtract(maxMoney).Value.Amount.Should().Be(0m);
        maxMoney.Subtract(Money.USD(-1m)).Error.Code.Should().Be("Money.AmountOutOfRange");

        oneUsd.TryMultiply(0m).Value.Amount.Should().Be(0m);
        decimal.GetBits(Money.USD(-1m).TryMultiply(-0m).Value.Amount)[3].Should().Be(0);
        maxMoney.TryMultiply(2m).Error.Code.Should().Be("Money.AmountOutOfRange");
        maxMoney.TryMultiply(decimal.MaxValue).Error.Code.Should().Be("Money.AmountOutOfRange");

        oneUsd.Divide(decimal.MaxValue).Value.Amount.Should().Be(0m);
        maxMoney.Divide(0.5m).Error.Code.Should().Be("Money.AmountOutOfRange");
        maxMoney.Divide(0.00000000000000000000000001m).Error.Code.Should().Be("Money.AmountOutOfRange");

        Action uninitDiscount = () => _ = default(Money).ApplyDiscount(10m);
        uninitDiscount.Should().Throw<DomainException>();
        Action overflowDiscount = () => _ = maxMoney.ApplyDiscount(-200m);
        overflowDiscount.Should().Throw<DomainException>().Which.Message.Should().Be("Money amount is outside the supported range.");

        Action uninitTax = () => _ = default(Money).CalculateTax(10m);
        uninitTax.Should().Throw<DomainException>();
        Action overflowTax = () => _ = maxMoney.CalculateTax(200m);
        overflowTax.Should().Throw<DomainException>().Which.Message.Should().Be("Money amount is outside the supported range.");

        Action uninitGross = () => _ = default(Money).WithTax(10m);
        uninitGross.Should().Throw<DomainException>();
    }

    [Fact]
    public void SpanishMoneyInWords_And_CurrencyLiteralProfile_AllNumbersAndProfiles_KillsMutants()
    {
        default(CurrencyLiteralProfile).IsoCode.Should().BeEmpty();
        default(CurrencyLiteralProfile).SingularLabel.Should().BeEmpty();
        default(CurrencyLiteralProfile).PluralLabel.Should().BeEmpty();

        CurrencyLiteralProfile.USD.IsoCode.Should().Be("USD");
        CurrencyLiteralProfile.USD.SingularLabel.Should().Contain("DOLAR");
        CurrencyLiteralProfile.EUR.SingularLabel.Should().Be("EURO");
        CurrencyLiteralProfile.EUR.PluralLabel.Should().Be("EUROS");
        CurrencyLiteralProfile.MXN.SingularLabel.Should().Be("PESO MEXICANO");
        CurrencyLiteralProfile.MXN.PluralLabel.Should().Be("PESOS MEXICANOS");
        CurrencyLiteralProfile.COP.SingularLabel.Should().Be("PESO COLOMBIANO");
        CurrencyLiteralProfile.COP.PluralLabel.Should().Be("PESOS COLOMBIANOS");

        for (int i = 0; i <= 35; i++)
        {
            SpanishMoneyInWords.Format(i, CurrencyLiteralProfile.USD).Value.Should().NotBeEmpty();
        }

        decimal[] milestones =
        [
            45m, 56m, 67m, 78m, 89m, 91m, 100m, 105m, 234m, 345m, 456m, 567m, 678m, 789m, 890m, 999m,
            1000m, 1234m, 1_000_000m, 2_000_000m, 2_345_678.99m, 999_999_999_999.99m
        ];
        foreach (decimal m in milestones)
        {
            SpanishMoneyInWords.Format(m, CurrencyLiteralProfile.DOP, includeSonPrefix: true).Value.Should().StartWith("SON: ");
        }

        SpanishMoneyInWords.Format(default, false).Error.Code.Should().Be("SpanishMoneyInWords.UninitializedMoney");
        SpanishMoneyInWords.Format(-1m).Error.Code.Should().Be("SpanishMoneyInWords.NegativeAmount");
        SpanishMoneyInWords.Format(1_000_000_000_000m).Error.Code.Should().Be("SpanishMoneyInWords.AmountOutOfRange");
        SpanishMoneyInWords.Format(Money.Create(100m, CurrencyCode.USD).Value).Value.Should().Contain("DOLARES ESTADOUNIDENSES");
    }

    [Fact]
    public void StringPipeline_HierarchyPath_And_CommercialPaymentTerms_Boundaries_KillsMutants()
    {
        // StringPipeline FixedTimeCompareTo & FixedTimeEquals
        StringPipeline.FixedTimeEquals(null, null).Should().BeTrue();
        StringPipeline.FixedTimeEquals(null, "a").Should().BeFalse();
        StringPipeline.FixedTimeEquals("a", null).Should().BeFalse();
        StringPipeline.FixedTimeEquals("ab", "abc").Should().BeFalse();
        StringPipeline.FixedTimeEquals("abc", "abc").Should().BeTrue();

        StringPipeline.FixedTimeCompareTo(null, null).Should().Be(0);
        StringPipeline.FixedTimeCompareTo(null, "a").Should().BeLessThan(0);
        StringPipeline.FixedTimeCompareTo("a", null).Should().BeGreaterThan(0);
        StringPipeline.FixedTimeCompareTo("abc", "abz").Should().BeLessThan(0);
        StringPipeline.FixedTimeCompareTo("abz", "abc").Should().BeGreaterThan(0);
        StringPipeline.FixedTimeCompareTo("ab", "abc").Should().BeLessThan(0);
        StringPipeline.FixedTimeCompareTo("abc", "ab").Should().BeGreaterThan(0);
        StringPipeline.FixedTimeCompareTo("abc", "abc").Should().Be(0);

        // HierarchyPath
        HierarchyPath.Root().Depth.Should().Be(0);
        HierarchyPath.Root().Value.Should().Be("/");
        Action longInit = () => _ = HierarchyPath.Root(new string('a', 4097));
        longInit.Should().Throw<ArgumentException>().Which.Message.Should().Contain("maximum hierarchy path length");
        Action slashBound = () => _ = HierarchyPath.Root(new string('a', 4095));
        slashBound.Should().Throw<ArgumentException>().Which.Message.Should().Contain("maximum hierarchy path length");
        HierarchyPath.Root(new string('a', 4094)).Value.Length.Should().Be(4096);
        HierarchyPath.Root("a/b").Value.Should().Be("/a_b/");
        HierarchyPath.Create($"/{new string('a', 4095)}/").IsFailure.Should().BeTrue();
        HierarchyPath.Create("/a//b/").IsFailure.Should().BeTrue();
        HierarchyPath.Create("/").Value.Should().Be(HierarchyPath.Root());
        HierarchyPath.Root("1").TryAppend(null).IsFailure.Should().BeTrue();
        HierarchyPath.Root("1").TryAppend(new string('a', 4097)).IsFailure.Should().BeTrue();
        HierarchyPath.Root("1").TryAppend("a\uD800").Error.Code.Should().Be("HierarchyPath.ControlCharacters");
        HierarchyPath.Root("1").TryAppend("a\u0007").Error.Code.Should().Be("HierarchyPath.ControlCharacters");

        // DateDrivenPaymentTerm
        DateDrivenPaymentTerm.Create(0, isEndOfMonth: false).IsFailure.Should().BeTrue();
        DateDrivenPaymentTerm.Create(1, isEndOfMonth: false).IsSuccess.Should().BeTrue();
        DateDrivenPaymentTerm.Create(31, isEndOfMonth: false).IsSuccess.Should().BeTrue();
        DateDrivenPaymentTerm.Create(32, isEndOfMonth: false).IsFailure.Should().BeTrue();
        DateDrivenPaymentTerm.Create(15, cutoffDays: 30).IsSuccess.Should().BeTrue();
        DateDrivenPaymentTerm.Create(15, cutoffDays: 31).IsFailure.Should().BeTrue();
        DateDrivenPaymentTerm.Create(15, monthsAfterInvoice: 120).IsSuccess.Should().BeTrue();
        DateDrivenPaymentTerm.Create(15, monthsAfterInvoice: 121).IsFailure.Should().BeTrue();
        DateDrivenPaymentTerm.Create(15, paymentPercentage: 100m).IsSuccess.Should().BeTrue();
        DateDrivenPaymentTerm.Create(15, paymentPercentage: 100.1m).IsFailure.Should().BeTrue();
        DateDrivenPaymentTerm.Create(15, discountDayOfMonth: 1, discountPercentage: 2m).IsSuccess.Should().BeTrue();
        DateDrivenPaymentTerm.Create(15, discountDayOfMonth: 31, discountPercentage: 2m).IsSuccess.Should().BeTrue();
        DateDrivenPaymentTerm.Create(15, discountDayOfMonth: 10, discountPercentage: 100m).IsSuccess.Should().BeTrue();
        DateDrivenPaymentTerm.Create(15, discountDayOfMonth: 10, discountPercentage: 101m).IsFailure.Should().BeTrue();

        var eomTerm = DateDrivenPaymentTerm.Create(1, monthsAfterInvoice: 0, cutoffDays: 5, discountDayOfMonth: 10, discountPercentage: 5m, isEndOfMonth: true).Value;
        eomTerm.CalculateDueDate(new DateOnly(2026, 2, 10)).Should().Be(new DateOnly(2026, 2, 28));
        eomTerm.CalculateDueDate(new DateOnly(2026, 2, 26)).Should().Be(new DateOnly(2026, 3, 31));
        eomTerm.CalculateDiscountAmount(1000m, new DateOnly(2026, 2, 10), new DateOnly(2026, 2, 1)).Should().Be(50m);
        eomTerm.CalculateDiscountAmount(0m, new DateOnly(2026, 2, 10), new DateOnly(2026, 2, 1)).Should().Be(0m);
        eomTerm.CalculateDiscountAmount(1000m, new DateOnly(2026, 2, 4), new DateOnly(2026, 2, 5)).Should().Be(0m);
        eomTerm.CalculateDiscountAmount(1000m, new DateOnly(2026, 2, 11), new DateOnly(2026, 2, 1)).Should().Be(0m);

        // StandardPaymentTerm
        StandardPaymentTerm.Create(0).IsSuccess.Should().BeTrue();
        StandardPaymentTerm.Create(3650).IsSuccess.Should().BeTrue();
        StandardPaymentTerm.Create(3651).IsFailure.Should().BeTrue();
        var stdTerm = StandardPaymentTerm.Create(30, 10, 100m).Value;
        stdTerm.CalculateDiscountAmount(100m, new DateOnly(2026, 1, 11), new DateOnly(2026, 1, 1)).Should().Be(100m);
        stdTerm.CalculateDiscountAmount(100m, new DateOnly(2026, 1, 12), new DateOnly(2026, 1, 1)).Should().Be(0m);
        stdTerm.CalculateDiscountAmount(0m, new DateOnly(2026, 1, 2), new DateOnly(2026, 1, 1)).Should().Be(0m);
        stdTerm.CalculateDiscountAmount(100m, new DateOnly(2026, 1, 4), new DateOnly(2026, 1, 5)).Should().Be(0m);
    }

    [Fact]
    public void GeoCoordinate_PhysicalDimensions_MassWeight_ContactInfo_Email_And_ExchangeRate_KillsMutants()
    {
        // GeoCoordinate
        GeoCoordinate.Create(-90.0001, 0.0).Error.Description.Should().Contain("-90.0 and 90.0");
        GeoCoordinate.Create(90.0001, 0.0).Error.Description.Should().Contain("-90.0 and 90.0");
        GeoCoordinate.Create(0.0, -180.0001).Error.Description.Should().Contain("-180.0 and 180.0");
        GeoCoordinate.Create(0.0, 180.0001).Error.Description.Should().Contain("-180.0 and 180.0");
        GeoCoordinate.Create(double.NaN, 0.0).Error.Code.Should().Be("GeoCoordinate.InvalidLatitude");
        GeoCoordinate.Create(0.0, double.PositiveInfinity).Error.Code.Should().Be("GeoCoordinate.InvalidLongitude");
        var zeroGeo = GeoCoordinate.Create(-90.0, -180.0).Value;
        GeoCoordinate.Create(90.0, 180.0).IsSuccess.Should().BeTrue();
        var originGeo = GeoCoordinate.Create(-0.0, -0.0).Value;
        originGeo.ToString().Should().Be("0.000000, 0.000000");
        default(GeoCoordinate).ToString().Should().BeEmpty();
        originGeo.ToString("", CultureInfo.InvariantCulture).Should().Be("0.000000, 0.000000");
        zeroGeo.DistanceToKilometers(GeoCoordinate.Create(0.0, 0.0).Value).Should().BeGreaterThan(0);
        Action badGeoSpan = () => _ = GeoCoordinate.Parse("invalid".AsSpan(), CultureInfo.InvariantCulture);
        badGeoSpan.Should().Throw<FormatException>().Which.Message.Should().Contain("invalid");
        GeoCoordinate.Parse("18.5; -69.9", CultureInfo.InvariantCulture).Latitude.Should().Be(18.5);
        GeoCoordinate.TryParse("18,5, -69,9", new CultureInfo("es-ES"), out _).Should().BeTrue();

        // PhysicalDimensions & MassWeight & ProductDimensions
        default(PhysicalDimensions).Volume.Should().Be(0m);
        default(PhysicalDimensions).VolumeM3.Should().Be(0m);
        var zeroDims = PhysicalDimensions.Create(-0m, -0m, -0m, DimensionUnit.Millimeter).Value;
        decimal.GetBits(zeroDims.Length)[3].Should().Be(0);
        decimal.GetBits(zeroDims.Width)[3].Should().Be(0);
        decimal.GetBits(zeroDims.Height)[3].Should().Be(0);
        foreach (DimensionUnit u in Enum.GetValues<DimensionUnit>())
        {
            var d = PhysicalDimensions.Create(10m, 10m, 10m, u).Value;
            d.VolumeM3.Should().BeGreaterThan(0m);
            d.ConvertTo(DimensionUnit.Centimeter).Length.Should().BeGreaterThan(0m);
            d.ToString().Should().NotBeEmpty();
        }
        Action badDimUnit = () => _ = zeroDims.ConvertTo((DimensionUnit)99);
        badDimUnit.Should().Throw<ArgumentOutOfRangeException>().Which.Message.Should().Contain("Unsupported dimension unit");

        default(MassWeight).ToKilograms().Should().Be(0m);
        default(MassWeight).ToGrams().Should().Be(0m);
        default(MassWeight).ToPounds().Should().Be(0m);
        default(MassWeight).ToOunces().Should().Be(0m);
        foreach (WeightUnit wu in Enum.GetValues<WeightUnit>())
        {
            var mw = MassWeight.Create(1000m, wu).Value;
            mw.ToKilograms().Should().BeGreaterThan(0m);
            mw.ToGrams().Should().BeGreaterThan(0m);
            mw.ToPounds().Should().BeGreaterThan(0m);
            mw.ToOunces().Should().BeGreaterThan(0m);
            mw.ConvertTo(WeightUnit.Kilogram).Value.Should().BeGreaterThan(0m);
            mw.ToString().Should().NotBeEmpty();
        }
        Action badWeightUnit = () => _ = default(MassWeight).ConvertTo((WeightUnit)99);
        badWeightUnit.Should().Throw<ArgumentOutOfRangeException>().Which.Message.Should().Contain("Unsupported weight unit");
        var mw1 = MassWeight.FromKilograms(1m).Value;
        var mw2 = MassWeight.FromKilograms(2m).Value;
        (mw1 < mw2).Should().BeTrue();
        (mw1 <= mw2).Should().BeTrue();
        (mw2 > mw1).Should().BeTrue();
        (mw2 >= mw1).Should().BeTrue();
        Action mwNull = () => _ = MassWeight.Parse((string)null!, CultureInfo.InvariantCulture);
        mwNull.Should().Throw<ArgumentNullException>();
        Action mwBad = () => _ = MassWeight.Parse("bad", CultureInfo.InvariantCulture);
        mwBad.Should().Throw<FormatException>().Which.Message.Should().Contain("bad");
        Action mwBadSpan = () => _ = MassWeight.Parse("bad".AsSpan(), CultureInfo.InvariantCulture);
        mwBadSpan.Should().Throw<FormatException>().Which.Message.Should().Contain("bad");

        // ProductDimensions
        default(ProductDimensions).VolumeCm3.Should().Be(0m);
        default(ProductDimensions).VolumeM3.Should().Be(0m);
        default(ProductDimensions).GrossWeightLbs.Should().Be(0m);
        var zeroProd = ProductDimensions.Create(-0m, -0m, -0m, -0m).Value;
        decimal.GetBits(zeroProd.LengthCm)[3].Should().Be(0);
        ProductDimensions.Create(100_000m, 1m, 1m, 1m).IsSuccess.Should().BeTrue();
        ProductDimensions.Create(100_001m, 1m, 1m, 1m).IsFailure.Should().BeTrue();
        ProductDimensions.Create(1m, 100_001m, 1m, 1m).IsFailure.Should().BeTrue();
        ProductDimensions.Create(1m, 1m, 100_001m, 1m).IsFailure.Should().BeTrue();
        ProductDimensions.Create(1m, 1m, 1m, 1_000_000m).IsSuccess.Should().BeTrue();
        ProductDimensions.Create(1m, 1m, 1m, 1_000_001m).IsFailure.Should().BeTrue();

        // ContactInfo & WebsiteUrl & Email & ExchangeRate
        var webOnly = ContactInfo.Create(null, null, null, "example.com:8080/path").Value;
        webOnly.HasAnyContact.Should().BeTrue();
        webOnly.PrimaryPhone.Should().BeNull();
        webOnly.ToString().Should().Be("- | - | https://example.com:8080/path");
        var secOnly = ContactInfo.Create(null, null, "+18095551234", null).Value;
        secOnly.PrimaryPhone.Should().NotBeNull();
        ContactInfo.Create(null, null, null, new string('a', 2049)).IsFailure.Should().BeTrue();
        ContactInfo.Create(null, null, null, "example.com:65536").IsFailure.Should().BeTrue();

        Email.Create("a\"b@example.com").IsFailure.Should().BeTrue();
        Email.Create("\"valid.quote\"@example.com").IsSuccess.Should().BeTrue();
        Email.Create("user@.example.com").IsFailure.Should().BeTrue();
        Email.Create("user@example.com.").IsFailure.Should().BeTrue();
        Email.Create("user@ex..ample.com").IsFailure.Should().BeTrue();
        Email.Create("user@example.com").Value.Domain.Should().Be("example.com");

        default(ExchangeRate).IsInitialized.Should().BeFalse();
        var exSmall = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 0.000000000001m).Value;
        exSmall.Inverse().Value.Rate.Should().Be(1_000_000_000_000m);
        ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 0.0000000000001m).Error.Code.Should().Be("ExchangeRate.TooManyDecimals");
        ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 1_000_000_000_000_000_000m).IsSuccess.Should().BeTrue();
        ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 1_000_000_000_000_000_001m).Error.Code.Should().Be("ExchangeRate.OutOfRange");
        var ex1 = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 59m).Value;
        var ex2 = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.EUR, 0.92m).Value;
        (ex1 < ex2).Should().BeTrue();
        (ex1 <= ex2).Should().BeTrue();
        (ex2 > ex1).Should().BeTrue();
        (ex2 >= ex1).Should().BeTrue();
        Action exCmp = () => _ = ((IComparable)ex1).CompareTo("bad");
        exCmp.Should().Throw<ArgumentException>().Which.Message.Should().Contain("Object is not an ExchangeRate.");
    }

    [Fact]
    public void DateRange_TimeRange_CountryCode_DecimalQuantity_TripleMoney_Barcode_Range_KillsMutants()
    {
        // DateRange
        var d1 = new DateOnly(2026, 1, 1);
        var d2 = new DateOnly(2026, 1, 10);
        var dr1 = DateRange.Create(d1, d2).Value;
        var dr2 = DateRange.Create(d1, new DateOnly(2026, 1, 20)).Value;
        dr1.DaysDifference.Should().Be(9);
        default(DateRange).DaysDifference.Should().Be(0);
        default(DateRange).Overlaps(dr1).Should().BeFalse();
        (dr1 < dr2).Should().BeTrue();
        (dr2 > dr1).Should().BeTrue();
        ((IComparable)dr1).CompareTo(null).Should().Be(1);
        Action drBadCmp = () => _ = ((IComparable)dr1).CompareTo("bad");
        drBadCmp.Should().Throw<ArgumentException>().Which.Message.Should().Contain("Object is not a DateRange");
        Action drNull = () => _ = DateRange.Parse((string)null!, CultureInfo.InvariantCulture);
        drNull.Should().Throw<ArgumentNullException>();
        Action drBad = () => _ = DateRange.Parse("bad", CultureInfo.InvariantCulture);
        drBad.Should().Throw<FormatException>().Which.Message.Should().Contain("bad");
        Action drBadSpan = () => _ = DateRange.Parse("bad".AsSpan(), CultureInfo.InvariantCulture);
        drBadSpan.Should().Throw<FormatException>().Which.Message.Should().Contain("bad");

        // TimeRange
        var t1 = new TimeOnly(8, 0);
        var t2 = new TimeOnly(17, 0);
        var tr1 = TimeRange.Create(t1, t2).Value;
        var tr2 = TimeRange.Create(t1, new TimeOnly(18, 0)).Value;
        var trNight = TimeRange.Create(new TimeOnly(22, 0), new TimeOnly(6, 0), allowOvernight: true).Value;
        (tr1 < trNight).Should().BeTrue();
        (tr1 < tr2).Should().BeTrue();
        ((IComparable)tr1).CompareTo(null).Should().Be(1);
        Action trNull = () => _ = TimeRange.Parse((string)null!, CultureInfo.InvariantCulture);
        trNull.Should().Throw<ArgumentNullException>();
        Action trBadSpan = () => _ = TimeRange.Parse("bad".AsSpan(), CultureInfo.InvariantCulture);
        trBadSpan.Should().Throw<FormatException>().Which.Message.Should().Contain("bad");

        // CountryCode
        default(CountryCode).Value.Should().BeEmpty();
        default(CountryCode).Alpha3.Should().BeEmpty();
        default(CountryCode).NumericCode.Should().BeEmpty();
        default(CountryCode).DgiiCode.Should().BeEmpty();
        CountryCode.Create("DOM").Value.Should().Be(CountryCode.DO);
        CountryCode.Create("214").Value.Should().Be(CountryCode.DO);
        CountryCode.Create("Dominican Republic").Value.Should().Be(CountryCode.DO);
        (CountryCode.AR < CountryCode.DO).Should().BeTrue();
        (CountryCode.AR <= CountryCode.DO).Should().BeTrue();
        (CountryCode.DO > CountryCode.AR).Should().BeTrue();

        // DecimalQuantity & DiscountRate & Percentage & TaxRate
        var zQty = DecimalQuantity.Create(-0m).Value;
        decimal.GetBits(zQty.Value)[3].Should().Be(0);
        DecimalQuantity.Create(999_999_999_999.999999m).IsSuccess.Should().BeTrue();
        var dq1 = DecimalQuantity.Create(1m).Value;
        var dq2 = DecimalQuantity.Create(2m).Value;
        (dq1 < dq2).Should().BeTrue();
        (dq1 <= dq2).Should().BeTrue();
        (dq2 > dq1).Should().BeTrue();
        Action dqNull = () => _ = DecimalQuantity.Parse((string)null!, CultureInfo.InvariantCulture);
        dqNull.Should().Throw<ArgumentNullException>();

        var pctZero = Percentage.Create(-0m).Value;
        decimal.GetBits(pctZero.Value)[3].Should().Be(0);
        Percentage.FromFraction(1m).Value.Value.Should().Be(100m);

        var drZero = DiscountRate.Create(-0m).Value;
        decimal.GetBits(drZero.Value)[3].Should().Be(0);
        DiscountRate.FromFraction(1m).Value.Value.Should().Be(100m);
        Action drUninitMoney = () => _ = drZero.CalculateDiscount((Money)default);
        drUninitMoney.Should().Throw<DomainException>().Which.Message.Should().Contain("uninitialized currency");
        Action drUninitNet = () => _ = drZero.ApplyTo((Money)default);
        drUninitNet.Should().Throw<DomainException>().Which.Message.Should().Contain("uninitialized currency");

        Action trUninitMoney = () => _ = TaxRate.Create(0m).Value.CalculateTax((Money)default);
        trUninitMoney.Should().Throw<DomainException>().Which.Message.Should().Contain("uninitialized currency");

        // TripleMoney
        Action tmUninitAdd = () => _ = default(TripleMoney).Add(default);
        tmUninitAdd.Should().Throw<DomainException>().Which.Message.Should().Contain("uninitialized TripleMoney");
        Action tmScale = () => _ = TripleMoney.Reconstitute(1.1234567m, "USD", 1m, "USD", 1m, "USD");
        tmScale.Should().Throw<DomainException>().Which.Message.Should().Contain("6 decimal places");

        // RetailScaleBarcodeParser (EAN-13 prefixes 20-29 and 02, all 4 modes)
        var priceMode = RetailScaleBarcodeParser.Parse("2000001001004", RetailScaleEncodingMode.PriceCents).Value;
        priceMode.IsPriceEncoded.Should().BeTrue();
        priceMode.EmbeddedPrice.Should().Be(1.00m);
        var weightGrams = RetailScaleBarcodeParser.Parse("2000001001004", RetailScaleEncodingMode.WeightGrams).Value;
        weightGrams.IsPriceEncoded.Should().BeFalse();
        weightGrams.EmbeddedWeight.Should().Be(0.100m);
        var weightPounds = RetailScaleBarcodeParser.Parse("2000001001004", RetailScaleEncodingMode.WeightHundredthsPound).Value;
        weightPounds.EmbeddedWeight.Should().Be(1.00m);
        RetailScaleBarcodeParser.Parse("0200001001000", RetailScaleEncodingMode.AutoByPrefix29).Value.Prefix.Should().Be(2);
        RetailScaleBarcodeParser.Parse("2000001001004", (RetailScaleEncodingMode)99).Error.Code.Should().Be("Barcode.InvalidEncodingMode");
        RetailScaleBarcodeParser.Parse("1900001001008", RetailScaleEncodingMode.PriceCents).Error.Code.Should().Be("Barcode.ScaleInvalidPrefix");
        RetailScaleBarcodeParser.Parse("3000001001003", RetailScaleEncodingMode.PriceCents).Error.Code.Should().Be("Barcode.ScaleInvalidPrefix");

        // SKU & FileName & PasswordHash & PhoneNumber
        SKU.Generate("A", 1, 1).IsSuccess.Should().BeTrue();
        SKU.Generate("A", 1, 12).IsSuccess.Should().BeTrue();
        SKU.Generate("A", 1, 13).IsFailure.Should().BeTrue();
        SKU.Generate("A", 0, 4).IsFailure.Should().BeTrue();
        SKU.Generate(new string('A', 16), 1, 4).IsSuccess.Should().BeTrue();
        SKU.Generate(new string('A', 17), 1, 4).IsFailure.Should().BeTrue();

        FileName.Create(".").IsFailure.Should().BeTrue();
        FileName.Create("..").IsFailure.Should().BeTrue();
        FileName.Create("bad<name").Error.Code.Should().Be("FileName.InvalidCharacters");
        FileName.Create(new string('a', 255)).IsSuccess.Should().BeTrue();
        FileName.Create(new string('a', 256)).IsFailure.Should().BeTrue();

        PasswordHash.Create("$2a$12$" + new string('a', 13)).IsSuccess.Should().BeTrue();
        PasswordHash.Create("$2a$12$" + new string('a', 12)).Error.Code.Should().Be("PasswordHash.TooShort");
        PasswordHash.Create("$2a$12$" + new string('a', 505)).IsSuccess.Should().BeTrue();
        PasswordHash.Create("$2a$12$" + new string('a', 506)).Error.Code.Should().Be("PasswordHash.TooLong");
        PasswordHash.Create(new string('a', 1025)).Error.Code.Should().Be("PasswordHash.TooLong");
        PasswordHash.Create(new string('a', 20)).Error.Code.Should().Be("PasswordHash.InvalidFormat");

        default(PhoneNumber).DigitsOnly.Should().BeEmpty();
        default(PhoneNumber).Formatted.Should().BeEmpty();
        default(PhoneNumber).ToString().Should().BeEmpty();
        default(PhoneNumber).ToString("M", CultureInfo.InvariantCulture).Should().BeEmpty();
        PhoneNumber.Create("+1234567").Error.Code.Should().Be("PhoneNumber.InvalidFormat");
        PhoneNumber.Create("+12345678").Value.ToMaskedString().Should().Be("+***5678");
        PhoneNumber.Create("+18095551234").Value.Formatted.Should().Be("(809) 555-1234");
    }

    [Fact]
    public void CoreBoundaryPrecisionAndOverflowTests_KillsMutants()
    {
        // Money exact MaxAbsoluteAmount boundaries, negative zero bit check, Allocate OverflowException fallback, Distribute 128 vs 129, ApplyDiscount/CalculateTax/WithTax overflow
        var maxExact = Money.Create(Money.MaxAbsoluteAmount, CurrencyCode.CLF, decimals: 6).Value;
        var zeroClf = Money.Zero(CurrencyCode.CLF);
        maxExact.Add(zeroClf).Value.Amount.Should().Be(Money.MaxAbsoluteAmount);
        var clfMax4 = Money.Create(999_999_999_999_999.9999m, CurrencyCode.CLF).Value;
        clfMax4.Subtract(zeroClf).Value.Amount.Should().Be(999_999_999_999_999.9999m);
        clfMax4.TryMultiply(1m).Value.Amount.Should().Be(999_999_999_999_999.9999m);
        clfMax4.Divide(1m).Value.Amount.Should().Be(999_999_999_999_999.9999m);
        clfMax4.ApplyDiscount(0m).Amount.Should().Be(999_999_999_999_999.9999m);
        clfMax4.WithTax(0m).Amount.Should().Be(999_999_999_999_999.9999m);

        var penny = Money.Create(0.01m, CurrencyCode.USD).Value;
        var usdMax = Money.Create(999_999_999_999_999.99m, CurrencyCode.USD).Value;
        usdMax.Add(penny).Error.Code.Should().Be("Money.AmountOutOfRange");
        usdMax.Subtract(Money.USD(-0.01m)).Error.Code.Should().Be("Money.AmountOutOfRange");
        Action discOutOfRange = () => _ = usdMax.ApplyDiscount(-10m);
        discOutOfRange.Should().Throw<DomainException>().Which.Message.Should().Contain("outside the supported range");
        Action discOverflow = () => _ = usdMax.ApplyDiscount(decimal.MaxValue);
        discOverflow.Should().Throw<DomainException>().Which.Message.Should().Contain("outside the supported range");
        Action taxOverflow = () => _ = usdMax.CalculateTax(decimal.MaxValue);
        taxOverflow.Should().Throw<DomainException>().Which.Message.Should().Contain("outside the supported range");
        Action withTaxOut = () => _ = usdMax.WithTax(10m);
        withTaxOut.Should().Throw<DomainException>().Which.Message.Should().Contain("outside the supported range");
        Action withTaxOverflow = () => _ = usdMax.WithTax(decimal.MaxValue);
        withTaxOverflow.Should().Throw<DomainException>().Which.Message.Should().Contain("outside the supported range");

        // Allocate OverflowException fallback (Amount * ratios[i] overflows decimal while Amount < MaxAbsoluteAmount)
        var hugeAlloc = usdMax.Allocate(new[] { int.MaxValue / 2, int.MaxValue / 2 });
        hugeAlloc.Length.Should().Be(2);
        var negAlloc = Money.USD(-10m).Allocate(new[] { 1, 2 });
        negAlloc.Sum(x => x.Amount).Should().Be(-10m);
        Money.USD(130m).Distribute(128).Length.Should().Be(128);
        Money.USD(130m).Distribute(129).Length.Should().Be(129);
        Action zeroDist = () => _ = Money.USD(10m).Distribute(0);
        zeroDist.Should().Throw<DomainException>();

        // HierarchyPath exact boundary paths, depth 64 vs 65, segment 512 vs 513, traversal, surrogates
        HierarchyPath.Root().Depth.Should().Be(0);
        var len8192 = new string('a', 8192);
        HierarchyPath.Create(len8192).IsFailure.Should().BeTrue();
        HierarchyPath.Create(new string('a', 8193)).IsFailure.Should().BeTrue();
        HierarchyPath.Create($"/{new string('a', 4094)}/").Value.Depth.Should().Be(1);
        HierarchyPath.Create($"/{new string('a', 4095)}/").IsFailure.Should().BeTrue();
        HierarchyPath.Create("//a/").Error.Code.Should().Be("HierarchyPath.InvalidFormat");
        var deep = HierarchyPath.Root("n1");
        for (int i = 2; i <= 64; i++)
        {
            deep = deep.TryAppend($"n{i}").Value;
        }
        deep.Depth.Should().Be(64);
        deep.TryAppend("n65").Error.Code.Should().Be("HierarchyPath.TooLong");
        HierarchyPath.Root("1").TryAppend(new string('a', 512)).IsSuccess.Should().BeTrue();
        HierarchyPath.Root("1").TryAppend(new string('a', 513)).IsFailure.Should().BeTrue();
        var almostFull = HierarchyPath.Root(new string('a', 4089));
        almostFull.TryAppend("bbbb").Value.Value.Length.Should().Be(4096);
        almostFull.TryAppend("bbbbb").IsFailure.Should().BeTrue();
        HierarchyPath.Root("1").TryAppend("..").Error.Description.Should().Contain("traversal token");
        HierarchyPath.Root("1").TryAppend(".").Error.Description.Should().Contain("traversal token");
        HierarchyPath.Root("1").TryAppend("a b").Error.Description.Should().Contain("whitespace or delimiter");
        HierarchyPath.Root("1").TryAppend("ok\uD83D\uDE00").IsSuccess.Should().BeTrue();
        HierarchyPath.Root("1").TryAppend("bad\uDC00").Error.Code.Should().Be("HierarchyPath.ControlCharacters");

        // SwiftBic remaining country codes & raw input length 32 vs 33
        foreach (string cc in new[]
        {
            "AD", "AE", "AF", "AG", "AI", "AL", "AM", "AO", "AQ", "AR", "AS", "AT", "AU", "AW", "AX", "AZ",
            "BA", "BB", "BD", "BE", "BF", "BG", "BH", "BI", "BJ", "BL", "BM", "BN", "BO", "BQ", "BR", "BS", "BT", "BV", "BW", "BY", "BZ",
            "CA", "CC", "CD", "CF", "CG", "CH", "CI", "CK", "CL", "CM", "CN", "CO", "CR", "CU", "CV", "CW", "CX", "CY", "CZ",
            "EC", "EE", "EG", "EH", "ER", "ES", "ET",
            "FI", "FJ", "FK", "FM", "FO", "FR",
            "GA", "GB", "GD", "GE", "GF", "GG", "GH", "GI", "GL", "GM", "GN", "GP", "GQ", "GR", "GS", "GT", "GU", "GW", "GY",
            "ID", "IE", "IL", "IM", "IN", "IO", "IQ", "IR", "IS", "IT",
            "JE", "JM", "JO", "JP",
            "KE", "KG", "KH", "KI", "KM", "KN", "KP", "KR", "KW", "KY", "KZ",
            "LA", "LB", "LC", "LI", "LK", "LR", "LS", "LT", "LU", "LV", "LY",
            "MA", "MC", "MD", "ME", "MF", "MG", "MH", "MK", "ML", "MM", "MN", "MO", "MP", "MQ", "MR", "MS", "MT", "MU", "MV", "MW", "MX", "MY", "MZ",
            "NA", "NC", "NE", "NF", "NG", "NI", "NL", "NO", "NP", "NR", "NU", "NZ",
            "PA", "PE", "PF", "PG", "PH", "PK", "PL", "PM", "PN", "PR", "PS", "PT", "PW", "PY", "QA",
            "SA", "SB", "SC", "SD", "SE", "SG", "SH", "SI", "SJ", "SK", "SL", "SM", "SN", "SO", "SR", "SS", "ST", "SV", "SX", "SY", "SZ",
            "TC", "TD", "TF", "TG", "TH", "TJ", "TK", "TL", "TM", "TN", "TO", "TR", "TT", "TV", "TW", "TZ",
            "UA", "UG", "UM", "US", "UY", "UZ", "VA", "VC", "VE", "VG", "VI", "VN", "VU", "YE", "YT"
        })
        {
            SwiftBic.Create($"BANK{cc}YY").IsSuccess.Should().BeTrue();
        }
        SwiftBic.Create(new string(' ', 60) + "BANKUS33" + new string(' ', 61)).IsSuccess.Should().BeTrue();
        SwiftBic.Create(new string(' ', 60) + "BANKUS33X" + new string(' ', 60)).IsFailure.Should().BeTrue();

        // PhysicalDimensions & ProductDimensions & MassWeight exact conversions & boundaries
        var pdMm = PhysicalDimensions.Create(100m, 200m, 300m, DimensionUnit.Millimeter).Value;
        pdMm.ConvertTo(DimensionUnit.Centimeter).Length.Should().Be(10m);
        pdMm.ConvertTo(DimensionUnit.Millimeter).Length.Should().Be(100m);
        pdMm.ToString().Should().EndWith("mm");
        PhysicalDimensions.Create(10m, 20m, 30m, DimensionUnit.Inch).Value.ConvertTo(DimensionUnit.Centimeter).Length.Should().Be(25.4m);
        PhysicalDimensions.Create(10m, 20m, 30m, DimensionUnit.Inch).Value.ConvertTo(DimensionUnit.Centimeter).ConvertTo(DimensionUnit.Inch).Length.Should().Be(10m);
        PhysicalDimensions.Create(10m, 20m, 30m, DimensionUnit.Foot).Value.ConvertTo(DimensionUnit.Centimeter).ConvertTo(DimensionUnit.Foot).Length.Should().Be(10m);
        PhysicalDimensions.Create(10m, 20m, 30m, DimensionUnit.Meter).Value.ToString().Should().EndWith("m");
        PhysicalDimensions.Create(10m, 20m, 30m, DimensionUnit.Inch, MassWeight.FromKilograms(2m).Value).Value.ToString().Should().Contain("(");
        PhysicalDimensions.Create(100_000m, 1m, 1m, DimensionUnit.Centimeter).IsSuccess.Should().BeTrue();
        PhysicalDimensions.Create(100_001m, 1m, 1m, DimensionUnit.Centimeter).IsFailure.Should().BeTrue();
        PhysicalDimensions.Create(1m, 100_001m, 1m, DimensionUnit.Centimeter).IsFailure.Should().BeTrue();
        PhysicalDimensions.Create(1m, 1m, 100_001m, DimensionUnit.Centimeter).IsFailure.Should().BeTrue();
        ProductDimensions.Create(10m, 20m, 30m, 5m).Value.VolumeM3.Should().Be(0.006m);
        ProductDimensions.Create(10m, 20m, 30m, 5m).Value.GrossWeightLbs.Should().BeGreaterThan(10m);
        ProductDimensions.Create(1m, 100_001m, 1m, 1m).IsFailure.Should().BeTrue();
        ProductDimensions.Create(1m, 1m, 100_001m, 1m).IsFailure.Should().BeTrue();

        var mg = MassWeight.Create(1_000_000m, WeightUnit.Milligram).Value;
        mg.ToKilograms().Should().Be(1m);
        mg.ToString().Should().EndWith("mg");
        MassWeight.Create(1000m, WeightUnit.Gram).Value.ToString().Should().EndWith("g");
        MassWeight.Create(1m, WeightUnit.MetricTon).Value.ToKilograms().Should().Be(1000m);
        MassWeight.Create(1m, WeightUnit.MetricTon).Value.ConvertTo(WeightUnit.MetricTon).Value.Should().Be(1m);
        MassWeight.Create(1m, WeightUnit.MetricTon).Value.ToString().Should().EndWith("t");
        MassWeight.Create(16m, WeightUnit.Ounce).Value.ToString().Should().EndWith("oz");
        MassWeight.FromKilograms(1m).Value.ConvertTo(WeightUnit.Milligram).Value.Should().Be(1_000_000m);
        MassWeight.FromKilograms(1m).Value.ConvertTo(WeightUnit.Gram).Value.Should().Be(1_000m);
        MassWeight.FromKilograms(1m).Value.ConvertTo(WeightUnit.Ounce).Value.Should().BeGreaterThan(35m);

        // ContactInfo, WebsiteUrl, ExchangeRate, SpanishMoneyInWords, IsoCountry, StringPipeline, TripleMoney
        var cSecOnly = ContactInfo.Create(null, null, "+18095550199", null).Value;
        cSecOnly.PrimaryPhone.Should().Be(cSecOnly.SecondaryPhone);
        cSecOnly.ToString().Should().Contain(" | ");
        ContactInfo.Create(null, null, null, "https://example.com/" + new string('a', 2028)).IsSuccess.Should().BeTrue();
        ContactInfo.Create(null, null, null, "https://example.com/" + new string('a', 2029)).IsFailure.Should().BeTrue();
        ContactInfo.Create(null, null, null, "example.com:65535").IsSuccess.Should().BeTrue();
        ContactInfo.Create(null, null, null, "example.com:65536").IsFailure.Should().BeTrue();
        ContactInfo.Create(null, null, null, "ftp://example.com").IsFailure.Should().BeTrue();
        ContactInfo.Create(null, null, null, "localhost:8080").IsFailure.Should().BeTrue();

        var wOk = WebsiteUrl.Create("example.com:8080/p").Value;
        wOk.Value.Should().StartWith("https://");
        WebsiteUrl.Create(":8080").IsFailure.Should().BeTrue();
        WebsiteUrl.Create("example.com:65536").IsFailure.Should().BeTrue();
        WebsiteUrl.Create("/relative").IsFailure.Should().BeTrue();

        ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 59.123456m).Value.Convert(Money.USD(1m), 6).Value.Currency.Should().Be(CurrencyCode.DOP);
        ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 59m).Value.Convert(Money.USD(1m), 7).Error.Code.Should().Be("ExchangeRate.InvalidDecimals");

        SpanishMoneyInWords.Format(Money.USD(0.999m)).Value.Should().Contain("UN");
        SpanishMoneyInWords.Format(Money.USD(1245m)).Value.Should().Contain("MIL DOSCIENTOS CUARENTA Y CINCO");
        SpanishMoneyInWords.Format(Money.USD(200m)).Value.Should().Contain("DOSCIENTOS");

        IsoCountry.FromCode(null).IsFailure.Should().BeTrue();
        IsoCountry.TryGetByAlpha2("99", out _).Should().BeFalse();
        IsoCountry.TryGetByAlpha2("Z9", out _).Should().BeFalse();
        IsoCountry.TryGetByDgiiCode("000", out _).Should().BeFalse();
        IsoCountry.TryGetByDgiiCode("214", out _).Should().BeTrue();
        IsoCountry.TryGetByDgiiCode("4", out _).Should().BeTrue();
        IsoCountry.TryGetByDgiiCode("1", out _).Should().BeFalse();

        StringPipeline.FixedTimeCompareTo("abcd", "ab").Should().BeGreaterThan(0);
        StringPipeline.FixedTimeCompareTo("ab", "abcd").Should().BeLessThan(0);
        StringPipeline.ContainsUnpairedSurrogate("\uD83D\uDE00".AsSpan()).Should().BeFalse();

        Action badTriRec = () => _ = TripleMoney.Reconstitute(1m, "ZZZ", 1m, "USD", 1m, "USD");
        badTriRec.Should().Throw<DomainException>().Which.Message.Should().Contain("Invalid LC currency");
        TripleMoney.Reconstitute(1.123456m, "USD", 1m, "USD", 1m, "USD").LocalCurrency.Amount.Should().Be(1.123456m);
    }

    private sealed class UncomparablePayload
    {
        public int Value { get; init; }
    }

    private sealed record UncomparableSvo : SingleValueObject<UncomparableSvo, UncomparablePayload>
    {
        public UncomparableSvo(UncomparablePayload value) : base(value) { }
    }

    private sealed record LongTextSvo : StringValueObject<LongTextSvo>
    {
        public LongTextSvo(string value) : base(value) { }
    }

    [Fact]
    public void Core_StrykerRound6_KillsMoneyDomainBoundaryAndFormatMutants()
    {
        var de = CultureInfo.GetCultureInfo("de-DE");

        // 1. Negative zero bit normalization across Money and numeric types + direct Equals/GetHashCode
        var negZeroMoney = Money.Create(-0.00m, CurrencyCode.USD).Value;
        (decimal.GetBits(negZeroMoney.Amount)[3] & unchecked((int)0x80000000)).Should().Be(0);
        Money.USD(10m).Equals(Money.USD(10m)).Should().BeTrue();
        Money.USD(10m).Equals(Money.EUR(10m)).Should().BeFalse();
        Money.USD(10m).Equals(Money.USD(20m)).Should().BeFalse();
        Money.USD(10m).GetHashCode().Should().Be(Money.USD(10m).GetHashCode());
        Money.USD(10m).GetHashCode().Should().NotBe(Money.EUR(10m).GetHashCode());
        CurrencyCode.USD.Equals(CurrencyCode.Create("USD").Value).Should().BeTrue();
        CurrencyCode.USD.Equals(CurrencyCode.EUR).Should().BeFalse();
        default(CurrencyCode).GetHashCode().Should().Be(0);
        CurrencyCode.USD.GetHashCode().Should().Be(CurrencyCode.Create("USD").Value.GetHashCode());

        // 2. Money rounding validation, uninitialized guard, negative-zero, and MaxAbsoluteAmount overflow
        Action defRound = () => _ = default(Money).Round();
        defRound.Should().Throw<DomainException>();
        Action defRoundComm = () => _ = default(Money).RoundCommercial();
        defRoundComm.Should().Throw<DomainException>();
        Action defRoundDop = () => _ = default(Money).RoundDop();
        defRoundDop.Should().Throw<DomainException>();
        Action defDistribute = () => _ = default(Money).Distribute(2);
        defDistribute.Should().Throw<DomainException>();
        Action defWithTax = () => _ = default(Money).WithTax(18m);
        defWithTax.Should().Throw<DomainException>();

        var oneUsd = Money.Create(1.235m, CurrencyCode.USD, 3).Value;
        oneUsd.Round(6).Amount.Should().Be(1.235m);
        oneUsd.RoundCommercial(6).Amount.Should().Be(1.235m);

        Action roundNegDec = () => _ = oneUsd.Round(-1);
        roundNegDec.Should().Throw<DomainException>().Which.Message.Should().Be("Decimals must be between 0 and 6.");
        Action roundTooManyDec = () => _ = oneUsd.Round(7);
        roundTooManyDec.Should().Throw<DomainException>().Which.Message.Should().Be("Decimals must be between 0 and 6.");
        Action roundCommNeg = () => _ = oneUsd.RoundCommercial(-1);
        roundCommNeg.Should().Throw<DomainException>().Which.Message.Should().Be("Decimals must be between 0 and 6.");
        Action roundCommTooMany = () => _ = oneUsd.RoundCommercial(7);
        roundCommTooMany.Should().Throw<DomainException>().Which.Message.Should().Be("Decimals must be between 0 and 6.");

        var tinyNegUsd = Money.Create(-0.001m, CurrencyCode.USD, 3).Value;
        (decimal.GetBits(tinyNegUsd.Round(2).Amount)[3] & unchecked((int)0x80000000)).Should().Be(0);
        (decimal.GetBits(tinyNegUsd.RoundCommercial(2).Amount)[3] & unchecked((int)0x80000000)).Should().Be(0);
        var tinyNegDop = Money.Create(-0.001m, CurrencyCode.DOP, 3).Value;
        (decimal.GetBits(tinyNegDop.RoundDop().Amount)[3] & unchecked((int)0x80000000)).Should().Be(0);

        var maxMoney = Money.Create(999_999_999_999_999.999999m, CurrencyCode.USD, 6).Value;
        Action roundOverflow = () => _ = maxMoney.Round(0);
        roundOverflow.Should().Throw<DomainException>().Which.Message.Should().Be("Money amount is outside the supported range.");
        Action roundCommOverflow = () => _ = maxMoney.RoundCommercial(0);
        roundCommOverflow.Should().Throw<DomainException>().Which.Message.Should().Be("Money amount is outside the supported range.");
        var maxDop = Money.Create(999_999_999_999_999.999999m, CurrencyCode.DOP, 6).Value;
        Action roundDopOverflow = () => _ = maxDop.RoundDop();
        roundDopOverflow.Should().Throw<DomainException>().Which.Message.Should().Be("Money amount is outside the supported range.");

        // 3. Money arithmetic boundaries & overflow handling
        var tenUsd = Money.USD(10m);
        default(Money).Add(tenUsd).IsFailure.Should().BeTrue();
        default(Money).Subtract(tenUsd).IsFailure.Should().BeTrue();
        default(Money).TryMultiply(2m).IsFailure.Should().BeTrue();
        default(Money).Divide(2m).IsFailure.Should().BeTrue();
        Action defAllocate = () => _ = default(Money).Allocate([1, 1]);
        defAllocate.Should().Throw<DomainException>();
        Money.USD(10m).Allocate([]).Should().BeEmpty();
        Money.USD(0m).Allocate([1, 1]).Should().OnlyContain(m => m.Amount == 0m);
        Action badDiscount = () => _ = default(Money).ApplyDiscount(10m);
        badDiscount.Should().Throw<DomainException>();
        Action badCalcTax = () => _ = default(Money).CalculateTax(18m);
        badCalcTax.Should().Throw<DomainException>();

        var wholeMaxMoney = Money.Create(999_999_999_999_999.99m, CurrencyCode.USD).Value;
        wholeMaxMoney.Add(Money.USD(1m)).Error.Description.Should().Be("Money amount is outside the supported range.");
        wholeMaxMoney.Subtract(Money.USD(0m)).IsSuccess.Should().BeTrue();
        wholeMaxMoney.Subtract(Money.USD(-1m)).Error.Description.Should().Be("Money amount is outside the supported range.");
        wholeMaxMoney.TryMultiply(1m).IsSuccess.Should().BeTrue();
        maxMoney.TryMultiply(2m).Error.Code.Should().Be("Money.AmountOutOfRange");
        wholeMaxMoney.Divide(0.5m).Error.Code.Should().Be("Money.AmountOutOfRange");
        wholeMaxMoney.Divide(1m).IsSuccess.Should().BeTrue();
        wholeMaxMoney.ApplyDiscount(0m).Should().Be(wholeMaxMoney);
        maxMoney.CalculateTax(0m).Amount.Should().Be(0m);
        Action maxDiscOverflow = () => _ = wholeMaxMoney.ApplyDiscount(-1m);
        maxDiscOverflow.Should().Throw<DomainException>();
        Action maxTaxOverflow = () => _ = wholeMaxMoney.CalculateTax(200m);
        maxTaxOverflow.Should().Throw<DomainException>();
        Action maxWithTaxOverflow = () => _ = wholeMaxMoney.WithTax(1m);
        maxWithTaxOverflow.Should().Throw<DomainException>();
        wholeMaxMoney.WithTax(0m).Should().Be(wholeMaxMoney);
        Action hugeWithTaxOverflow = () => _ = wholeMaxMoney.WithTax(decimal.MaxValue / 1000m);
        hugeWithTaxOverflow.Should().Throw<DomainException>().Which.Message.Should().Be("Money amount is outside the supported range.");

        // 4. Negative Allocate / Distribute + stackalloc boundary (128 vs 129)
        var negAlloc = Money.USD(-10m).Distribute(3);
        negAlloc.Should().HaveCount(3);
        negAlloc[0].Amount.Should().Be(-3.34m);
        negAlloc[1].Amount.Should().Be(-3.33m);
        negAlloc[2].Amount.Should().Be(-3.33m);
        Money.USD(10m).Allocate([2, 2]).Sum(m => m.Amount).Should().Be(10m);
        Money.USD(128m).Distribute(128).Should().HaveCount(128);
        var dist129 = Money.USD(129m).Distribute(129);
        dist129.Should().HaveCount(129);
        dist129[0].Amount.Should().Be(1m);

        // 5. Money formatting, TryFormat, Parse, TryParse & N1..N6 scales (>= 1000 so group separator distinguishes N* from general format)
        Money.Create(1234.5m, CurrencyCode.JPY, 1).Value.ToString(null, CultureInfo.InvariantCulture).Should().Be("1,234.5 JPY");
        Money.Create(1234.5m, CurrencyCode.BHD, 3).Value.ToString(null, CultureInfo.InvariantCulture).Should().Be("1,234.500 BHD");
        Money.Create(1234.5m, CurrencyCode.CLF, 4).Value.ToString(null, CultureInfo.InvariantCulture).Should().Be("1,234.5000 CLF");
        Money.Create(1234.12345m, CurrencyCode.USD, 5).Value.ToString(null, CultureInfo.InvariantCulture).Should().Be("1,234.12345 USD");
        Money.Create(1234.123456m, CurrencyCode.USD, 6).Value.ToString(null, CultureInfo.InvariantCulture).Should().Be("1,234.123456 USD");
        Money.Create(1.2m, CurrencyCode.JPY, 1).Value.ToString(null, CultureInfo.InvariantCulture).Should().Be("1.2 JPY");
        Money.Create(1.234m, CurrencyCode.USD, 3).Value.ToString(null, CultureInfo.InvariantCulture).Should().Be("1.234 USD");
        Money.Create(1.2345m, CurrencyCode.USD, 4).Value.ToString(null, CultureInfo.InvariantCulture).Should().Be("1.2345 USD");
        Money.Create(1.23456m, CurrencyCode.USD, 5).Value.ToString(null, CultureInfo.InvariantCulture).Should().Be("1.23456 USD");
        Money.Create(1.234567m, CurrencyCode.USD, 6).Value.ToString(null, CultureInfo.InvariantCulture).Should().Be("1.234567 USD");
        Money.Create(999_999_999_999_999.999998m, CurrencyCode.USD, 6).Value.Add(Money.Create(0.000001m, CurrencyCode.USD, 6).Value).Value.Amount.Should().Be(999_999_999_999_999.999999m);
        Money.Create(999_999_999_999_999.999998m, CurrencyCode.USD, 6).Value.Subtract(Money.Create(-0.000001m, CurrencyCode.USD, 6).Value).Value.Amount.Should().Be(999_999_999_999_999.999999m);
        Money.Create(1.123456m, CurrencyCode.USD).IsSuccess.Should().BeTrue();
        Money.USD(1234.50m).ToString(null, de).Should().Be("1.234,50 USD");

        Span<char> moneyBuf = stackalloc char[32];
        Money.USD(1234.50m).TryFormat(moneyBuf, out int mChars, default, de).Should().BeTrue();
        moneyBuf[..mChars].ToString().Should().Be("1.234,50 USD");
        Money.Create(1.234567m, CurrencyCode.USD, 6).Value.TryFormat(moneyBuf, out int m6Chars, default, CultureInfo.InvariantCulture).Should().BeTrue();
        moneyBuf[..m6Chars].ToString().Should().Be("1.234567 USD");

        Action nullMoneyParse = () => _ = Money.Parse((string)null!, CultureInfo.InvariantCulture);
        nullMoneyParse.Should().Throw<ArgumentNullException>();
        Action badMoneyParse = () => _ = Money.Parse("invalid".AsSpan(), CultureInfo.InvariantCulture);
        badMoneyParse.Should().Throw<FormatException>().Which.Message.Should().Be("Cannot parse 'invalid' as Money.");

        Money.TryParse("nospace", CultureInfo.InvariantCulture, out _).Should().BeFalse();
        Money.TryParse("1.234,50 USD", de, out var parsedDe1).Should().BeTrue();
        parsedDe1.Amount.Should().Be(1234.50m);
        Money.TryParse("USD 1.234,50", de, out var parsedDe2).Should().BeTrue();
        parsedDe2.Amount.Should().Be(1234.50m);
        Money.TryParse("1.123456 USD", CultureInfo.InvariantCulture, out var p6a).Should().BeTrue();
        p6a.Amount.Should().Be(1.123456m);
        Money.TryParse("1.1234567 USD", CultureInfo.InvariantCulture, out _).Should().BeFalse();
        Money.TryParse("USD 1.123456", CultureInfo.InvariantCulture, out var p6b).Should().BeTrue();
        p6b.Amount.Should().Be(1.123456m);
        Money.TryParse("USD 1.1234567", CultureInfo.InvariantCulture, out _).Should().BeFalse();

        // 6. NumericValidation boundaries
        NumericValidation.GetEffectiveScale(0m, 6).Should().Be(0);
        NumericValidation.GetEffectiveScale(1m, 0).Should().Be(0);
        NumericValidation.GetEffectiveScale(1.123456m, 6).Should().Be(6);
        NumericValidation.GetEffectiveScale(1.123456m, 7).Should().Be(6);
        NumericValidation.GetEffectiveScale(1.12300m, 6).Should().Be(3);
        (decimal.GetBits(NumericValidation.NormalizeZero(-0m))[3] & unchecked((int)0x80000000)).Should().Be(0);

        // 7. TripleMoney uninitialized components, TryAdd, Add, Reconstitute
        var uninitTriple1 = TripleMoney.Reconstitute(1m, "USD", 1m, "USD", 1m, "USD");
        var badFcRec = () => _ = TripleMoney.Reconstitute(1m, "USD", 1m, "ZZZ", 1m, "USD");
        badFcRec.Should().Throw<DomainException>().Which.Message.Should().Contain("Invalid FC currency");
        var badScRec = () => _ = TripleMoney.Reconstitute(1m, "USD", 1m, "USD", 1m, "ZZZ");
        badScRec.Should().Throw<DomainException>().Which.Message.Should().Contain("Invalid SC currency");
        var badLcAmtRec = () => _ = TripleMoney.Reconstitute(999_999_999_999_999_999m, "USD", 1m, "USD", 1m, "USD");
        badLcAmtRec.Should().Throw<DomainException>().Which.Message.Should().Contain("Invalid LC amount");

        default(TripleMoney).IsInitialized.Should().BeFalse();
        default(TripleMoney).TryAdd(uninitTriple1).Error.Code.Should().Be("TripleMoney.UninitializedComponent");
        uninitTriple1.TryAdd(default).Error.Code.Should().Be("TripleMoney.UninitializedComponent");
        Action addLeftUninit = () => _ = default(TripleMoney).Add(uninitTriple1);
        addLeftUninit.Should().Throw<DomainException>().Which.Message.Should().Be("Cannot operate on an uninitialized TripleMoney instance.");
        Action addRightUninit = () => _ = uninitTriple1.Add(default);
        addRightUninit.Should().Throw<DomainException>().Which.Message.Should().Be("Cannot operate on an uninitialized TripleMoney instance.");
        uninitTriple1.Add(uninitTriple1).LocalCurrency.Amount.Should().Be(2m);

        // 8. ExchangeRate inverse, compare, operators & bounds
        var xr = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 50m).Value;
        var xrCopy = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 50m).Value;
        var defXr = default(ExchangeRate);
        defXr.IsInitialized.Should().BeFalse();
        ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 0.000000000001m).Value.Inverse().IsSuccess.Should().BeTrue();
        xr.Inverse().Value.Rate.Should().Be(0.02m);
        var hugeXr = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 1_000_000_000_000_000_000m).Value;
        hugeXr.Inverse().Error.Code.Should().Be("ExchangeRate.OutOfRange");
        xr.CompareTo(defXr).Should().Be(1);
        (xr < ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 60m).Value).Should().BeTrue();
        (xr <= xrCopy).Should().BeTrue();
        (xr > defXr).Should().BeTrue();

        // 9. Payment terms (DateDrivenPaymentTerm, StandardPaymentTerm, PaymentTermSchedule)
        var dpt0 = DateDrivenPaymentTerm.Create(31, isEndOfMonth: false, cutoffDays: 5, monthsAfterInvoice: 0, discountDayOfMonth: 25, discountPercentage: 2m, paymentPercentage: 50m).Value;
        dpt0.DueDayOfMonth.Should().Be(31);
        dpt0.CalculateDueDate(new DateOnly(2025, 2, 10)).Should().Be(new DateOnly(2025, 2, 28));
        dpt0.CalculateDueDate(new DateOnly(2025, 1, 28)).Should().Be(new DateOnly(2025, 2, 28));
        var dptPrevMonthDisc = DateDrivenPaymentTerm.Create(15, isEndOfMonth: false, cutoffDays: 0, monthsAfterInvoice: 1, discountDayOfMonth: 20, discountPercentage: 5m, paymentPercentage: 50m).Value;
        dptPrevMonthDisc.CalculateDiscountExpirationDate(new DateOnly(2025, 2, 21)).Should().BeNull();
        dptPrevMonthDisc.CalculateDiscountExpirationDate(new DateOnly(2025, 2, 20)).Should().Be(new DateOnly(2025, 2, 20));
        dptPrevMonthDisc.CalculateDiscountAmount(0m, new DateOnly(2025, 2, 20), new DateOnly(2025, 2, 20)).Should().Be(0m);
        dptPrevMonthDisc.CalculateDiscountAmount(1000m, new DateOnly(2025, 2, 19), new DateOnly(2025, 2, 20)).Should().Be(0m);
        dptPrevMonthDisc.CalculateDiscountAmount(1000m, new DateOnly(2025, 2, 20), new DateOnly(2025, 2, 20)).Should().Be(25m);

        var dptEom = DateDrivenPaymentTerm.Create(10, isEndOfMonth: true, cutoffDays: 0, monthsAfterInvoice: 1, discountDayOfMonth: 15, discountPercentage: 2m, paymentPercentage: 50m).Value;
        dptEom.CalculateDueDate(new DateOnly(2025, 2, 1)).Should().Be(new DateOnly(2025, 3, 31));
        var allocSched = PaymentTermSchedule.AllocateInstallments(Money.USD(1000m), [dpt0, dptEom]).Value;
        allocSched.Should().HaveCount(2);
        allocSched[0].Amount.Should().Be(500m);

        var stdTerm = StandardPaymentTerm.Create(30, discountDays: 0, discountPercentage: 2m, paymentPercentage: 100m).Value;
        stdTerm.CalculateDiscountAmount(0m, new DateOnly(2025, 1, 1), new DateOnly(2025, 1, 1)).Should().Be(0m);
        stdTerm.CalculateDiscountAmount(100m, new DateOnly(2025, 1, 1), new DateOnly(2025, 1, 2)).Should().Be(0m);
        stdTerm.CalculateDiscountAmount(100m, new DateOnly(2025, 1, 1), new DateOnly(2025, 1, 1)).Should().Be(2m);

        // 10. SpanishMoneyInWords cent wrap, exact 100/tens/units, bounds
        SpanishMoneyInWords.Format(Money.Create(0.999m, CurrencyCode.USD, 3).Value).Value.Should().StartWith("UN ");
        SpanishMoneyInWords.Format(Money.USD(100m)).Value.Should().Contain("CIEN ");
        SpanishMoneyInWords.Format(Money.USD(40m)).Value.Should().Contain("CUARENTA ");
        SpanishMoneyInWords.Format(Money.USD(42m)).Value.Should().Contain("CUARENTA Y DOS");

        // 11. ContactInfo, PhoneNumber, Email, WebsiteUrl
        var secOnlyContact = ContactInfo.Create(null, null, "+18095551234", null).Value;
        secOnlyContact.PrimaryPhone!.Value.DigitsOnly.Should().Be("18095551234");
        secOnlyContact.ToMaskedString().Should().Be("- | +***1234 | -");
        ContactInfo.Create(null, null, null, "http://sub.example.com/path:999999").IsSuccess.Should().BeTrue();
        ContactInfo.Create(null, null, null, ":invalid.com").Error.Code.Should().Be("ContactInfo.InvalidWebsite");
        ContactInfo.Create(null, null, null, "example.com/foo:8080").IsFailure.Should().BeTrue();
        ContactInfo.Create(null, null, null, "example.com:0").IsSuccess.Should().BeTrue();
        ContactInfo.Create(null, null, null, "example.com:12345").IsSuccess.Should().BeTrue();
        ContactInfo.Create(null, null, null, "example.com:123456").Error.Code.Should().Be("ContactInfo.InvalidWebsite");
        ContactInfo.Create(null, null, null, "example.com:80a").Error.Code.Should().Be("ContactInfo.InvalidWebsite");
        ContactInfo.Create(null, null, null, "example.com/a\tb").Error.Code.Should().Be("ContactInfo.InvalidWebsite");

        var intlPhone = PhoneNumber.Create("+4412345678").Value;
        intlPhone.ToMaskedString().Should().Be("+***5678");
        intlPhone.ToString("M", CultureInfo.InvariantCulture).Should().Be("+***5678");
        intlPhone.ToString("G", CultureInfo.InvariantCulture).Should().Be("+4412345678");
        intlPhone.ToString().Should().Be("+4412345678");
        intlPhone.Formatted.Should().Be("+4412345678");
        default(PhoneNumber).ToString().Should().Be(string.Empty);
        default(PhoneNumber).DigitsOnly.Should().Be(string.Empty);

        WebsiteUrl.Create("host.com:abc").IsFailure.Should().BeTrue();
        WebsiteUrl.Create("host.com:8080").IsSuccess.Should().BeTrue();
        WebsiteUrl.Create("host.com/a:8080").IsFailure.Should().BeTrue();
        WebsiteUrl.Create(":host.com").IsFailure.Should().BeTrue();
        WebsiteUrl.Create("/relative/path").IsFailure.Should().BeTrue();
        WebsiteUrl.Create("://no-host").IsFailure.Should().BeTrue();
        WebsiteUrl.Create("host.com/foo bar").IsFailure.Should().BeTrue();

        string longEmail = new string('a', 60) + "@" + new string('b', 60) + "." + new string('c', 60) + "." + new string('d', 60) + "." + new string('e', 20) + ".com";
        var longEmailRes = Email.Create(longEmail);
        longEmailRes.Error.Code.Should().Be("Email.TooLong");
        longEmailRes.Error.Description.Should().Contain("254");
        Email.Create("good@example.com").IsSuccess.Should().BeTrue();
        Email.Create("\".user.\"@example.com").IsSuccess.Should().BeTrue();
        Email.Create("\"user@example.com").IsFailure.Should().BeTrue();

        // 12. HierarchyPath depth, bounds, surrogates, control chars, traversal
        HierarchyPath.Root(null).Should().Be(HierarchyPath.RootConstant);
        HierarchyPath.Root().Depth.Should().Be(0);
        HierarchyPath.Root("dept").Depth.Should().Be(1);
        HierarchyPath.Sanitize("  a/b ").Should().Be("a_b");
        HierarchyPath.Sanitize(" ").Should().Be(string.Empty);
        HierarchyPath.Create(new string('a', 8193)).IsFailure.Should().BeTrue();
        HierarchyPath.Create("/").Value.IsRoot.Should().BeTrue();
        Action rootTooLong = () => _ = HierarchyPath.Root(new string('a', 4097));
        rootTooLong.Should().Throw<ArgumentException>();
        HierarchyPath.Root("a").TryAppend(new string('b', 513)).Error.Code.Should().Be("HierarchyPath.TooLong");
        HierarchyPath.Root("a").TryAppend("b\uD800").Error.Code.Should().Be("HierarchyPath.ControlCharacters");
        HierarchyPath.Root("a").TryAppend("b\u007F").Error.Code.Should().Be("HierarchyPath.ControlCharacters");
        HierarchyPath.Root("a").TryAppend("b\u200B").Error.Code.Should().Be("HierarchyPath.ControlCharacters");
        HierarchyPath.Root("a").TryAppend("..").Error.Code.Should().Be("HierarchyPath.InvalidSegment");
        HierarchyPath.Root("a").TryAppend("b c").Error.Code.Should().Be("HierarchyPath.InvalidSegment");
        HierarchyPath.Root("a").TryAppend("\uD83D\uDE00").IsSuccess.Should().BeTrue();
        HierarchyPath.Create("/a/b/c/").Value.Depth.Should().Be(3);
        string max64 = "/" + string.Join('/', Enumerable.Range(1, 64).Select(static i => i.ToString(CultureInfo.InvariantCulture))) + "/";
        HierarchyPath.Create(max64).Value.Depth.Should().Be(64);
        string over65 = "/" + string.Join('/', Enumerable.Range(1, 65).Select(static i => i.ToString(CultureInfo.InvariantCulture))) + "/";
        HierarchyPath.Create(over65).Error.Code.Should().Be("HierarchyPath.MaxDepthExceeded");
        HierarchyPath.Root("a").IsAncestorOf(HierarchyPath.Root("a")).Should().BeFalse();

        // 13. IsoCountry, Country, CountryCode, CurrencyCode
        IsoCountry.TryGetByAlpha2("AA", out _).Should().BeFalse();
        IsoCountry.TryGetByAlpha2("Z@", out _).Should().BeFalse();
        IsoCountry.TryGetByAlpha2("A[", out _).Should().BeFalse();
        IsoCountry.TryGetByAlpha2("A`", out _).Should().BeFalse();
        IsoCountry.TryGetByAlpha2("A{", out _).Should().BeFalse();
        IsoCountry.TryGetByAlpha2("za", out var zaIso).Should().BeTrue();
        zaIso!.Alpha2.Should().Be("ZA");
        IsoCountry.TryGetByDgiiCode("0", out _).Should().BeFalse();
        IsoCountry.TryGetByDgiiCode("00", out _).Should().BeFalse();
        IsoCountry.FromCode("DO").IsSuccess.Should().BeTrue();
        IsoCountry.FromCode("DOM").IsSuccess.Should().BeTrue();
        IsoCountry.FromCode("214").IsSuccess.Should().BeTrue();
        IsoCountry.FromCode("Japan").IsSuccess.Should().BeTrue();

        Country.CreateNormalized((string?)null).Error.Code.Should().Be("Country.Required");
        Country.CreateNormalized("   ".AsSpan()).Error.Code.Should().Be("Country.Required");
        Country.CreateNormalized("DOM").Value.Value.Should().Be("DO");
        CurrencyCode.COP.Value.Should().Be("COP");
        CurrencyCode.MXN.Value.Should().Be("MXN");
        CurrencyCode.PEN.Value.Should().Be("PEN");
        CurrencyCode.Create("ABCDEFGHIJKLMNOP").Error.Description.Should().Contain("ABCDEFGHIJKLMNOP");
        CurrencyCode.Create("ABCDEFGHIJKLMNOPQ").Error.Description.Should().Contain("ABCDEFGHIJKLMNOP");
        CurrencyCode.Create("usd").IsSuccess.Should().BeTrue();
        CurrencyCode.Create("zzz").IsFailure.Should().BeTrue();
        CurrencyCode.Create("a`a").IsFailure.Should().BeTrue();
        CurrencyCode.Create("a{a").IsFailure.Should().BeTrue();
        CurrencyCode.Create("US\u0001").IsFailure.Should().BeTrue();
        CurrencyCode.Create("US\uD800").IsFailure.Should().BeTrue();

        var c1 = CountryCode.Create("AR").Value;
        var c1Copy = CountryCode.Create("AR").Value;
        var c2 = CountryCode.Create("BR").Value;
        (c1 < c2).Should().BeTrue();
        (c1 <= c1Copy).Should().BeTrue();
        (c2 > c1).Should().BeTrue();
        Action badCountryCmp = () => _ = ((IComparable)c1).CompareTo("not-a-country");
        badCountryCmp.Should().Throw<ArgumentException>().Which.Message.Should().Contain("Object is not a CountryCode.");

        // 14. TaxRate, Percentage, DiscountRate, UnitConversionFactor, DecimalQuantity
        TaxRate.FromFraction(-0.01m).IsFailure.Should().BeTrue();
        TaxRate.FromFraction(1.01m).IsFailure.Should().BeTrue();
        TaxRate.FromFraction(0m).Value.Value.Should().Be(0m);
        TaxRate.FromFraction(1m).Value.Value.Should().Be(100m);
        (decimal.GetBits(TaxRate.Create(0m).Value.CalculateTax(-0m))[3] & unchecked((int)0x80000000)).Should().Be(0);
        Span<char> rateBuf = stackalloc char[16];
        TaxRate.Create(12.5m).Value.TryFormat(rateBuf, out int trChars, "N1", de).Should().BeTrue();
        rateBuf[..trChars].ToString().Should().Be("12,5%");

        Percentage.FromFraction(0m).Value.Value.Should().Be(0m);
        (decimal.GetBits(Percentage.Zero.ApplyTo(-0m))[3] & unchecked((int)0x80000000)).Should().Be(0);
        Percentage.Create(12.5m).Value.TryFormat(rateBuf, out int pctChars, "N1", de).Should().BeTrue();
        rateBuf[..pctChars].ToString().Should().Be("12,5%");

        var discZero = DiscountRate.Create(0m).Value;
        (decimal.GetBits(discZero.CalculateDiscount(-0m))[3] & unchecked((int)0x80000000)).Should().Be(0);
        (decimal.GetBits(DiscountRate.Create(100m).Value.ApplyTo(50m))[3] & unchecked((int)0x80000000)).Should().Be(0);
        DiscountRate.Create(12.5m).Value.TryFormat(rateBuf, out int drChars, "N1", de).Should().BeTrue();
        rateBuf[..drChars].ToString().Should().Be("12,5%");

        default(UnitConversionFactor).IsInitialized.Should().BeFalse();
        default(UnitConversionFactor).Ratio.Should().Be(0m);
        var ucf = UnitConversionFactor.Create(1m, 2m).Value;
        ucf.IsInitialized.Should().BeTrue();
        ucf.Ratio.Should().Be(0.5m);
        ucf.Convert(10m, 0).Value.Should().Be(5m);
        ucf.Convert(10m, 6).Value.Should().Be(5m);
        ucf.Convert(-0m, 2).Value.Should().Be(0m);
        (decimal.GetBits(ucf.Convert(-0m, 2).Value)[3] & unchecked((int)0x80000000)).Should().Be(0);
        ucf.Convert(10m, -1).Error.Code.Should().Be("UnitConversionFactor.InvalidScale");
        ucf.Convert(10m, 7).Error.Code.Should().Be("UnitConversionFactor.InvalidScale");

        var dq1 = DecimalQuantity.Create(10m).Value;
        var dq2 = DecimalQuantity.Create(10m).Value;
        dq1.Subtract(dq2).Value.Value.Should().Be(0m);
        (dq1 > DecimalQuantity.Zero).Should().BeTrue();
        Action badDqCmp = () => _ = ((IComparable)dq1).CompareTo("bad");
        badDqCmp.Should().Throw<ArgumentException>().Which.Message.Should().Contain("Object is not a DecimalQuantity.");
        Action badDqParse = () => _ = DecimalQuantity.Parse("-5", CultureInfo.InvariantCulture);
        badDqParse.Should().Throw<FormatException>().Which.Message.Should().Be("Input string is not a valid non-negative DecimalQuantity.");
        DecimalQuantity.TryParse("1.234,56", de, out var parsedDqDe).Should().BeTrue();
        parsedDqDe.Value.Should().Be(1234.56m);

        // 15. PhysicalDimensions, ProductDimensions, MassWeight
        var dimM = PhysicalDimensions.Create(1m, 2m, 3m, DimensionUnit.Meter, MassWeight.FromKilograms(5m).Value).Value;
        dimM.Volume.Should().Be(6m);
        dimM.VolumeM3.Should().Be(6m);
        PhysicalDimensions.Create(-0m, -0m, -0m, DimensionUnit.Millimeter).Value.ToString().Should().Be("0x0x0 mm");
        PhysicalDimensions.Create(10m, 10m, 10m, DimensionUnit.Inch).Value.ToString().Should().Be("10x10x10 in");
        PhysicalDimensions.Create(10m, 10m, 10m, DimensionUnit.Foot).Value.ToString().Should().Be("10x10x10 ft");
        PhysicalDimensions.Create(100_000m, 100_000m, 100_000m, DimensionUnit.Centimeter).Value.ConvertTo(DimensionUnit.Millimeter).Length.Should().Be(1_000_000m);
        PhysicalDimensions.Create(100_000.01m, 1m, 1m, DimensionUnit.Centimeter).IsFailure.Should().BeTrue();
        PhysicalDimensions.Create(1m, 100_000.01m, 1m, DimensionUnit.Centimeter).IsFailure.Should().BeTrue();
        PhysicalDimensions.Create(1m, 1m, 100_000.01m, DimensionUnit.Centimeter).IsFailure.Should().BeTrue();
        dimM.CalculateChargeableWeight(5000m).Value.Value.Should().Be(1200m);

        var prodDims = ProductDimensions.Create(10m, 20m, 30m, 2m).Value;
        prodDims.VolumeCm3.Should().Be(6000m);
        prodDims.VolumeM3.Should().Be(0.006m);
        prodDims.GrossWeightLbs.Should().BeGreaterThan(4m);
        ProductDimensions.Create(100_000m, 100_000m, 100_000m, 1_000_000m).IsSuccess.Should().BeTrue();
        ProductDimensions.Create(10m, 100_001m, 10m, 1m).IsFailure.Should().BeTrue();
        ProductDimensions.Create(10m, 10m, 100_001m, 1m).IsFailure.Should().BeTrue();

        var mwOunce = MassWeight.Create(16m, WeightUnit.Ounce).Value;
        var mwOunceCopy = MassWeight.Create(16m, WeightUnit.Ounce).Value;
        mwOunce.ToGrams().Should().BeGreaterThan(400m);
        mwOunce.ToPounds().Should().Be(1m);
        mwOunce.ToOunces().Should().Be(16m);
        mwOunce.ToString().Should().EndWith("oz");
        MassWeight.Create(1m, WeightUnit.Pound).Value.ToString().Should().Be("1 lb");
        MassWeight.Create(1000m, WeightUnit.Kilogram).Value.ConvertTo(WeightUnit.MetricTon).Value.Should().Be(1m);
        MassWeight.Create(1m, WeightUnit.Kilogram).Value.ConvertTo(WeightUnit.Pound).Value.Should().BeGreaterThan(2m);
        (mwOunce < MassWeight.FromKilograms(1m).Value).Should().BeTrue();
        (mwOunce <= mwOunceCopy).Should().BeTrue();
        (MassWeight.FromKilograms(1m).Value > mwOunce).Should().BeTrue();
        Action badMwCmp = () => _ = ((IComparable)mwOunce).CompareTo("bad");
        badMwCmp.Should().Throw<ArgumentException>().Which.Message.Should().Contain("Object is not a MassWeight.");
        MassWeight.TryParse("1.234,5 kg", de, out var mwDe).Should().BeTrue();
        mwDe.Value.Should().Be(1234.5m);

        // 16. DateRange, TimeRange, Range<int>, BusinessDate, GeoCoordinate
        var dr = DateRange.Create(new DateOnly(2025, 1, 1), new DateOnly(2025, 1, 10)).Value;
        dr.Overlaps(dr).Should().BeTrue();
        dr.Overlaps(default).Should().BeFalse();
        default(DateRange).Overlaps(dr).Should().BeFalse();
        (DateRange.Create(new DateOnly(2025, 1, 2), new DateOnly(2025, 1, 10)).Value > dr).Should().BeTrue();
        default(DateRange).ToString().Should().Be(string.Empty);
        DateRange.TryParse("[2025-01-01 .. 2025-01-10]", null, out var parsedDr).Should().BeTrue();
        parsedDr.Should().Be(dr);

        var tr = TimeRange.Create(new TimeOnly(8, 0), new TimeOnly(17, 0)).Value;
        tr.Overlaps(default).Should().BeFalse();
        default(TimeRange).Overlaps(tr).Should().BeFalse();
        default(TimeRange).ToString().Should().Be(string.Empty);
        TimeRange.TryParse("[08:00:00 .. 17:00:00]", null, out var parsedTr).Should().BeTrue();
        parsedTr.Should().Be(tr);
        parsedTr.CrossesMidnight.Should().BeFalse();
        TimeRange.TryParse("08:00:00 .. 17:00:00", null, out var parsedTrDay).Should().BeTrue();
        parsedTrDay.CrossesMidnight.Should().BeFalse();
        TimeRange.TryParse("[08:00:00 .. 17:00:00", null, out _).Should().BeFalse();
        TimeRange.TryParse("08:00:00 .. 17:00:00]", null, out _).Should().BeFalse();
        TimeRange.TryParse("08:00:00 .. 08:00:00", null, out _).Should().BeFalse();
        TimeRange.TryParse("22:00:00 .. 06:00:00", null, out var parsedTrNight).Should().BeTrue();
        parsedTrNight.CrossesMidnight.Should().BeTrue();
        TimeRange.TryParse("no-separator", null, out _).Should().BeFalse();

        var rng = Range<int>.Create(1, 10).Value;
        rng.Contains(5).Should().BeTrue();
        default(Range<int>).Contains(5).Should().BeFalse();
        rng.ContainsHalfOpen(10).Should().BeFalse();
        default(Range<int>).ContainsHalfOpen(5).Should().BeFalse();
        rng.Contains(rng).Should().BeTrue();
        default(Range<int>).Contains(rng).Should().BeFalse();
        rng.Overlaps(rng).Should().BeTrue();
        default(Range<int>).Overlaps(rng).Should().BeFalse();
        default(Range<int>).ToString().Should().Be(string.Empty);

        default(BusinessDate).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture).Should().Be(string.Empty);

        var geo = GeoCoordinate.Create(18.4861, -69.9312).Value;
        geo.ToString().Should().Contain("18.486100");
        GeoCoordinate.TryParse("18.4861, -69.9312", CultureInfo.InvariantCulture, out _).Should().BeTrue();
        GeoCoordinate.TryParse("18,4861; -69,9312", de, out _).Should().BeTrue();
        GeoCoordinate.TryParse("18,4861, -69,9312", de, out _).Should().BeTrue();
        GeoCoordinate.TryParse("18.4861, -69.9312", de, out _).Should().BeTrue();
        GeoCoordinate.TryParse("; -69.9312", CultureInfo.InvariantCulture, out _).Should().BeFalse();
        GeoCoordinate.Create(double.NaN, 0.0).IsFailure.Should().BeTrue();
        GeoCoordinate.Create(double.PositiveInfinity, 0.0).IsFailure.Should().BeTrue();
        GeoCoordinate.Create(0.0, double.NaN).IsFailure.Should().BeTrue();
        GeoCoordinate.Create(0.0, double.PositiveInfinity).IsFailure.Should().BeTrue();
        geo.DistanceToKilometers(GeoCoordinate.Create(-18.4861, 110.0688).Value).Should().BeApproximately(20_015.0, 250.0);

        // 17. Barcode, RetailScaleBarcodeParser, SKU, SwiftBic, VehicleVin, FileName, PasswordHash, HmacSha256Hash, Comment/Note/MessageBody, StringValueObject, StringPipeline
        Barcode.Create("1234567", enforceGs1CheckDigitForNumeric: true).IsSuccess.Should().BeTrue();
        Barcode.Create("1234567A", enforceGs1CheckDigitForNumeric: true).IsSuccess.Should().BeTrue();
        Barcode.CreateGtin("1234567".AsSpan()).Error.Code.Should().Be("Barcode.InvalidGtinFormat");
        Barcode.CreateGtin("1234567A".AsSpan()).Error.Code.Should().Be("Barcode.InvalidGtinFormat");
        // Valid 13-digit EAN-13 scale barcode with prefix 21, PLU 00123, weight 01500, check digit 9 -> check digit calculation:
        // digits: 2,1,0,0,1,2,3,0,1,5,0,0 -> odd(0,2,4,6,8,10)=2+0+1+3+1+0=7; even(1,3,5,7,9,11)=1+0+2+0+5+0=8*3=24 -> 31 -> cd = 9!
        var scaleData = RetailScaleBarcodeParser.Parse("2100123015009", RetailScaleEncodingMode.WeightGrams).Value;
        scaleData.Prefix.Should().Be(21);
        scaleData.ItemPlu.Should().Be("00123");
        scaleData.EmbeddedWeight.Should().Be(1.5m);
        RetailScaleBarcodeParser.Parse("0200123015001", RetailScaleEncodingMode.WeightHundredthsPound).IsFailure.Should().BeTrue();
        RetailScaleBarcodeParser.IsAllAsciiDigits(ReadOnlySpan<char>.Empty).Should().BeFalse();

        SKU.Create("AB-C").Value.IsAutoGenerated.Should().BeFalse();
        SKU.Create("ABCD").Value.IsAutoGenerated.Should().BeFalse();
        SKU.Create("AB-1").Value.IsAutoGenerated.Should().BeTrue();
        FileName.Create("a\"b.txt").Error.Code.Should().Be("FileName.InvalidCharacters");
        FileName.Create(".").Error.Code.Should().Be("FileName.InvalidName");
        FileName.Create("..").Error.Code.Should().Be("FileName.InvalidName");

        SwiftBic.Create(new string(' ', 125) + "DEUTDEFF").IsSuccess.Should().BeTrue();
        SwiftBic.Create(new string(' ', 125) + "DEUTDEF").Error.Code.Should().Be("SwiftBic.InvalidLength");
        SwiftBic.Create("DEUTDEFF").IsSuccess.Should().BeTrue();
        SwiftBic.Create("deutdeff009").IsSuccess.Should().BeTrue();
        SwiftBic.Create("DEUTDEFFz09").IsSuccess.Should().BeTrue();
        SwiftBic.Create("DEUTDEFF0/9").IsFailure.Should().BeTrue();
        SwiftBic.Create("DEUTDEFF0:9").IsFailure.Should().BeTrue();

        VehicleVin.Create(new string('A', 65)).Error.Code.Should().Be("VehicleVin.InvalidLength");
        VehicleVin.Create("BKSENV00300000000").IsSuccess.Should().BeTrue();

        var unc1 = new UncomparableSvo(new UncomparablePayload { Value = 1 });
        var unc2 = new UncomparableSvo(new UncomparablePayload { Value = 2 });
        unc1.Equals((object)unc1).Should().BeTrue();
        unc1.Equals(unc1).Should().BeTrue();
        Action uncCmp = () => _ = unc1.CompareTo(unc2);
        uncCmp.Should().Throw<NotSupportedException>();

        Action hmacNull = () => _ = HmacSha256Hash.Hydrate(null!);
        hmacNull.Should().Throw<ArgumentNullException>();
        Action hmacBad = () => _ = HmacSha256Hash.Hydrate("short");
        hmacBad.Should().Throw<ArgumentException>().Which.Message.Should().StartWith("HMAC-SHA256 hash must be exactly 64 hexadecimal characters.");

        PasswordHash.Create("!" + new string('a', 30) + "~").Error.Code.Should().NotBe("PasswordHash.ControlCharacters");
        PasswordHash.Create(new string('a', 15) + "\u0020" + new string('b', 15)).Error.Code.Should().Be("PasswordHash.ContainsWhitespace");
        PasswordHash.Create(new string('a', 15) + "\u007F" + new string('b', 15)).Error.Code.Should().Be("PasswordHash.ControlCharacters");
        PasswordHash.Create(new string('a', 15) + "\u0080" + new string('b', 15)).Error.Code.Should().Be("PasswordHash.ControlCharacters");

        Comment.Create("x\u007Fy").IsFailure.Should().BeTrue();
        Comment.Create("e\u0301").Value.Value.Length.Should().Be(1);
        Note.Create("x\u007Fy").IsFailure.Should().BeTrue();
        MessageBody.Create("x\u007Fy").IsFailure.Should().BeTrue();

        _ = new LongTextSvo(new string('a', 20_000));
        Action overMaxSvo = () => _ = new LongTextSvo(new string('a', 20_001));
        overMaxSvo.Should().Throw<ArgumentException>().Which.Message.Should().Contain("20,000");
        Action surrogateSvo = () => _ = new LongTextSvo("a\uD800");
        surrogateSvo.Should().Throw<ArgumentException>().Which.Message.Should().Contain("unpaired UTF-16 surrogate");

        StringPipeline.FixedTimeEquals("abc", "abc").Should().BeTrue();
        StringPipeline.FixedTimeEquals("ab", "abcd").Should().BeFalse();
        StringPipeline.FixedTimeEquals("abcd", "ab").Should().BeFalse();
        StringPipeline.FixedTimeCompareTo("a", "b").Should().Be(-1);
        StringPipeline.FixedTimeCompareTo("b", "a").Should().Be(1);
        StringPipeline.ContainsUnpairedSurrogate("a\uD83D\uDE00b".AsSpan()).Should().BeFalse();
        StringPipeline.ContainsUnpairedSurrogate("a\uD83D".AsSpan()).Should().BeTrue();

        // 18. Direct DecimalsEqual, TimeRange.TryParseInvariantFast, and extra Round 6 kills
        Money.DecimalsEqual(1.0m, 1.00m).Should().BeTrue();
        Money.DecimalsEqual(0m, -0m).Should().BeTrue();
        Money.DecimalsEqual(10m, -10m).Should().BeFalse();
        Money.DecimalsEqual(999_999_999_999_999.999999m, 999_999_999_999_999.999998m).Should().BeFalse();
        Money.DecimalsEqual(999_999_999_999_999.999999m, 999_999_999_999_999.999999m).Should().BeTrue();
        Money.DecimalsEqual(18_446_744_073_709.551616m, 0.000000m).Should().BeFalse();

        TimeRange.TryParseInvariantFast("08:00:00".AsSpan(), out var fastT1).Should().BeTrue();
        fastT1.Should().Be(new TimeOnly(8, 0, 0));
        TimeRange.TryParseInvariantFast("23:59:59".AsSpan(), out var fastT2).Should().BeTrue();
        fastT2.Should().Be(new TimeOnly(23, 59, 59));
        TimeRange.TryParseInvariantFast("00:00:00".AsSpan(), out var fastT3).Should().BeTrue();
        fastT3.Should().Be(new TimeOnly(0, 0, 0));
        TimeRange.TryParseInvariantFast("24:00:00".AsSpan(), out _).Should().BeFalse();
        TimeRange.TryParseInvariantFast("08:60:00".AsSpan(), out _).Should().BeFalse();
        TimeRange.TryParseInvariantFast("08:00:60".AsSpan(), out _).Should().BeFalse();
        TimeRange.TryParseInvariantFast("a8:00:00".AsSpan(), out _).Should().BeFalse();
        TimeRange.TryParseInvariantFast("0a:00:00".AsSpan(), out _).Should().BeFalse();
        TimeRange.TryParseInvariantFast("08:a0:00".AsSpan(), out _).Should().BeFalse();
        TimeRange.TryParseInvariantFast("08:0a:00".AsSpan(), out _).Should().BeFalse();
        TimeRange.TryParseInvariantFast("08:00:a0".AsSpan(), out _).Should().BeFalse();
        TimeRange.TryParseInvariantFast("08:00:0a".AsSpan(), out _).Should().BeFalse();
        TimeRange.TryParseInvariantFast("08-00:00".AsSpan(), out _).Should().BeFalse();
        TimeRange.TryParseInvariantFast("08:00-00".AsSpan(), out _).Should().BeFalse();
        TimeRange.TryParseInvariantFast("08:00".AsSpan(), out _).Should().BeFalse();
        TimeRange.TryParse("08:00/17:00", de, out var trDe).Should().BeTrue();
        trDe.Start.Should().Be(new TimeOnly(8, 0));

        Action badSpanCurrency16 = () => _ = CurrencyCode.Parse("INVALIDCODE12345".AsSpan(), null);
        badSpanCurrency16.Should().Throw<FormatException>().Which.Message.Should().Contain("INVALIDCODE12345");
        Action badSpanCurrency17 = () => _ = CurrencyCode.Parse("INVALIDCODE123456".AsSpan(), null);
        badSpanCurrency17.Should().Throw<FormatException>().Which.Message.Should().NotContain("123456");
        CurrencyCode.Create("US1").Error.Description.Should().Contain("US1");
        CurrencyCode.Create("US\u0001").Error.Description.Should().Contain("US");
        default(CurrencyCode).CompareTo(CurrencyCode.USD).Should().Be(-1);
        CurrencyCode.USD.CompareTo(default(CurrencyCode)).Should().Be(1);

        var drCopy = DateRange.Create(new DateOnly(2025, 1, 1), new DateOnly(2025, 1, 10)).Value;
        (dr < drCopy).Should().BeFalse();
        (dr > drCopy).Should().BeFalse();
        default(DateRange).DaysDifference.Should().Be(0);
        DateRange.TryParse("2025-01-01/2025-01-10", null, out var drSlash).Should().BeTrue();
        drSlash.Should().Be(dr);

        var dqCopy = DecimalQuantity.Create(10m).Value;
        (dq1 < dqCopy).Should().BeFalse();
        (dq1 <= dqCopy).Should().BeTrue();
        (dq1 > dqCopy).Should().BeFalse();
        dq1.CompareTo(default(DecimalQuantity)).Should().Be(1);
        (decimal.GetBits(DecimalQuantity.Create(-0m).Value.Value)[3] & unchecked((int)0x80000000)).Should().Be(0);
        DecimalQuantity.Create(1m, maxScale: 0).IsSuccess.Should().BeTrue();

        DiscountRate.FromFraction(0m).Value.Value.Should().Be(0m);
        DiscountRate.FromFraction(-0.01m).IsFailure.Should().BeTrue();
        (decimal.GetBits(DiscountRate.Create(-0m).Value.Value)[3] & unchecked((int)0x80000000)).Should().Be(0);
        DiscountRate.Create(10m).Value.CompareTo(default(DiscountRate)).Should().Be(1);

        (c1 < c1Copy).Should().BeFalse();
        (c1 > c1Copy).Should().BeFalse();
        default(CountryCode).Alpha3.Should().BeEmpty();
        default(CountryCode).NumericCode.Should().BeEmpty();
        default(CountryCode).DgiiCode.Should().BeEmpty();
        (xr < xrCopy).Should().BeFalse();
        (xr > xrCopy).Should().BeFalse();

        string[] swiftCountryCodes =
        [
            "AD", "AE", "AF", "AG", "AI", "AL", "AM", "AO", "AQ", "AR", "AS", "AT", "AU", "AW", "AX", "AZ",
            "BA", "BB", "BD", "BE", "BF", "BG", "BH", "BI", "BJ", "BL", "BM", "BN", "BO", "BQ", "BR", "BS", "BT", "BV", "BW", "BY", "BZ",
            "CA", "CC", "CD", "CF", "CG", "CH", "CI", "CK", "CL", "CM", "CN", "CO", "CR", "CU", "CV", "CW", "CX", "CY", "CZ",
            "DE", "DJ", "DK", "DM", "DO", "DZ",
            "EC", "EE", "EG", "EH", "ER", "ES", "ET",
            "FI", "FJ", "FK", "FM", "FO", "FR",
            "GA", "GB", "GD", "GE", "GF", "GG", "GH", "GI", "GL", "GM", "GN", "GP", "GQ", "GR", "GS", "GT", "GU", "GW", "GY",
            "HK", "HM", "HN", "HR", "HT", "HU",
            "ID", "IE", "IL", "IM", "IN", "IO", "IQ", "IR", "IS", "IT",
            "JE", "JM", "JO", "JP",
            "KE", "KG", "KH", "KI", "KM", "KN", "KP", "KR", "KW", "KY", "KZ",
            "LA", "LB", "LC", "LI", "LK", "LR", "LS", "LT", "LU", "LV", "LY",
            "MA", "MC", "MD", "ME", "MF", "MG", "MH", "MK", "ML", "MM", "MN", "MO", "MP", "MQ", "MR", "MS", "MT", "MU", "MV", "MW", "MX", "MY", "MZ",
            "NA", "NC", "NE", "NF", "NG", "NI", "NL", "NO", "NP", "NR", "NU", "NZ",
            "OM",
            "PA", "PE", "PF", "PG", "PH", "PK", "PL", "PM", "PN", "PR", "PS", "PT", "PW", "PY",
            "QA",
            "RE", "RO", "RS", "RU", "RW",
            "SA", "SB", "SC", "SD", "SE", "SG", "SH", "SI", "SJ", "SK", "SL", "SM", "SN", "SO", "SR", "SS", "ST", "SV", "SX", "SY", "SZ",
            "TC", "TD", "TF", "TG", "TH", "TJ", "TK", "TL", "TM", "TN", "TO", "TR", "TT", "TV", "TW", "TZ",
            "UA", "UG", "UM", "US", "UY", "UZ",
            "VA", "VC", "VE", "VG", "VI", "VN", "VU",
            "WF", "WS",
            "XK",
            "YE", "YT",
            "ZA", "ZM", "ZW"
        ];
        foreach (string cc in swiftCountryCodes)
        {
            SwiftBic.Create($"DEUT{cc}FF").IsSuccess.Should().BeTrue();
        }
    }

    [Fact]
    public void Core_StrykerRound7_KillsStringPipelineDomainAndBoundaryMutants()
    {
        var de = CultureInfo.GetCultureInfo("de-DE");

        // 1. StringPipeline FixedTimeCompareTo, FixedTimeEquals & ContainsControlCharacters
        StringPipeline.FixedTimeCompareTo("ac", "ab").Should().Be(1);
        StringPipeline.FixedTimeCompareTo("ab", "ac").Should().Be(-1);
        StringPipeline.FixedTimeCompareTo("ax", "by").Should().Be(-1);
        StringPipeline.FixedTimeCompareTo("by", "ax").Should().Be(1);
        StringPipeline.FixedTimeCompareTo("az", "ba").Should().Be(-1);
        StringPipeline.FixedTimeCompareTo("ba", "az").Should().Be(1);
        StringPipeline.FixedTimeCompareTo("ab", "ab").Should().Be(0);
        StringPipeline.FixedTimeCompareTo("abc", "ab").Should().Be(1);
        StringPipeline.FixedTimeCompareTo("ab", "abc").Should().Be(-1);
        StringPipeline.FixedTimeCompareTo("abc", "ax").Should().Be(-1);
        StringPipeline.FixedTimeCompareTo("ax", "abc").Should().Be(1);
        StringPipeline.FixedTimeEquals("ab", "abc").Should().BeFalse();
        StringPipeline.FixedTimeEquals("abc", "ab").Should().BeFalse();
        StringPipeline.ContainsControlCharacters("\uD83D\uDE00".AsSpan()).Should().BeFalse();
        StringPipeline.ContainsControlCharacters("\uD83D\uDE00\u0001".AsSpan()).Should().BeTrue();
        StringPipeline.ContainsControlCharacters("\uD83D".AsSpan()).Should().BeTrue();
        StringPipeline.ContainsControlCharacters("\u007F".AsSpan()).Should().BeTrue();

        // 2. Email length > 512, ToString, ToString("G"), ToString("M"), Domain
        var emailOk = Email.Create("User@Example.COM").Value;
        emailOk.ToString().Should().Be("user@example.com");
        emailOk.ToString("G").Should().Be("user@example.com");
        emailOk.ToString("M").Should().Contain("@example.com");
        emailOk.Domain.Should().Be("example.com");
        var emailOver512 = Email.Create(new string('a', 513));
        emailOver512.Error.Code.Should().Be("Email.TooLong");
        emailOver512.Error.Description.Should().Contain("254");

        // 3. TimeRange CompareTo, CrossesMidnight tiebreaker, Parse exact message
        var defTr = default(TimeRange);
        var trDayEarly = TimeRange.Create(new TimeOnly(8, 0), new TimeOnly(12, 0)).Value;
        var trDayLate = TimeRange.Create(new TimeOnly(8, 0), new TimeOnly(17, 0)).Value;
        var trNightSameStart = TimeRange.Create(new TimeOnly(8, 0), new TimeOnly(6, 0), allowOvernight: true).Value;
        defTr.CompareTo(trDayEarly).Should().Be(-1);
        defTr.CompareTo(defTr).Should().Be(0);
        trDayEarly.CompareTo(defTr).Should().Be(1);
        trDayLate.CompareTo(trNightSameStart).Should().Be(-1);
        trDayEarly.CompareTo(trDayLate).Should().Be(-1);
        trDayEarly.Overlaps(defTr).Should().BeFalse();
        defTr.Overlaps(trDayEarly).Should().BeFalse();
        Action badTrParse = () => _ = TimeRange.Parse("bad-time-range");
        badTrParse.Should().Throw<FormatException>().Which.Message.Should().Be("Invalid TimeRange: 'bad-time-range'.");

        // 4. DateDrivenPaymentTerm exact boundaries
        var dptEom = DateDrivenPaymentTerm.Create(15, isEndOfMonth: true, cutoffDays: 0, monthsAfterInvoice: 0).Value;
        dptEom.DueDayOfMonth.Should().Be(31);
        dptEom.CalculateDueDate(new DateOnly(2025, 2, 1)).Should().Be(new DateOnly(2025, 2, 28));
        var dptM0 = DateDrivenPaymentTerm.Create(10, isEndOfMonth: false, cutoffDays: 0, monthsAfterInvoice: 0).Value;
        dptM0.CalculateDueDate(new DateOnly(2025, 1, 15)).Should().Be(new DateOnly(2025, 2, 10));
        dptM0.CalculateDueDate(new DateOnly(2025, 1, 10)).Should().Be(new DateOnly(2025, 1, 10));
        var dptM1 = DateDrivenPaymentTerm.Create(10, isEndOfMonth: false, cutoffDays: 0, monthsAfterInvoice: 1).Value;
        dptM1.CalculateDueDate(new DateOnly(2025, 1, 15)).Should().Be(new DateOnly(2025, 2, 10));
        var dptCut5 = DateDrivenPaymentTerm.Create(15, isEndOfMonth: false, cutoffDays: 5, monthsAfterInvoice: 0, discountDayOfMonth: 15, discountPercentage: 2m).Value;
        dptCut5.CalculateDueDate(new DateOnly(2025, 1, 10)).Should().Be(new DateOnly(2025, 1, 15));
        dptCut5.CalculateDueDate(new DateOnly(2025, 1, 11)).Should().Be(new DateOnly(2025, 2, 15));
        dptCut5.CalculateDiscountExpirationDate(new DateOnly(2025, 1, 10)).Should().Be(new DateOnly(2025, 1, 15));
        dptCut5.CalculateDiscountAmount(-5m, new DateOnly(2025, 1, 10), new DateOnly(2025, 1, 10)).Should().Be(0m);
        dptCut5.CalculateDiscountAmount(0m, new DateOnly(2025, 1, 10), new DateOnly(2025, 1, 10)).Should().Be(0m);
        dptM0.CalculateDiscountAmount(100m, new DateOnly(2025, 1, 10), new DateOnly(2025, 1, 10)).Should().Be(0m);

        // 5. ContactInfo PrimaryPhone precedence & WebsiteUrl parsing
        var bothPhones = ContactInfo.Create(null, "+18095550001", "+18095550002", "foo.bar:8080/path").Value;
        bothPhones.PrimaryPhone!.Value.Value.Should().Be("+18095550001");
        ContactInfo.Create(null, null, null, "mailto:a@b.com").Error.Code.Should().Be("ContactInfo.InvalidWebsite");
        ContactInfo.Create(null, null, null, "foo:8080").Error.Code.Should().Be("ContactInfo.InvalidWebsite");
        ContactInfo.Create(null, null, null, "foo.bar:").Error.Code.Should().Be("ContactInfo.InvalidWebsite");
        ContactInfo.Create(null, null, null, "foo.bar:1").IsSuccess.Should().BeTrue();
        ContactInfo.Create(null, null, null, "foo.bar:65535").IsSuccess.Should().BeTrue();

        WebsiteUrl.Create("example.com:").IsFailure.Should().BeTrue();
        WebsiteUrl.Create("example.com:8080/a?b=1#c").IsSuccess.Should().BeTrue();
        WebsiteUrl.Create("example.com:123456").IsFailure.Should().BeTrue();
        WebsiteUrl.Create("example.com:8a").IsFailure.Should().BeTrue();
        WebsiteUrl.Create("example.com:1").IsSuccess.Should().BeTrue();

        // 6. GeoCoordinate ToString, provider, TryParse edge cases
        var geoExact = GeoCoordinate.Create(0.1234567, 0.0).Value;
        geoExact.ToString().Should().Be("0.123457, 0.000000");
        geoExact.ToString("F2", de).Should().Be("0,12, 0,00");
        GeoCoordinate.TryParse("; 1.0", CultureInfo.InvariantCulture, out _).Should().BeFalse();
        GeoCoordinate.TryParse(", 1.0", CultureInfo.InvariantCulture, out _).Should().BeFalse();
        GeoCoordinate.TryParse("1.0, 2.0, 3.0", CultureInfo.InvariantCulture, out _).Should().BeFalse();
        GeoCoordinate.TryParse("1,2;3,4", de, out var geoSemiDe).Should().BeTrue();
        geoSemiDe.Latitude.Should().Be(1.2);

        // 7. HierarchyPath error descriptions, lone surrogates, RootConstant
        HierarchyPath.RootConstant.Depth.Should().Be(0);
        HierarchyPath.Root("a").Depth.Should().Be(1);
        HierarchyPath.Sanitize(null).Should().BeEmpty();
        HierarchyPath.Root("a").TryAppend(" \uD83D ").Error.Description.Should().Contain("surrogate");
        HierarchyPath.Root("a").TryAppend("\uDC00").Error.Description.Should().Contain("surrogate");
        HierarchyPath.Root("a").TryAppend("a\u0001b").Error.Description.Should().Contain("control");
        HierarchyPath.Root("a").TryAppend("a b").Error.Description.Should().Contain("whitespace");
        HierarchyPath.Root("a").TryAppend("..").Error.Description.Should().Contain("traversal");
        HierarchyPath.Root("a").TryAppend(new string('b', 513)).Error.Description.Should().Contain("maximum");

        // 8. PhysicalDimensions, ProductDimensions, MassWeight
        default(PhysicalDimensions).Volume.Should().Be(0m);
        default(PhysicalDimensions).VolumeM3.Should().Be(0m);
        default(PhysicalDimensions).ConvertTo(DimensionUnit.Meter).IsInitialized.Should().BeFalse();
        var zeroDims = PhysicalDimensions.Create(-0m, -0m, -0m, DimensionUnit.Centimeter).Value;
        (decimal.GetBits(zeroDims.Length)[3] & unchecked((int)0x80000000)).Should().Be(0);
        (decimal.GetBits(zeroDims.Width)[3] & unchecked((int)0x80000000)).Should().Be(0);
        (decimal.GetBits(zeroDims.Height)[3] & unchecked((int)0x80000000)).Should().Be(0);
        var equalVolDim = PhysicalDimensions.Create(1m, 1m, 1m, DimensionUnit.Centimeter, MassWeight.FromKilograms(0.0002m).Value).Value;
        equalVolDim.CalculateChargeableWeight(5000m).Value.Value.Should().Be(0.0002m);
        PhysicalDimensions.Create(1m, 2m, 3m, DimensionUnit.Meter, MassWeight.FromKilograms(5m).Value).Value.ToString().Should().Be("1x2x3 m (5 kg)");

        default(ProductDimensions).VolumeCm3.Should().Be(0m);
        default(ProductDimensions).VolumeM3.Should().Be(0m);
        default(ProductDimensions).GrossWeightLbs.Should().Be(0m);
        var zeroProd = ProductDimensions.Create(-0m, -0m, -0m, -0m).Value;
        (decimal.GetBits(zeroProd.LengthCm)[3] & unchecked((int)0x80000000)).Should().Be(0);
        (decimal.GetBits(zeroProd.WidthCm)[3] & unchecked((int)0x80000000)).Should().Be(0);
        (decimal.GetBits(zeroProd.HeightCm)[3] & unchecked((int)0x80000000)).Should().Be(0);
        (decimal.GetBits(zeroProd.GrossWeightKg)[3] & unchecked((int)0x80000000)).Should().Be(0);

        var mw1 = MassWeight.FromKilograms(1m).Value;
        var mw1Copy = MassWeight.FromKilograms(1m).Value;
        default(MassWeight).CompareTo(mw1).Should().Be(-1);
        mw1.CompareTo(default).Should().Be(1);
        (mw1 < mw1Copy).Should().BeFalse();

        // 9. CountryCode, CurrencyCode, IsoCountry, TenantCode
        var doCode = CountryCode.Create("DO").Value;
        doCode.Alpha3.Should().Be("DOM");
        doCode.NumericCode.Should().Be("214");
        doCode.DgiiCode.Should().Be("214");
        CurrencyCode.Create("USD").Value.CompareTo(CurrencyCode.Create("USD").Value).Should().Be(0);
        IsoCountry.TryGetByAlpha2("az", out _).Should().BeTrue();
        IsoCountry.TryGetByAlpha2("Az", out _).Should().BeTrue();
        IsoCountry.TryGetByDgiiCode("10", out _).Should().BeTrue();
        IsoCountry.TryGetByDgiiCode("01", out _).Should().BeFalse();
        TenantCode.Create(new string('a', 63)).Value.IsValidDnsSubdomain.Should().BeTrue();
        TenantCode.Create(new string('a', 64)).Value.IsValidDnsSubdomain.Should().BeFalse();

        // 10. Range<T>, DateRange, PhoneNumber, RetailScaleBarcodeParser, NumericValidation, Rates
        var dRng = Range<double>.Create(1.0, 10.0).Value;
        dRng.Contains(double.NaN).Should().BeFalse();
        dRng.ContainsHalfOpen(double.NaN).Should().BeFalse();
        dRng.Contains(default(Range<double>)).Should().BeFalse();
        dRng.Overlaps(default(Range<double>)).Should().BeFalse();
        var drValid = DateRange.Create(new DateOnly(2025, 1, 1), new DateOnly(2025, 1, 10)).Value;
        drValid.DaysDifference.Should().Be(9);
        DateRange.TryParse(".. 2025-01-10", null, out _).Should().BeFalse();

        PhoneNumber.Create("+18095551234").Value.Formatted.Should().Be("(809) 555-1234");
        PhoneNumber.Create("+180955512345").Value.Formatted.Should().Be("+180955512345");
        default(PhoneNumber).Formatted.Should().BeEmpty();
        default(PhoneNumber).ToMaskedString().Should().BeEmpty();
        default(PhoneNumber).ToString("G", null).Should().BeEmpty();

        var scale02 = RetailScaleBarcodeParser.Parse("0200123015008", RetailScaleEncodingMode.WeightGrams).Value;
        scale02.Prefix.Should().Be(2);
        scale02.EmbeddedWeight.Should().Be(1.5m);
        NumericValidation.GetEffectiveScale(1.123m, 3).Should().Be(3);
        NumericValidation.GetEffectiveScale(1.1234m, 3).Should().Be(3);
        NumericValidation.GetEffectiveScale(1.1200m, 4).Should().Be(2);
        (decimal.GetBits(TaxRate.Create(-0m).Value.Value)[3] & unchecked((int)0x80000000)).Should().Be(0);
        (decimal.GetBits(Percentage.Create(-0m).Value.Value)[3] & unchecked((int)0x80000000)).Should().Be(0);
    }

    private static readonly byte[] s_coreAssemblyBytes = File.ReadAllBytes(typeof(IsoCountry).Assembly.Location);
    private static readonly Lock s_cctorProbeLock = new();
    private static HashSet<int>? s_staticInitializerMutantIds;

    [Fact]
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Test-only collectible ALC static constructor probe.")]
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Test-only collectible ALC static constructor probe.")]
    public void StaticCatalogInitializers_WhenEvaluatedInFreshCollectibleLoadContext_MatchCanonicalBaseline()
    {
        Type? defaultMc = typeof(IsoCountry).Assembly.GetTypes()
            .FirstOrDefault(static t => string.Equals(t.Name, "MutantControl", StringComparison.Ordinal));

        if (defaultMc is null)
        {
            VerifyCoreStaticInitializersInCollectibleContext(captureCoverage: false, out _);
            return;
        }

        const BindingFlags staticAll = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        bool isCapturing = (bool)(defaultMc.GetField("CaptureCoverage", staticAll)?.GetValue(null) ?? false);

        if (isCapturing || s_staticInitializerMutantIds is null)
        {
            lock (s_cctorProbeLock)
            {
                if (isCapturing || s_staticInitializerMutantIds is null)
                {
                    VerifyCoreStaticInitializersInCollectibleContext(captureCoverage: true, out HashSet<int> coveredIds);
                    s_staticInitializerMutantIds = coveredIds;

                    if (isCapturing)
                    {
                        MethodInfo? registerCoverage = defaultMc.GetMethod("RegisterCoverage", staticAll);
                        if (registerCoverage is not null)
                        {
                            foreach (int id in coveredIds)
                            {
                                registerCoverage.Invoke(null, [id]);
                            }
                        }

                        return;
                    }
                }
            }
        }

        MethodInfo? tryRead = defaultMc.GetMethod("TryReadMutantFromFile", staticAll);
        if (tryRead is not null)
        {
            object?[] readArgs = [0];
            if ((bool)(tryRead.Invoke(null, readArgs) ?? false))
            {
                int activeId = (int)readArgs[0]!;
                if (activeId >= 0 && s_staticInitializerMutantIds is not null && !s_staticInitializerMutantIds.Contains(activeId))
                {
                    return;
                }
            }
        }

        VerifyCoreStaticInitializersInCollectibleContext(captureCoverage: false, out _);
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Test-only collectible ALC static constructor probe.")]
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Test-only collectible ALC static constructor probe.")]
    private static void VerifyCoreStaticInitializersInCollectibleContext(bool captureCoverage, out HashSet<int> coveredIds)
    {
        coveredIds = [];
        const BindingFlags staticNonPublic = BindingFlags.NonPublic | BindingFlags.Static;
        const BindingFlags staticAll = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

        var alc = new AssemblyLoadContext("CoreStaticCctorProbe", isCollectible: true);
        alc.Resolving += static (_, name) =>
            AssemblyLoadContext.Default.Assemblies.FirstOrDefault(a => string.Equals(a.GetName().Name, name.Name, StringComparison.Ordinal));

        try
        {
            using var ms = new MemoryStream(s_coreAssemblyBytes, writable: false);
            Assembly asm = alc.LoadFromStream(ms);
            Type? alcMc = asm.GetTypes().FirstOrDefault(static t => string.Equals(t.Name, "MutantControl", StringComparison.Ordinal));

            if (captureCoverage && alcMc is not null)
            {
                alcMc.GetField("CaptureCoverage", staticAll)?.SetValue(null, true);
            }

            // 1. CurrencyCode static catalog & packed table
            Type alcCurrency = asm.GetType(typeof(CurrencyCode).FullName!)!;
            var baseIsoCodes = (string[])typeof(CurrencyCode).GetField("s_iso4217Codes", staticNonPublic)!.GetValue(null)!;
            var alcIsoCodes = (string[])alcCurrency.GetField("s_iso4217Codes", staticNonPublic)!.GetValue(null)!;
            alcIsoCodes.SequenceEqual(baseIsoCodes, StringComparer.Ordinal).Should().BeTrue();

            var basePackedCodes = (int[])typeof(CurrencyCode).GetField("s_packedCodes", staticNonPublic)!.GetValue(null)!;
            var alcPackedCodes = (int[])alcCurrency.GetField("s_packedCodes", staticNonPublic)!.GetValue(null)!;
            alcPackedCodes.SequenceEqual(basePackedCodes).Should().BeTrue();

            // 2. SwiftBic static packed country table
            Type alcSwift = asm.GetType(typeof(SwiftBic).FullName!)!;
            var baseSwiftPacked = (ushort[])typeof(SwiftBic).GetField("s_iso3166Alpha2Packed", staticNonPublic)!.GetValue(null)!;
            var alcSwiftPacked = (ushort[])alcSwift.GetField("s_iso3166Alpha2Packed", staticNonPublic)!.GetValue(null)!;
            alcSwiftPacked.SequenceEqual(baseSwiftPacked).Should().BeTrue();

            // 3. SpanishMoneyInWords static literal tables
            Type alcWords = asm.GetType(typeof(SpanishMoneyInWords).FullName!)!;
            foreach (string fieldName in new[] { "Units", "Tens", "Hundreds" })
            {
                var baseArr = (string[])typeof(SpanishMoneyInWords).GetField(fieldName, staticNonPublic)!.GetValue(null)!;
                var alcArr = (string[])alcWords.GetField(fieldName, staticNonPublic)!.GetValue(null)!;
                alcArr.SequenceEqual(baseArr, StringComparer.Ordinal).Should().BeTrue();
            }

            // 4. Money static powers of 10
            Type alcMoney = asm.GetType(typeof(Money).FullName!)!;
            var basePowers = (decimal[])typeof(Money).GetField("s_powersOf10", staticNonPublic)!.GetValue(null)!;
            var alcPowers = (decimal[])alcMoney.GetField("s_powersOf10", staticNonPublic)!.GetValue(null)!;
            alcPowers.SequenceEqual(basePowers).Should().BeTrue();

            // 5. VehicleVin model year codes
            Type alcVin = asm.GetType(typeof(VehicleVin).FullName!)!;
            MethodInfo alcVinReconstitute = alcVin.GetMethod("Reconstitute", staticNonPublic)!;
            PropertyInfo alcVinYear = alcVin.GetProperty(nameof(VehicleVin.ModelYear))!;
            foreach (char ch in "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789")
            {
                string sampleVin = $"1HGCM8263{ch}A004352";
                int expectedYear = VehicleVin.Reconstitute(sampleVin).ModelYear;
                int actualYear = (int)alcVinYear.GetValue(alcVinReconstitute.Invoke(null, [sampleVin]))!;
                actualYear.Should().Be(expectedYear);
            }

            // 6. IsoCountry 249-entry catalog, fast lookup tables, and Spanish/English aliases
            Type alcIso = asm.GetType(typeof(IsoCountry).FullName!)!;
            var alcAll = ((System.Collections.IEnumerable)alcIso.GetProperty(nameof(IsoCountry.All))!.GetValue(null)!).Cast<object>().ToArray();
            alcAll.Length.Should().Be(IsoCountry.All.Count);

            PropertyInfo pA2 = alcIso.GetProperty(nameof(IsoCountry.Alpha2))!;
            PropertyInfo pA3 = alcIso.GetProperty(nameof(IsoCountry.Alpha3))!;
            PropertyInfo pNum = alcIso.GetProperty(nameof(IsoCountry.NumericCode))!;
            PropertyInfo pDgii = alcIso.GetProperty(nameof(IsoCountry.DgiiCode))!;
            PropertyInfo pEng = alcIso.GetProperty(nameof(IsoCountry.EnglishName))!;
            PropertyInfo pEsp = alcIso.GetProperty(nameof(IsoCountry.SpanishName))!;
            PropertyInfo pCall = alcIso.GetProperty(nameof(IsoCountry.CallingCode))!;
            PropertyInfo pCurr = alcIso.GetProperty(nameof(IsoCountry.CurrencyCode))!;
            MethodInfo mFromCode = alcIso.GetMethod(nameof(IsoCountry.FromCode), [typeof(string)])!;
            MethodInfo mTryAlpha2 = alcIso.GetMethod(nameof(IsoCountry.TryGetByAlpha2), [typeof(string), alcIso.MakeByRefType()])!;
            MethodInfo mTryDgii = alcIso.GetMethod(nameof(IsoCountry.TryGetByDgiiCode), [typeof(string), alcIso.MakeByRefType()])!;
            MethodInfo mTryName = alcIso.GetMethod(nameof(IsoCountry.TryGetByName), [typeof(string), alcIso.MakeByRefType()])!;

            for (int i = 0; i < alcAll.Length; i++)
            {
                IsoCountry expected = IsoCountry.All[i];
                object actual = alcAll[i];

                ((string)pA2.GetValue(actual)!).Should().Be(expected.Alpha2);
                ((string)pA3.GetValue(actual)!).Should().Be(expected.Alpha3);
                ((string)pNum.GetValue(actual)!).Should().Be(expected.NumericCode);
                ((string)pDgii.GetValue(actual)!).Should().Be(expected.DgiiCode);
                ((string)pEng.GetValue(actual)!).Should().Be(expected.EnglishName);
                ((string)pEsp.GetValue(actual)!).Should().Be(expected.SpanishName);
                ((string)pCall.GetValue(actual)!).Should().Be(expected.CallingCode);
                ((string)pCurr.GetValue(actual)!).Should().Be(expected.CurrencyCode);

                object?[] outArgs = [expected.Alpha2.ToLowerInvariant(), null];
                ((bool)mTryAlpha2.Invoke(null, outArgs)!).Should().BeTrue();
                ReferenceEquals(outArgs[1], actual).Should().BeTrue();

                object?[] dgiiArgs = [expected.DgiiCode, null];
                ((bool)mTryDgii.Invoke(null, dgiiArgs)!).Should().BeTrue();
                dgiiArgs[1].Should().NotBeNull();

                object fromA3 = mFromCode.Invoke(null, [expected.Alpha3])!;
                ((bool)fromA3.GetType().GetProperty("IsSuccess")!.GetValue(fromA3)!).Should().BeTrue();
                object fromEng = mFromCode.Invoke(null, [expected.EnglishName])!;
                ((bool)fromEng.GetType().GetProperty("IsSuccess")!.GetValue(fromEng)!).Should().BeTrue();
                object fromEsp = mFromCode.Invoke(null, [expected.SpanishName])!;
                ((bool)fromEsp.GetType().GetProperty("IsSuccess")!.GetValue(fromEsp)!).Should().BeTrue();
            }

            string[] aliases =
            [
                "Estados Unidos de America", "Estados Unidos de América", "USA",
                "Espana", "Mexico", "Panama", "Peru", "Haiti", "Canada", "Japon", "Belgica", "Paises Bajos"
            ];
            foreach (string alias in aliases)
            {
                IsoCountry.TryGetByName(alias, out IsoCountry? expectedAlias).Should().BeTrue();
                object?[] aliasArgs = [alias, null];
                ((bool)mTryName.Invoke(null, aliasArgs)!).Should().BeTrue();
                ((string)pA2.GetValue(aliasArgs[1]!)!).Should().Be(expectedAlias!.Alpha2);
            }

            // 7. Remaining domain static properties (HierarchyPath, Percentage, DiscountRate, TaxRate, CurrencyLiteralProfile)
            Type alcHierarchy = asm.GetType(typeof(HierarchyPath).FullName!)!;
            object alcRoot = alcHierarchy.GetProperty(nameof(HierarchyPath.RootConstant))!.GetValue(null)!;
            ((int)alcHierarchy.GetProperty(nameof(HierarchyPath.Depth))!.GetValue(alcRoot)!).Should().Be(0);

            foreach (Type srcType in new[] { typeof(Percentage), typeof(DiscountRate), typeof(TaxRate), typeof(CurrencyLiteralProfile) })
            {
                Type alcType = asm.GetType(srcType.FullName!)!;
                RuntimeHelpers.RunClassConstructor(alcType.TypeHandle);
                foreach (PropertyInfo baseProp in srcType.GetProperties(BindingFlags.Public | BindingFlags.Static))
                {
                    PropertyInfo alcProp = alcType.GetProperty(baseProp.Name, BindingFlags.Public | BindingFlags.Static)!;
                    string? baseStr = baseProp.GetValue(null)?.ToString();
                    string? alcStr = alcProp.GetValue(null)?.ToString();
                    alcStr.Should().Be(baseStr);
                }
            }

            if (captureCoverage && alcMc is not null)
            {
                MethodInfo? getCov = alcMc.GetMethod("GetCoverageData", staticAll);
                if (getCov?.Invoke(null, null) is IList<int>[] lists)
                {
                    foreach (IList<int>? list in lists)
                    {
                        if (list is not null)
                        {
                            foreach (int id in list)
                            {
                                coveredIds.Add(id);
                            }
                        }
                    }
                }
            }
        }
        finally
        {
            alc.Unload();
        }
    }
}
