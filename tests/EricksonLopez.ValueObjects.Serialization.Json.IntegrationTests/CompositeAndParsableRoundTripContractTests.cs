// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using AwesomeAssertions;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Fiscal.Argentina;
using EricksonLopez.ValueObjects.Fiscal.Chile;
using EricksonLopez.ValueObjects.Fiscal.Colombia;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;
using EricksonLopez.ValueObjects.Fiscal.Mexico;
using EricksonLopez.ValueObjects.Fiscal.Peru;
using EricksonLopez.ValueObjects.Serialization.Json;
using Xunit;

namespace EricksonLopez.ValueObjects.Serialization.Json.IntegrationTests;

public sealed class CompositeAndParsableRoundTripContractTests
{
    private readonly JsonSerializerOptions _options;

    public CompositeAndParsableRoundTripContractTests()
    {
        _options = new JsonSerializerOptions();
        _options.Converters.Add(new ValueObjectJsonConverterFactory());
    }

    [Fact]
    public void Address_RoundTrip_WithPostalCode_Succeeds()
    {
        var country = Country.Create("US").Value;
        var postal = PostalCode.Create("10001").Value;
        var address = Address.Create("350 5th Ave", "New York", "NY", country, postal).Value;

        string json = JsonSerializer.Serialize(address, _options);
        json.Should().Contain("\"street\":\"350 5th Ave\"");
        json.Should().Contain("\"city\":\"New York\"");
        json.Should().Contain("\"province\":\"NY\"");
        json.Should().Contain("\"country\":\"US\"");
        json.Should().Contain("\"postalCode\":\"10001\"");

        var deserialized = JsonSerializer.Deserialize<Address>(json, _options);
        deserialized.Should().NotBeNull();
        deserialized!.Street.Should().Be("350 5th Ave");
        deserialized.City.Should().Be("New York");
        deserialized.Province.Should().Be("NY");
        deserialized.Country.Should().Be(country);
        deserialized.PostalCode.Should().Be(postal);
        deserialized.Should().Be(address);
    }

    [Fact]
    public void Address_RoundTrip_WithoutPostalCode_Succeeds()
    {
        var country = Country.Create("DO").Value;
        var address = Address.Create("Av. Winston Churchill #1099", "Santo Domingo", "Distrito Nacional", country).Value;

        string json = JsonSerializer.Serialize(address, _options);
        var deserialized = JsonSerializer.Deserialize<Address>(json, _options);

        deserialized.Should().NotBeNull();
        deserialized!.PostalCode.Should().BeNull();
        deserialized.Should().Be(address);
    }

    [Fact]
    public void Address_InvalidJsonPayload_ThrowsJsonException()
    {
        // Missing required fields
        string emptyJson = "{}";
        Action actEmpty = () => JsonSerializer.Deserialize<Address>(emptyJson, _options);
        actEmpty.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        string missingCountry = "{\"street\":\"123 Main St\",\"city\":\"City\",\"province\":\"Prov\"}";
        Action actMissing = () => JsonSerializer.Deserialize<Address>(missingCountry, _options);
        actMissing.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void FullName_RoundTrip_WithMiddleName_Succeeds()
    {
        var first = FirstName.Create("Erickson").Value;
        var middle = MiddleName.Create("Alexander").Value;
        var last = LastName.Create("Lopez").Value;
        var fullName = FullName.Create(first, last, middle).Value;

        string json = JsonSerializer.Serialize(fullName, _options);
        json.Should().Contain("\"firstName\":\"Erickson\"");
        json.Should().Contain("\"middleName\":\"Alexander\"");
        json.Should().Contain("\"lastName\":\"Lopez\"");

        var deserialized = JsonSerializer.Deserialize<FullName>(json, _options);
        deserialized.Should().NotBeNull();
        deserialized!.FirstName.Should().Be(first);
        deserialized.MiddleName.Should().Be(middle);
        deserialized.LastName.Should().Be(last);
        deserialized.Should().Be(fullName);
    }

    [Fact]
    public void FullName_RoundTrip_WithoutMiddleName_Succeeds()
    {
        var first = FirstName.Create("John").Value;
        var last = LastName.Create("Doe").Value;
        var fullName = FullName.Create(first, last).Value;

        string json = JsonSerializer.Serialize(fullName, _options);
        var deserialized = JsonSerializer.Deserialize<FullName>(json, _options);

        deserialized.Should().NotBeNull();
        deserialized!.MiddleName.Should().BeNull();
        deserialized.Should().Be(fullName);
    }

    [Fact]
    public void FullName_InvalidJsonPayload_ThrowsJsonException()
    {
        string emptyJson = "{}";
        Action actEmpty = () => JsonSerializer.Deserialize<FullName>(emptyJson, _options);
        actEmpty.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        string missingLast = "{\"firstName\":\"John\"}";
        Action actMissing = () => JsonSerializer.Deserialize<FullName>(missingLast, _options);
        actMissing.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void ExchangeRate_RoundTrip_Succeeds()
    {
        var rate = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.EUR, 0.85m).Value;

        string json = JsonSerializer.Serialize(rate, _options);
        json.Should().Contain("\"fromCurrency\":\"USD\"");
        json.Should().Contain("\"toCurrency\":\"EUR\"");
        json.Should().Contain("\"rate\":0.85");

        var deserialized = JsonSerializer.Deserialize<ExchangeRate>(json, _options);
        deserialized.FromCurrency.Should().Be(CurrencyCode.USD);
        deserialized.ToCurrency.Should().Be(CurrencyCode.EUR);
        deserialized.Rate.Should().Be(0.85m);
        deserialized.Should().Be(rate);
    }

    [Fact]
    public void ExchangeRate_InvalidJsonPayload_ThrowsJsonException()
    {
        string emptyJson = "{}";
        Action actEmpty = () => JsonSerializer.Deserialize<ExchangeRate>(emptyJson, _options);
        actEmpty.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        string negativeRate = "{\"fromCurrency\":\"USD\",\"toCurrency\":\"EUR\",\"rate\":-1}";
        Action actNegative = () => JsonSerializer.Deserialize<ExchangeRate>(negativeRate, _options);
        actNegative.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        string sameCurrency = "{\"fromCurrency\":\"USD\",\"toCurrency\":\"USD\",\"rate\":1}";
        Action actSame = () => JsonSerializer.Deserialize<ExchangeRate>(sameCurrency, _options);
        actSame.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void EcfType_RoundTrip_Succeeds()
    {
        var ecf = EcfType.ElectronicCreditFiscal;

        string json = JsonSerializer.Serialize(ecf, _options);
        json.Should().Be("\"31\"");

        var deserialized = JsonSerializer.Deserialize<EcfType>(json, _options);
        deserialized.Should().Be(ecf);
    }

    [Fact]
    public void EcfType_InvalidCode_ThrowsJsonException()
    {
        string invalidJson = "\"999\"";
        Action act = () => JsonSerializer.Deserialize<EcfType>(invalidJson, _options);
        act.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void NcfType_RoundTrip_Succeeds()
    {
        var ncf = NcfType.CreditFiscal;

        string json = JsonSerializer.Serialize(ncf, _options);
        json.Should().Be("\"01\"");

        var deserialized = JsonSerializer.Deserialize<NcfType>(json, _options);
        deserialized.Should().Be(ncf);
    }

    [Fact]
    public void TaxpayerId_RoundTrip_Rnc_And_Cedula_Succeeds()
    {
        var rnc = TaxpayerId.Create("101000015").Value;
        string jsonRnc = JsonSerializer.Serialize(rnc, _options);
        var desRnc = JsonSerializer.Deserialize<TaxpayerId>(jsonRnc, _options);
        desRnc.Should().Be(rnc);

        var cedula = TaxpayerId.Create("00112345673").Value;
        string jsonCed = JsonSerializer.Serialize(cedula, _options);
        var desCed = JsonSerializer.Deserialize<TaxpayerId>(jsonCed, _options);
        desCed.Should().Be(cedula);
    }

    [Fact]
    public void FiscalPeriod_RoundTrip_Succeeds()
    {
        var period = FiscalPeriod.Create(2026, 12).Value;

        string json = JsonSerializer.Serialize(period, _options);
        json.Should().Be("\"202612\"");

        var deserialized = JsonSerializer.Deserialize<FiscalPeriod>(json, _options);
        deserialized.Should().Be(period);
    }

    [Fact]
    public void NcfExpirationDate_RoundTrip_Succeeds()
    {
        var exp = NcfExpirationDate.Create(new DateOnly(2026, 12, 31)).Value;

        string json = JsonSerializer.Serialize(exp, _options);
        var deserialized = JsonSerializer.Deserialize<NcfExpirationDate>(json, _options);
        deserialized.Should().Be(exp);
    }

    [Fact]
    public void AuthorizationRange_RoundTrip_Succeeds()
    {
        var range = AuthorizationRange.Create(1, 500).Value;

        string json = JsonSerializer.Serialize(range, _options);
        json.Should().Be("\"[1..500]\"");

        var deserialized = JsonSerializer.Deserialize<AuthorizationRange>(json, _options);
        deserialized.Should().Be(range);
    }

    [Fact]
    public void StructValueObjects_EmptyJson_ThrowsJsonException()
    {
        // Enforce strict invariant validation: {} cannot deserialize into uninitialized structs
        string emptyJson = "{}";

        Action actExchangeRate = () => JsonSerializer.Deserialize<ExchangeRate>(emptyJson, _options);
        actExchangeRate.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        Action actFiscalPeriod = () => JsonSerializer.Deserialize<FiscalPeriod>(emptyJson, _options);
        actFiscalPeriod.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        Action actNcfExpirationDate = () => JsonSerializer.Deserialize<NcfExpirationDate>(emptyJson, _options);
        actNcfExpirationDate.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        Action actAuthorizationRange = () => JsonSerializer.Deserialize<AuthorizationRange>(emptyJson, _options);
        actAuthorizationRange.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        Action actDocumentReference = () => JsonSerializer.Deserialize<DocumentReference>(emptyJson, _options);
        actDocumentReference.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        Action actEcfInformationalSubtotal = () => JsonSerializer.Deserialize<EcfInformationalSubtotal>(emptyJson, _options);
        actEcfInformationalSubtotal.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void Cae_JsonRoundTrip_PreservesExactExpirationDate()
    {
        var exp = new DateOnly(2026, 12, 31);
        var cae = Cae.Create("12345678901234", exp).Value;

        string json = JsonSerializer.Serialize(cae, _options);
        json.Should().Be("\"12345678901234 (Vto: 2026-12-31)\"");

        var deserialized = JsonSerializer.Deserialize<Cae>(json, _options);
        deserialized.Code.Should().Be("12345678901234");
        deserialized.ExpirationDate.Should().Be(exp);
        deserialized.Should().Be(cae);
    }

    [Fact]
    public void CatalogTypes_JsonRoundTrip_SucceedsAcrossAll10Catalogs()
    {
        // 1. AffectationTypeCode
        var aff = AffectationTypeCode.TaxedOnerous;
        JsonSerializer.Deserialize<AffectationTypeCode>(JsonSerializer.Serialize(aff, _options), _options).Should().Be(aff);

        // 2. CpeTypeCode
        var cpe = CpeTypeCode.Invoice;
        JsonSerializer.Deserialize<CpeTypeCode>(JsonSerializer.Serialize(cpe, _options), _options).Should().Be(cpe);

        // 3. RejectionReasonCode
        var rej = RejectionReasonCode.Inconsistencies;
        JsonSerializer.Deserialize<RejectionReasonCode>(JsonSerializer.Serialize(rej, _options), _options).Should().Be(rej);

        // 4. TaxTypeCode
        var tax = TaxTypeCode.Iva;
        JsonSerializer.Deserialize<TaxTypeCode>(JsonSerializer.Serialize(tax, _options), _options).Should().Be(tax);

        // 5. CfdiUsageCode
        var cfdi = CfdiUsageCode.GoodsAcquisition;
        JsonSerializer.Deserialize<CfdiUsageCode>(JsonSerializer.Serialize(cfdi, _options), _options).Should().Be(cfdi);

        // 6. PaymentFormCode
        var pay = PaymentFormCode.Cash;
        JsonSerializer.Deserialize<PaymentFormCode>(JsonSerializer.Serialize(pay, _options), _options).Should().Be(pay);

        // 7. TaxRegimeCode
        var reg = TaxRegimeCode.GeneralLegalEntities;
        JsonSerializer.Deserialize<TaxRegimeCode>(JsonSerializer.Serialize(reg, _options), _options).Should().Be(reg);

        // 8. JurisdictionCode
        var jur = JurisdictionCode.Caba;
        JsonSerializer.Deserialize<JurisdictionCode>(JsonSerializer.Serialize(jur, _options), _options).Should().Be(jur);

        // 9. VoucherType
        var vch = VoucherType.InvoiceA;
        JsonSerializer.Deserialize<VoucherType>(JsonSerializer.Serialize(vch, _options), _options).Should().Be(vch);

        // 10. DteTypeCode
        var dte = DteTypeCode.ElectronicInvoice;
        JsonSerializer.Deserialize<DteTypeCode>(JsonSerializer.Serialize(dte, _options), _options).Should().Be(dte);
    }

    [Fact]
    public void EdgeCases_NullTokens_InvalidTokens_UnknownProperties_SerializingNull()
    {
        // 1. Deserializing "null" for reference types
        JsonSerializer.Deserialize<Address>("null", _options).Should().BeNull();
        JsonSerializer.Deserialize<FullName>("null", _options).Should().BeNull();
        JsonSerializer.Deserialize<TaxpayerId>("null", _options).Should().BeNull();

        // 2. Deserializing invalid token types (numbers when objects expected)
        Action actAddress = () => JsonSerializer.Deserialize<Address>("123", _options);
        actAddress.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        Action actFullName = () => JsonSerializer.Deserialize<FullName>("123", _options);
        actFullName.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        Action actRate = () => JsonSerializer.Deserialize<ExchangeRate>("123", _options);
        actRate.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // 3. Deserializing payloads with unknown properties (reader.Skip)
        var addrWithExtra = JsonSerializer.Deserialize<Address>(
            "{\"street\":\"Av. Winston Churchill\",\"city\":\"Santo Domingo\",\"province\":\"DN\",\"country\":\"DO\",\"extraField\":42}",
            _options);
        addrWithExtra.Should().NotBeNull();
        addrWithExtra!.Street.Should().Be("Av. Winston Churchill");

        var rateWithExtra = JsonSerializer.Deserialize<ExchangeRate>(
            "{\"fromCurrency\":\"USD\",\"toCurrency\":\"EUR\",\"rate\":0.85,\"extraMeta\":\"info\"}",
            _options);
        rateWithExtra.IsInitialized.Should().BeTrue();
        rateWithExtra.Rate.Should().Be(0.85m);

        var nameWithExtra = JsonSerializer.Deserialize<FullName>(
            "{\"firstName\":\"John\",\"lastName\":\"Doe\",\"unexpected\":true}",
            _options);
        nameWithExtra.Should().NotBeNull();
        nameWithExtra!.FirstName.Value.Should().Be("John");

        // 4. Missing required property validation
        Action actMissingCountry = () => JsonSerializer.Deserialize<Address>("{\"street\":\"Main\",\"city\":\"City\",\"province\":\"Prov\"}", _options);
        actMissingCountry.Should().Throw<JsonException>().WithMessage("*country*");

        Action actInvalidRateCur = () => JsonSerializer.Deserialize<ExchangeRate>("{\"fromCurrency\":\"INVALID\",\"toCurrency\":\"EUR\",\"rate\":1}", _options);
        actInvalidRateCur.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        Action actZeroRate = () => JsonSerializer.Deserialize<ExchangeRate>("{\"fromCurrency\":\"USD\",\"toCurrency\":\"EUR\",\"rate\":0}", _options);
        actZeroRate.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // 5. Serializing null values
        JsonSerializer.Serialize((Address?)null, _options).Should().Be("null");
        JsonSerializer.Serialize((FullName?)null, _options).Should().Be("null");
        JsonSerializer.Serialize((TaxpayerId?)null, _options).Should().Be("null");
    }

    [Fact]
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Test suite reflecting over loaded types.")]
    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Test suite reflecting over loaded types.")]
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Test suite reflecting over loaded types.")]
    public void AutomatedReflection_IParsableValueObjects_RoundTrip_Test()
    {
        // Discover all IParsable<T> Value Objects in our ecosystem assemblies
        var assemblies = new[]
        {
            typeof(Email).Assembly,
            typeof(EcfType).Assembly,
            typeof(Cae).Assembly,
            typeof(DteTypeCode).Assembly,
            typeof(TaxTypeCode).Assembly,
            typeof(CfdiUsageCode).Assembly,
            typeof(AffectationTypeCode).Assembly
        };

        int totalParsableTypesCount = 0;
        int verifiedCount = 0;

        foreach (var assembly in assemblies)
        {
            var publicTypes = assembly.GetExportedTypes();

            foreach (var type in publicTypes)
            {
                if (type.IsAbstract || type.IsInterface) continue;

                var parsableInterface = type.GetInterfaces().FirstOrDefault(i =>
                    i.IsGenericType &&
                    (i.GetGenericTypeDefinition() == typeof(IParsable<>) || i.GetGenericTypeDefinition() == typeof(ISpanParsable<>)) &&
                    i.GetGenericArguments()[0] == type);

                if (parsableInterface == null) continue;

                totalParsableTypesCount++;

                // Obtain an instance of this type to test
                var sampleInstance = GetSampleInstance(type);
                sampleInstance.Should().NotBeNull($"Sample instance must be provided for IParsable type '{type.FullName}'. Do not silently bypass types.");

                // 1. Test T.Parse(x.ToString(), CultureInfo.InvariantCulture) == x
                string str = sampleInstance!.ToString()!;
                str.Should().NotBeNullOrEmpty($"ToString() for {type.Name} must not be null/empty.");

                var parseMethod = type.GetMethod("Parse", BindingFlags.Public | BindingFlags.Static, new[] { typeof(string), typeof(IFormatProvider) });
                if (parseMethod != null)
                {
                    object? parsed = parseMethod.Invoke(null, new object?[] { str, CultureInfo.InvariantCulture });
                    parsed.Should().Be(sampleInstance, $"T.Parse(x.ToString()) for {type.Name} must equal original instance.");
                }

                // 2. Test JsonSerializer round-trip
                string json = JsonSerializer.Serialize(sampleInstance, type, _options);
                object? jsonParsed = JsonSerializer.Deserialize(json, type, _options);
                jsonParsed.Should().Be(sampleInstance, $"JsonSerializer round-trip for {type.Name} must equal original instance.");

                verifiedCount++;
            }
        }

        totalParsableTypesCount.Should().BeGreaterThanOrEqualTo(65, "Expected at least 65 public IParsable Value Objects across all 7 assemblies.");
        verifiedCount.Should().Be(totalParsableTypesCount, $"All {totalParsableTypesCount} public IParsable Value Objects across all 7 assemblies must be verified.");
    }

    [Fact]
    public void PhysicalDimensions_And_CountryCode_JsonRoundTrip_Succeeds()
    {
        var weight = MassWeight.Create(2.5m, WeightUnit.Kilogram).Value;
        var dims = PhysicalDimensions.Create(40m, 30m, 20m, DimensionUnit.Centimeter, weight).Value;

        string json = JsonSerializer.Serialize(dims, _options);
        var roundTripped = JsonSerializer.Deserialize<PhysicalDimensions>(json, _options);
        roundTripped.Should().Be(dims);

        var doCode = CountryCode.Create("214").Value;
        doCode.Alpha2.Should().Be("DO");
        string codeJson = JsonSerializer.Serialize(doCode, _options);
        codeJson.Should().Be("\"DO\"");
        JsonSerializer.Deserialize<CountryCode>(codeJson, _options).Should().Be(CountryCode.DO);
    }

    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Test suite reflecting over loaded types.")]
    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Test suite reflecting over loaded types.")]
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Test suite reflecting over loaded types.")]
    private static object? GetSampleInstance(Type type)
    {
        if (type == typeof(SecurityCode)) return SecurityCode.Create("Ab+9/=").Value;

        // 1. Look for public static properties returning an initialized sample instance of the type
        var isInitProp = type.GetProperty("IsInitialized", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        foreach (var staticProp in type.GetProperties(BindingFlags.Public | BindingFlags.Static)
            .Where(p => p.PropertyType == type && p.Name is not ("Empty" or "Default")))
        {
            var val = staticProp.GetValue(null);
            if (val != null && (isInitProp == null || (bool)isInitProp.GetValue(val)!))
            {
                return val;
            }
        }

        // 2. Look for public static fields returning an initialized sample instance of the type
        foreach (var staticField in type.GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.FieldType == type && f.Name is not ("Empty" or "Default")))
        {
            var val = staticField.GetValue(null);
            if (val != null && (isInitProp == null || (bool)isInitProp.GetValue(val)!))
            {
                return val;
            }
        }

        // 3. Known factory patterns or default samples
        // EricksonLopez.ValueObjects (Common)
        if (type == typeof(Email)) return Email.Create("test@example.com").Value;
        if (type == typeof(PhoneNumber)) return PhoneNumber.Create("+18095550100").Value;
        if (type == typeof(PostalCode)) return PostalCode.Create("10101").Value;
        if (type == typeof(CurrencyCode)) return CurrencyCode.USD;
        if (type == typeof(CountryCode)) return CountryCode.DO;
        if (type == typeof(DiscountRate)) return DiscountRate.Create(15m).Value;
        if (type == typeof(TaxRate)) return TaxRate.Create(18m).Value;
        if (type == typeof(Percentage)) return Percentage.Create(25m).Value;
        if (type == typeof(Quantity)) return Quantity.Create(5).Value;
        if (type == typeof(DecimalQuantity)) return DecimalQuantity.Create(2.5m).Value;
        if (type == typeof(ExchangeRate)) return ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 59.25m).Value;
        if (type == typeof(MassWeight)) return MassWeight.Create(12.5m, WeightUnit.Kilogram).Value;
        if (type == typeof(PhysicalDimensions)) return PhysicalDimensions.Create(40m, 30m, 20m, DimensionUnit.Centimeter).Value;
        if (type == typeof(UnitConversionFactor)) return UnitConversionFactor.Create(12m, 1m).Value;
        if (type == typeof(WebsiteUrl)) return WebsiteUrl.Create("https://ericksonlopez.dev/docs").Value;
        if (type == typeof(Money)) return Money.Create(100.50m, CurrencyCode.USD).Value;
        if (type == typeof(BusinessDate)) return BusinessDate.Create(new DateOnly(2026, 10, 31)).Value;
        if (type == typeof(DateRange)) return DateRange.Create(new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31)).Value;
        if (type == typeof(TimeRange)) return TimeRange.Create(new TimeOnly(9, 0), new TimeOnly(17, 0)).Value;
        if (type == typeof(GeoCoordinate)) return GeoCoordinate.Create(18.4861, -69.9312).Value;

        // EricksonLopez.ValueObjects.Fiscal.DominicanRepublic
        if (type == typeof(Cedula)) return Cedula.Create("00112345673").Value;
        if (type == typeof(Rnc)) return Rnc.Create("131880738").Value;
        if (type == typeof(RncStruct)) return RncStruct.Create("131880738").Value;
        if (type == typeof(Ncf)) return Ncf.Create("B0100000001").Value;
        if (type == typeof(ElectronicNcf)) return ElectronicNcf.Create("E310000000001").Value;
        if (type == typeof(EncfStruct)) return EncfStruct.Create("E310000000001").Value;
        if (type == typeof(Nss)) return Nss.Create("123456782").Value;
        if (type == typeof(ProvinceMunicipality)) return ProvinceMunicipality.Create("01001").Value;
        if (type == typeof(FiscalPeriod)) return FiscalPeriod.Create(2026, 12).Value;
        if (type == typeof(NcfExpirationDate)) return NcfExpirationDate.Create(new DateOnly(2026, 12, 31)).Value;
        if (type == typeof(AuthorizationRange)) return AuthorizationRange.Create(1, 500).Value;
        if (type == typeof(TaxpayerId)) return TaxpayerId.Create("101000015").Value;

        // EricksonLopez.ValueObjects.Fiscal.Argentina
        if (type == typeof(Cae)) return Cae.Create("12345678901234", new DateOnly(2026, 12, 31)).Value;
        if (type == typeof(Caea)) return Caea.Create("12345678901234", new DateOnly(2026, 12, 31)).Value;
        if (type == typeof(Cai)) return Cai.Create("12345678901234", new DateOnly(2026, 12, 31)).Value;
        if (type == typeof(Cbu)) return Cbu.Create("0720000700000001234565").Value;
        if (type == typeof(Cdi)) return Cdi.Create("87-12345678-3").Value;
        if (type == typeof(Cuil)) return Cuil.Create("20-12345678-6").Value;
        if (type == typeof(Cuit)) return Cuit.Create("20-12345678-6").Value;
        if (type == typeof(Cvu)) return Cvu.Create("0000001700000001234565").Value;
        if (type == typeof(PointOfSale)) return PointOfSale.Create(1).Value;
        if (type == typeof(VoucherNumber)) return VoucherNumber.Create(1).Value;

        // EricksonLopez.ValueObjects.Fiscal.Chile
        if (type == typeof(FiscalFolio)) return FiscalFolio.Create(12345678).Value;
        if (type == typeof(Rut)) return Rut.Create("12.345.678-5").Value;
        if (type == typeof(EricksonLopez.ValueObjects.Fiscal.Chile.WithholdingRate)) return EricksonLopez.ValueObjects.Fiscal.Chile.WithholdingRate.Create(10m).Value;
        if (type == typeof(EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.WithholdingRate)) return EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.WithholdingRate.Create(10m).Value;

        // EricksonLopez.ValueObjects.Fiscal.Colombia
        if (type == typeof(CiiuCode)) return CiiuCode.Create("6201").Value;
        if (type == typeof(Cude)) return Cude.Create(new string('a', 96)).Value;
        if (type == typeof(Cufe)) return Cufe.Create(new string('a', 96)).Value;
        if (type == typeof(Cune)) return Cune.Create(new string('a', 96)).Value;
        if (type == typeof(DaneMunicipalityCode)) return DaneMunicipalityCode.Create("11001").Value;
        if (type == typeof(Nit)) return Nit.Create(830099999L).Value;

        // EricksonLopez.ValueObjects.Fiscal.Mexico
        if (type == typeof(Curp)) return Curp.Create("GODE561231HDFRRN00").Value;
        if (type == typeof(FiscalUuid)) return FiscalUuid.Create(Guid.Parse("a3bb189e-8bf9-4888-9912-ace4e6543002")).Value;
        if (type == typeof(IdCcp)) return IdCcp.Create("CCCa3bb1-8bf9-4888-9912-ace4e6543002").Value;
        if (type == typeof(PedimentoNumber)) return PedimentoNumber.Create("15  24  3000  5001234").Value;
        if (type == typeof(Rfc)) return Rfc.Create("AAA010101AAA").Value;

        // EricksonLopez.ValueObjects.Fiscal.Peru
        if (type == typeof(CpeIdentifier)) return CpeIdentifier.Parse("01-F001-00000001", CultureInfo.InvariantCulture);
        if (type == typeof(DetractionAccount)) return DetractionAccount.Create("00051123456").Value;
        if (type == typeof(Ruc)) return Ruc.Create("20456789014").Value;
        if (type == typeof(SunatProductCode)) return SunatProductCode.Create("10101501").Value;
        if (type == typeof(TaxPeriod)) return TaxPeriod.Create(2026, 10).Value;
        if (type == typeof(UbigeoCode)) return UbigeoCode.Create("150101").Value;

        return null;
    }
}
