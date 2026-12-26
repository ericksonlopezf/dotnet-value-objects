// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using AwesomeAssertions;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects.Commercial;
using EricksonLopez.ValueObjects.Formatting;
using Xunit;

namespace EricksonLopez.ValueObjects.Serialization.Json.IntegrationTests;

[Collection("ValueObjectJsonConverterFactoryCache")]
public sealed class JsonStrykerBoundaryTests
{
    [Fact]
    public void BuiltInAndFactoryConverters_AllErrorPathsAndNamingPolicies_KillsMutants()
    {
        var snakeOpts = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower }
            .AddValueObjectConverters();
        var pascalOpts = new JsonSerializerOptions().AddValueObjectConverters();

        // Address across camel/snake/pascal + missing/invalid fields + unknown skip
        var addr = Address.Create("123 Main St", "Santo Domingo", "DN", Country.Create("DO").Value, PostalCode.Create("10101").Value).Value;
        string snakeAddrJson = JsonSerializer.Serialize(addr, snakeOpts);
        snakeAddrJson.Should().Contain("\"postal_code\"");
        JsonSerializer.Deserialize<Address>(snakeAddrJson, snakeOpts).Should().Be(addr);

        string pascalAddrJson = JsonSerializer.Serialize(addr, pascalOpts);
        JsonSerializer.Deserialize<Address>(pascalAddrJson, pascalOpts).Should().Be(addr);

        var addrNoPostal = Address.Create("123 Main St", "Santo Domingo", "DN", Country.Create("DO").Value, null).Value;
        string noPostalJson = JsonSerializer.Serialize(addrNoPostal, pascalOpts);
        noPostalJson.Should().Contain("\"postalCode\":null");
        JsonSerializer.Deserialize<Address>(noPostalJson, pascalOpts).Should().Be(addrNoPostal);

        string stateAliasAddr = "{\"street\":\"Street 1\",\"city\":\"CityName\",\"state\":\"NY\",\"country\":\"US\",\"extra\":123}";
        JsonSerializer.Deserialize<Address>(stateAliasAddr, pascalOpts)!.Province.Should().Be("NY");

        AssertJsonError<Address>("123", pascalOpts, "Expected StartObject");
        AssertJsonError<Address>("{\"street\":\"Street 1\",\"city\":\"CityName\",\"province\":\"DN\",\"country\":\"\"}", pascalOpts, "requires a 'country'");
        AssertJsonError<Address>("{\"street\":\"Street 1\",\"city\":\"CityName\",\"province\":\"DN\",\"country\":\"1\"}", pascalOpts, "Invalid country code in Address");
        AssertJsonError<Address>("{\"street\":\"Street 1\",\"city\":\"CityName\",\"province\":\"DN\",\"country\":\"US\",\"postalCode\":\"!\"}", pascalOpts, "Invalid postal code in Address");
        AssertJsonError<Address>("{\"street\":\"Street 1\",\"city\":\"CityName\",\"country\":\"US\"}", pascalOpts, "Failed to deserialize Address");

        // PhysicalDimensions across camel/snake/pascal + unit numeric + grossWeight + errors
        var dims = PhysicalDimensions.Create(10m, 20m, 30m, DimensionUnit.Inch, MassWeight.FromKilograms(5m).Value).Value;
        string snakeDims = JsonSerializer.Serialize(dims, snakeOpts);
        snakeDims.Should().Contain("\"gross_weight\"");
        JsonSerializer.Deserialize<PhysicalDimensions>(snakeDims, snakeOpts).Should().Be(dims);
        JsonSerializer.Deserialize<PhysicalDimensions>("{\"length\":1,\"width\":2,\"height\":3,\"unit\":1,\"grossWeight\":null,\"extra\":true}", pascalOpts)
            .Unit.Should().Be(DimensionUnit.Centimeter);

        AssertJsonError<PhysicalDimensions>("null", pascalOpts, "null into PhysicalDimensions");
        AssertJsonError<PhysicalDimensions>("123", pascalOpts, "Expected StartObject");
        AssertJsonError<PhysicalDimensions>("{\"length\":1,\"width\":2}", pascalOpts, "must specify length, width, and height");
        AssertJsonError<PhysicalDimensions>("{\"length\":1,\"width\":2,\"height\":3,\"unit\":999999999999}", pascalOpts, "Int32 range");
        AssertJsonError<PhysicalDimensions>("{\"length\":1,\"width\":2,\"height\":3,\"unit\":true}", pascalOpts, "Expected String or Number");
        AssertJsonError<PhysicalDimensions>("{\"length\":1,\"width\":2,\"height\":3,\"grossWeight\":\"bad\"}", pascalOpts, "Invalid grossWeight");
        AssertJsonError<PhysicalDimensions>("{\"length\":1,\"width\":2,\"height\":3,\"grossWeight\":123}", pascalOpts, "Expected String or Null");

        // ExchangeRate across aliases + snake + errors
        var ex = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 59m).Value;
        string snakeEx = JsonSerializer.Serialize(ex, snakeOpts);
        snakeEx.Should().Contain("\"from_currency\"").And.Contain("\"to_currency\"");
        JsonSerializer.Deserialize<ExchangeRate>(snakeEx, snakeOpts).Should().Be(ex);
        JsonSerializer.Deserialize<ExchangeRate>("{\"source_currency\":\"USD\",\"target_currency\":\"DOP\",\"rate\":59}", snakeOpts).Should().Be(ex);

        AssertJsonError<ExchangeRate>("123", pascalOpts, "Expected StartObject");
        AssertJsonError<ExchangeRate>("{\"toCurrency\":\"DOP\",\"rate\":59}", pascalOpts, "requires a 'fromCurrency'");
        AssertJsonError<ExchangeRate>("{\"fromCurrency\":\"USD\",\"rate\":59}", pascalOpts, "requires a 'toCurrency'");
        AssertJsonError<ExchangeRate>("{\"fromCurrency\":\"USD\",\"toCurrency\":\"DOP\"}", pascalOpts, "requires a 'rate'");
        AssertJsonError<ExchangeRate>("{\"fromCurrency\":\"ZZZ\",\"toCurrency\":\"DOP\",\"rate\":59}", pascalOpts, "Invalid 'fromCurrency'");
        AssertJsonError<ExchangeRate>("{\"fromCurrency\":\"USD\",\"toCurrency\":\"ZZZ\",\"rate\":59}", pascalOpts, "Invalid 'toCurrency'");
        AssertJsonError<ExchangeRate>("{\"fromCurrency\":\"USD\",\"toCurrency\":\"USD\",\"rate\":59}", pascalOpts, "Failed to deserialize ExchangeRate");

        // FullName across snake/pascal/null middleName + errors
        var fn = FullName.Create("Erickson", "Lopez", "J").Value;
        string snakeFn = JsonSerializer.Serialize(fn, snakeOpts);
        snakeFn.Should().Contain("\"first_name\"").And.Contain("\"middle_name\"");
        JsonSerializer.Deserialize<FullName>(snakeFn, snakeOpts).Should().Be(fn);
        var fnNoMid = FullName.Create("Erickson", "Lopez").Value;
        string noMidJson = JsonSerializer.Serialize(fnNoMid, pascalOpts);
        noMidJson.Should().Contain("\"middleName\":null");
        AssertJsonError<FullName>("123", pascalOpts, "Expected StartObject");
        AssertJsonError<FullName>("{\"firstName\":\"\",\"lastName\":\"L\"}", pascalOpts, "Failed to deserialize FullName");

        // Money & CurrencyCode & Range<int> & BusinessDate
        JsonSerializer.Deserialize<Money>("{\"amount\":10,\"currency_code\":\"USD\"}", snakeOpts).Should().Be(Money.USD(10m));
        AssertJsonError<Money>("\"   \"", pascalOpts, "empty or whitespace string");
        AssertJsonError<Money>("\"10\"", pascalOpts, "Cannot parse '10' as Money.");
        AssertJsonError<Money>("{\"currency\":\"USD\"}", pascalOpts, "Money");

        AssertJsonError<CurrencyCode>("null", pascalOpts, "null token");
        AssertJsonError<CurrencyCode>("123", pascalOpts, "Expected string token");
        AssertJsonError<CurrencyCode>("\"   \"", pascalOpts, "empty or whitespace string");
        AssertJsonError<CurrencyCode>("\"ZZZ\"", pascalOpts, "not a recognized ISO 4217");

        var range = Range<int>.Create(1, 5).Value;
        string snakeRange = JsonSerializer.Serialize(range, snakeOpts);
        JsonSerializer.Deserialize<Range<int>>(snakeRange, snakeOpts).Should().Be(range);
        JsonSerializer.Deserialize<Range<int>>("{\"start\":1,\"end\":5,\"extra\":{\"a\":1}}", pascalOpts).Should().Be(range);

        // Date, GeoCoordinate, ContactInfo, TimeRange, DateRange, SingleValueObject errors
        JsonSerializer.Serialize(BusinessDate.Create(new DateOnly(2026, 4, 15)).Value, pascalOpts).Should().Be("\"2026-04-15\"");
        AssertJsonError<Email>("123", pascalOpts, "Expected String token");
        JsonSerializer.Deserialize<CountryCode>("null", pascalOpts).IsInitialized.Should().BeFalse();
        AssertJsonError<CountryCode>("123", pascalOpts, "Expected String token");
        AssertJsonError<CountryCode>("{}", pascalOpts, "empty or invalid JSON object");

        // Factory CanConvert null guard + WeightUnit string formats
        var factory = new ValueObjectJsonConverterFactory();
        Action canConvertNull = () => _ = factory.CanConvert(null!);
        canConvertNull.Should().Throw<ArgumentNullException>();
        factory.CanConvert(typeof(int)).Should().BeFalse();
        factory.CanConvert(typeof(DayOfWeek)).Should().BeFalse();

        // JsonReaderHelper token errors
        AssertJsonError<PhysicalDimensions>("{\"length\":\"not-a-num\",\"width\":2,\"height\":3}", pascalOpts, "Expected Number token");
        AssertJsonError<PhysicalDimensions>("{\"length\":1e50,\"width\":2,\"height\":3}", pascalOpts, "out of decimal range");
        AssertJsonError<Address>("{\"street\":123,\"city\":\"CityName\",\"country\":\"US\"}", pascalOpts, "Expected String token");

        static void AssertJsonError<T>(string json, JsonSerializerOptions opts, string expectedContains)
        {
            Action act = () => _ = JsonSerializer.Deserialize<T>(json, opts);
            act.Should().Throw<JsonException>().Which.Message.Should().Contain(expectedContains);
        }
    }

    [Fact]
    public void Converters_WriterNullAndUninitializedObjectGuards_KillsMutants()
    {
        var opts = new JsonSerializerOptions().AddValueObjectConverters();
        var factory = new ValueObjectJsonConverterFactory();

        var dimsConv = (PhysicalDimensionsJsonConverter)factory.CreateConverter(typeof(PhysicalDimensions), opts)!;
        Action dimsWriterNull = () => dimsConv.Write(null!, PhysicalDimensions.Create(1, 1, 1).Value, opts);
        dimsWriterNull.Should().Throw<ArgumentNullException>();

        var addrConv = (AddressJsonConverter)factory.CreateConverter(typeof(Address), opts)!;
        var validAddr = Address.Create("Street 1", "Santo Domingo", "DN", Country.Create("DO").Value, null).Value;
        Action addrWriterNull = () => addrConv.Write(null!, validAddr, opts);
        addrWriterNull.Should().Throw<ArgumentNullException>();
        using (var ms = new MemoryStream())
        using (var w = new Utf8JsonWriter(ms))
        {
            addrConv.Write(w, null!, opts);
            w.Flush();
            Encoding.UTF8.GetString(ms.ToArray()).Should().Be("null");
        }

        var exConv = (ExchangeRateJsonConverter)factory.CreateConverter(typeof(ExchangeRate), opts)!;
        Action exWriterNull = () => exConv.Write(null!, ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 59m).Value, opts);
        exWriterNull.Should().Throw<ArgumentNullException>();

        var fnConv = (FullNameJsonConverter)factory.CreateConverter(typeof(FullName), opts)!;
        Action fnWriterNull = () => fnConv.Write(null!, FullName.Create("A", "B").Value, opts);
        fnWriterNull.Should().Throw<ArgumentNullException>();
        using (var ms = new MemoryStream())
        using (var w = new Utf8JsonWriter(ms))
        {
            fnConv.Write(w, null!, opts);
            w.Flush();
            Encoding.UTF8.GetString(ms.ToArray()).Should().Be("null");
        }
    }

    [Fact]
    public void BuiltInCompositeConvertersAndDynamicFallbacks_AllNamingPoliciesAndErrors_KillsMutants()
    {
        var camelOpts = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }
            .AddValueObjectConverters();
        var snakeOpts = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower }
            .AddValueObjectConverters();
        var pascalOpts = new JsonSerializerOptions().AddValueObjectConverters();

        // PhysicalDimensions string units + grossWeight null & MassWeight all WeightUnits
        foreach (string unitJson in new[]
        {
            "{\"length\":1,\"width\":2,\"height\":3,\"unit\":\"mm\"}",
            "{\"length\":1,\"width\":2,\"height\":3,\"unit\":\"cm\"}",
            "{\"length\":1,\"width\":2,\"height\":3,\"unit\":\"m\"}",
            "{\"length\":1,\"width\":2,\"height\":3,\"unit\":\"in\"}",
            "{\"length\":1,\"width\":2,\"height\":3,\"unit\":\"ft\"}",
            "{\"length\":1,\"width\":2,\"height\":3,\"unit\":\"Kilometer\"}".Replace("Kilometer", "Meter", StringComparison.Ordinal)
        })
        {
            var pd = JsonSerializer.Deserialize<PhysicalDimensions>(unitJson, pascalOpts);
            pd.IsInitialized.Should().BeTrue();
        }
        AssertJsonError<PhysicalDimensions>("{\"length\":1,\"width\":2,\"height\":3,\"unit\":\"km\"}", pascalOpts, "Unknown DimensionUnit 'km'");

        foreach (WeightUnit wu in Enum.GetValues<WeightUnit>())
        {
            var mw = MassWeight.Create(5m, wu).Value;
            string mwJson = JsonSerializer.Serialize(mw, pascalOpts);
            JsonSerializer.Deserialize<MassWeight>(mwJson, pascalOpts).Should().Be(mw);
        }

        // IsoCountry all input keys + naming policies + errors
        string isoSnake = JsonSerializer.Serialize(IsoCountry.DominicanRepublic, snakeOpts);
        JsonSerializer.Deserialize<IsoCountry>(isoSnake, snakeOpts).Should().Be(IsoCountry.DominicanRepublic);
        string isoCamel = JsonSerializer.Serialize(IsoCountry.DominicanRepublic, camelOpts);
        JsonSerializer.Deserialize<IsoCountry>(isoCamel, camelOpts).Should().Be(IsoCountry.DominicanRepublic);
        JsonSerializer.Deserialize<IsoCountry>("\"DO\"", pascalOpts).Should().Be(IsoCountry.DominicanRepublic);
        JsonSerializer.Deserialize<IsoCountry>("{\"alpha2\":\"DO\",\"extra\":1}", pascalOpts).Should().Be(IsoCountry.DominicanRepublic);
        JsonSerializer.Deserialize<IsoCountry>("{\"code\":\"DOM\"}", pascalOpts).Should().Be(IsoCountry.DominicanRepublic);
        JsonSerializer.Deserialize<IsoCountry>("{\"codeOrName\":\"214\"}", pascalOpts).Should().Be(IsoCountry.DominicanRepublic);
        JsonSerializer.Deserialize<IsoCountry>("{\"value\":\"DO\"}", pascalOpts).Should().Be(IsoCountry.DominicanRepublic);
        JsonSerializer.Deserialize<IsoCountry>("{\"alpha3\":\"DOM\"}", pascalOpts).Should().Be(IsoCountry.DominicanRepublic);
        JsonSerializer.Deserialize<IsoCountry>("{\"numericCode\":\"214\"}", pascalOpts).Should().Be(IsoCountry.DominicanRepublic);
        JsonSerializer.Deserialize<IsoCountry>("{\"dgiiCode\":\"DO\"}", pascalOpts).Should().Be(IsoCountry.DominicanRepublic);
        JsonSerializer.Deserialize<IsoCountry>("{\"englishName\":\"Dominican Republic\"}", pascalOpts).Should().Be(IsoCountry.DominicanRepublic);
        JsonSerializer.Deserialize<IsoCountry>("{\"spanishName\":\"República Dominicana\"}", pascalOpts).Should().Be(IsoCountry.DominicanRepublic);
        JsonSerializer.Deserialize<IsoCountry>("null", pascalOpts).Should().BeNull();
        AssertJsonError<IsoCountry>("123", pascalOpts, "Expected String or StartObject");
        AssertJsonError<IsoCountry>("{}", pascalOpts, "requires an 'alpha2'");
        AssertJsonError<IsoCountry>("{\"alpha2\":\"ZZ\"}", pascalOpts, "Failed to deserialize IsoCountry");

        // ContactInfo across naming policies + nullable fields + errors + uninitialized
        var contactFull = ContactInfo.Create("a@example.com", "+18095550100", "+18095550199", "https://example.com").Value;
        var contactMin = ContactInfo.Create("a@example.com", null, null, null).Value;
        foreach (var o in new[] { camelOpts, snakeOpts, pascalOpts })
        {
            JsonSerializer.Deserialize<ContactInfo>(JsonSerializer.Serialize(contactFull, o), o).Should().Be(contactFull);
            JsonSerializer.Deserialize<ContactInfo>(JsonSerializer.Serialize(contactMin, o), o).Should().Be(contactMin);
        }
        JsonSerializer.Deserialize<ContactInfo>("{\"email\":\"a@example.com\",\"extra\":1}", pascalOpts).Should().Be(contactMin);
        AssertJsonError<ContactInfo>("null", pascalOpts, "non-nullable struct 'ContactInfo'");
        AssertJsonError<ContactInfo>("123", pascalOpts, "Expected StartObject");
        AssertJsonError<ContactInfo>("{}", pascalOpts, "empty JSON object");
        AssertJsonError<ContactInfo>("{\"email\":\"bad\"}", pascalOpts, "Failed to deserialize ContactInfo");
        AssertWriteUninitialized<ContactInfo>(default, pascalOpts);

        // ProductDimensions
        var prodDim = ProductDimensions.Create(10m, 20m, 30m, 5m).Value;
        foreach (var o in new[] { camelOpts, snakeOpts, pascalOpts })
        {
            JsonSerializer.Deserialize<ProductDimensions>(JsonSerializer.Serialize(prodDim, o), o).Should().Be(prodDim);
        }
        JsonSerializer.Deserialize<ProductDimensions>("{\"lengthCm\":10,\"widthCm\":20,\"heightCm\":30,\"grossWeightKg\":5,\"extra\":1}", pascalOpts).Should().Be(prodDim);
        AssertJsonError<ProductDimensions>("null", pascalOpts, "non-nullable struct 'ProductDimensions'");
        AssertJsonError<ProductDimensions>("123", pascalOpts, "Expected StartObject");
        AssertJsonError<ProductDimensions>("{\"lengthCm\":1}", pascalOpts, "requires 'lengthCm'");
        AssertJsonError<ProductDimensions>("{\"lengthCm\":-1,\"widthCm\":2,\"heightCm\":3,\"grossWeightKg\":4}", pascalOpts, "Failed to deserialize ProductDimensions");
        AssertWriteUninitialized<ProductDimensions>(default, pascalOpts);

        // TripleMoney
        var tm = TripleMoney.Create(Money.DOP(100m), Money.USD(2m), Money.USD(2m)).Value;
        foreach (var o in new[] { camelOpts, snakeOpts, pascalOpts })
        {
            JsonSerializer.Deserialize<TripleMoney>(JsonSerializer.Serialize(tm, o), o).Should().Be(tm);
        }
        JsonSerializer.Deserialize<TripleMoney>("{\"localCurrency\":{\"amount\":100,\"currency\":\"DOP\"},\"foreignCurrency\":{\"amount\":2,\"currency\":\"USD\"},\"systemCurrency\":{\"amount\":2,\"currency\":\"USD\"},\"extra\":1}", pascalOpts).Should().Be(tm);
        AssertJsonError<TripleMoney>("null", pascalOpts, "non-nullable struct 'TripleMoney'");
        AssertJsonError<TripleMoney>("123", pascalOpts, "Expected StartObject");
        AssertJsonError<TripleMoney>("{\"localCurrency\":{\"amount\":1,\"currency\":\"USD\"}}", pascalOpts, "requires 'localCurrency'");
        AssertWriteUninitialized<TripleMoney>(default, pascalOpts);

        // UnitConversionFactor
        var ucf = UnitConversionFactor.Create(12m, 5m).Value;
        foreach (var o in new[] { camelOpts, snakeOpts, pascalOpts })
        {
            JsonSerializer.Deserialize<UnitConversionFactor>(JsonSerializer.Serialize(ucf, o), o).Should().Be(ucf);
        }
        JsonSerializer.Deserialize<UnitConversionFactor>("{\"numerator\":4,\"extra\":1}", pascalOpts).Ratio.Should().Be(4m);
        AssertJsonError<UnitConversionFactor>("null", pascalOpts, "non-nullable struct 'UnitConversionFactor'");
        AssertJsonError<UnitConversionFactor>("123", pascalOpts, "Expected StartObject");
        AssertJsonError<UnitConversionFactor>("{\"denominator\":2}", pascalOpts, "requires a 'numerator'");
        AssertJsonError<UnitConversionFactor>("{\"numerator\":0}", pascalOpts, "Failed to deserialize UnitConversionFactor");
        AssertWriteUninitialized<UnitConversionFactor>(default, pascalOpts);

        // CurrencyLiteralProfile
        var clp = CurrencyLiteralProfile.Create("DOP", "PESO", "PESOS").Value;
        foreach (var o in new[] { camelOpts, snakeOpts, pascalOpts })
        {
            JsonSerializer.Deserialize<CurrencyLiteralProfile>(JsonSerializer.Serialize(clp, o), o).Should().Be(clp);
        }
        JsonSerializer.Deserialize<CurrencyLiteralProfile>("{\"isoCode\":\"DOP\",\"singularLabel\":\"PESO\",\"pluralLabel\":\"PESOS\",\"extra\":1}", pascalOpts).Should().Be(clp);
        AssertJsonError<CurrencyLiteralProfile>("null", pascalOpts, "non-nullable struct 'CurrencyLiteralProfile'");
        AssertJsonError<CurrencyLiteralProfile>("123", pascalOpts, "Expected StartObject");
        AssertJsonError<CurrencyLiteralProfile>("{\"isoCode\":\"DOP\"}", pascalOpts, "requires 'isoCode'");
        AssertJsonError<CurrencyLiteralProfile>("{\"isoCode\":\"ZZ\",\"singularLabel\":\"A\",\"pluralLabel\":\"B\"}", pascalOpts, "Failed to deserialize CurrencyLiteralProfile");
        AssertWriteUninitialized<CurrencyLiteralProfile>(default, pascalOpts);

        // Payment terms (Standard, DateDriven, PaymentTermSchedule)
        var std1 = StandardPaymentTerm.Create(30, 10, 2m, 50m).Value;
        var std2 = StandardPaymentTerm.Create(30).Value;
        var dd1 = DateDrivenPaymentTerm.Create(15, 2, 5, 10, 3m, isEndOfMonth: true, paymentPercentage: 50m).Value;
        var dd2 = DateDrivenPaymentTerm.Create(15, isEndOfMonth: false).Value;
        foreach (var o in new[] { camelOpts, snakeOpts, pascalOpts })
        {
            JsonSerializer.Deserialize<StandardPaymentTerm>(JsonSerializer.Serialize(std1, o), o).Should().Be(std1);
            JsonSerializer.Deserialize<StandardPaymentTerm>(JsonSerializer.Serialize(std2, o), o).Should().Be(std2);
            JsonSerializer.Deserialize<DateDrivenPaymentTerm>(JsonSerializer.Serialize(dd1, o), o).Should().Be(dd1);
            JsonSerializer.Deserialize<DateDrivenPaymentTerm>(JsonSerializer.Serialize(dd2, o), o).Should().Be(dd2);
            JsonSerializer.Deserialize<PaymentTermSchedule>(JsonSerializer.Serialize<PaymentTermSchedule>(std1, o), o).Should().Be(std1);
            JsonSerializer.Deserialize<PaymentTermSchedule>(JsonSerializer.Serialize<PaymentTermSchedule>(dd1, o), o).Should().Be(dd1);
        }
        JsonSerializer.Deserialize<StandardPaymentTerm>("null", pascalOpts).Should().BeNull();
        JsonSerializer.Deserialize<DateDrivenPaymentTerm>("null", pascalOpts).Should().BeNull();
        JsonSerializer.Deserialize<PaymentTermSchedule>("null", pascalOpts).Should().BeNull();
        JsonSerializer.Deserialize<PaymentTermSchedule>("{\"dueDayOfMonth\":15,\"extra\":1}", pascalOpts).Should().BeOfType<DateDrivenPaymentTerm>();
        AssertJsonError<StandardPaymentTerm>("123", pascalOpts, "Expected StartObject");
        AssertJsonError<StandardPaymentTerm>("{\"dueDays\":-1}", pascalOpts, "Failed to deserialize StandardPaymentTerm");
        AssertJsonError<DateDrivenPaymentTerm>("123", pascalOpts, "Expected StartObject");
        AssertJsonError<DateDrivenPaymentTerm>("{\"dueDayOfMonth\":0}", pascalOpts, "Failed to deserialize DateDrivenPaymentTerm");
        AssertJsonError<PaymentTermSchedule>("123", pascalOpts, "Expected StartObject");

        // DateRange, TimeRange, GeoCoordinate
        var dr = DateRange.Create(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31)).Value;
        var tr = TimeRange.Create(new TimeOnly(8, 0), new TimeOnly(17, 0)).Value;
        var geo = GeoCoordinate.Create(18.5, -69.9).Value;
        foreach (var o in new[] { camelOpts, snakeOpts, pascalOpts })
        {
            JsonSerializer.Deserialize<DateRange>(JsonSerializer.Serialize(dr, o), o).Should().Be(dr);
            JsonSerializer.Deserialize<TimeRange>(JsonSerializer.Serialize(tr, o), o).Should().Be(tr);
            JsonSerializer.Deserialize<GeoCoordinate>(JsonSerializer.Serialize(geo, o), o).Should().Be(geo);
        }
        AssertWriteUninitialized<DateRange>(default, pascalOpts);
        AssertWriteUninitialized<TimeRange>(default, pascalOpts);
        AssertWriteUninitialized<GeoCoordinate>(default, pascalOpts);
        AssertWriteUninitialized<Email>(default, pascalOpts);
        AssertWriteUninitialized<MassWeight>(default, pascalOpts);
        AssertWriteUninitialized<Range<int>>(default, pascalOpts);

        // Naming variants for ExchangeRate aliases & Address & FullName in camelCase explicit
        JsonSerializer.Deserialize<ExchangeRate>("{\"sourceCurrency\":\"USD\",\"targetCurrency\":\"DOP\",\"rate\":59}", pascalOpts).Should().Be(ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 59m).Value);
        JsonSerializer.Deserialize<ExchangeRate>("{\"fromCurrency\":\"USD\",\"toCurrency\":\"DOP\",\"rate\":59}", pascalOpts).Should().Be(ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 59m).Value);
        JsonSerializer.Deserialize<Address>("{\"street\":\"Street 1\",\"city\":\"CityName\",\"province\":\"DN\",\"country\":\"DO\",\"postalCode\":\"10101\"}", camelOpts)!.City.Should().Be("CityName");
        JsonSerializer.Deserialize<FullName>("{\"firstName\":\"Ana\",\"lastName\":\"Perez\",\"middleName\":null}", camelOpts)!.MiddleName.Should().BeNull();

        static void AssertJsonError<T>(string json, JsonSerializerOptions opts, string expectedContains)
        {
            Action act = () => _ = JsonSerializer.Deserialize<T>(json, opts);
            act.Should().Throw<JsonException>().Which.Message.Should().Contain(expectedContains);
        }

        static void AssertWriteUninitialized<T>(T value, JsonSerializerOptions opts)
        {
            Action act = () => _ = JsonSerializer.Serialize(value, opts);
            act.Should().Throw<JsonException>();
        }
    }

    [Fact]
    public void ConverterNullWriters_Aliases_DynamicFactories_And_AllReaderErrors_KillsMutants()
    {
        var pascalOpts = new JsonSerializerOptions().AddValueObjectConverters();
        var camelOpts = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }.AddValueObjectConverters();
        var snakeOpts = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower }.AddValueObjectConverters();

        // Verify exact serialized property keys across built-ins (kills Write property string mutants)
        var fn = FullName.Create("Ana", "Perez", "Maria").Value;
        string fnCamel = JsonSerializer.Serialize(fn, camelOpts);
        fnCamel.Should().Contain("\"firstName\":\"Ana\"").And.Contain("\"lastName\":\"Perez\"").And.Contain("\"middleName\":\"Maria\"").And.Contain("\"value\":");
        string fnSnake = JsonSerializer.Serialize(fn, snakeOpts);
        fnSnake.Should().Contain("\"first_name\":").And.Contain("\"last_name\":").And.Contain("\"middle_name\":").And.Contain("\"value\":");
        JsonSerializer.Deserialize<FullName>("{\"firstName\":\"Ana\",\"lastName\":\"Perez\"}", pascalOpts)!.MiddleName.Should().BeNull();

        var std1 = StandardPaymentTerm.Create(30, 10, 2m, 50m).Value;
        var stdNoDisc = StandardPaymentTerm.Create(30).Value;
        JsonSerializer.Serialize(stdNoDisc, camelOpts).Should().Contain("\"discountDays\":null").And.Contain("\"discountPercentage\":null");
        JsonSerializer.Serialize<PaymentTermSchedule>(std1, camelOpts).Should().Contain("\"kind\":\"standard\"");
        JsonSerializer.Serialize<PaymentTermSchedule>(std1, snakeOpts).Should().Contain("\"kind\":\"standard\"");
        var dd1 = DateDrivenPaymentTerm.Create(15, isEndOfMonth: true).Value;
        JsonSerializer.Serialize(dd1, camelOpts).Should().Contain("\"discountDayOfMonth\":null").And.Contain("\"discountPercentage\":null");
        JsonSerializer.Serialize<PaymentTermSchedule>(dd1, camelOpts).Should().Contain("\"kind\":\"dateDriven\"");
        JsonSerializer.Deserialize<DateDrivenPaymentTerm>("{\"isEndOfMonth\":true,\"paymentPercentage\":100}", camelOpts)!.IsEndOfMonth.Should().BeTrue();
        Action ddReq = () => _ = JsonSerializer.Deserialize<DateDrivenPaymentTerm>("{\"isEndOfMonth\":false,\"paymentPercentage\":100}", camelOpts);
        ddReq.Should().Throw<JsonException>().Which.Message.Should().Contain("dueDayOfMonth");
        JsonSerializer.Deserialize<PaymentTermSchedule>("{\"other\":{\"nested\":1},\"dueDayOfMonth\":10}", camelOpts).Should().BeOfType<DateDrivenPaymentTerm>();
        Action schedBad = () => _ = JsonSerializer.Deserialize<PaymentTermSchedule>("{\"kind\":\"unknown\",\"dueDayOfMonth\":10}", camelOpts);
        schedBad.Should().Throw<JsonException>().Which.Message.Should().Contain("dueDays");
        Action schedBadToken = () => _ = JsonSerializer.Deserialize<PaymentTermSchedule>("[1]", camelOpts);
        schedBadToken.Should().Throw<JsonException>().Which.Message.Should().Contain("Expected StartObject");

        var pdNoWt = PhysicalDimensions.Create(1m, 2m, 3m, DimensionUnit.Centimeter).Value;
        JsonSerializer.Serialize(pdNoWt, camelOpts).Should().Contain("\"grossWeight\":null");
        foreach (var (unitStr, expectedUnit) in new[]
        {
            ("mm", DimensionUnit.Millimeter), ("millimeter", DimensionUnit.Millimeter),
            ("cm", DimensionUnit.Centimeter), ("centimeter", DimensionUnit.Centimeter),
            ("m", DimensionUnit.Meter), ("meter", DimensionUnit.Meter),
            ("in", DimensionUnit.Inch), ("inch", DimensionUnit.Inch),
            ("ft", DimensionUnit.Foot), ("foot", DimensionUnit.Foot),
            ("Millimeter", DimensionUnit.Millimeter),
        })
        {
            JsonSerializer.Deserialize<PhysicalDimensions>($"{{\"length\":1,\"width\":2,\"height\":3,\"unit\":\"{unitStr}\"}}", camelOpts).Unit.Should().Be(expectedUnit);
        }
        Action badPdFields = () => _ = JsonSerializer.Deserialize<PhysicalDimensions>("{\"length\":1,\"width\":2}", camelOpts);
        badPdFields.Should().Throw<JsonException>().Which.Message.Should().Contain("length, width, and height");

        var contactMin = ContactInfo.Create("a@b.com").Value;
        string cCamel = JsonSerializer.Serialize(contactMin, camelOpts);
        cCamel.Should().Contain("\"email\":").And.Contain("\"phone\":null").And.Contain("\"secondaryPhone\":null").And.Contain("\"website\":null");
        JsonSerializer.Deserialize<ContactInfo>("{\"email\":\"a@b.com\",\"phone\":\"+18095550199\",\"secondaryPhone\":\"+18095550100\",\"website\":\"https://example.com\"}", pascalOpts)!.Website.Should().Contain("example.com");

        // Address state alias & postalCode camel/snake
        JsonSerializer.Deserialize<Address>("{\"street\":\"Street 1\",\"city\":\"CityName\",\"state\":\"NY\",\"country\":\"US\",\"postalCode\":\"10001\"}", camelOpts)!.Province.Should().Be("NY");
        // IsoCountry all aliases (alpha2, code, codeOrName, value, alpha3, dgiiCode, englishName, spanishName)
        foreach (string key in new[] { "alpha2", "code", "codeOrName", "value", "alpha3", "dgiiCode", "englishName", "spanishName" })
        {
            string val = key switch
            {
                "alpha3" => "DOM",
                "dgiiCode" => "214",
                "englishName" => "Dominican Republic",
                "spanishName" => "República Dominicana",
                _ => "DO",
            };
            JsonSerializer.Deserialize<IsoCountry>($"{{\"{key}\":\"{val}\"}}", camelOpts)!.Alpha2.Should().Be("DO");
        }
        Action isoBadFallback = () => _ = JsonSerializer.Deserialize<IsoCountry>("{\"alpha3\":\"\"}", camelOpts);
        isoBadFallback.Should().Throw<JsonException>();

        // Money currencyCode alias + decimal scale > 6 + Rate.ToString G17
        JsonSerializer.Deserialize<Money>("{\"amount\":10.5,\"currencyCode\":\"USD\"}", camelOpts).Currency.Should().Be(CurrencyCode.USD);
        Action moneyBadScale = () => _ = JsonSerializer.Deserialize<Money>("{\"amount\":1.1234567,\"currency\":\"USD\"}", camelOpts);
        moneyBadScale.Should().Throw<JsonException>();
        var rateHi = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 59.123456789012m).Value;
        JsonSerializer.Deserialize<ExchangeRate>(JsonSerializer.Serialize(rateHi, camelOpts), camelOpts).Rate.Should().Be(rateHi.Rate);

        // JsonReaderHelper edge cases: Number/Null out of range, Boolean token error, MassWeight mg/g/kg/t/oz/lb, truncated comment skip
        foreach (var (mw, unitTxt) in new[]
        {
            (MassWeight.Create(5m, WeightUnit.Milligram).Value, "5 mg"),
            (MassWeight.Create(5m, WeightUnit.Gram).Value, "5 g"),
            (MassWeight.Create(5m, WeightUnit.Kilogram).Value, "5 kg"),
            (MassWeight.Create(5m, WeightUnit.MetricTon).Value, "5 t"),
            (MassWeight.Create(5m, WeightUnit.Ounce).Value, "5 oz"),
            (MassWeight.Create(5m, WeightUnit.Pound).Value, "5 lb"),
        })
        {
            var pdw = PhysicalDimensions.Create(1m, 1m, 1m, DimensionUnit.Centimeter, mw).Value;
            JsonSerializer.Serialize(pdw, camelOpts).Should().Contain($"\"{unitTxt}\"");
        }
        Action ddBadBool = () => _ = JsonSerializer.Deserialize<DateDrivenPaymentTerm>("{\"dueDayOfMonth\":10,\"isEndOfMonth\":\"yes\"}", camelOpts);
        ddBadBool.Should().Throw<JsonException>().Which.Message.Should().Contain("Expected Boolean token");
        Action stdBadDiscPct = () => _ = JsonSerializer.Deserialize<StandardPaymentTerm>("{\"dueDays\":30,\"discountPercentage\":\"x\"}", camelOpts);
        stdBadDiscPct.Should().Throw<JsonException>().Which.Message.Should().Contain("Expected Number or Null token");
        Action stdHugeDiscPct = () => _ = JsonSerializer.Deserialize<StandardPaymentTerm>("{\"dueDays\":30,\"discountPercentage\":1e100}", camelOpts);
        stdHugeDiscPct.Should().Throw<JsonException>().Which.Message.Should().Contain("out of decimal range");

        // ArgumentNullException.ThrowIfNull(writer) on every resolved converter & direct converters
        static void AssertNullWriter<T>(JsonSerializerOptions o, T sample)
        {
            var conv = (JsonConverter<T>)o.GetConverter(typeof(T));
            Action act = () => conv.Write(null!, sample, o);
            act.Should().Throw<ArgumentNullException>();
        }
        AssertNullWriter(camelOpts, Email.Create("a@b.com").Value);
        AssertNullWriter(camelOpts, Range<int>.Create(1, 2).Value);
        AssertNullWriter(camelOpts, IsoCountry.FromCode("DO").Value);
        AssertNullWriter(camelOpts, ContactInfo.Create("a@b.com").Value);
        AssertNullWriter(camelOpts, ProductDimensions.Create(1m, 1m, 1m, 1m).Value);
        AssertNullWriter(camelOpts, TripleMoney.Create(Money.USD(1m), Money.USD(1m), Money.USD(1m)).Value);
        AssertNullWriter(camelOpts, UnitConversionFactor.Create(1m, 1m).Value);
        AssertNullWriter(camelOpts, CurrencyLiteralProfile.Create("USD", "Dollar", "Dollars").Value);
        AssertNullWriter(camelOpts, std1);
        AssertNullWriter(camelOpts, dd1);
        AssertNullWriter<PaymentTermSchedule>(camelOpts, std1);
        AssertNullWriter(camelOpts, Address.Create("123 Main St", "Santo Domingo", "DN", Country.Create("DO").Value).Value);
        AssertNullWriter(camelOpts, ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 59m).Value);
        AssertNullWriter(camelOpts, fn);
        AssertNullWriter(camelOpts, Money.USD(1m));
        AssertNullWriter(camelOpts, pdNoWt);

        // StringValueObjectJsonConverter & StructStringValueObjectJsonConverter direct tests
        var strStructOpts = new JsonSerializerOptions();
        strStructOpts.Converters.Add(new TestStructStringConverter());
        strStructOpts.Converters.Add(new TestClassStringConverter());
        var ts = new TestStructString("abc");
        JsonSerializer.Deserialize<TestStructString>(JsonSerializer.Serialize(ts, strStructOpts), strStructOpts).Should().Be(ts);
        Action tssNull = () => _ = JsonSerializer.Deserialize<TestStructString>("null", strStructOpts);
        tssNull.Should().Throw<JsonException>().Which.Message.Should().Contain("non-nullable struct 'TestStructString'");
        Action tssNum = () => _ = JsonSerializer.Deserialize<TestStructString>("123", strStructOpts);
        tssNum.Should().Throw<JsonException>().Which.Message.Should().Contain("Expected string token for TestStructString");
        Action tssUninit = () => _ = JsonSerializer.Serialize(default(TestStructString), strStructOpts);
        tssUninit.Should().Throw<JsonException>();
        AssertNullWriter(strStructOpts, ts);

        var tcs = TestClassString.Create("hello").Value;
        JsonSerializer.Deserialize<TestClassString>(JsonSerializer.Serialize(tcs, strStructOpts), strStructOpts).Should().Be(tcs);
        JsonSerializer.Deserialize<TestClassString>("null", strStructOpts).Should().BeNull();
        JsonSerializer.Serialize<TestClassString>(null!, strStructOpts).Should().Be("null");
        Action tcsNum = () => _ = JsonSerializer.Deserialize<TestClassString>("123", strStructOpts);
        tcsNum.Should().Throw<JsonException>().Which.Message.Should().Contain("Expected String token when deserializing 'TestClassString'");
        Action tcsBad = () => _ = JsonSerializer.Deserialize<TestClassString>("\"x\"", strStructOpts);
        tcsBad.Should().Throw<JsonException>().Which.Message.Should().Contain("Too short");
        AssertNullWriter(strStructOpts, tcs);

        // Factory dynamic fallback paths: ReflectionSingleValueObjectJsonConverter (with optional param + Sensitive + 64-char truncation),
        // CompositeValueObjectJsonConverter (empty {}, missing required param, optional bool security guard, uninitialized struct),
        // ParsableJsonConverter (object { code/value } payload, null, error, uninitialized struct, Sensitive class/struct),
        // CoreSingleValueObjectJsonConverter (with custom string converter in options)
        var factory = new ValueObjectJsonConverterFactory();
        factory.CanConvert(typeof(object)).Should().BeFalse();
        Action canNull = () => _ = factory.CanConvert(null!);
        canNull.Should().Throw<ArgumentNullException>();
        Action createNull = () => _ = factory.CreateConverter(null!, pascalOpts);
        createNull.Should().Throw<ArgumentNullException>();

        var dynOpts = new JsonSerializerOptions().AddValueObjectConverters();
        var svoOpt = TestOptionalSvo.Create("AB", true).Value;
        JsonSerializer.Deserialize<TestOptionalSvo>(JsonSerializer.Serialize(svoOpt, dynOpts), dynOpts)!.Value.Should().Be("AB");
        JsonSerializer.Deserialize<TestOptionalSvo>("null", dynOpts).Should().BeNull();
        var svoBaseVal = JsonSerializer.Deserialize<SingleValueObject<TestOptionalSvo, string>>("\"xy\"", dynOpts);
        svoBaseVal!.Value.Should().Be("xy");
        Action svoLongFail = () => _ = JsonSerializer.Deserialize<TestOptionalSvo>($"\"{new string('z', 65)}\"", dynOpts);
        svoLongFail.Should().Throw<JsonException>().Which.Message.Should().Contain("...");
        var svo64Exact = new string('z', 64);
        JsonSerializer.Deserialize<TestOptionalSvo>($"\"{svo64Exact}\"", dynOpts)!.Value.Should().Be(svo64Exact);
        Action svoSensFail = () => _ = JsonSerializer.Deserialize<TestSensitiveSvo>("\"badsecret\"", dynOpts);
        svoSensFail.Should().Throw<JsonException>().Which.Message.Should().Contain("[REDACTED]").And.NotContain("badsecret");
        AssertNullWriter(dynOpts, svoOpt);

        // Composite reflection converter
        var compOk = TestCompositeClass.Create("alpha", 7, allowUnsafe: false).Value;
        JsonSerializer.Deserialize<TestCompositeClass>("{\"name\":\"alpha\",\"count\":7,\"allowUnsafe\":true}", dynOpts)!.AllowUnsafe.Should().BeTrue();
        Action compEmpty = () => _ = JsonSerializer.Deserialize<TestCompositeClass>("{}", dynOpts);
        compEmpty.Should().Throw<JsonException>().Which.Message.Should().Contain("empty JSON object");
        Action compBadTok = () => _ = JsonSerializer.Deserialize<TestCompositeClass>("123", dynOpts);
        compBadTok.Should().Throw<JsonException>().Which.Message.Should().Contain("Expected StartObject token");
        Action compMissingReq = () => _ = JsonSerializer.Deserialize<TestCompositeClass>("{\"name\":\"alpha\"}", dynOpts);
        compMissingReq.Should().Throw<JsonException>().Which.Message.Should().Contain("Missing required property 'count'");
        Action compNullStruct = () => _ = JsonSerializer.Deserialize<TestCompositeStruct>("null", dynOpts);
        compNullStruct.Should().Throw<JsonException>().Which.Message.Should().Contain("non-nullable struct 'TestCompositeStruct'");
        Action compStructUninit = () => _ = JsonSerializer.Serialize(default(TestCompositeStruct), dynOpts);
        compStructUninit.Should().Throw<JsonException>();
        JsonSerializer.Serialize<TestCompositeClass?>(null, dynOpts).Should().Be("null");
        AssertNullWriter(dynOpts, compOk);

        // Parsable reflection converter (string, {"code":...}, {"value":...}, null, SensitiveData, uninitialized struct)
        JsonSerializer.Deserialize<TestParsableStruct>("{\"code\":\"ok\"}", dynOpts).Raw.Should().Be("ok");
        JsonSerializer.Deserialize<TestParsableStruct>("{\"value\":\"ok\"}", dynOpts).Raw.Should().Be("ok");
        JsonSerializer.Deserialize<TestParsableStruct>("null", dynOpts).Raw.Should().BeNull();
        Action parsBadTok = () => _ = JsonSerializer.Deserialize<TestParsableStruct>("123", dynOpts);
        parsBadTok.Should().Throw<JsonException>().Which.Message.Should().Contain("Expected String or Object token");
        Action parsUninit = () => _ = JsonSerializer.Serialize(default(TestParsableStruct), dynOpts);
        parsUninit.Should().Throw<JsonException>();
        JsonSerializer.Serialize(TestSensitiveParsableClass.Parse("secret-val", CultureInfo.InvariantCulture), dynOpts)
            .Should().Be("\"secret-val\"");
        AssertNullWriter(dynOpts, TestParsableStruct.Parse("ok", CultureInfo.InvariantCulture));

        // CoreSingleValueObjectJsonConverter with custom string converter registered in options
        var customStrOpts = new JsonSerializerOptions().AddValueObjectConverters();
        customStrOpts.Converters.Add(new PassThroughStringConverter());
        var em = Email.Create("a@b.com").Value;
        JsonSerializer.Deserialize<Email>(JsonSerializer.Serialize(em, customStrOpts), customStrOpts).Should().Be(em);
    }

    [Fact]
    public void PropertyNaming_AllCamelAndSnakeUnderNullPolicy_PropertyErrors_And_CacheClear_KillsMutants()
    {
        ValueObjectJsonConverterFactory.ClearCache();
        var pascalOpts = new JsonSerializerOptions().AddValueObjectConverters();

        // Both camelCase AND snake_case deserialized under null PropertyNamingPolicy (kills MatchesProperty duplicate/camel/snake string mutants!)
        JsonSerializer.Deserialize<Address>("{\"street\":\"Street 1\",\"city\":\"CityName\",\"province\":\"DN\",\"country\":\"DO\",\"postalCode\":\"10101\"}", pascalOpts)!.PostalCode!.Value.Should().Be("10101");
        JsonSerializer.Deserialize<Address>("{\"street\":\"Street 1\",\"city\":\"CityName\",\"province\":\"DN\",\"country\":\"DO\",\"postal_code\":\"10101\"}", pascalOpts)!.PostalCode!.Value.Should().Be("10101");
        JsonSerializer.Deserialize<ExchangeRate>("{\"fromCurrency\":\"USD\",\"toCurrency\":\"DOP\",\"rate\":59}", pascalOpts).Rate.Should().Be(59m);
        JsonSerializer.Deserialize<ExchangeRate>("{\"from_currency\":\"USD\",\"to_currency\":\"DOP\",\"rate\":59}", pascalOpts).Rate.Should().Be(59m);
        JsonSerializer.Deserialize<ExchangeRate>("{\"sourceCurrency\":\"USD\",\"targetCurrency\":\"DOP\",\"rate\":59}", pascalOpts).Rate.Should().Be(59m);
        JsonSerializer.Deserialize<ExchangeRate>("{\"source_currency\":\"USD\",\"target_currency\":\"DOP\",\"rate\":59}", pascalOpts).Rate.Should().Be(59m);
        JsonSerializer.Deserialize<FullName>("{\"firstName\":\"Ana\",\"lastName\":\"Perez\",\"middleName\":\"M\"}", pascalOpts)!.MiddleName!.Value.Should().Be("M");
        JsonSerializer.Deserialize<FullName>("{\"first_name\":\"Ana\",\"last_name\":\"Perez\",\"middle_name\":\"M\"}", pascalOpts)!.MiddleName!.Value.Should().Be("M");
        JsonSerializer.Deserialize<Money>("{\"amount\":10,\"currencyCode\":\"USD\"}", pascalOpts).Currency.Should().Be(CurrencyCode.USD);
        JsonSerializer.Deserialize<Money>("{\"amount\":10,\"currency_code\":\"USD\"}", pascalOpts).Currency.Should().Be(CurrencyCode.USD);
        JsonSerializer.Deserialize<PhysicalDimensions>("{\"length\":1,\"width\":2,\"height\":3,\"grossWeight\":\"5 kg\"}", pascalOpts).GrossWeight!.Value.ToKilograms().Should().Be(5m);
        JsonSerializer.Deserialize<PhysicalDimensions>("{\"length\":1,\"width\":2,\"height\":3,\"gross_weight\":\"5 kg\"}", pascalOpts).GrossWeight!.Value.ToKilograms().Should().Be(5m);
        JsonSerializer.Deserialize<IsoCountry>("{\"alpha2\":\"DO\"}", pascalOpts)!.Alpha2.Should().Be("DO");
        JsonSerializer.Deserialize<IsoCountry>("{\"alpha_2\":\"DO\"}", pascalOpts)!.Alpha2.Should().Be("DO");
        JsonSerializer.Deserialize<IsoCountry>("{\"codeOrName\":\"DO\"}", pascalOpts)!.Alpha2.Should().Be("DO");
        JsonSerializer.Deserialize<IsoCountry>("{\"code_or_name\":\"DO\"}", pascalOpts)!.Alpha2.Should().Be("DO");
        JsonSerializer.Deserialize<IsoCountry>("{\"alpha3\":\"DOM\"}", pascalOpts)!.Alpha2.Should().Be("DO");
        JsonSerializer.Deserialize<IsoCountry>("{\"alpha_3\":\"DOM\"}", pascalOpts)!.Alpha2.Should().Be("DO");
        JsonSerializer.Deserialize<IsoCountry>("{\"numericCode\":\"214\"}", pascalOpts)!.Alpha2.Should().Be("DO");
        JsonSerializer.Deserialize<IsoCountry>("{\"numeric_code\":\"214\"}", pascalOpts)!.Alpha2.Should().Be("DO");
        JsonSerializer.Deserialize<IsoCountry>("{\"dgiiCode\":\"214\"}", pascalOpts)!.Alpha2.Should().Be("DO");
        JsonSerializer.Deserialize<IsoCountry>("{\"dgii_code\":\"214\"}", pascalOpts)!.Alpha2.Should().Be("DO");
        JsonSerializer.Deserialize<IsoCountry>("{\"englishName\":\"Dominican Republic\"}", pascalOpts)!.Alpha2.Should().Be("DO");
        JsonSerializer.Deserialize<IsoCountry>("{\"english_name\":\"Dominican Republic\"}", pascalOpts)!.Alpha2.Should().Be("DO");
        JsonSerializer.Deserialize<IsoCountry>("{\"spanishName\":\"República Dominicana\"}", pascalOpts)!.Alpha2.Should().Be("DO");
        JsonSerializer.Deserialize<IsoCountry>("{\"spanish_name\":\"República Dominicana\"}", pascalOpts)!.Alpha2.Should().Be("DO");
        JsonSerializer.Deserialize<ContactInfo>("{\"email\":\"a@b.com\",\"secondaryPhone\":\"+18095550199\"}", pascalOpts).SecondaryPhone!.Value.Value.Should().NotBeEmpty();
        JsonSerializer.Deserialize<ContactInfo>("{\"email\":\"a@b.com\",\"secondary_phone\":\"+18095550199\"}", pascalOpts).SecondaryPhone!.Value.Value.Should().NotBeEmpty();
        JsonSerializer.Deserialize<ProductDimensions>("{\"lengthCm\":1,\"widthCm\":2,\"heightCm\":3,\"grossWeightKg\":4}", pascalOpts).GrossWeightKg.Should().Be(4m);
        JsonSerializer.Deserialize<ProductDimensions>("{\"length_cm\":1,\"width_cm\":2,\"height_cm\":3,\"gross_weight_kg\":4}", pascalOpts).GrossWeightKg.Should().Be(4m);
        string tmC = "{\"localCurrency\":{\"amount\":1,\"currency\":\"DOP\"},\"foreignCurrency\":{\"amount\":1,\"currency\":\"USD\"},\"systemCurrency\":{\"amount\":1,\"currency\":\"USD\"}}";
        string tmS = "{\"local_currency\":{\"amount\":1,\"currency\":\"DOP\"},\"foreign_currency\":{\"amount\":1,\"currency\":\"USD\"},\"system_currency\":{\"amount\":1,\"currency\":\"USD\"}}";
        JsonSerializer.Deserialize<TripleMoney>(tmC, pascalOpts).LocalCurrency.Currency.Should().Be(CurrencyCode.DOP);
        JsonSerializer.Deserialize<TripleMoney>(tmS, pascalOpts).ForeignCurrency.Currency.Should().Be(CurrencyCode.USD);
        JsonSerializer.Deserialize<CurrencyLiteralProfile>("{\"isoCode\":\"USD\",\"singularLabel\":\"Dollar\",\"pluralLabel\":\"Dollars\"}", pascalOpts).IsoCode.Should().Be("USD");
        JsonSerializer.Deserialize<CurrencyLiteralProfile>("{\"iso_code\":\"USD\",\"singular_label\":\"Dollar\",\"plural_label\":\"Dollars\"}", pascalOpts).IsoCode.Should().Be("USD");
        JsonSerializer.Deserialize<StandardPaymentTerm>("{\"dueDays\":30,\"discountDays\":5,\"discountPercentage\":2,\"paymentPercentage\":100}", pascalOpts)!.DiscountDays.Should().Be(5);
        JsonSerializer.Deserialize<StandardPaymentTerm>("{\"due_days\":30,\"discount_days\":5,\"discount_percentage\":2,\"payment_percentage\":100}", pascalOpts)!.DiscountDays.Should().Be(5);
        JsonSerializer.Deserialize<DateDrivenPaymentTerm>("{\"dueDayOfMonth\":15,\"cutoffDays\":2,\"monthsAfterInvoice\":1,\"discountDayOfMonth\":5,\"discountPercentage\":2,\"isEndOfMonth\":false,\"paymentPercentage\":100}", pascalOpts)!.CutoffDays.Should().Be(2);
        JsonSerializer.Deserialize<DateDrivenPaymentTerm>("{\"due_day_of_month\":15,\"cutoff_days\":2,\"months_after_invoice\":1,\"discount_day_of_month\":5,\"discount_percentage\":2,\"is_end_of_month\":false,\"payment_percentage\":100}", pascalOpts)!.CutoffDays.Should().Be(2);
        JsonSerializer.Deserialize<PaymentTermSchedule>("{\"due_day_of_month\":15,\"payment_percentage\":100}", pascalOpts).Should().BeOfType<DateDrivenPaymentTerm>();
        JsonSerializer.Deserialize<PaymentTermSchedule>("{\"is_end_of_month\":true,\"payment_percentage\":100}", pascalOpts).Should().BeOfType<DateDrivenPaymentTerm>();

        // Property-level wrong token assertions (kills ReadNullableString / ReadDecimal / ReadInt32 / ReadBoolean propertyName & typeName string mutants!)
        static void AssertPropErr<T>(string json, JsonSerializerOptions o, string propToken, string typeToken)
        {
            Action act = () => _ = JsonSerializer.Deserialize<T>(json, o);
            act.Should().Throw<JsonException>().Which.Message.Should().Contain(propToken).And.Contain(typeToken);
        }
        AssertPropErr<Address>("{\"street\":123}", pascalOpts, "street", "Address");
        AssertPropErr<Address>("{\"city\":123}", pascalOpts, "city", "Address");
        AssertPropErr<Address>("{\"province\":123}", pascalOpts, "province", "Address");
        AssertPropErr<Address>("{\"country\":123}", pascalOpts, "country", "Address");
        AssertPropErr<Address>("{\"postalCode\":123}", pascalOpts, "postalCode", "Address");
        AssertPropErr<ExchangeRate>("{\"fromCurrency\":123}", pascalOpts, "fromCurrency", "ExchangeRate");
        AssertPropErr<ExchangeRate>("{\"toCurrency\":123}", pascalOpts, "toCurrency", "ExchangeRate");
        AssertPropErr<ExchangeRate>("{\"rate\":\"x\"}", pascalOpts, "rate", "ExchangeRate");
        AssertPropErr<FullName>("{\"firstName\":123}", pascalOpts, "firstName", "FullName");
        AssertPropErr<FullName>("{\"lastName\":123}", pascalOpts, "lastName", "FullName");
        AssertPropErr<FullName>("{\"middleName\":123}", pascalOpts, "middleName", "FullName");
        AssertPropErr<Money>("{\"amount\":\"x\"}", pascalOpts, "amount", "Money");
        AssertPropErr<Money>("{\"currency\":123}", pascalOpts, "currency", "Money");
        AssertPropErr<PhysicalDimensions>("{\"length\":\"x\"}", pascalOpts, "length", "PhysicalDimensions");
        AssertPropErr<PhysicalDimensions>("{\"width\":\"x\"}", pascalOpts, "width", "PhysicalDimensions");
        AssertPropErr<PhysicalDimensions>("{\"height\":\"x\"}", pascalOpts, "height", "PhysicalDimensions");
        AssertPropErr<IsoCountry>("{\"alpha2\":123}", pascalOpts, "alpha2", "IsoCountry");
        AssertPropErr<ContactInfo>("{\"email\":123}", pascalOpts, "email", "ContactInfo");
        AssertPropErr<ContactInfo>("{\"phone\":123}", pascalOpts, "phone", "ContactInfo");
        AssertPropErr<ContactInfo>("{\"secondaryPhone\":123}", pascalOpts, "secondaryPhone", "ContactInfo");
        AssertPropErr<ContactInfo>("{\"website\":123}", pascalOpts, "website", "ContactInfo");
        AssertPropErr<ProductDimensions>("{\"lengthCm\":\"x\"}", pascalOpts, "lengthCm", "ProductDimensions");
        AssertPropErr<ProductDimensions>("{\"widthCm\":\"x\"}", pascalOpts, "widthCm", "ProductDimensions");
        AssertPropErr<ProductDimensions>("{\"heightCm\":\"x\"}", pascalOpts, "heightCm", "ProductDimensions");
        AssertPropErr<ProductDimensions>("{\"grossWeightKg\":\"x\"}", pascalOpts, "grossWeightKg", "ProductDimensions");
        AssertPropErr<UnitConversionFactor>("{\"numerator\":\"x\"}", pascalOpts, "numerator", "UnitConversionFactor");
        AssertPropErr<UnitConversionFactor>("{\"denominator\":\"x\"}", pascalOpts, "denominator", "UnitConversionFactor");
        AssertPropErr<CurrencyLiteralProfile>("{\"isoCode\":123}", pascalOpts, "isoCode", "CurrencyLiteralProfile");
        AssertPropErr<CurrencyLiteralProfile>("{\"singularLabel\":123}", pascalOpts, "singularLabel", "CurrencyLiteralProfile");
        AssertPropErr<CurrencyLiteralProfile>("{\"pluralLabel\":123}", pascalOpts, "pluralLabel", "CurrencyLiteralProfile");
        AssertPropErr<StandardPaymentTerm>("{\"dueDays\":\"x\"}", pascalOpts, "dueDays", "StandardPaymentTerm");
        AssertPropErr<StandardPaymentTerm>("{\"discountDays\":\"x\"}", pascalOpts, "discountDays", "StandardPaymentTerm");
        AssertPropErr<StandardPaymentTerm>("{\"discountPercentage\":\"x\"}", pascalOpts, "discountPercentage", "StandardPaymentTerm");
        AssertPropErr<StandardPaymentTerm>("{\"paymentPercentage\":\"x\"}", pascalOpts, "paymentPercentage", "StandardPaymentTerm");
        AssertPropErr<DateDrivenPaymentTerm>("{\"dueDayOfMonth\":\"x\"}", pascalOpts, "dueDayOfMonth", "DateDrivenPaymentTerm");
        AssertPropErr<DateDrivenPaymentTerm>("{\"cutoffDays\":\"x\"}", pascalOpts, "cutoffDays", "DateDrivenPaymentTerm");
        AssertPropErr<DateDrivenPaymentTerm>("{\"monthsAfterInvoice\":\"x\"}", pascalOpts, "monthsAfterInvoice", "DateDrivenPaymentTerm");
        AssertPropErr<DateDrivenPaymentTerm>("{\"discountDayOfMonth\":\"x\"}", pascalOpts, "discountDayOfMonth", "DateDrivenPaymentTerm");
        AssertPropErr<DateDrivenPaymentTerm>("{\"discountPercentage\":\"x\"}", pascalOpts, "discountPercentage", "DateDrivenPaymentTerm");
        AssertPropErr<DateDrivenPaymentTerm>("{\"isEndOfMonth\":\"x\"}", pascalOpts, "isEndOfMonth", "DateDrivenPaymentTerm");
        AssertPropErr<DateDrivenPaymentTerm>("{\"paymentPercentage\":\"x\"}", pascalOpts, "paymentPercentage", "DateDrivenPaymentTerm");
        AssertPropErr<PaymentTermSchedule>("{\"kind\":123}", pascalOpts, "kind", "PaymentTermSchedule");
        AssertPropErr<TripleMoney>("{\"localCurrency\":123}", pascalOpts, "Money", "Expected StartObject");

        // Fresh factory & AotParsableJsonConverter / RegisterSingleValueConverter + CanConvert checks
        ValueObjectJsonConverterFactory.ClearCache();
        var freshOpts = new JsonSerializerOptions().AddValueObjectConverters();
        var svoOpt = TestOptionalSvo.Create("AB", true).Value;
        JsonSerializer.Deserialize<TestOptionalSvo>(JsonSerializer.Serialize(svoOpt, freshOpts), freshOpts)!.Value.Should().Be("AB");
        JsonSerializer.Deserialize<TestCompositeClass>("{\"name\":\"alpha\",\"count\":7}", freshOpts)!.AllowUnsafe.Should().BeFalse();
        JsonSerializer.Deserialize<TestParsableStruct>("\"ok\"", freshOpts).Raw.Should().Be("ok");

        var aotOpts = new JsonSerializerOptions();
        ValueObjectJsonConverterFactory.RegisterParsableConverter<TestParsableStruct>(v => v.Raw, v => v.IsInitialized);
        ValueObjectJsonConverterFactory.RegisterSingleValueConverter<TestOptionalSvo, string>(v => TestOptionalSvo.Create(v));
        aotOpts.AddValueObjectConverters();
        var ps = TestParsableStruct.Parse("ok", CultureInfo.InvariantCulture);
        JsonSerializer.Deserialize<TestParsableStruct>(JsonSerializer.Serialize(ps, aotOpts), aotOpts).Raw.Should().Be("ok");
        JsonSerializer.Deserialize<TestParsableStruct>("{\"code\":\"ok\"}", aotOpts).Raw.Should().Be("ok");
        Action aotUninit = () => _ = JsonSerializer.Serialize(default(TestParsableStruct), aotOpts);
        aotUninit.Should().Throw<JsonException>();
        ValueObjectJsonConverterFactory.ClearCache();

        var customFactory = new ValueObjectJsonConverterFactory();
        customFactory.CanConvert(typeof(Range<int>)).Should().BeTrue();
        customFactory.CanConvert(typeof(TestOptionalSvo)).Should().BeTrue();
        customFactory.CanConvert(typeof(TestParsableStruct)).Should().BeTrue();
        customFactory.CanConvert(typeof(TestCompositeClass)).Should().BeTrue();
        customFactory.CanConvert(typeof(string)).Should().BeFalse();
        Action uninitTri = () => _ = JsonSerializer.Serialize(default(TripleMoney), pascalOpts);
        uninitTri.Should().Throw<JsonException>();
    }

    private sealed class PassThroughStringConverter : JsonConverter<string>
    {
        public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.GetString();
        public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) => writer.WriteStringValue(value);
    }

    private readonly record struct TestStructString(string Value)
    {
        public override string ToString() => Value ?? string.Empty;
    }

    private sealed class TestStructStringConverter : StructStringValueObjectJsonConverter<TestStructString>
    {
        protected override Result<TestStructString> CreateInstance(string value) =>
            value.Length >= 2 ? Result<TestStructString>.Success(new TestStructString(value)) : Result<TestStructString>.Failure(Error.Validation("T", "Too short"));
    }

    private sealed record TestClassString : SingleValueObject<TestClassString, string>
    {
        private TestClassString(string v) : base(v) { }
        public static Result<TestClassString> Create(string v) =>
            v.Length >= 2 ? Result<TestClassString>.Success(new TestClassString(v)) : Result<TestClassString>.Failure(Error.Validation("T", "Too short"));
    }

    private sealed class TestClassStringConverter : StringValueObjectJsonConverter<TestClassString>
    {
        protected override Result<TestClassString> CreateInstance(string value) => TestClassString.Create(value);
    }

    private sealed record TestOptionalSvo : SingleValueObject<TestOptionalSvo, string>
    {
        private TestOptionalSvo(string v) : base(v) { }
        public static Result<TestOptionalSvo> Create(string value, bool trim = false) =>
            value.Length <= 64
                ? Result<TestOptionalSvo>.Success(new TestOptionalSvo(trim ? value.Trim() : value))
                : Result<TestOptionalSvo>.Failure(Error.Validation("Len", "Too long"));
    }

    [SensitiveData]
    private sealed record TestSensitiveSvo : SingleValueObject<TestSensitiveSvo, string>
    {
        private TestSensitiveSvo(string v) : base(v) { }
        public static Result<TestSensitiveSvo> Create(string value) =>
            Result<TestSensitiveSvo>.Failure(Error.Validation("Bad", "Rejected"));
    }

    private sealed class TestCompositeClass
    {
        public string Name { get; }
        public int Count { get; }
        public bool AllowUnsafe { get; }
        private TestCompositeClass(string name, int count, bool allowUnsafe)
        {
            Name = name; Count = count; AllowUnsafe = allowUnsafe;
        }
        public static Result<TestCompositeClass> Create(string name, int count, bool allowUnsafe = false) =>
            count > 0 ? Result<TestCompositeClass>.Success(new TestCompositeClass(name, count, allowUnsafe)) : Result<TestCompositeClass>.Failure(Error.Validation("C", "Bad"));
    }

    private readonly struct TestCompositeStruct
    {
        public bool IsInitialized => false;
        public string Name { get; }
        private TestCompositeStruct(string name) => Name = name;
        public static Result<TestCompositeStruct> Create(string name) => Result<TestCompositeStruct>.Success(new TestCompositeStruct(name));
    }

    private readonly struct TestParsableStruct : IParsable<TestParsableStruct>
    {
        public bool IsInitialized => Raw is not null;
        public string Raw { get; }
        private TestParsableStruct(string raw) => Raw = raw;
        public override string ToString() => Raw ?? string.Empty;
        public static TestParsableStruct Parse(string s, IFormatProvider? provider) => new(s);
        public static bool TryParse(string? s, IFormatProvider? provider, out TestParsableStruct result)
        {
            if (s is not null) { result = new(s); return true; }
            result = default; return false;
        }
    }

    [SensitiveData]
    private sealed class TestSensitiveParsableClass : IParsable<TestSensitiveParsableClass>
    {
        public string Value { get; }
        private TestSensitiveParsableClass(string v) => Value = v;
        public override string ToString() => "[MASKED]";
        public static TestSensitiveParsableClass Parse(string s, IFormatProvider? provider) => new(s);
        public static bool TryParse(string? s, IFormatProvider? provider, out TestSensitiveParsableClass result)
        {
            result = new(s ?? string.Empty); return true;
        }
    }

    private sealed class CustomPrefixStringConverter : JsonConverter<string>
    {
        public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            string? s = reader.GetString();
            return s is not null && s.StartsWith("CUSTOM:", StringComparison.Ordinal) ? s.Substring(7) : s;
        }

        public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
            => writer.WriteStringValue("CUSTOM:" + value);
    }

    private sealed class PrefixedNamingPolicy : JsonNamingPolicy
    {
        public override string ConvertName(string name) => "p_" + name;
    }

    private readonly struct CustomNonSystemStruct { }

    [SensitiveData]
    private readonly struct TestSensitiveParsableStruct : IParsable<TestSensitiveParsableStruct>
    {
        public string Value { get; }
        public bool IsInitialized => Value is not null;
        private TestSensitiveParsableStruct(string v) => Value = v;
        public override string ToString() => "[MASKED]";
        public static TestSensitiveParsableStruct Parse(string s, IFormatProvider? provider) => new(s);
        public static bool TryParse(string? s, IFormatProvider? provider, out TestSensitiveParsableStruct result)
        {
            result = new(s ?? string.Empty); return true;
        }
    }

    [SensitiveData]
    private sealed record TestSensitiveReflectionSvo : SingleValueObject<TestSensitiveReflectionSvo, string>
    {
        private TestSensitiveReflectionSvo(string v) : base(v) { }
        public static Result<TestSensitiveReflectionSvo> Create(string value) =>
            value.StartsWith("secret", StringComparison.Ordinal)
                ? Result<TestSensitiveReflectionSvo>.Failure(Error.Validation("S", "Bad"))
                : Result<TestSensitiveReflectionSvo>.Success(new TestSensitiveReflectionSvo(value));
    }

    private readonly struct TestFlagInitParsableStruct : IParsable<TestFlagInitParsableStruct>
    {
        public string Raw { get; }
        public bool IsInitialized { get; }
        public TestFlagInitParsableStruct(string raw, bool isInitialized) { Raw = raw; IsInitialized = isInitialized; }
        public override string ToString() => Raw ?? string.Empty;
        public static TestFlagInitParsableStruct Parse(string s, IFormatProvider? provider) => new(s, true);
        public static bool TryParse(string? s, IFormatProvider? provider, out TestFlagInitParsableStruct result)
        {
            result = new(s ?? string.Empty, true); return true;
        }
    }

    private sealed class TestSameArityComposite : IValueObject<TestSameArityComposite>
    {
        public string Name { get; }
        public string Source { get; }
        private TestSameArityComposite(string name, string source) { Name = name; Source = source; }
        public static Result<TestSameArityComposite> Create(string name, int mode = 1) => Result<TestSameArityComposite>.Success(new TestSameArityComposite(name, "FIRST"));
        public static Result<TestSameArityComposite> Create(string name, string alt = "x") => Result<TestSameArityComposite>.Success(new TestSameArityComposite(name, "SECOND"));
        public bool Equals(TestSameArityComposite? other) => other is not null && Name == other.Name && Source == other.Source;
        public override bool Equals(object? obj) => Equals(obj as TestSameArityComposite);
        public override int GetHashCode() => HashCode.Combine(Name, Source);
    }

    private readonly struct TestAotCustomFormatStruct : IParsable<TestAotCustomFormatStruct>
    {
        public string Raw { get; }
        public bool Flag { get; }
        public TestAotCustomFormatStruct(string raw, bool flag) { Raw = raw; Flag = flag; }
        public override string ToString() => "RAW";
        public static TestAotCustomFormatStruct Parse(string s, IFormatProvider? provider) => new(s, true);
        public static bool TryParse(string? s, IFormatProvider? provider, out TestAotCustomFormatStruct result)
        {
            result = new(s ?? string.Empty, true); return true;
        }
    }

    private sealed class TestMultiOverloadComposite : IValueObject<TestMultiOverloadComposite>
    {
        public string Name { get; }
        public int? OptNum { get; }
        public int Extra { get; }
        public bool WasValidated { get; }
        public int InternalVersion { get; }
        private TestMultiOverloadComposite(string name, int? optNum, int extra, bool wasValidated, int internalVersion)
        {
            Name = name; OptNum = optNum; Extra = extra; WasValidated = wasValidated; InternalVersion = internalVersion;
        }

        public static Result<TestMultiOverloadComposite> Create(string name) => Result<TestMultiOverloadComposite>.Success(new TestMultiOverloadComposite(name, null, 1, true, 0));
        public static Result<TestMultiOverloadComposite> Create(string name, int? optNum) => Result<TestMultiOverloadComposite>.Success(new TestMultiOverloadComposite(name, optNum, 2, true, 0));
        public static Result<TestMultiOverloadComposite> Create(string name, int? optNum, int extra = 3, bool validateCheckDigit = true, int internalVersion = 99) => Result<TestMultiOverloadComposite>.Success(new TestMultiOverloadComposite(name, optNum, extra, validateCheckDigit, internalVersion));
        public static Result<TestMultiOverloadComposite> Create(ReadOnlySpan<char> name, int? optNum, int extra, int ignored, bool unused, int v) => Result<TestMultiOverloadComposite>.Failure(Error.Validation("Span", "Span"));
        public bool Equals(TestMultiOverloadComposite? other) => other is not null && Name == other.Name && OptNum == other.OptNum && Extra == other.Extra && WasValidated == other.WasValidated && InternalVersion == other.InternalVersion;
        public override bool Equals(object? obj) => Equals(obj as TestMultiOverloadComposite);
        public override int GetHashCode() => HashCode.Combine(Name, OptNum, Extra, WasValidated, InternalVersion);
    }

    private sealed record TestMixedOverloadSvo : SingleValueObject<TestMixedOverloadSvo, string>
    {
        private TestMixedOverloadSvo(string v) : base(v) { }
        public static Result<TestMixedOverloadSvo> Create(string value, object requiredNonOptional) =>
            Result<TestMixedOverloadSvo>.Failure(Error.Validation("Req", "Required"));
        public static Result<TestMixedOverloadSvo> Create(string value, bool trim = true) =>
            Result<TestMixedOverloadSvo>.Success(new TestMixedOverloadSvo(trim ? value.Trim() : value));
    }

    private sealed record TestExactAndOptSvo : SingleValueObject<TestExactAndOptSvo, string>
    {
        private TestExactAndOptSvo(string v) : base(v) { }
        public static Result<TestExactAndOptSvo> Create(string value, int fail = 0) =>
            Result<TestExactAndOptSvo>.Failure(Error.Validation("Fail", "Opt"));
        public static Result<TestExactAndOptSvo> Create(string value) =>
            Result<TestExactAndOptSvo>.Success(new TestExactAndOptSvo(value));
    }

    private sealed class UpperNamingPolicy : JsonNamingPolicy
    {
        public override string ConvertName(string name) => name.ToUpperInvariant();
    }

    private sealed class NullStringConverter : JsonConverter<string>
    {
        public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            _ = reader.GetString();
            return null;
        }

        public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
            => writer.WriteStringValue(value);
    }

    private abstract class AbstractDummyVo { }

    private sealed record NoCreateDummyVo : IValueObject<NoCreateDummyVo>;

    private readonly struct TestAotNoInitStruct : IParsable<TestAotNoInitStruct>
    {
        public string Raw { get; }
        private TestAotNoInitStruct(string raw) => Raw = raw;
        public override string ToString() => Raw ?? string.Empty;
        public static TestAotNoInitStruct Parse(string s, IFormatProvider? provider) => new(s);
        public static bool TryParse(string? s, IFormatProvider? provider, out TestAotNoInitStruct result)
        {
            if (s is not null) { result = new(s); return true; }
            result = default; return false;
        }
    }

    private readonly struct TestNoInitParsableStruct : IParsable<TestNoInitParsableStruct>
    {
        public string Raw { get; }
        private TestNoInitParsableStruct(string raw) => Raw = raw;
        public override string ToString() => Raw ?? string.Empty;
        public static TestNoInitParsableStruct Parse(string s, IFormatProvider? provider) => new(s);
        public static bool TryParse(string? s, IFormatProvider? provider, out TestNoInitParsableStruct result)
        {
            if (s is not null) { result = new(s); return true; }
            result = default; return false;
        }
    }

    private sealed record TestMultiCreateComposite : IValueObject<TestMultiCreateComposite>
    {
        public string Name { get; }
        public string? Middle { get; }
        private TestMultiCreateComposite(string name, string? middle)
        {
            Name = name;
            Middle = middle;
        }

        public static string Create() => "not-a-result";
        public static Result<TestMultiCreateComposite> Create(string name, string? middle) =>
            name == "bad"
                ? Result<TestMultiCreateComposite>.Failure(Error.Validation("MC", "Bad multi name"))
                : Result<TestMultiCreateComposite>.Success(new TestMultiCreateComposite(name, middle));
    }

    private readonly record struct TestNoInitCompositeStruct : IValueObject<TestNoInitCompositeStruct>
    {
        public string Label { get; }
        private TestNoInitCompositeStruct(string label) => Label = label;
        public static Result<TestNoInitCompositeStruct> Create(string label) => Result<TestNoInitCompositeStruct>.Success(new TestNoInitCompositeStruct(label));
    }

    private sealed record TestOptionalChainSvo : SingleValueObject<TestOptionalChainSvo, string>
    {
        private TestOptionalChainSvo(string v) : base(v) { }
        public static Result<TestOptionalChainSvo> Create(int unused) => Result<TestOptionalChainSvo>.Failure(Error.Validation("Unused", "Unused"));
        public static Result<TestOptionalChainSvo> Create(string value, bool trim = false, int maxLen = 50) =>
            value.Length <= maxLen
                ? Result<TestOptionalChainSvo>.Success(new TestOptionalChainSvo(trim ? value.Trim() : value))
                : Result<TestOptionalChainSvo>.Failure(Error.Validation("Len", "Too long"));
    }

    [Fact]
    public void JsonConverters_StrykerRound5_KillsFactoryCacheHandleNullAndEdgeMutants()
    {
        ValueObjectJsonConverterFactory.ClearCache();
        var factory = new ValueObjectJsonConverterFactory();
        var opts = new JsonSerializerOptions().AddValueObjectConverters();
        var upperOpts = new JsonSerializerOptions { PropertyNamingPolicy = new UpperNamingPolicy() }.AddValueObjectConverters();
        var prefOpts = new JsonSerializerOptions { PropertyNamingPolicy = new PrefixedNamingPolicy() }.AddValueObjectConverters();

        // 1. Factory null guards (exact ParamName), Cache reference identity, CanConvert guards
        Action nullCan = () => _ = factory.CanConvert(null!);
        nullCan.Should().Throw<ArgumentNullException>().Which.ParamName.Should().Be("typeToConvert");
        Action nullCreate = () => _ = factory.CreateConverter(null!, opts);
        nullCreate.Should().Throw<ArgumentNullException>().Which.ParamName.Should().Be("typeToConvert");
        factory.CanConvert(typeof(Email)).Should().BeTrue();
        factory.CanConvert(typeof(int)).Should().BeFalse();
        factory.CanConvert(typeof(DayOfWeek)).Should().BeFalse();
        factory.CanConvert(typeof(Guid)).Should().BeFalse();
        factory.CanConvert(typeof(CustomNonSystemStruct)).Should().BeFalse();
        factory.CanConvert(typeof(AbstractDummyVo)).Should().BeFalse();
        factory.CanConvert(typeof(NoCreateDummyVo)).Should().BeFalse();

        ReferenceEquals(factory.CreateConverter(typeof(Email), opts), factory.CreateConverter(typeof(Email), opts)).Should().BeTrue();
        ReferenceEquals(factory.CreateConverter(typeof(Range<decimal>), opts), factory.CreateConverter(typeof(Range<decimal>), opts)).Should().BeTrue();
        ReferenceEquals(factory.CreateConverter(typeof(TestOptionalChainSvo), opts), factory.CreateConverter(typeof(TestOptionalChainSvo), opts)).Should().BeTrue();
        ReferenceEquals(factory.CreateConverter(typeof(TestNoInitParsableStruct), opts), factory.CreateConverter(typeof(TestNoInitParsableStruct), opts)).Should().BeTrue();
        ReferenceEquals(factory.CreateConverter(typeof(TestMultiCreateComposite), opts), factory.CreateConverter(typeof(TestMultiCreateComposite), opts)).Should().BeTrue();

        // 2. HandleNull checks via factory directly (bypasses any type-level [JsonConverter] attributes)
        ((JsonConverter<MiddleName>)factory.CreateConverter(typeof(MiddleName), opts)!).HandleNull.Should().BeTrue();
        ((JsonConverter<IsoCountry>)factory.CreateConverter(typeof(IsoCountry), opts)!).HandleNull.Should().BeTrue();
        ((JsonConverter<StandardPaymentTerm>)factory.CreateConverter(typeof(StandardPaymentTerm), opts)!).HandleNull.Should().BeTrue();
        ((JsonConverter<DateDrivenPaymentTerm>)factory.CreateConverter(typeof(DateDrivenPaymentTerm), opts)!).HandleNull.Should().BeTrue();
        ((JsonConverter<PaymentTermSchedule>)factory.CreateConverter(typeof(PaymentTermSchedule), opts)!).HandleNull.Should().BeTrue();
        ((JsonConverter<TestMultiCreateComposite>)factory.CreateConverter(typeof(TestMultiCreateComposite), opts)!).HandleNull.Should().BeTrue();
        ((JsonConverter<TestOptionalChainSvo>)factory.CreateConverter(typeof(TestOptionalChainSvo), opts)!).HandleNull.Should().BeTrue();

        // 3. Write(null!, ...) ArgumentNullException guards
        static void AssertWriteNullThrows<T>(JsonSerializerOptions o, T val)
        {
            var conv = (JsonConverter<T>)o.GetConverter(typeof(T));
            Action act = () => conv.Write(null!, val, o);
            act.Should().Throw<ArgumentNullException>();
        }

        AssertWriteNullThrows(opts, GeoCoordinate.Create(18.5, -69.9).Value);
        AssertWriteNullThrows(opts, DateRange.Create(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 2)).Value);
        AssertWriteNullThrows(opts, TimeRange.Create(new TimeOnly(9, 0), new TimeOnly(17, 0)).Value);
        AssertWriteNullThrows(opts, PhysicalDimensions.Create(1m, 2m, 3m).Value);
        AssertWriteNullThrows(opts, ProductDimensions.Create(1m, 2m, 3m, 4m).Value);
        AssertWriteNullThrows(opts, UnitConversionFactor.Create(2m, 1m).Value);
        AssertWriteNullThrows(opts, CurrencyLiteralProfile.Create("USD", "Dollar", "Dollars").Value);
        AssertWriteNullThrows(opts, StandardPaymentTerm.Create(30).Value);
        AssertWriteNullThrows(opts, DateDrivenPaymentTerm.Create(15).Value);
        AssertWriteNullThrows<PaymentTermSchedule>(opts, StandardPaymentTerm.Create(30).Value);
        AssertWriteNullThrows(opts, ContactInfo.Create("a@example.com").Value);
        AssertWriteNullThrows(opts, IsoCountry.FromCode("DO").Value);
        AssertWriteNullThrows(opts, Money.Create(10m, CurrencyCode.USD).Value);
        AssertWriteNullThrows(opts, ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 60m).Value);
        AssertWriteNullThrows(opts, JsonSerializer.Deserialize<Address>("{\"street\":\"1 Main\",\"city\":\"Santo Domingo\",\"state\":\"DN\",\"country\":\"DO\"}", opts)!);
        AssertWriteNullThrows(opts, FullName.Create("Ana", "Lopez").Value);
        AssertWriteNullThrows(opts, Quantity.Parse("5", CultureInfo.InvariantCulture));
        AssertWriteNullThrows(opts, Percentage.Parse("10", CultureInfo.InvariantCulture));
        AssertWriteNullThrows(opts, BusinessDate.Parse("2026-01-02", CultureInfo.InvariantCulture));
        AssertWriteNullThrows(opts, MiddleName.Create("Marie").Value);
        AssertWriteNullThrows(opts, EricksonLopez.ValueObjects.Range<int>.Create(1, 5).Value);
        AssertWriteNullThrows(opts, Email.Create("a@example.com").Value);
        AssertWriteNullThrows(opts, TestOptionalChainSvo.Create("ok").Value);
        AssertWriteNullThrows(opts, TestNoInitParsableStruct.Parse("ok", CultureInfo.InvariantCulture));
        AssertWriteNullThrows(opts, TestMultiCreateComposite.Create("ok", null).Value);

        // 4. JsonReaderHelper truncated non-final blocks + MassWeight formatting
        var addrConv = (JsonConverter<Address>)opts.GetConverter(typeof(Address));
        Action truncAfterProp = () =>
        {
            var r = new Utf8JsonReader("{\"street\":"u8, isFinalBlock: false, state: default);
            r.Read();
            _ = addrConv.Read(ref r, typeof(Address), opts);
        };
        truncAfterProp.Should().Throw<JsonException>().Which.Message.Should().Contain("Unexpected end of JSON after property 'street'");

        Action truncSkip = () =>
        {
            var r = new Utf8JsonReader("{\"unknown\":"u8, isFinalBlock: false, state: default);
            r.Read();
            _ = addrConv.Read(ref r, typeof(Address), opts);
        };
        truncSkip.Should().Throw<JsonException>().Which.Message.Should().Contain("Unexpected end of JSON while skipping property");

        var pdMass = PhysicalDimensions.Create(1m, 2m, 3m, DimensionUnit.Centimeter, MassWeight.Create(1.500m, WeightUnit.Kilogram).Value).Value;
        JsonSerializer.Serialize(pdMass, opts).Should().Contain("\"1.5 kg\"");

        // 5. PrefixedNamingPolicy alias checks + unknown/null checks across ExchangeRate, Money, Range, FullName, PhysicalDimensions, Geo, TripleMoney
        JsonSerializer.Deserialize<Address>("{\"street\":\"1 Main\",\"city\":\"SD\",\"p_State\":\"DN\",\"country\":\"DO\"}", prefOpts)!
            .Province.Should().Be("DN");
        JsonSerializer.Deserialize<ExchangeRate>("{\"p_SourceCurrency\":\"USD\",\"p_TargetCurrency\":\"DOP\",\"rate\":60}", prefOpts)!
            .Rate.Should().Be(60m);
        JsonSerializer.Deserialize<ExchangeRate>("{\"extra\":1,\"fromCurrency\":\"USD\",\"toCurrency\":\"DOP\",\"rate\":60}", opts)!
            .Rate.Should().Be(60m);
        Action erNullFrom = () => _ = JsonSerializer.Deserialize<ExchangeRate>("{\"fromCurrency\":null,\"toCurrency\":\"USD\",\"rate\":1}", opts);
        erNullFrom.Should().Throw<JsonException>().Which.Message.Should().Contain("requires a 'fromCurrency'");
        Action erNullTo = () => _ = JsonSerializer.Deserialize<ExchangeRate>("{\"fromCurrency\":\"USD\",\"toCurrency\":null,\"rate\":1}", opts);
        erNullTo.Should().Throw<JsonException>().Which.Message.Should().Contain("requires a 'toCurrency'");
        Action erBlankFrom = () => _ = JsonSerializer.Deserialize<ExchangeRate>("{\"fromCurrency\":\"   \",\"toCurrency\":\"USD\",\"rate\":1}", opts);
        erBlankFrom.Should().Throw<JsonException>();
        Action erBlankTo = () => _ = JsonSerializer.Deserialize<ExchangeRate>("{\"fromCurrency\":\"USD\",\"toCurrency\":\"   \",\"rate\":1}", opts);
        erBlankTo.Should().Throw<JsonException>();

        JsonSerializer.Deserialize<Money>("{\"amount\":10,\"p_CurrencyCode\":\"USD\"}", prefOpts)!.Currency.Should().Be(CurrencyCode.USD);
        Action moneyNullCur = () => _ = JsonSerializer.Deserialize<Money>("{\"amount\":10,\"currency\":null}", opts);
        moneyNullCur.Should().Throw<JsonException>().Which.Message.Should().Contain("requires a 'currency'");
        Action moneyBlankCur = () => _ = JsonSerializer.Deserialize<Money>("{\"amount\":10,\"currency\":\"   \"}", opts);
        moneyBlankCur.Should().Throw<JsonException>();

        var fn = FullName.Create("Ana", "Lopez").Value;
        JsonSerializer.Serialize(fn, opts).Should().Contain("\"value\":\"Ana Lopez\"");
        JsonSerializer.Serialize(fn, prefOpts).Should().Contain("\"p_Value\":\"Ana Lopez\"");

        var rangeConv = (JsonConverter<EricksonLopez.ValueObjects.Range<int>>)opts.GetConverter(typeof(EricksonLopez.ValueObjects.Range<int>));
        JsonSerializer.Deserialize<EricksonLopez.ValueObjects.Range<int>>("{\"extra\":1,\"start\":1,\"end\":5}", opts).Start.Should().Be(1);
        Action rangeTruncStart = () => { var r = new Utf8JsonReader("{\"start\":"u8, false, default); r.Read(); _ = rangeConv.Read(ref r, typeof(EricksonLopez.ValueObjects.Range<int>), opts); };
        rangeTruncStart.Should().Throw<JsonException>().Which.Message.Should().Contain("when deserializing Range.");
        Action rangeTruncEnd = () => { var r = new Utf8JsonReader("{\"start\":1,\"end\":"u8, false, default); r.Read(); _ = rangeConv.Read(ref r, typeof(EricksonLopez.ValueObjects.Range<int>), opts); };
        rangeTruncEnd.Should().Throw<JsonException>().Which.Message.Should().Contain("when deserializing Range.");
        Action rangeTruncSkip = () => { var r = new Utf8JsonReader("{\"other\":"u8, false, default); r.Read(); _ = rangeConv.Read(ref r, typeof(EricksonLopez.ValueObjects.Range<int>), opts); };
        rangeTruncSkip.Should().Throw<JsonException>().Which.Message.Should().Contain("while skipping property in Range.");

        var geoHigh = GeoCoordinate.Create(18.123456789012345, -69.98765432109876).Value;
        JsonSerializer.Serialize(geoHigh, opts).Should().Be($"\"{geoHigh.ToString("G17", CultureInfo.InvariantCulture)}\"");

        // 6. PhysicalDimensions partial/missing props + truncated unit/grossWeight
        var pdConv = (JsonConverter<PhysicalDimensions>)opts.GetConverter(typeof(PhysicalDimensions));
        Action pdEmpty = () => _ = JsonSerializer.Deserialize<PhysicalDimensions>("{}", opts);
        pdEmpty.Should().Throw<JsonException>();
        Action pdOnlyGross = () => _ = JsonSerializer.Deserialize<PhysicalDimensions>("{\"grossWeight\":\"1 kg\"}", opts);
        pdOnlyGross.Should().Throw<JsonException>();
        Action pdNoLength = () => _ = JsonSerializer.Deserialize<PhysicalDimensions>("{\"width\":2,\"height\":3}", opts);
        pdNoLength.Should().Throw<JsonException>();
        Action pdNoHeight = () => _ = JsonSerializer.Deserialize<PhysicalDimensions>("{\"length\":1,\"width\":2}", opts);
        pdNoHeight.Should().Throw<JsonException>();
        Action pdTruncUnit = () => { var r = new Utf8JsonReader("{\"unit\":"u8, false, default); r.Read(); _ = pdConv.Read(ref r, typeof(PhysicalDimensions), opts); };
        pdTruncUnit.Should().Throw<JsonException>().Which.Message.Should().Contain("after property 'unit'");
        Action pdTruncWt = () => { var r = new Utf8JsonReader("{\"grossWeight\":"u8, false, default); r.Read(); _ = pdConv.Read(ref r, typeof(PhysicalDimensions), opts); };
        pdTruncWt.Should().Throw<JsonException>().Which.Message.Should().Contain("after property 'grossWeight'");
        JsonSerializer.Deserialize<PhysicalDimensions>("{\"length\":1,\"width\":2,\"height\":3,\"unit\":\"millimeter\"}", opts)
            .Unit.Should().Be(DimensionUnit.Millimeter);
        Action pdBlankUnit = () => _ = JsonSerializer.Deserialize<PhysicalDimensions>("{\"length\":1,\"width\":2,\"height\":3,\"unit\":\"   \"}", opts);
        pdBlankUnit.Should().Throw<JsonException>();
        Action pdBlankGross = () => _ = JsonSerializer.Deserialize<PhysicalDimensions>("{\"length\":1,\"width\":2,\"height\":3,\"grossWeight\":\"   \"}", opts);
        pdBlankGross.Should().Throw<JsonException>();
        JsonSerializer.Deserialize<PhysicalDimensions>("{\"length\":1,\"width\":2,\"height\":3,\"grossWeight\":null}", opts)
            .GrossWeight.Should().BeNull();
        Action pdBadWtObj = () => _ = JsonSerializer.Deserialize<PhysicalDimensions>("{\"length\":1,\"width\":2,\"height\":3,\"grossWeight\":{\"value\":1,\"unit\":\"kg\"}}", opts);
        pdBadWtObj.Should().Throw<JsonException>();

        // 7. IsoCountry PrefixedNamingPolicy aliases, empty, unknown prop
        JsonSerializer.Deserialize<IsoCountry>("{\"p_CodeOrName\":\"DO\"}", prefOpts)!.Alpha2.Should().Be("DO");
        JsonSerializer.Deserialize<IsoCountry>("{\"p_Value\":\"DO\"}", prefOpts)!.Alpha2.Should().Be("DO");
        JsonSerializer.Deserialize<IsoCountry>("{\"alpha2\":\"   \",\"alpha3\":\"DOM\"}", opts)!.Alpha2.Should().Be("DO");
        JsonSerializer.Deserialize<IsoCountry>("{\"alpha2\":\"DO\",\"alpha3\":\"USA\"}", opts)!.Alpha2.Should().Be("DO");
        JsonSerializer.Deserialize<IsoCountry>("{\"englishName\":\"United States\"}", opts)!.Alpha2.Should().Be("US");
        Action isoUnknown = () => _ = JsonSerializer.Deserialize<IsoCountry>("{\"unknown\":1}", opts);
        isoUnknown.Should().Throw<JsonException>();
        Action isoEmpty = () => _ = JsonSerializer.Deserialize<IsoCountry>("{}", opts);
        isoEmpty.Should().Throw<JsonException>();

        // 8. ProductDimensions, TripleMoney truncated + missing foreign, CurrencyLiteralProfile missing singularLabel
        var ciPhoneOnly = ContactInfo.Create(null, "+18095550000").Value;
        JsonSerializer.Serialize(ciPhoneOnly, opts).Should().Contain("\"email\":null");
        Action prodMissingL = () => _ = JsonSerializer.Deserialize<ProductDimensions>("{\"widthCm\":2,\"heightCm\":3,\"grossWeightKg\":4}", opts);
        prodMissingL.Should().Throw<JsonException>();
        Action prodMissingW = () => _ = JsonSerializer.Deserialize<ProductDimensions>("{\"lengthCm\":1,\"heightCm\":2,\"grossWeightKg\":3}", opts);
        prodMissingW.Should().Throw<JsonException>();
        Action prodMissingH = () => _ = JsonSerializer.Deserialize<ProductDimensions>("{\"lengthCm\":1,\"widthCm\":2,\"grossWeightKg\":3}", opts);
        prodMissingH.Should().Throw<JsonException>();
        Action prodMissingWeight = () => _ = JsonSerializer.Deserialize<ProductDimensions>("{\"lengthCm\":1,\"widthCm\":2,\"heightCm\":3}", opts);
        prodMissingWeight.Should().Throw<JsonException>();

        var triConv = (JsonConverter<TripleMoney>)opts.GetConverter(typeof(TripleMoney));
        Action triTruncL = () => { var r = new Utf8JsonReader("{\"localCurrency\":"u8, false, default); r.Read(); _ = triConv.Read(ref r, typeof(TripleMoney), opts); };
        triTruncL.Should().Throw<JsonException>().Which.Message.Should().Contain("after property 'localCurrency'");
        Action triTruncF = () => { var r = new Utf8JsonReader("{\"foreignCurrency\":"u8, false, default); r.Read(); _ = triConv.Read(ref r, typeof(TripleMoney), opts); };
        triTruncF.Should().Throw<JsonException>().Which.Message.Should().Contain("after property 'foreignCurrency'");
        Action triTruncS = () => { var r = new Utf8JsonReader("{\"systemCurrency\":"u8, false, default); r.Read(); _ = triConv.Read(ref r, typeof(TripleMoney), opts); };
        triTruncS.Should().Throw<JsonException>().Which.Message.Should().Contain("after property 'systemCurrency'");
        Action triMissingF = () => _ = JsonSerializer.Deserialize<TripleMoney>("{\"localCurrency\":{\"amount\":1,\"currency\":\"DOP\"},\"systemCurrency\":{\"amount\":1,\"currency\":\"USD\"}}", opts);
        triMissingF.Should().Throw<JsonException>();
        Action triMissingSys = () => _ = JsonSerializer.Deserialize<TripleMoney>("{\"localCurrency\":{\"amount\":1,\"currency\":\"DOP\"},\"foreignCurrency\":{\"amount\":1,\"currency\":\"USD\"}}", opts);
        triMissingSys.Should().Throw<JsonException>();
        using (var triMs = new MemoryStream())
        using (var triW = new Utf8JsonWriter(triMs))
        {
            Action triUninit = () => triConv.Write(triW, default, opts);
            triUninit.Should().Throw<JsonException>().Which.Message.Should().Be("Cannot serialize an uninitialized struct Value Object.");
            triW.BytesPending.Should().Be(0);
            triMs.Length.Should().Be(0);
        }
        Action clpMissingIso = () => _ = JsonSerializer.Deserialize<CurrencyLiteralProfile>("{\"singularLabel\":\"Dollar\",\"pluralLabel\":\"Dollars\"}", opts);
        clpMissingIso.Should().Throw<JsonException>();
        Action clpMissingSing = () => _ = JsonSerializer.Deserialize<CurrencyLiteralProfile>("{\"isoCode\":\"USD\",\"pluralLabel\":\"Dollars\"}", opts);
        clpMissingSing.Should().Throw<JsonException>();
        Action clpMissingPlural = () => _ = JsonSerializer.Deserialize<CurrencyLiteralProfile>("{\"isoCode\":\"USD\",\"singularLabel\":\"Dollar\"}", opts);
        clpMissingPlural.Should().Throw<JsonException>();

        // 9. PaymentTermSchedule lookahead, Standard/DateDriven writeKind false + PrefixedNamingPolicy
        var sTerm = StandardPaymentTerm.Create(30).Value;
        JsonSerializer.Serialize(sTerm, opts).Should().NotContain("\"kind\"");
        JsonSerializer.Serialize(sTerm, prefOpts).Should().Contain("\"p_PaymentPercentage\":100");
        JsonSerializer.Deserialize<StandardPaymentTerm>("{\"dueDays\":30,\"p_PaymentPercentage\":25}", prefOpts)!.PaymentPercentage.Should().Be(25m);
        JsonSerializer.Serialize<PaymentTermSchedule>(sTerm, opts).Should().Contain("\"kind\":\"standard\"");
        JsonSerializer.Serialize<PaymentTermSchedule>(sTerm, prefOpts).Should().Contain("\"p_Kind\":\"standard\"");
        var dTerm = DateDrivenPaymentTerm.Create(15, cutoffDays: 5, monthsAfterInvoice: 1, paymentPercentage: 50m).Value;
        JsonSerializer.Serialize(dTerm, opts).Should().NotContain("\"kind\"");
        JsonSerializer.Serialize(dTerm, prefOpts).Should().Contain("\"p_MonthsAfterInvoice\":1");
        JsonSerializer.Serialize(dTerm, prefOpts).Should().Contain("\"p_PaymentPercentage\":50");
        var ddPrefRead = JsonSerializer.Deserialize<DateDrivenPaymentTerm>("{\"dueDayOfMonth\":15,\"p_MonthsAfterInvoice\":2,\"p_PaymentPercentage\":25}", prefOpts)!;
        ddPrefRead.MonthsAfterInvoice.Should().Be(2);
        ddPrefRead.PaymentPercentage.Should().Be(25m);
        JsonSerializer.Serialize<PaymentTermSchedule>(dTerm, opts).Should().Contain("\"kind\":\"dateDriven\"");
        JsonSerializer.Serialize<PaymentTermSchedule>(dTerm, prefOpts).Should().Contain("\"p_Kind\":\"dateDriven\"");
        JsonSerializer.Deserialize<PaymentTermSchedule>("{\"dueDays\":30}", opts).Should().BeOfType<StandardPaymentTerm>();
        JsonSerializer.Deserialize<PaymentTermSchedule>("{\"kind\":\"standard\",\"dueDays\":30,\"isEndOfMonth\":true}", opts).Should().BeOfType<StandardPaymentTerm>();
        JsonSerializer.Deserialize<PaymentTermSchedule>("{\"dueDayOfMonth\":15,\"kind\":\"standard\"}", opts).Should().BeOfType<DateDrivenPaymentTerm>();
        JsonSerializer.Deserialize<PaymentTermSchedule>("{\"p_IsEndOfMonth\":true}", prefOpts).Should().BeOfType<DateDrivenPaymentTerm>();
        JsonSerializer.Deserialize<PaymentTermSchedule>("{\"p_IsEndOfMonth\":true,\"dueDayOfMonth\":28}", prefOpts).Should().BeOfType<DateDrivenPaymentTerm>();
        Action ptEmptyLookahead = () => _ = JsonSerializer.Deserialize<PaymentTermSchedule>("{}", opts);
        ptEmptyLookahead.Should().Throw<JsonException>().Which.Message.Should().Contain("requires 'dueDays'");
        JsonSerializer.Serialize<PaymentTermSchedule?>(null, opts).Should().Be("null");
        Action ptNotObj = () => _ = JsonSerializer.Deserialize<PaymentTermSchedule>("\"bad\"", opts);
        ptNotObj.Should().Throw<JsonException>().Which.Message.Should().Contain("PaymentTermSchedule");

        // 10. CoreSingleValueObject custom converter + ReadCodeOrValueObjectPayload + Reflection + Composite + Parsable + AotParsable edges
        var customStrOpts = new JsonSerializerOptions();
        customStrOpts.Converters.Add(new CustomPrefixStringConverter());
        customStrOpts.AddValueObjectConverters();
        var midConv = (JsonConverter<MiddleName>)factory.CreateConverter(typeof(MiddleName), customStrOpts)!;
        var mid = MiddleName.Create("Marie").Value;
        string midCustomJson = JsonSerializer.Serialize(mid, customStrOpts);
        midCustomJson.Should().Be("\"CUSTOM:Marie\"");
        JsonSerializer.Deserialize<MiddleName>(midCustomJson, customStrOpts)!.Value.Should().Be("Marie");
        using (var ms = new MemoryStream())
        using (var w = new Utf8JsonWriter(ms))
        {
            midConv.Write(w, mid, customStrOpts);
            w.Flush();
            Encoding.UTF8.GetString(ms.ToArray()).Should().Be("\"CUSTOM:Marie\"");
        }
        Action midNum = () =>
        {
            var r = new Utf8JsonReader("123"u8);
            r.Read();
            _ = ((JsonConverter<MiddleName>)factory.CreateConverter(typeof(MiddleName), opts)!).Read(ref r, typeof(MiddleName), opts);
        };
        midNum.Should().Throw<JsonException>().Which.Message.Should().Contain("Expected String token");

        var nullStrOpts = new JsonSerializerOptions();
        nullStrOpts.Converters.Add(new NullStringConverter());
        nullStrOpts.AddValueObjectConverters();
        JsonSerializer.Deserialize<TestOptionalChainSvo>("\"anything\"", nullStrOpts).Should().BeNull();

        JsonSerializer.Deserialize<TestMixedOverloadSvo>("\"  trimmed  \"", opts)!.Value.Should().Be("trimmed");
        JsonSerializer.Deserialize<TestExactAndOptSvo>("\"exact\"", opts)!.Value.Should().Be("exact");

        ValueObjectJsonConverterFactory.ClearCache();
        ValueObjectJsonConverterFactory.RegisterSingleValueConverter<TestSensitiveSvo, string>(TestSensitiveSvo.Create);
        var coreSensOpts = new JsonSerializerOptions().AddValueObjectConverters();
        Action coreSensFail = () => _ = JsonSerializer.Deserialize<TestSensitiveSvo>("\"secret-123\"", coreSensOpts);
        coreSensFail.Should().Throw<JsonException>().Which.Message.Should().NotContain("secret-123");
        Action reflSensFail = () => _ = JsonSerializer.Deserialize<TestSensitiveReflectionSvo>("\"secret-456\"", opts);
        reflSensFail.Should().Throw<JsonException>().Which.Message.Should().NotContain("secret-456");
        var reflSensOk = JsonSerializer.Deserialize<TestSensitiveReflectionSvo>("\"ok-val\"", opts)!;
        JsonSerializer.Serialize(reflSensOk, customStrOpts).Should().Be("\"CUSTOM:ok-val\"");

        string exactly64 = new string('x', 64);
        string sixtyFive = new string('x', 65);
        Action svo64Fail = () => _ = JsonSerializer.Deserialize<TestOptionalChainSvo>($"\"{exactly64}\"", opts);
        svo64Fail.Should().Throw<JsonException>().Which.Message.Should().NotContain("...");
        Action reflTrunc = () => _ = JsonSerializer.Deserialize<TestOptionalChainSvo>($"\"{sixtyFive}\"", opts);
        reflTrunc.Should().Throw<JsonException>().Which.Message.Should().Contain("...");

        // ReadCodeOrValueObjectPayload + Parsable (flag-init struct + sensitive struct & class) + Composite (multi-overload, security guard, TestSameArityComposite)
        JsonSerializer.Deserialize<TestNoInitParsableStruct>("{\"value\":\"dyn\"}", opts).Raw.Should().Be("dyn");
        Action pBadObj = () => _ = JsonSerializer.Deserialize<TestNoInitParsableStruct>("{\"other\":1}", opts);
        pBadObj.Should().Throw<JsonException>();
        Action pNullCode = () => _ = JsonSerializer.Deserialize<TestNoInitParsableStruct>("{\"code\":null}", opts);
        pNullCode.Should().Throw<JsonException>();
        Action noInitParDefault = () => _ = JsonSerializer.Serialize(default(TestNoInitParsableStruct), opts);
        noInitParDefault.Should().Throw<JsonException>();
        Action flagUninit = () => _ = JsonSerializer.Serialize(new TestFlagInitParsableStruct("raw", false), opts);
        flagUninit.Should().Throw<JsonException>().Which.Message.Should().Be("Cannot serialize an uninitialized struct Value Object.");
        JsonSerializer.Serialize(new TestFlagInitParsableStruct("raw", true), opts).Should().Be("\"raw\"");
        JsonSerializer.Serialize<TestSensitiveParsableClass?>(null, opts).Should().Be("null");
        JsonSerializer.Serialize(TestSensitiveParsableClass.Parse("raw-class", CultureInfo.InvariantCulture), opts).Should().Be("\"raw-class\"");
        var sensStruct = TestSensitiveParsableStruct.Parse("secret-val", CultureInfo.InvariantCulture);
        JsonSerializer.Serialize(sensStruct, opts).Should().Be("\"secret-val\"");

        JsonSerializer.Deserialize<TestCompositeClass>("{\"name\":\"alpha\",\"count\":7,\"allowUnsafe\":true}", opts)!.AllowUnsafe.Should().BeTrue();
        Action testCompStructUninit = () => _ = JsonSerializer.Serialize(TestCompositeStruct.Create("x").Value, opts);
        testCompStructUninit.Should().Throw<JsonException>().Which.Message.Should().Be("Cannot serialize an uninitialized struct Value Object.");

        JsonSerializer.Deserialize<TestSameArityComposite>("{\"name\":\"x\"}", opts)!.Source.Should().Be("FIRST");
        var mo = JsonSerializer.Deserialize<TestMultiOverloadComposite>("{\"extra1\":1,\"name\":\"Beta\",\"name\":\"Last\",\"extra2\":2,\"validateCheckDigit\":false,\"internalVersion\":1}", opts)!;
        mo.Name.Should().Be("Beta");
        mo.OptNum.Should().BeNull();
        mo.Extra.Should().Be(3);
        mo.WasValidated.Should().BeTrue();
        mo.InternalVersion.Should().Be(1);
        JsonSerializer.Serialize(mo, prefOpts).Should().Contain("\"p_OptNum\"");

        var mc = TestMultiCreateComposite.Create("Alpha", null).Value;
        JsonSerializer.Deserialize<TestMultiCreateComposite>(JsonSerializer.Serialize(mc, opts), opts)!.Name.Should().Be("Alpha");
        Action mcEmpty = () => _ = JsonSerializer.Deserialize<TestMultiCreateComposite>("{}", opts);
        mcEmpty.Should().Throw<JsonException>();
        Action mcFail = () => _ = JsonSerializer.Deserialize<TestMultiCreateComposite>("{\"name\":\"bad\"}", opts);
        mcFail.Should().Throw<JsonException>().Which.Message.Should().Contain("Bad multi name");
        var noInitComp = TestNoInitCompositeStruct.Create("lbl").Value;
        JsonSerializer.Serialize(noInitComp, opts).Should().Contain("\"label\":\"lbl\"");
        Action noInitCompDefault = () => _ = JsonSerializer.Serialize(default(TestNoInitCompositeStruct), opts);
        noInitCompDefault.Should().Throw<JsonException>();

        ValueObjectJsonConverterFactory.ClearCache();
        ValueObjectJsonConverterFactory.RegisterParsableConverter<TestAotNoInitStruct>();
        ValueObjectJsonConverterFactory.RegisterParsableConverter<TestSensitiveParsableClass>();
        ValueObjectJsonConverterFactory.RegisterParsableConverter<TestAotCustomFormatStruct>(v => "FMT", v => v.Flag);
        var aotNoInitOpts = new JsonSerializerOptions().AddValueObjectConverters();
        var aotVal = TestAotNoInitStruct.Parse("aot", CultureInfo.InvariantCulture);
        JsonSerializer.Serialize(aotVal, aotNoInitOpts).Should().Be("\"aot\"");
        Action aotUninit = () => _ = JsonSerializer.Serialize(default(TestAotNoInitStruct), aotNoInitOpts);
        aotUninit.Should().Throw<JsonException>();
        AssertWriteNullThrows(aotNoInitOpts, aotVal);
        JsonSerializer.Serialize(new TestAotCustomFormatStruct("x", true), aotNoInitOpts).Should().Be("\"FMT\"");
        Action aotCustomFalseFlag = () => _ = JsonSerializer.Serialize(new TestAotCustomFormatStruct("x", false), aotNoInitOpts);
        aotCustomFalseFlag.Should().Throw<JsonException>();
        JsonSerializer.Serialize<TestSensitiveParsableClass?>(null, aotNoInitOpts).Should().Be("null");
        ValueObjectJsonConverterFactory.ClearCache();
    }

    private abstract class CustomNonSystemAbstractVo
    {
        public static Result<CustomNonSystemAbstractVo> Create(string value) =>
            Result<CustomNonSystemAbstractVo>.Failure(Error.Validation("Abstract.Fail", value));
    }

    private static readonly byte[] s_jsonAssemblyBytes = File.ReadAllBytes(typeof(ValueObjectJsonConverterFactory).Assembly.Location);
    private static readonly Lock s_jsonProbeLock = new();
    private static HashSet<int>? s_jsonStaticMutantIds;

    [Fact]
    public void FormattingWhitespaceAndTypeClassificationBoundaries_AcrossBuiltInConverters_EnforceExactContracts()
    {
        var opts = new JsonSerializerOptions().AddValueObjectConverters();
        var factory = new ValueObjectJsonConverterFactory();

        // Non-System abstract class classification (kills IsAbstract logical mutants in HasStaticCreateMethod/IsParsableType)
        factory.CanConvert(typeof(CustomNonSystemAbstractVo)).Should().BeFalse();
        factory.CreateConverter(typeof(CustomNonSystemAbstractVo), opts).Should().BeNull();

        // DateRange exact ISO-8601 format string
        var dr = DateRange.Create(new DateOnly(2025, 3, 4), new DateOnly(2025, 3, 10)).Value;
        JsonSerializer.Serialize(dr, opts).Should().Be("\"[2025-03-04 .. 2025-03-10]\"");

        // TimeRange whole-second vs sub-second in Start only vs sub-second in End only
        var trWhole = TimeRange.Create(new TimeOnly(10, 20, 30), new TimeOnly(11, 40, 50)).Value;
        JsonSerializer.Serialize(trWhole, opts).Should().Be("\"[10:20:30 .. 11:40:50]\"");

        var trStartTicks = TimeRange.Create(new TimeOnly(10, 20, 30).Add(TimeSpan.FromTicks(5)), new TimeOnly(11, 40, 50)).Value;
        JsonSerializer.Serialize(trStartTicks, opts).Should().Be("\"[10:20:30.0000005 .. 11:40:50.0000000]\"");

        var trEndTicks = TimeRange.Create(new TimeOnly(10, 20, 30), new TimeOnly(11, 40, 50).Add(TimeSpan.FromTicks(7))).Value;
        JsonSerializer.Serialize(trEndTicks, opts).Should().Be("\"[10:20:30.0000000 .. 11:40:50.0000007]\"");

        // Whitespace-only property guards across Address, ExchangeRate, Money, PhysicalDimensions, IsoCountry
        var addrWsPostal = JsonSerializer.Deserialize<Address>(
            "{\"street\":\"123 Main St\",\"city\":\"Santo Domingo\",\"province\":\"DN\",\"country\":\"DO\",\"postalCode\":\"   \"}",
            opts)!;
        addrWsPostal.PostalCode.Should().BeNull();

        Action exFromWs = () => _ = JsonSerializer.Deserialize<ExchangeRate>("{\"fromCurrency\":\"   \",\"toCurrency\":\"DOP\",\"rate\":59}", opts);
        exFromWs.Should().Throw<JsonException>().Which.Message.Should().Contain("requires a 'fromCurrency'");

        Action exToWs = () => _ = JsonSerializer.Deserialize<ExchangeRate>("{\"fromCurrency\":\"USD\",\"toCurrency\":\"   \",\"rate\":59}", opts);
        exToWs.Should().Throw<JsonException>().Which.Message.Should().Contain("requires a 'toCurrency'");

        Action moneyCurrWs = () => _ = JsonSerializer.Deserialize<Money>("{\"amount\":10,\"currency\":\"   \"}", opts);
        moneyCurrWs.Should().Throw<JsonException>().Which.Message.Should().Contain("requires a 'currency' property");

        Action dimsEmpty = () => _ = JsonSerializer.Deserialize<PhysicalDimensions>("{}", opts);
        dimsEmpty.Should().Throw<JsonException>();

        Action isoAlpha2Ws = () => _ = JsonSerializer.Deserialize<IsoCountry>("{\"alpha2\":\"   \"}", opts);
        isoAlpha2Ws.Should().Throw<JsonException>().Which.Message.Should().Contain("requires an 'alpha2'");

        Action isoAlpha3Ws = () => _ = JsonSerializer.Deserialize<IsoCountry>("{\"alpha3\":\"   \"}", opts);
        isoAlpha3Ws.Should().Throw<JsonException>().Which.Message.Should().Contain("requires an 'alpha2'");

        Action isoExtraOnly = () => _ = JsonSerializer.Deserialize<IsoCountry>("{\"extra\":1}", opts);
        isoExtraOnly.Should().Throw<JsonException>().Which.Message.Should().Contain("requires an 'alpha2'");
    }

    [Fact]
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Test-only collectible ALC static constructor probe.")]
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Test-only collectible ALC static constructor probe.")]
    public void BuiltInConverterStaticRegistry_WhenEvaluatedInFreshCollectibleLoadContext_MatchesAll96CanonicalConverters()
    {
        Type? defaultMc = typeof(ValueObjectJsonConverterFactory).Assembly.GetTypes()
            .FirstOrDefault(static t => string.Equals(t.Name, "MutantControl", StringComparison.Ordinal));

        if (defaultMc is null)
        {
            VerifyJsonFactoryStaticRegistryInCollectibleContext(captureCoverage: false, out _);
            return;
        }

        const BindingFlags staticAll = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        bool isCapturing = (bool)(defaultMc.GetField("CaptureCoverage", staticAll)?.GetValue(null) ?? false);

        if (isCapturing || s_jsonStaticMutantIds is null)
        {
            lock (s_jsonProbeLock)
            {
                if (isCapturing || s_jsonStaticMutantIds is null)
                {
                    VerifyJsonFactoryStaticRegistryInCollectibleContext(captureCoverage: true, out HashSet<int> coveredIds);
                    s_jsonStaticMutantIds = coveredIds;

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
                if (activeId >= 0 && s_jsonStaticMutantIds is not null && !s_jsonStaticMutantIds.Contains(activeId))
                {
                    return;
                }
            }
        }

        VerifyJsonFactoryStaticRegistryInCollectibleContext(captureCoverage: false, out _);
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Test-only collectible ALC static constructor probe.")]
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Test-only collectible ALC static constructor probe.")]
    private static void VerifyJsonFactoryStaticRegistryInCollectibleContext(bool captureCoverage, out HashSet<int> coveredIds)
    {
        coveredIds = [];
        const BindingFlags staticAll = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

        var alc = new AssemblyLoadContext("JsonStaticCctorProbe", isCollectible: true);
        alc.Resolving += static (_, name) =>
            AssemblyLoadContext.Default.Assemblies.FirstOrDefault(a => string.Equals(a.GetName().Name, name.Name, StringComparison.Ordinal));

        try
        {
            using var ms = new MemoryStream(s_jsonAssemblyBytes, writable: false);
            Assembly asm = alc.LoadFromStream(ms);
            Type? alcMc = asm.GetTypes().FirstOrDefault(static t => string.Equals(t.Name, "MutantControl", StringComparison.Ordinal));

            if (captureCoverage && alcMc is not null)
            {
                alcMc.GetField("CaptureCoverage", staticAll)?.SetValue(null, true);
            }

            Type alcFactoryType = asm.GetType(typeof(ValueObjectJsonConverterFactory).FullName!)!;
            var baseBuiltIn = (IDictionary)typeof(ValueObjectJsonConverterFactory).GetField("BuiltInConverters", staticAll)!.GetValue(null)!;
            var alcBuiltIn = (IDictionary)alcFactoryType.GetField("BuiltInConverters", staticAll)!.GetValue(null)!;

            alcBuiltIn.Count.Should().Be(baseBuiltIn.Count);
            foreach (DictionaryEntry entry in baseBuiltIn)
            {
                alcBuiltIn.Contains(entry.Key).Should().BeTrue();
                object? alcConv = alcBuiltIn[entry.Key];
                alcConv.Should().NotBeNull();
                alcConv!.GetType().Name.Should().Be(entry.Value!.GetType().Name);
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

    [Fact]
    public void CoreScalarStructAndRangeObjectPayloads_AllErrorMessagesAndBranches_KillsMutants()
    {
        var opts = new JsonSerializerOptions().AddValueObjectConverters();
        var camelOpts = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }.AddValueObjectConverters();

        // CoreStringStructJsonConverter (Email)
        JsonSerializer.Deserialize<Email>("{\"code\":\"a@b.com\"}", opts).Value.Should().Be("a@b.com");
        JsonSerializer.Deserialize<Email>("{\"value\":\"a@b.com\",\"extra\":1}", opts).Value.Should().Be("a@b.com");
        Action emailBad = () => _ = JsonSerializer.Deserialize<Email>("\"not-an-email\"", opts);
        emailBad.Should().Throw<JsonException>().Which.Message.Should().Contain("Failed to deserialize 'Email'");

        // CoreInt32StructJsonConverter (Quantity)
        JsonSerializer.Deserialize<Quantity>("5", opts).Value.Should().Be(5);
        JsonSerializer.Deserialize<Quantity>("\"5\"", opts).Value.Should().Be(5);
        JsonSerializer.Deserialize<Quantity>("{\"value\":5,\"extra\":1}", opts).Value.Should().Be(5);
        JsonSerializer.Deserialize<Quantity>("{\"value\":\"5\"}", opts).Value.Should().Be(5);
        AssertMsg<Quantity>("null", opts, "Cannot deserialize null into non-nullable struct 'Quantity'");
        AssertMsg<Quantity>("9999999999", opts, "out of Int32 range");
        AssertMsg<Quantity>("{\"value\":true}", opts, "Expected Number or String for 'value'");
        AssertMsg<Quantity>("{}", opts, "empty or invalid JSON object");
        AssertMsg<Quantity>("[1]", opts, "Expected Number or String token");
        AssertMsg<Quantity>("-1", opts, "Failed to deserialize 'Quantity'");
        AssertUninitWrite<Quantity>(default, opts);

        // CoreDecimalStructJsonConverter (Percentage)
        JsonSerializer.Deserialize<Percentage>("25.5", opts).Value.Should().Be(25.5m);
        JsonSerializer.Deserialize<Percentage>("\"25.5\"", opts).Value.Should().Be(25.5m);
        JsonSerializer.Deserialize<Percentage>("{\"value\":25.5,\"extra\":1}", opts).Value.Should().Be(25.5m);
        JsonSerializer.Deserialize<Percentage>("{\"value\":\"25.5\"}", opts).Value.Should().Be(25.5m);
        AssertMsg<Percentage>("null", opts, "Cannot deserialize null into non-nullable struct 'Percentage'");
        AssertMsg<Percentage>("1e50", opts, "out of decimal range");
        AssertMsg<Percentage>("{\"value\":true}", opts, "Expected Number or String for 'value'");
        AssertMsg<Percentage>("{}", opts, "empty or invalid JSON object");
        AssertMsg<Percentage>("[1]", opts, "Expected Number or String token");
        AssertMsg<Percentage>("-1", opts, "Failed to deserialize 'Percentage'");
        AssertUninitWrite<Percentage>(default, opts);

        // GeoCoordinateJsonConverter
        var expectedGeo = GeoCoordinate.Create(18.5, -69.9).Value;
        JsonSerializer.Deserialize<GeoCoordinate>("{\"latitude\":18.5,\"longitude\":-69.9,\"extra\":1}", camelOpts).Should().Be(expectedGeo);
        JsonSerializer.Deserialize<GeoCoordinate>("{\"lat\":18.5,\"lon\":-69.9}", opts).Should().Be(expectedGeo);
        JsonSerializer.Deserialize<GeoCoordinate>("{\"lat\":18.5,\"lng\":-69.9}", opts).Should().Be(expectedGeo);
        AssertMsg<GeoCoordinate>("null", opts, "Cannot deserialize null into non-nullable struct 'GeoCoordinate'");
        AssertMsg<GeoCoordinate>("\"bad\"", opts, "Failed to deserialize GeoCoordinate from");
        AssertMsg<GeoCoordinate>("[1]", opts, "Expected String or StartObject token");
        AssertMsg<GeoCoordinate>("{\"lat\":18.5}", opts, "requires 'latitude' and 'longitude'");
        AssertMsg<GeoCoordinate>("{\"lat\":999,\"lon\":0}", opts, "Failed to deserialize GeoCoordinate:");

        // DateRangeJsonConverter
        var expectedDr = DateRange.Create(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31)).Value;
        JsonSerializer.Deserialize<DateRange>("{\"start\":\"2026-01-01\",\"end\":\"2026-01-31\",\"extra\":1}", camelOpts).Should().Be(expectedDr);
        AssertMsg<DateRange>("null", opts, "Cannot deserialize null into non-nullable struct 'DateRange'");
        AssertMsg<DateRange>("\"bad\"", opts, "Failed to deserialize DateRange from");
        AssertMsg<DateRange>("[1]", opts, "Expected String or StartObject token");
        AssertMsg<DateRange>("{\"start\":\"2026-01-01\"}", opts, "requires valid 'start' and 'end'");
        AssertMsg<DateRange>("{\"start\":\"2026-02-01\",\"end\":\"2026-01-01\"}", opts, "Failed to deserialize DateRange:");

        // TimeRangeJsonConverter
        var expectedTr = TimeRange.Create(new TimeOnly(8, 0), new TimeOnly(17, 0)).Value;
        JsonSerializer.Deserialize<TimeRange>("{\"start\":\"08:00:00\",\"end\":\"17:00:00\",\"allowOvernight\":false,\"extra\":1}", camelOpts).Should().Be(expectedTr);
        JsonSerializer.Deserialize<TimeRange>("{\"start\":\"22:00:00\",\"end\":\"06:00:00\",\"crossesMidnight\":true}", camelOpts).CrossesMidnight.Should().BeTrue();
        AssertMsg<TimeRange>("null", opts, "Cannot deserialize null into non-nullable struct 'TimeRange'");
        AssertMsg<TimeRange>("\"bad\"", opts, "Failed to deserialize TimeRange from");
        AssertMsg<TimeRange>("[1]", opts, "Expected String or StartObject token");
        AssertMsg<TimeRange>("{\"start\":\"08:00:00\"}", opts, "requires valid 'start' and 'end'");
        AssertMsg<TimeRange>("{\"start\":\"22:00:00\",\"end\":\"06:00:00\",\"allowOvernight\":false}", opts, "Failed to deserialize TimeRange:");

        // PhysicalDimensions & Composite fallback edge cases
        AssertMsg<PhysicalDimensions>("{}", opts, "must specify length, width, and height");
        JsonSerializer.Deserialize<TestCompositeClass>("null", opts).Should().BeNull();
        AssertMsg<TestCompositeClass>("{\"name\":\"x\",\"count\":0}", opts, "Failed to deserialize 'TestCompositeClass'");
        JsonSerializer.Serialize(TestCompositeClass.Create("ok", 1).Value, opts).Should().Contain("\"name\":\"ok\"");

        static void AssertMsg<T>(string json, JsonSerializerOptions options, string expectedSubstring)
        {
            Action act = () => _ = JsonSerializer.Deserialize<T>(json, options);
            act.Should().Throw<JsonException>().Which.Message.Should().Contain(expectedSubstring);
        }

        static void AssertUninitWrite<T>(T value, JsonSerializerOptions options)
        {
            Action act = () => _ = JsonSerializer.Serialize(value, options);
            act.Should().Throw<JsonException>().Which.Message.Should().Contain("uninitialized");
        }
    }

    [Fact]
    public void NamingPolicyAndFallbackConverters_EdgeCasesAndContracts_KillsRemainingMutants()
    {
        var snakeOpts = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower }.AddValueObjectConverters();
        var pascalOpts = new JsonSerializerOptions().AddValueObjectConverters();

        // 1. SnakeCaseLower & PascalCase CLR property matching on GeoCoordinate, DateRange, TimeRange, CurrencyLiteralProfile, PaymentTermSchedule
        var geo = GeoCoordinate.Create(18.5, -69.9).Value;
        JsonSerializer.Deserialize<GeoCoordinate>("{\"Latitude\":18.5,\"Longitude\":-69.9}", pascalOpts).Should().Be(geo);
        JsonSerializer.Deserialize<GeoCoordinate>("{\"latitude\":18.5,\"longitude\":-69.9}", snakeOpts).Should().Be(geo);

        var dr = DateRange.Create(new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 10)).Value;
        JsonSerializer.Deserialize<DateRange>("{\"Start\":\"2026-03-01\",\"End\":\"2026-03-10\"}", pascalOpts).Should().Be(dr);
        JsonSerializer.Deserialize<DateRange>("{\"start\":\"2026-03-01\",\"end\":\"2026-03-10\"}", snakeOpts).Should().Be(dr);
        Action drMissingEnd = () => _ = JsonSerializer.Deserialize<DateRange>("{\"start\":\"2026-03-01\"}", snakeOpts);
        drMissingEnd.Should().Throw<JsonException>().Which.Message.Should().Contain("valid 'start' and 'end'");

        var tr = TimeRange.Create(new TimeOnly(22, 0), new TimeOnly(6, 0), allowOvernight: true).Value;
        JsonSerializer.Deserialize<TimeRange>("{\"Start\":\"22:00:00\",\"End\":\"06:00:00\",\"AllowOvernight\":true}", pascalOpts).Should().Be(tr);
        JsonSerializer.Deserialize<TimeRange>("{\"start\":\"22:00:00\",\"end\":\"06:00:00\",\"allow_overnight\":true}", snakeOpts).Should().Be(tr);
        JsonSerializer.Deserialize<TimeRange>("{\"start\":\"22:00:00\",\"end\":\"06:00:00\",\"crosses_midnight\":true}", snakeOpts).Should().Be(tr);
        Action trMissingEnd = () => _ = JsonSerializer.Deserialize<TimeRange>("{\"start\":\"08:00:00\"}", snakeOpts);
        trMissingEnd.Should().Throw<JsonException>().Which.Message.Should().Contain("valid 'start' and 'end'");

        // 2. PhysicalDimensions string unit + MassWeight round-trip + explicit null overwrite
        var dims = PhysicalDimensions.Create(10m, 20m, 30m, DimensionUnit.Centimeter, MassWeight.FromKilograms(2.5m).Value).Value;
        string dimsJson = JsonSerializer.Serialize(dims, pascalOpts);
        dimsJson.Should().Contain("\"grossWeight\":\"2.5");
        JsonSerializer.Deserialize<PhysicalDimensions>("{\"length\":10,\"width\":20,\"height\":30,\"unit\":\"cm\",\"grossWeight\":\"2.5 kg\"}", pascalOpts).Should().Be(dims);
        JsonSerializer.Deserialize<PhysicalDimensions>("{\"length\":10,\"width\":20,\"height\":30,\"grossWeight\":\"5 kg\",\"grossWeight\":null}", pascalOpts).GrossWeight.Should().BeNull();

        // 3. CurrencyLiteralProfile & PaymentTermSchedule snake/error branches
        var clp = CurrencyLiteralProfile.Create("DOP", "Peso", "Pesos").Value;
        string snakeClp = JsonSerializer.Serialize(clp, snakeOpts);
        JsonSerializer.Deserialize<CurrencyLiteralProfile>(snakeClp, snakeOpts).Should().Be(clp);
        Action clpMissingSingular = () => _ = JsonSerializer.Deserialize<CurrencyLiteralProfile>("{\"isoCode\":\"DOP\",\"pluralLabel\":\"Pesos\"}", pascalOpts);
        clpMissingSingular.Should().Throw<JsonException>().Which.Message.Should().Contain("singularLabel");
        Action clpMissingPlural = () => _ = JsonSerializer.Deserialize<CurrencyLiteralProfile>("{\"isoCode\":\"DOP\",\"singularLabel\":\"Peso\"}", pascalOpts);
        clpMissingPlural.Should().Throw<JsonException>().Which.Message.Should().Contain("pluralLabel");

        var dateTerm = DateDrivenPaymentTerm.Create(15, isEndOfMonth: false).Value;
        string snakeDateTerm = JsonSerializer.Serialize(dateTerm, snakeOpts);
        JsonSerializer.Deserialize<DateDrivenPaymentTerm>(snakeDateTerm, snakeOpts).Should().Be(dateTerm);
        JsonSerializer.Deserialize<PaymentTermSchedule>("{\"due_day_of_month\":15,\"is_end_of_month\":false}", snakeOpts).Should().Be(dateTerm);

        // 4. StructStringValueObjectJsonConverter base FormatValue & Read
        var structOpts = new JsonSerializerOptions();
        structOpts.Converters.Add(new TestCountryCodeStructStringConverter());
        JsonSerializer.Serialize(CountryCode.DO, structOpts).Should().Be("\"DO\"");
        JsonSerializer.Deserialize<CountryCode>("\"DO\"", structOpts).Should().Be(CountryCode.DO);

        // 5. AotParsableJsonConverter edge cases (null ref, invalid token, parse failure, null formatValue)
        ValueObjectJsonConverterFactory.RegisterParsableConverter<TestBoundarySensitiveParsableClass>();
        try
        {
            JsonSerializer.Serialize<TestBoundarySensitiveParsableClass?>(null, pascalOpts).Should().Be("null");
            Action badToken = () => _ = JsonSerializer.Deserialize<TestBoundarySensitiveParsableClass>("[1]", pascalOpts);
            badToken.Should().Throw<JsonException>().Which.Message.Should().Contain("Expected String or Object token");
            Action badParse = () => _ = JsonSerializer.Deserialize<TestBoundarySensitiveParsableClass>("\"BAD\"", pascalOpts);
            badParse.Should().Throw<JsonException>().Which.Message.Should().Contain("Failed to deserialize 'TestBoundarySensitiveParsableClass'");
        }
        finally
        {
            ValueObjectJsonConverterFactory.ClearCache();
        }

        // 6. ParsableJsonConverter [SensitiveData] struct & class raw Value preservation + error paths
        var fallbackOpts = new JsonSerializerOptions().AddValueObjectConverters();
        var sensitiveStruct = TestSensitiveFallbackStruct.Parse("SECRET-42", CultureInfo.InvariantCulture);
        JsonSerializer.Serialize(sensitiveStruct, fallbackOpts).Should().Be("\"SECRET-42\"");
        JsonSerializer.Deserialize<TestSensitiveFallbackStruct>("\"SECRET-42\"", fallbackOpts).Should().Be(sensitiveStruct);
        Action uninitStruct = () => _ = JsonSerializer.Serialize(default(TestSensitiveFallbackStruct), fallbackOpts);
        uninitStruct.Should().Throw<JsonException>().Which.Message.Should().Contain("uninitialized");

        var sensitiveClass = TestBoundarySensitiveParsableClass.Parse("TOKEN-99", CultureInfo.InvariantCulture);
        JsonSerializer.Serialize(sensitiveClass, fallbackOpts).Should().Be("\"TOKEN-99\"");
        JsonSerializer.Serialize<TestBoundarySensitiveParsableClass?>(null, fallbackOpts).Should().Be("null");
        Action parsableBadToken = () => _ = JsonSerializer.Deserialize<TestBoundarySensitiveParsableClass>("[1]", fallbackOpts);
        parsableBadToken.Should().Throw<JsonException>().Which.Message.Should().Contain("Expected String or Object token");
        Action parsableFail = () => _ = JsonSerializer.Deserialize<TestBoundarySensitiveParsableClass>("\"BAD\"", fallbackOpts);
        parsableFail.Should().Throw<JsonException>().Which.Message.Should().Contain("Failed to deserialize 'TestBoundarySensitiveParsableClass'");

        // 7. CompositeValueObjectJsonConverter with optional bool + nullable string + ReflectionSingleValueObjectJsonConverter null/Sensitive
        var comp = TestCompositeWithOptionalBool.Create("alpha", null, strictMode: true).Value;
        JsonSerializer.Deserialize<TestCompositeWithOptionalBool>("{\"label\":\"alpha\"}", fallbackOpts)!.StrictMode.Should().BeFalse();
        JsonSerializer.Deserialize<TestCompositeWithOptionalBool>("{\"label\":\"alpha\",\"tag\":null,\"strictMode\":true}", fallbackOpts).Should().Be(comp);

        var sensSvo = TestSensitiveSvoWithExtraParam.Create("RAW-KEY").Value;
        JsonSerializer.Serialize(sensSvo, fallbackOpts).Should().Be("\"RAW-KEY\"");
        JsonSerializer.Deserialize<TestSensitiveSvoWithExtraParam>("null", fallbackOpts).Should().BeNull();
        Action badSvo = () => _ = JsonSerializer.Deserialize<TestSensitiveSvoWithExtraParam>("\"\"", fallbackOpts);
        badSvo.Should().Throw<JsonException>().Which.Message.Should().Contain("[REDACTED]");

        // 8. Custom JsonNamingPolicy (forces CLR pascalCase ConvertName paths) + ReadDouble error + Money 4-decimal scale
        var customOpts = new JsonSerializerOptions { PropertyNamingPolicy = new PrefixNamingPolicy() }.AddValueObjectConverters();
        JsonSerializer.Deserialize<GeoCoordinate>("{\"p_Latitude\":18.5,\"p_Longitude\":-69.9}", customOpts).Should().Be(geo);
        Action badLat = () => _ = JsonSerializer.Deserialize<GeoCoordinate>("{\"p_Latitude\":\"bad\",\"p_Longitude\":0}", customOpts);
        badLat.Should().Throw<JsonException>().Which.Message.Should().Contain("Expected valid IEEE-754 Number token");

        JsonSerializer.Deserialize<DateRange>("{\"p_Start\":\"2026-03-01\",\"p_End\":\"2026-03-10\"}", customOpts).Should().Be(dr);
        JsonSerializer.Deserialize<TimeRange>("{\"p_Start\":\"22:00:00\",\"p_End\":\"06:00:00\",\"p_AllowOvernight\":true}", customOpts).Should().Be(tr);
        JsonSerializer.Deserialize<TimeRange>("{\"p_Start\":\"22:00:00\",\"p_End\":\"06:00:00\",\"p_CrossesMidnight\":true}", customOpts).Should().Be(tr);
        JsonSerializer.Deserialize<CurrencyLiteralProfile>("{\"p_IsoCode\":\"DOP\",\"p_SingularLabel\":\"Peso\",\"p_PluralLabel\":\"Pesos\"}", customOpts).Should().Be(clp);
        JsonSerializer.Deserialize<PaymentTermSchedule>("{\"p_DueDayOfMonth\":15,\"p_IsEndOfMonth\":false}", customOpts).Should().Be(dateTerm);

        // Empty property name guard & Money high-precision scale (rawScale > Currency.DecimalPlaces)
        Action emptyPropMoney = () => _ = JsonSerializer.Deserialize<Money>("{\"\":1,\"amount\":10,\"currency\":\"USD\"}", pascalOpts);
        emptyPropMoney.Should().NotThrow();
        var preciseMoney = JsonSerializer.Deserialize<Money>("{\"amount\":1.2345,\"currency\":\"USD\"}", pascalOpts);
        preciseMoney.Amount.Should().Be(1.2345m);

        // 9. Cache.TryAdd for open Range<T>, TimeRange default allowOvernight=true, [SensitiveData] redaction on PasswordHash,
        //    AotParsableJsonConverter.Write(null) + null formatValue, ReflectionSingleValueObjectJsonConverter.Read(null),
        //    Composite optional/required bool + class IsInitialized=false, TripleMoney error, and camelCase/property error messages
        var factory = new ValueObjectJsonConverterFactory();
        var r1 = factory.CreateConverter(typeof(Range<uint>), pascalOpts);
        var r2 = factory.CreateConverter(typeof(Range<uint>), pascalOpts);
        ReferenceEquals(r1, r2).Should().BeTrue();
        factory.CanConvert(typeof(LocalTestEnum)).Should().BeFalse();

        JsonSerializer.Deserialize<TimeRange>("{\"start\":\"22:00:00\",\"end\":\"06:00:00\"}", pascalOpts).CrossesMidnight.Should().BeTrue();

        Action badPwd = () => _ = JsonSerializer.Deserialize<PasswordHash>("\"bad\"", pascalOpts);
        badPwd.Should().Throw<JsonException>().Which.Message.Should().Contain("[REDACTED]").And.NotContain("\"bad\"");

        JsonSerializer.Deserialize<TestCompositeWithOptionalBool>("{\"label\":\"alpha\",\"tag\":\"hello\",\"strictMode\":true}", fallbackOpts)!.Tag.Should().Be("hello");
        var reqBoolComp = JsonSerializer.Deserialize<TestCompositeWithRequiredBool>("{\"label\":\"alpha\",\"requiredFlag\":true}", fallbackOpts)!;
        reqBoolComp.RequiredFlag.Should().BeTrue();
        JsonSerializer.Serialize(reqBoolComp, fallbackOpts).Should().Contain("\"label\":\"alpha\"");

        // TripleMoney missing component error path
        Action badTriple = () => _ = JsonSerializer.Deserialize<TripleMoney>(
            "{\"localCurrency\":{\"amount\":10,\"currency\":\"USD\"},\"foreignCurrency\":{\"amount\":1,\"currency\":\"EUR\"}}",
            pascalOpts);
        badTriple.Should().Throw<JsonException>().Which.Message.Should().Contain("TripleMoney JSON requires");

        // CamelCase/SnakeCase fallback matching & exact property error messages
        JsonSerializer.Deserialize<StandardPaymentTerm>("{\"dueDays\":30,\"paymentPercentage\":50}", pascalOpts)!.PaymentPercentage.Should().Be(50m);
        JsonSerializer.Deserialize<StandardPaymentTerm>("{\"dueDays\":30,\"payment_percentage\":50}", pascalOpts)!.PaymentPercentage.Should().Be(50m);
        JsonSerializer.Deserialize<DateDrivenPaymentTerm>("{\"dueDayOfMonth\":15,\"monthsAfterInvoice\":2,\"paymentPercentage\":50}", pascalOpts)!.MonthsAfterInvoice.Should().Be(2);
        var ddSnake = JsonSerializer.Deserialize<DateDrivenPaymentTerm>("{\"dueDayOfMonth\":15,\"months_after_invoice\":2,\"payment_percentage\":50}", pascalOpts)!;
        ddSnake.MonthsAfterInvoice.Should().Be(2);
        ddSnake.PaymentPercentage.Should().Be(50m);
        JsonSerializer.Deserialize<PaymentTermSchedule>("{\"dueDayOfMonth\":15,\"isEndOfMonth\":false}", pascalOpts).Should().BeOfType<DateDrivenPaymentTerm>();
        var scheduleArray = JsonSerializer.Deserialize<PaymentTermSchedule[]>("[{\"dueDays\":30},{\"dueDayOfMonth\":15}]", pascalOpts)!;
        scheduleArray[0].Should().BeOfType<StandardPaymentTerm>();
        scheduleArray[1].Should().BeOfType<DateDrivenPaymentTerm>();

        Action qtyErr = () => _ = JsonSerializer.Deserialize<Quantity>("{\"value\":true}", pascalOpts);
        qtyErr.Should().Throw<JsonException>().Which.Message.Should().Contain("for 'value'");
        Action pctErr = () => _ = JsonSerializer.Deserialize<Percentage>("{\"value\":true}", pascalOpts);
        pctErr.Should().Throw<JsonException>().Which.Message.Should().Contain("for 'value'");
        Action geoLatErr = () => _ = JsonSerializer.Deserialize<GeoCoordinate>("{\"latitude\":\"bad\",\"longitude\":0}", pascalOpts);
        geoLatErr.Should().Throw<JsonException>().Which.Message.Should().Contain("property 'latitude'");
        Action geoLonErr = () => _ = JsonSerializer.Deserialize<GeoCoordinate>("{\"latitude\":0,\"longitude\":\"bad\"}", pascalOpts);
        geoLonErr.Should().Throw<JsonException>().Which.Message.Should().Contain("property 'longitude'");
        Action ccWsErr = () => _ = JsonSerializer.Deserialize<CountryCode>("{\"code\":\"   \"}", pascalOpts);
        ccWsErr.Should().Throw<JsonException>().Which.Message.Should().Contain("empty or invalid JSON object");
        factory.CanConvert(typeof(Range<>)).Should().BeTrue();
        Action drStartErr = () => _ = JsonSerializer.Deserialize<DateRange>("{\"start\":123,\"end\":\"2026-01-31\"}", pascalOpts);
        drStartErr.Should().Throw<JsonException>().Which.Message.Should().Contain("property 'start'");
        Action drEndErr = () => _ = JsonSerializer.Deserialize<DateRange>("{\"start\":\"2026-01-01\",\"end\":123}", pascalOpts);
        drEndErr.Should().Throw<JsonException>().Which.Message.Should().Contain("property 'end'");
        Action trStartErr = () => _ = JsonSerializer.Deserialize<TimeRange>("{\"start\":123,\"end\":\"17:00:00\"}", pascalOpts);
        trStartErr.Should().Throw<JsonException>().Which.Message.Should().Contain("property 'start'");
        Action trEndErr = () => _ = JsonSerializer.Deserialize<TimeRange>("{\"start\":\"08:00:00\",\"end\":123}", pascalOpts);
        trEndErr.Should().Throw<JsonException>().Which.Message.Should().Contain("property 'end'");
        Action trBoolErr = () => _ = JsonSerializer.Deserialize<TimeRange>("{\"start\":\"08:00:00\",\"end\":\"17:00:00\",\"allowOvernight\":123}", pascalOpts);
        trBoolErr.Should().Throw<JsonException>().Which.Message.Should().Contain("property 'allowOvernight'");

        var directSvoConv = (JsonConverter<TestSensitiveSvoWithExtraParam>)fallbackOpts.GetConverter(typeof(TestSensitiveSvoWithExtraParam));
        var nullReader = new Utf8JsonReader("null"u8);
        nullReader.Read();
        directSvoConv.Read(ref nullReader, typeof(TestSensitiveSvoWithExtraParam), fallbackOpts).Should().BeNull();

        ValueObjectJsonConverterFactory.RegisterParsableConverter<TestBoundarySensitiveParsableClass>(static _ => null!);
        try
        {
            var aotOpts = new JsonSerializerOptions().AddValueObjectConverters();
            var aotConv = (JsonConverter<TestBoundarySensitiveParsableClass>)aotOpts.GetConverter(typeof(TestBoundarySensitiveParsableClass));
            using var ms = new MemoryStream();
            using (var writer = new Utf8JsonWriter(ms))
            {
                aotConv.Write(writer, null!, aotOpts);
            }
            Encoding.UTF8.GetString(ms.ToArray()).Should().Be("null");
            JsonSerializer.Serialize(TestBoundarySensitiveParsableClass.Parse("X", CultureInfo.InvariantCulture), aotOpts).Should().Be("\"\"");
        }
        finally
        {
            ValueObjectJsonConverterFactory.ClearCache();
        }

        // Reference type implementing IParsable<T> with IsInitialized=false should NOT throw UninitializedStructMessage
        var classInitObj = TestParsableClassWithIsInitialized.Parse("OK", CultureInfo.InvariantCulture);
        JsonSerializer.Serialize(classInitObj, fallbackOpts).Should().Be("\"OK\"");

        // Derived class inheriting [SensitiveData] tests inherit: true in ParsableJsonConverter
        var derivedSens = DerivedSensitiveParsableClass.Parse("DERIVED-SECRET", CultureInfo.InvariantCulture);
        JsonSerializer.Serialize(derivedSens, fallbackOpts).Should().Be("\"DERIVED-SECRET\"");

        // Abstract SingleValueObject<TSelf, TValue> base serialization path (L2371/L2373) & default-arg Create overload break (L2403)
        SingleValueObject<TestNonSensitiveSvo, string> baseSvoRef = TestNonSensitiveSvo.Create("PLAIN-KEY").Value;
        JsonSerializer.Serialize(baseSvoRef, fallbackOpts).Should().Be("\"PLAIN-KEY\"");
        object? roundTrippedBase = JsonSerializer.Deserialize<SingleValueObject<TestNonSensitiveSvo, string>>("\"PLAIN-KEY\"", fallbackOpts);
        roundTrippedBase.Should().Be(baseSvoRef);
    }

    private sealed class TestCompositeWithRequiredBool
    {
        public string Label { get; }
        public bool RequiredFlag { get; }
        public bool IsInitialized => false;
        private TestCompositeWithRequiredBool(string label, bool requiredFlag) { Label = label; RequiredFlag = requiredFlag; }
        public static Result<TestCompositeWithRequiredBool> Create(string label, bool requiredFlag) =>
            Result<TestCompositeWithRequiredBool>.Success(new TestCompositeWithRequiredBool(label, requiredFlag));
    }

    private enum LocalTestEnum { First, Second }

    private sealed class TestParsableClassWithIsInitialized : IParsable<TestParsableClassWithIsInitialized>
    {
        public string Value { get; }
        public bool IsInitialized => false;
        private TestParsableClassWithIsInitialized(string value) => Value = value;
        public override string ToString() => Value;
        public static TestParsableClassWithIsInitialized Parse(string s, IFormatProvider? provider) => new(s);
        public static bool TryParse(string? s, IFormatProvider? provider, out TestParsableClassWithIsInitialized result)
        {
            result = new(s ?? string.Empty); return true;
        }
    }

    [SensitiveData]
    private class BaseSensitiveParsableClass
    {
    }

    private sealed class DerivedSensitiveParsableClass : BaseSensitiveParsableClass, IParsable<DerivedSensitiveParsableClass>
    {
        public string Value { get; }
        private DerivedSensitiveParsableClass(string value) => Value = value;
        public override string ToString() => "***";
        public static DerivedSensitiveParsableClass Parse(string s, IFormatProvider? provider) => new(s);
        public static bool TryParse(string? s, IFormatProvider? provider, out DerivedSensitiveParsableClass result)
        {
            result = new(s ?? string.Empty); return true;
        }
    }

    private sealed class PrefixNamingPolicy : JsonNamingPolicy
    {
        public override string ConvertName(string name) => "p_" + name;
    }

    private sealed class TestCountryCodeStructStringConverter : StructStringValueObjectJsonConverter<CountryCode>
    {
        protected override Result<CountryCode> CreateInstance(string value) => CountryCode.Create(value);
        protected override bool IsInitialized(CountryCode value) => value.IsInitialized;
    }

    [SensitiveData]
    private readonly record struct TestSensitiveFallbackStruct : IParsable<TestSensitiveFallbackStruct>
    {
        public string Value { get; }
        public bool IsInitialized { get; }
        private TestSensitiveFallbackStruct(string value) { Value = value; IsInitialized = true; }
        public override string ToString() => "***";
        public static TestSensitiveFallbackStruct Parse(string s, IFormatProvider? provider) =>
            s == "BAD" ? throw new FormatException("Invalid secret") : new TestSensitiveFallbackStruct(s);
        public static bool TryParse(string? s, IFormatProvider? provider, out TestSensitiveFallbackStruct result)
        {
            if (string.IsNullOrEmpty(s) || s == "BAD") { result = default; return false; }
            result = new TestSensitiveFallbackStruct(s); return true;
        }
    }

    [SensitiveData]
    private sealed class TestBoundarySensitiveParsableClass : IParsable<TestBoundarySensitiveParsableClass>
    {
        public string Value { get; }
        private TestBoundarySensitiveParsableClass(string value) => Value = value;
        public override string ToString() => "***";
        public static TestBoundarySensitiveParsableClass Parse(string s, IFormatProvider? provider) =>
            s == "BAD" ? throw new FormatException("Invalid token") : new TestBoundarySensitiveParsableClass(s);
        public static bool TryParse(string? s, IFormatProvider? provider, out TestBoundarySensitiveParsableClass result)
        {
            if (string.IsNullOrEmpty(s) || s == "BAD") { result = default!; return false; }
            result = new TestBoundarySensitiveParsableClass(s); return true;
        }
    }

    private sealed record TestCompositeWithOptionalBool
    {
        public string Label { get; }
        public string? Tag { get; }
        public bool StrictMode { get; }
        private TestCompositeWithOptionalBool(string label, string? tag, bool strictMode) { Label = label; Tag = tag; StrictMode = strictMode; }
        public static Result<TestCompositeWithOptionalBool> Create(string label, string? tag = null, bool strictMode = false) =>
            string.IsNullOrWhiteSpace(label)
                ? Result<TestCompositeWithOptionalBool>.Failure(Error.Validation("Test.Empty", "Label required"))
                : Result<TestCompositeWithOptionalBool>.Success(new TestCompositeWithOptionalBool(label, tag, strictMode));
    }

    [SensitiveData]
    private sealed record TestSensitiveSvoWithExtraParam : SingleValueObject<TestSensitiveSvoWithExtraParam, string>
    {
        private TestSensitiveSvoWithExtraParam(string value) : base(value) { }
        protected override bool IsSensitive => true;
        public static Result<TestSensitiveSvoWithExtraParam> Create(string value, bool allowWhitespace = false) =>
            !allowWhitespace && string.IsNullOrWhiteSpace(value)
                ? Result<TestSensitiveSvoWithExtraParam>.Failure(Error.Validation("Test.Empty", "Value required"))
                : Result<TestSensitiveSvoWithExtraParam>.Success(new TestSensitiveSvoWithExtraParam(value));
        public static Result<TestSensitiveSvoWithExtraParam> Create(string value, bool allowWhitespace, int mode = 0) =>
            mode == 0
                ? Result<TestSensitiveSvoWithExtraParam>.Failure(Error.Validation("Test.Mode", "Mode must be non-zero"))
                : Create(value, allowWhitespace);
    }

    private sealed record TestNonSensitiveSvo : SingleValueObject<TestNonSensitiveSvo, string>
    {
        private TestNonSensitiveSvo(string value) : base(value) { }
        public static Result<TestNonSensitiveSvo> Create(string value) =>
            Result<TestNonSensitiveSvo>.Success(new TestNonSensitiveSvo(value));
    }
}
