// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AwesomeAssertions;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects.Commercial;
using EricksonLopez.ValueObjects.Formatting;
using Xunit;

namespace EricksonLopez.ValueObjects.Serialization.Json.IntegrationTests;

[Collection("ValueObjectJsonConverterFactoryCache")]
public sealed class ValueObjectJsonCoverageExhaustiveTests
{
    private readonly JsonSerializerOptions _options;
    private readonly JsonSerializerOptions _snakeOptions;

    public ValueObjectJsonCoverageExhaustiveTests()
    {
        _options = new JsonSerializerOptions
        {
            ReadCommentHandling = JsonCommentHandling.Skip,
            Converters = { new ValueObjectJsonConverterFactory() },
        };

        _snakeOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            ReadCommentHandling = JsonCommentHandling.Skip,
            Converters = { new ValueObjectJsonConverterFactory() },
        };
    }

    [Fact]
    public void Factory_NullGuards_And_NonValueObjectTypes_BehaveDeterministically()
    {
        var factory = new ValueObjectJsonConverterFactory();

        Action canConvertNull = () => factory.CanConvert(null!);
        canConvertNull.Should().Throw<ArgumentNullException>();

        Action createNull = () => factory.CreateConverter(null!, _options);
        createNull.Should().Throw<ArgumentNullException>();

        Action regNull = () => ValueObjectJsonConverterFactory.RegisterConverter<int>(null!);
        regNull.Should().Throw<ArgumentNullException>();

        Action regSvoNull = () => ValueObjectJsonConverterFactory.RegisterSingleValueConverter<CustomRegisteredVo, string>(null!);
        regSvoNull.Should().Throw<ArgumentNullException>();

        factory.CanConvert(typeof(int)).Should().BeFalse();
        factory.CanConvert(typeof(WeightUnit)).Should().BeFalse();
        factory.CanConvert(typeof(string)).Should().BeFalse();
        factory.CanConvert(typeof(PlainPoko)).Should().BeFalse();
        factory.CreateConverter(typeof(PlainPoko), _options).Should().BeNull();
    }

    [Fact]
    public void Factory_DynamicFallbacks_RangeUshort_SingleValueObject_Parsable_And_Composite_CoverAllPaths()
    {
        // 1. Non-pre-registered Range<ushort> -> hits Range<> MakeGenericType path
        var ushortRange = Range<ushort>.Create(10, 50).Value;
        string rangeJson = JsonSerializer.Serialize(ushortRange, _options);
        JsonSerializer.Deserialize<Range<ushort>>(rangeJson, _options).Should().Be(ushortRange);

        // 2. ReflectionSingleValueObjectJsonConverter: exact Create(int), optional Create(string, bool = true), and missing Create
        var exactVo = CustomIntVo.Create(42).Value;
        string exactJson = JsonSerializer.Serialize(exactVo, _options);
        exactJson.Should().Be("42");
        JsonSerializer.Deserialize<CustomIntVo>(exactJson, _options).Should().Be(exactVo);
        JsonSerializer.Deserialize<CustomIntVo>("null", _options).Should().BeNull();
        JsonSerializer.Serialize<CustomIntVo?>(null, _options).Should().Be("null");
        Action badExact = () => JsonSerializer.Deserialize<CustomIntVo>("-5", _options);
        badExact.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        var optVo = CustomOptionalVo.Create("hello").Value;
        string optJson = JsonSerializer.Serialize(optVo, _options);
        JsonSerializer.Deserialize<CustomOptionalVo>(optJson, _options).Should().Be(optVo);
        Action badOpt = () => JsonSerializer.Deserialize<CustomOptionalVo>("\"\"", _options);
        badOpt.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        var noCreateJson = JsonSerializer.Serialize(CustomNoCreateVo.Sample, _options);
        noCreateJson.Should().Be("\"SAMPLE\"");
        Action readNoCreate = () => JsonSerializer.Deserialize<CustomNoCreateVo>("\"SAMPLE\"", _options);
        readNoCreate.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // 3. RegisterSingleValueConverter + custom primitive JsonConverter<string>
        ValueObjectJsonConverterFactory.RegisterSingleValueConverter<CustomRegisteredVo, string>(CustomRegisteredVo.Create);
        var regVo = CustomRegisteredVo.Create("REG-01").Value;
        JsonSerializer.Deserialize<CustomRegisteredVo>(JsonSerializer.Serialize(regVo, _options), _options).Should().Be(regVo);
        JsonSerializer.Deserialize<CustomRegisteredVo>("null", _options).Should().BeNull();
        JsonSerializer.Serialize<CustomRegisteredVo?>(null, _options).Should().Be("null");
        Action badTokenReg = () => JsonSerializer.Deserialize<CustomRegisteredVo>("123", _options);
        badTokenReg.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        Action badDomainReg = () => JsonSerializer.Deserialize<CustomRegisteredVo>("\"\"", _options);
        badDomainReg.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        var customStringOptions = new JsonSerializerOptions
        {
            Converters = { new TrimmingStringJsonConverter(), new ValueObjectJsonConverterFactory() },
        };
        string customSerialized = JsonSerializer.Serialize(Code.Create("ABC").Value, customStringOptions);
        customSerialized.Should().Be("\"ABC\"");
        JsonSerializer.Deserialize<Code>("\"  ABC  \"", customStringOptions)!.Value.Should().Be("ABC");
        JsonSerializer.Deserialize<Code>("null", customStringOptions).Should().BeNull();

        // 4. RegisterParsableConverter (AotParsableJsonConverter) & ParsableJsonConverter
        ValueObjectJsonConverterFactory.RegisterParsableConverter<CustomAotParsableStruct>(
            static v => v.Value,
            static v => v.IsInitialized);
        var aotVal = CustomAotParsableStruct.Parse("AOT-1", CultureInfo.InvariantCulture);
        JsonSerializer.Serialize(aotVal, _options).Should().Be("\"AOT-1\"");
        JsonSerializer.Deserialize<CustomAotParsableStruct>("\"AOT-1\"", _options).Should().Be(aotVal);
        JsonSerializer.Deserialize<CustomAotParsableStruct>("{\"code\":\"AOT-1\",\"extra\":[1,2]}", _options).Should().Be(aotVal);
        JsonSerializer.Deserialize<CustomAotParsableStruct>("null", _options).Should().Be(default(CustomAotParsableStruct));
        Action badAotToken = () => JsonSerializer.Deserialize<CustomAotParsableStruct>("123", _options);
        badAotToken.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        Action badAotParse = () => JsonSerializer.Deserialize<CustomAotParsableStruct>("\"INVALID\"", _options);
        badAotParse.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        Action uninitAot = () => JsonSerializer.Serialize(default(CustomAotParsableStruct), _options);
        uninitAot.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        ValueObjectJsonConverterFactory.RegisterParsableConverter<CustomAotParsableNoPredicateStruct>();
        Action uninitAot2 = () => JsonSerializer.Serialize(default(CustomAotParsableNoPredicateStruct), _options);
        uninitAot2.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        ValueObjectJsonConverterFactory.RegisterParsableConverter<CustomAotParsableClass>();
        JsonSerializer.Serialize<CustomAotParsableClass?>(null, _options).Should().Be("null");
        var aotCls = CustomAotParsableClass.Parse("CLS-1", CultureInfo.InvariantCulture);
        JsonSerializer.Deserialize<CustomAotParsableClass>(JsonSerializer.Serialize(aotCls, _options), _options).Should().Be(aotCls);

        // Reflection ParsableJsonConverter on sensitive struct & sensitive class
        var sensStruct = CustomSensitiveParsableStruct.Parse("SEC-99", CultureInfo.InvariantCulture);
        string sensStructJson = JsonSerializer.Serialize(sensStruct, _options);
        sensStructJson.Should().Be("\"SEC-99\"");
        JsonSerializer.Deserialize<CustomSensitiveParsableStruct>(sensStructJson, _options).Should().Be(sensStruct);
        JsonSerializer.Deserialize<CustomSensitiveParsableStruct>("{\"value\":\"SEC-99\",\"ignored\":{\"k\":1}}", _options).Should().Be(sensStruct);
        JsonSerializer.Deserialize<CustomSensitiveParsableStruct>("null", _options).Should().Be(default(CustomSensitiveParsableStruct));
        Action uninitSensStruct = () => JsonSerializer.Serialize(default(CustomSensitiveParsableStruct), _options);
        uninitSensStruct.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        Action badSensStructToken = () => JsonSerializer.Deserialize<CustomSensitiveParsableStruct>("true", _options);
        badSensStructToken.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        Action badSensStructVal = () => JsonSerializer.Deserialize<CustomSensitiveParsableStruct>("\"BAD\"", _options);
        badSensStructVal.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        var sensClass = CustomSensitiveParsableClass.Parse("SEC-CLS", CultureInfo.InvariantCulture);
        JsonSerializer.Serialize(sensClass, _options).Should().Be("\"SEC-CLS\"");
        JsonSerializer.Serialize<CustomSensitiveParsableClass?>(null, _options).Should().Be("null");
        JsonSerializer.Deserialize<CustomSensitiveParsableClass>("\"SEC-CLS\"", _options).Should().Be(sensClass);

        // 5. CompositeValueObjectJsonConverter (class + struct)
        var comp = CustomCompositeClass.Create("Widget", 3, null).Value;
        string compJson = JsonSerializer.Serialize(comp, _snakeOptions);
        JsonSerializer.Deserialize<CustomCompositeClass>(compJson, _snakeOptions).Should().Be(comp);
        JsonSerializer.Deserialize<CustomCompositeClass>("{\"label\":\"Widget\",\"validateStrict\":false}", _options)!.Count.Should().Be(1);
        JsonSerializer.Deserialize<CustomCompositeClass>("null", _options).Should().BeNull();
        JsonSerializer.Serialize<CustomCompositeClass?>(null, _options).Should().Be("null");
        Action emptyComp = () => JsonSerializer.Deserialize<CustomCompositeClass>("{}", _options);
        emptyComp.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        Action nonObjComp = () => JsonSerializer.Deserialize<CustomCompositeClass>("\"str\"", _options);
        nonObjComp.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        Action badCompVal = () => JsonSerializer.Deserialize<CustomCompositeClass>("{\"label\":\"\"}", _options);
        badCompVal.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        var compStruct = CustomCompositeStruct.Create(7, "tag").Value;
        JsonSerializer.Deserialize<CustomCompositeStruct>(JsonSerializer.Serialize(compStruct, _options), _options).Should().Be(compStruct);
        Action nullCompStruct = () => JsonSerializer.Deserialize<CustomCompositeStruct>("null", _options);
        nullCompStruct.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        Action missingReqCompStruct = () => JsonSerializer.Deserialize<CustomCompositeStruct>("{\"tag\":\"only\"}", _options);
        missingReqCompStruct.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        Action uninitCompStruct = () => JsonSerializer.Serialize(default(CustomCompositeStruct), _options);
        uninitCompStruct.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void BuiltIn_ScalarAndTemporalStructConverters_CoverAllSuccessAndErrorBranches()
    {
        // CurrencyCode
        JsonSerializer.Deserialize<CurrencyCode>("\"DOP\"", _options).Should().Be(CurrencyCode.DOP);
        AssertThrowsJson<CurrencyCode>("null");
        AssertThrowsJson<CurrencyCode>("123");
        AssertThrowsJson<CurrencyCode>("\"   \"");
        AssertThrowsJson<CurrencyCode>("\"ZZZ\"");
        AssertWriteUninitializedThrows(default(CurrencyCode));

        // CoreStringStructJsonConverter: Email, PhoneNumber, CountryCode, MassWeight (all 6 units), BusinessDate
        foreach (WeightUnit unit in new[] { WeightUnit.Milligram, WeightUnit.Gram, WeightUnit.Kilogram, WeightUnit.MetricTon, WeightUnit.Ounce, WeightUnit.Pound })
        {
            var mw = MassWeight.Create(15m, unit).Value;
            string mwJson = JsonSerializer.Serialize(mw, _options);
            JsonSerializer.Deserialize<MassWeight>(mwJson, _options).Should().Be(mw);
        }

        JsonSerializer.Deserialize<CountryCode>("{\"code\":\"DO\",\"ignored\":[1,2]}", _options).Should().Be(CountryCode.DO);
        JsonSerializer.Deserialize<BusinessDate>("{\"value\":\"2026-05-10\"}", _options).Should().Be(BusinessDate.Create(new DateOnly(2026, 5, 10)).Value);
        JsonSerializer.Deserialize<Email>("null", _options).Should().Be(default(Email));
        AssertThrowsJson<CountryCode>("{}");
        AssertThrowsJson<CountryCode>("{\"code\":null}");
        AssertThrowsJson<CountryCode>("123");
        AssertThrowsJson<MassWeight>("\"bad-weight\"");
        AssertThrowsJson<BusinessDate>("\"bad-date\"");
        AssertWriteUninitializedThrows(default(Email));
        AssertWriteUninitializedThrows(default(MassWeight));
        AssertWriteUninitializedThrows(default(BusinessDate));

        // CoreInt32StructJsonConverter: Quantity
        var qty = Quantity.Create(12).Value;
        JsonSerializer.Serialize(qty, _options).Should().Be("12");
        JsonSerializer.Deserialize<Quantity>("12", _options).Should().Be(qty);
        JsonSerializer.Deserialize<Quantity>("\"12\"", _options).Should().Be(qty);
        JsonSerializer.Deserialize<Quantity>("{\"value\":12,\"extra\":1}", _options).Should().Be(qty);
        JsonSerializer.Deserialize<Quantity>("{\"value\":\"12\"}", _options).Should().Be(qty);
        AssertThrowsJson<Quantity>("null");
        AssertThrowsJson<Quantity>("9999999999999999");
        AssertThrowsJson<Quantity>("-5");
        AssertThrowsJson<Quantity>("\"not-int\"");
        AssertThrowsJson<Quantity>("{\"value\":true}");
        AssertThrowsJson<Quantity>("{}");
        AssertThrowsJson<Quantity>("true");
        AssertWriteUninitializedThrows(default(Quantity));

        // CoreDecimalStructJsonConverter: DecimalQuantity, Percentage, TaxRate, DiscountRate
        var decQty = DecimalQuantity.Create(4.25m).Value;
        JsonSerializer.Serialize(decQty, _options).Should().Be("4.25");
        JsonSerializer.Deserialize<DecimalQuantity>("4.25", _options).Should().Be(decQty);
        JsonSerializer.Deserialize<DecimalQuantity>("\"4.25\"", _options).Should().Be(decQty);
        JsonSerializer.Deserialize<DecimalQuantity>("{\"value\":4.25,\"extra\":{}}", _options).Should().Be(decQty);
        JsonSerializer.Deserialize<DecimalQuantity>("{\"value\":\"4.25\"}", _options).Should().Be(decQty);
        JsonSerializer.Deserialize<Percentage>("\"25\"", _options).Should().Be(Percentage.Create(25m).Value);
        JsonSerializer.Deserialize<TaxRate>("\"18\"", _options).Should().Be(TaxRate.Create(18m).Value);
        JsonSerializer.Deserialize<DiscountRate>("\"10\"", _options).Should().Be(DiscountRate.Create(10m).Value);
        AssertThrowsJson<DecimalQuantity>("null");
        AssertThrowsJson<DecimalQuantity>("1e99");
        AssertThrowsJson<DecimalQuantity>("-1");
        AssertThrowsJson<DecimalQuantity>("\"bad\"");
        AssertThrowsJson<Percentage>("\"bad\"");
        AssertThrowsJson<TaxRate>("\"bad\"");
        AssertThrowsJson<DiscountRate>("\"bad\"");
        AssertThrowsJson<DecimalQuantity>("{\"value\":false}");
        AssertThrowsJson<DecimalQuantity>("{}");
        AssertThrowsJson<DecimalQuantity>("false");
        AssertWriteUninitializedThrows(default(DecimalQuantity));
        AssertWriteUninitializedThrows(default(Percentage));
        AssertWriteUninitializedThrows(default(TaxRate));
        AssertWriteUninitializedThrows(default(DiscountRate));
    }

    [Fact]
    public void BuiltIn_CompositeAndSpatialConverters_CoverAllSuccessAndErrorBranches()
    {
        // GeoCoordinate
        var geo = GeoCoordinate.Create(18.4861, -69.9312).Value;
        JsonSerializer.Deserialize<GeoCoordinate>(JsonSerializer.Serialize(geo, _options), _options).Should().Be(geo);
        JsonSerializer.Deserialize<GeoCoordinate>("{\"latitude\":18.4861,\"longitude\":-69.9312,\"extra\":1}", _options).Should().Be(geo);
        JsonSerializer.Deserialize<GeoCoordinate>("{\"lat\":18.4861,\"lng\":-69.9312}", _options).Should().Be(geo);
        JsonSerializer.Deserialize<GeoCoordinate>("{\"lat\":18.4861,\"lon\":-69.9312}", _options).Should().Be(geo);
        AssertThrowsJson<GeoCoordinate>("null");
        AssertThrowsJson<GeoCoordinate>("123");
        AssertThrowsJson<GeoCoordinate>("\"bad-coord\"");
        AssertThrowsJson<GeoCoordinate>("{\"latitude\":18.48}");
        AssertThrowsJson<GeoCoordinate>("{\"lat\":999,\"lon\":0}");
        AssertThrowsJson<GeoCoordinate>("{\"lat\":\"bad\",\"lon\":0}");
        AssertWriteUninitializedThrows(default(GeoCoordinate));

        // DateRange
        var dr = DateRange.Create(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31)).Value;
        JsonSerializer.Deserialize<DateRange>(JsonSerializer.Serialize(dr, _options), _options).Should().Be(dr);
        JsonSerializer.Deserialize<DateRange>("{\"start\":\"2026-01-01\",\"end\":\"2026-01-31\",\"extra\":true}", _options).Should().Be(dr);
        AssertThrowsJson<DateRange>("null");
        AssertThrowsJson<DateRange>("123");
        AssertThrowsJson<DateRange>("\"bad-range\"");
        AssertThrowsJson<DateRange>("{\"start\":\"2026-01-31\",\"end\":\"2026-01-01\"}");
        AssertThrowsJson<DateRange>("{\"start\":\"bad\",\"end\":\"2026-01-31\"}");
        AssertWriteUninitializedThrows(default(DateRange));

        // TimeRange (standard, sub-second, overnight, error paths)
        var tr = TimeRange.Create(new TimeOnly(9, 0), new TimeOnly(17, 0)).Value;
        var trSub = TimeRange.Create(new TimeOnly(9, 0, 0, 250), new TimeOnly(17, 0, 0, 500)).Value;
        JsonSerializer.Deserialize<TimeRange>(JsonSerializer.Serialize(tr, _options), _options).Should().Be(tr);
        JsonSerializer.Deserialize<TimeRange>(JsonSerializer.Serialize(trSub, _options), _options).Should().Be(trSub);
        JsonSerializer.Deserialize<TimeRange>("{\"start\":\"22:00:00\",\"end\":\"06:00:00\",\"allowOvernight\":true,\"extra\":1}", _options).CrossesMidnight.Should().BeTrue();
        AssertThrowsJson<TimeRange>("null");
        AssertThrowsJson<TimeRange>("123");
        AssertThrowsJson<TimeRange>("\"bad\"");
        AssertThrowsJson<TimeRange>("{\"start\":\"22:00:00\",\"end\":\"06:00:00\",\"crosses_midnight\":false}");
        AssertThrowsJson<TimeRange>("{\"start\":\"22:00:00\",\"end\":\"06:00:00\",\"allowOvernight\":\"yes\"}");
        AssertThrowsJson<TimeRange>("{\"start\":\"bad\",\"end\":\"06:00:00\"}");
        AssertWriteUninitializedThrows(default(TimeRange));

        // IsoCountry
        JsonSerializer.Deserialize<IsoCountry>("\"DO\"", _options).Should().Be(IsoCountry.DominicanRepublic);
        JsonSerializer.Deserialize<IsoCountry>("null", _options).Should().BeNull();
        JsonSerializer.Serialize<IsoCountry?>(null, _options).Should().Be("null");
        JsonSerializer.Deserialize<IsoCountry>("{\"alpha2\":\"DO\",\"extra\":1}", _options).Should().Be(IsoCountry.DominicanRepublic);
        JsonSerializer.Deserialize<IsoCountry>("{\"alpha3\":\"DOM\"}", _options).Should().Be(IsoCountry.DominicanRepublic);
        JsonSerializer.Deserialize<IsoCountry>("{\"numeric_code\":\"214\"}", _options).Should().Be(IsoCountry.DominicanRepublic);
        JsonSerializer.Deserialize<IsoCountry>("{\"dgiiCode\":\"214\"}", _options).Should().Be(IsoCountry.DominicanRepublic);
        JsonSerializer.Deserialize<IsoCountry>("{\"code\":\"DO\"}", _options).Should().Be(IsoCountry.DominicanRepublic);
        JsonSerializer.Deserialize<IsoCountry>("{\"codeOrName\":\"DOM\"}", _options).Should().Be(IsoCountry.DominicanRepublic);
        JsonSerializer.Deserialize<IsoCountry>("{\"value\":\"DO\"}", _options).Should().Be(IsoCountry.DominicanRepublic);
        JsonSerializer.Deserialize<IsoCountry>("{\"englishName\":\"Dominican Republic\"}", _options).Should().Be(IsoCountry.DominicanRepublic);
        JsonSerializer.Deserialize<IsoCountry>("{\"spanishName\":\"República Dominicana\"}", _options).Should().Be(IsoCountry.DominicanRepublic);
        JsonSerializer.Serialize<IsoCountry?>(null, _options).Should().Be("null");
        AssertThrowsJson<IsoCountry>("123");
        AssertThrowsJson<IsoCountry>("{}");
        AssertThrowsJson<IsoCountry>("{\"alpha2\":\"ZZ\"}");

        // ContactInfo
        var fullContact = ContactInfo.Create("user@example.com", "+18095550101", "+18095550102", "https://ericksonlopez.dev").Value;
        var emailOnlyContact = ContactInfo.Create("user@example.com", null, null, null).Value;
        var phoneOnlyContact = ContactInfo.Create(null, "+18095550101", null, null).Value;
        JsonSerializer.Deserialize<ContactInfo>(JsonSerializer.Serialize(fullContact, _snakeOptions), _snakeOptions).Should().Be(fullContact);
        JsonSerializer.Deserialize<ContactInfo>(JsonSerializer.Serialize(emailOnlyContact, _options), _options).Should().Be(emailOnlyContact);
        JsonSerializer.Deserialize<ContactInfo>(JsonSerializer.Serialize(phoneOnlyContact, _options), _options).Should().Be(phoneOnlyContact);
        JsonSerializer.Deserialize<ContactInfo>("{\"email\":\"user@example.com\",\"extra\":{\"a\":1}}", _options).Should().Be(emailOnlyContact);
        AssertThrowsJson<ContactInfo>("null");
        AssertThrowsJson<ContactInfo>("\"str\"");
        AssertThrowsJson<ContactInfo>("{}");
        AssertThrowsJson<ContactInfo>("{\"email\":\"not-an-email\"}");
        AssertWriteUninitializedThrows(default(ContactInfo));

        // ProductDimensions
        var prodDims = ProductDimensions.Create(30m, 20m, 10m, 1.5m).Value;
        JsonSerializer.Deserialize<ProductDimensions>(JsonSerializer.Serialize(prodDims, _options), _options).Should().Be(prodDims);
        JsonSerializer.Deserialize<ProductDimensions>(JsonSerializer.Serialize(prodDims, _snakeOptions), _snakeOptions).Should().Be(prodDims);
        JsonSerializer.Deserialize<ProductDimensions>("{\"lengthCm\":30,\"widthCm\":20,\"heightCm\":10,\"grossWeightKg\":1.5,\"extra\":1}", _options).Should().Be(prodDims);
        AssertThrowsJson<ProductDimensions>("null");
        AssertThrowsJson<ProductDimensions>("\"str\"");
        AssertThrowsJson<ProductDimensions>("{\"lengthCm\":30}");
        AssertThrowsJson<ProductDimensions>("{\"lengthCm\":-1,\"widthCm\":20,\"heightCm\":10,\"grossWeightKg\":1.5}");
        AssertWriteUninitializedThrows(default(ProductDimensions));

        // TripleMoney
        var triple = TripleMoney.Create(
            Money.Create(5900m, CurrencyCode.DOP).Value,
            Money.Create(100m, CurrencyCode.USD).Value,
            Money.Create(100m, CurrencyCode.USD).Value).Value;
        JsonSerializer.Deserialize<TripleMoney>(JsonSerializer.Serialize(triple, _options), _options).Should().Be(triple);
        JsonSerializer.Deserialize<TripleMoney>(JsonSerializer.Serialize(triple, _snakeOptions), _snakeOptions).Should().Be(triple);
        JsonSerializer.Deserialize<TripleMoney>(
            "{\"localCurrency\":{\"amount\":5900,\"currency\":\"DOP\"},\"foreignCurrency\":{\"amount\":100,\"currency\":\"USD\"},\"systemCurrency\":{\"amount\":100,\"currency\":\"USD\"},\"extra\":1}",
            _options).Should().Be(triple);
        AssertThrowsJson<TripleMoney>("null");
        AssertThrowsJson<TripleMoney>("\"str\"");
        AssertThrowsJson<TripleMoney>("{\"localCurrency\":{\"amount\":100,\"currency\":\"DOP\"}}");
        AssertWriteUninitializedThrows(default(TripleMoney));

        // UnitConversionFactor
        var ucf = UnitConversionFactor.Create(12m, 1m).Value;
        JsonSerializer.Deserialize<UnitConversionFactor>(JsonSerializer.Serialize(ucf, _snakeOptions), _snakeOptions).Should().Be(ucf);
        JsonSerializer.Deserialize<UnitConversionFactor>("{\"numerator\":12,\"extra\":1}", _options).Should().Be(ucf);
        AssertThrowsJson<UnitConversionFactor>("null");
        AssertThrowsJson<UnitConversionFactor>("\"str\"");
        AssertThrowsJson<UnitConversionFactor>("{}");
        AssertThrowsJson<UnitConversionFactor>("{\"numerator\":12,\"denominator\":0}");
        AssertWriteUninitializedThrows(default(UnitConversionFactor));

        // CurrencyLiteralProfile
        var profile = CurrencyLiteralProfile.DOP;
        JsonSerializer.Deserialize<CurrencyLiteralProfile>(JsonSerializer.Serialize(profile, _snakeOptions), _snakeOptions).Should().Be(profile);
        JsonSerializer.Deserialize<CurrencyLiteralProfile>("{\"isoCode\":\"DOP\",\"singularLabel\":\"PESO\",\"pluralLabel\":\"PESOS\",\"extra\":1}", _options).IsInitialized.Should().BeTrue();
        AssertThrowsJson<CurrencyLiteralProfile>("null");
        AssertThrowsJson<CurrencyLiteralProfile>("\"str\"");
        AssertThrowsJson<CurrencyLiteralProfile>("{\"isoCode\":\"DOP\"}");
        AssertThrowsJson<CurrencyLiteralProfile>("{\"isoCode\":\"1\",\"singularLabel\":\"A\",\"pluralLabel\":\"B\"}");
        AssertWriteUninitializedThrows(default(CurrencyLiteralProfile));
    }

    [Fact]
    public void BuiltIn_CommercialPaymentTerms_And_All20PreRegisteredRanges_CoverAllBranches()
    {
        // StandardPaymentTerm (with and without discount)
        var stdNoDisc = StandardPaymentTerm.Create(30).Value;
        var stdDisc = StandardPaymentTerm.Create(30, 10, 2m, 100m).Value;
        JsonSerializer.Deserialize<StandardPaymentTerm>(JsonSerializer.Serialize(stdNoDisc, _snakeOptions), _snakeOptions).Should().Be(stdNoDisc);
        JsonSerializer.Deserialize<StandardPaymentTerm>(JsonSerializer.Serialize(stdDisc, _options), _options).Should().Be(stdDisc);
        JsonSerializer.Deserialize<StandardPaymentTerm>("{\"dueDays\":30,\"extra\":1}", _options).Should().Be(stdNoDisc);
        JsonSerializer.Deserialize<StandardPaymentTerm>("null", _options).Should().BeNull();
        JsonSerializer.Serialize<StandardPaymentTerm?>(null, _options).Should().Be("null");
        AssertThrowsJson<StandardPaymentTerm>("\"str\"");
        AssertThrowsJson<StandardPaymentTerm>("{}");
        AssertThrowsJson<StandardPaymentTerm>("{\"dueDays\":-1}");
        AssertThrowsJson<StandardPaymentTerm>("{\"dueDays\":30,\"discountDays\":\"bad\"}");
        AssertThrowsJson<StandardPaymentTerm>("{\"dueDays\":30,\"discountPercentage\":\"bad\"}");
        AssertThrowsJson<StandardPaymentTerm>("{\"dueDays\":30,\"discountPercentage\":1e99}");

        // DateDrivenPaymentTerm (with and without discount, EOM)
        var ddNoDisc = DateDrivenPaymentTerm.Create(15, 5, 1).Value;
        var ddDisc = DateDrivenPaymentTerm.Create(30, 5, 1, 10, 2m, false, 100m).Value;
        var ddEom = DateDrivenPaymentTerm.Create(31, 0, 1, isEndOfMonth: true).Value;
        JsonSerializer.Deserialize<DateDrivenPaymentTerm>(JsonSerializer.Serialize(ddNoDisc, _snakeOptions), _snakeOptions).Should().Be(ddNoDisc);
        JsonSerializer.Deserialize<DateDrivenPaymentTerm>(JsonSerializer.Serialize(ddDisc, _options), _options).Should().Be(ddDisc);
        JsonSerializer.Deserialize<DateDrivenPaymentTerm>("{\"isEndOfMonth\":true,\"monthsAfterInvoice\":1,\"extra\":1}", _options).Should().Be(ddEom);
        JsonSerializer.Deserialize<DateDrivenPaymentTerm>("null", _options).Should().BeNull();
        JsonSerializer.Serialize<DateDrivenPaymentTerm?>(null, _options).Should().Be("null");
        AssertThrowsJson<DateDrivenPaymentTerm>("\"str\"");
        AssertThrowsJson<DateDrivenPaymentTerm>("{}");
        AssertThrowsJson<DateDrivenPaymentTerm>("{\"dueDayOfMonth\":99}");

        // PaymentTermSchedule polymorphic
        PaymentTermSchedule polyStd = stdDisc;
        PaymentTermSchedule polyDd = ddDisc;
        JsonSerializer.Deserialize<PaymentTermSchedule>(JsonSerializer.Serialize(polyStd, _options), _options).Should().Be(polyStd);
        JsonSerializer.Deserialize<PaymentTermSchedule>(JsonSerializer.Serialize(polyDd, _options), _options).Should().Be(polyDd);
        JsonSerializer.Deserialize<PaymentTermSchedule>("{\"extra\":1,\"dueDayOfMonth\":15,\"cutoffDays\":5,\"monthsAfterInvoice\":1}", _options).Should().Be(ddNoDisc);
        JsonSerializer.Deserialize<PaymentTermSchedule>("{\"extra\":1,\"dueDays\":30}", _options).Should().Be(stdNoDisc);
        JsonSerializer.Deserialize<PaymentTermSchedule>("null", _options).Should().BeNull();
        JsonSerializer.Serialize<PaymentTermSchedule?>(null, _options).Should().Be("null");
        AssertThrowsJson<PaymentTermSchedule>("\"str\"");

        // All 20 pre-registered Range<T>
        AssertRangeRoundTrip(Range<int>.Create(1, 10).Value);
        AssertRangeRoundTrip(Range<long>.Create(1L, 10L).Value);
        AssertRangeRoundTrip(Range<short>.Create(1, 10).Value);
        AssertRangeRoundTrip(Range<byte>.Create(1, 10).Value);
        AssertRangeRoundTrip(Range<decimal>.Create(1.5m, 10.5m).Value);
        AssertRangeRoundTrip(Range<double>.Create(1.5, 10.5).Value);
        AssertRangeRoundTrip(Range<float>.Create(1.5f, 10.5f).Value);
        AssertRangeRoundTrip(Range<DateTime>.Create(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc)).Value);
        AssertRangeRoundTrip(Range<DateTimeOffset>.Create(DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch.AddDays(1)).Value);
        AssertRangeRoundTrip(Range<TimeSpan>.Create(TimeSpan.Zero, TimeSpan.FromHours(1)).Value);
        AssertRangeRoundTrip(Range<Guid>.Create(Guid.Empty, Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff")).Value);
        AssertRangeRoundTrip(Range<DateOnly>.Create(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31)).Value);
        AssertRangeRoundTrip(Range<TimeOnly>.Create(new TimeOnly(8, 0), new TimeOnly(17, 0)).Value);
        AssertRangeRoundTrip(Range<BusinessDate>.Create(BusinessDate.Create(new DateOnly(2026, 1, 1)).Value, BusinessDate.Create(new DateOnly(2026, 1, 5)).Value).Value);
        AssertRangeRoundTrip(Range<Quantity>.Create(Quantity.Create(1).Value, Quantity.Create(5).Value).Value);
        AssertRangeRoundTrip(Range<DecimalQuantity>.Create(DecimalQuantity.Create(1m).Value, DecimalQuantity.Create(5m).Value).Value);
        AssertRangeRoundTrip(Range<Percentage>.Create(Percentage.Create(10m).Value, Percentage.Create(50m).Value).Value);
        AssertRangeRoundTrip(Range<TaxRate>.Create(TaxRate.Create(5m).Value, TaxRate.Create(18m).Value).Value);
        AssertRangeRoundTrip(Range<DiscountRate>.Create(DiscountRate.Create(0m).Value, DiscountRate.Create(20m).Value).Value);
        AssertRangeRoundTrip(Range<MassWeight>.Create(MassWeight.Create(1m, WeightUnit.Kilogram).Value, MassWeight.Create(5m, WeightUnit.Kilogram).Value).Value);
    }

    [Fact]
    public void DedicatedPublicConverters_PhysicalDimensions_StructString_Address_FullName_Money_ExchangeRate_StringVo_CoverAllBranches()
    {
        // StructStringValueObjectJsonConverter<TSelf>
        var structOpts = new JsonSerializerOptions { Converters = { new SampleStructStringConverter() } };
        var sampleStruct = new SampleStructVo("HELLO");
        string sJson = JsonSerializer.Serialize(sampleStruct, structOpts);
        sJson.Should().Be("\"HELLO\"");
        JsonSerializer.Deserialize<SampleStructVo>(sJson, structOpts).Should().Be(sampleStruct);
        Action sNull = () => JsonSerializer.Deserialize<SampleStructVo>("null", structOpts);
        sNull.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        Action sNum = () => JsonSerializer.Deserialize<SampleStructVo>("123", structOpts);
        sNum.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        Action sBad = () => JsonSerializer.Deserialize<SampleStructVo>("\"\"", structOpts);
        sBad.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        Action sUninit = () => JsonSerializer.Serialize(default(SampleStructVo), structOpts);
        sUninit.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // PhysicalDimensionsJsonConverter: all units, numeric unit, comments, grossWeight null/string/invalid, errors
        foreach (string unitToken in new[] { "\"mm\"", "\"cm\"", "\"m\"", "\"in\"", "\"ft\"", "\"Millimeter\"", "1" })
        {
            string pdJson = $$"""
            {
              /* comment */
              "length": 10,
              "width": 20,
              "height": 30,
              "unit": {{unitToken}},
              "grossWeight": null,
              "unknownProp": [1, 2]
            }
            """;
            var pd = JsonSerializer.Deserialize<PhysicalDimensions>(pdJson, _options);
            pd.IsInitialized.Should().BeTrue();
            JsonSerializer.Deserialize<PhysicalDimensions>(JsonSerializer.Serialize(pd, _options), _options).Should().Be(pd);
        }

        AssertThrowsJson<PhysicalDimensions>("null");
        AssertThrowsJson<PhysicalDimensions>("\"str\"");
        AssertThrowsJson<PhysicalDimensions>("{}");
        AssertThrowsJson<PhysicalDimensions>("{\"length\":-1,\"width\":10,\"height\":10}");
        AssertThrowsJson<PhysicalDimensions>("{\"length\":10,\"width\":10,\"height\":10,\"unit\":\"lightyear\"}");
        AssertThrowsJson<PhysicalDimensions>("{\"length\":10,\"width\":10,\"height\":10,\"unit\":9999999999999}");
        AssertThrowsJson<PhysicalDimensions>("{\"length\":10,\"width\":10,\"height\":10,\"unit\":true}");
        AssertThrowsJson<PhysicalDimensions>("{\"length\":10,\"width\":10,\"height\":10,\"grossWeight\":\"bad\"}");
        AssertThrowsJson<PhysicalDimensions>("{\"length\":10,\"width\":10,\"height\":10,\"grossWeight\":123}");
        AssertWriteUninitializedThrows(default(PhysicalDimensions));

        // StringValueObjectJsonConverter subclass instantiation
        var svoOpts = new JsonSerializerOptions { Converters = { new SampleCodeStringJsonConverter() } };
        JsonSerializer.Deserialize<Code>(JsonSerializer.Serialize(Code.Create("C1").Value, svoOpts), svoOpts)!.Value.Should().Be("C1");
        JsonSerializer.Deserialize<Code>("null", svoOpts).Should().BeNull();
        JsonSerializer.Serialize<Code?>(null, svoOpts).Should().Be("null");
        Action svoNum = () => JsonSerializer.Deserialize<Code>("123", svoOpts);
        svoNum.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        Action svoBad = () => JsonSerializer.Deserialize<Code>("\"\"", svoOpts);
        svoBad.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // Address, FullName, Money, ExchangeRate, Range error & comment branches
        JsonSerializer.Deserialize<Address>("null", _options).Should().BeNull();
        JsonSerializer.Serialize<Address?>(null, _options).Should().Be("null");
        AssertThrowsJson<Address>("\"str\"");
        AssertThrowsJson<Address>("{}");

        JsonSerializer.Deserialize<FullName>("null", _options).Should().BeNull();
        JsonSerializer.Serialize<FullName?>(null, _options).Should().Be("null");
        AssertThrowsJson<FullName>("\"str\"");
        AssertThrowsJson<FullName>("{}");

        AssertThrowsJson<Money>("{\"amount\":1e99,\"currency\":\"USD\"}");
        AssertThrowsJson<Money>("{\"amount\":\"bad\",\"currency\":\"USD\"}");
        AssertWriteUninitializedThrows(default(Money));
        AssertWriteUninitializedThrows(default(ExchangeRate));
        AssertWriteUninitializedThrows(default(Range<int>));

        // Address, FullName, JsonReaderHelper & PhysicalDimensions all WeightUnits
        var addrWithZip = Address.Create("Calle El Conde 10", "Santo Domingo", "DN", Country.Create("DO").Value, PostalCode.Create("10210").Value).Value;
        var addrNoZip = Address.Create("Calle El Conde 10", "Santo Domingo", "DN", Country.Create("DO").Value, null).Value;
        JsonSerializer.Deserialize<Address>(JsonSerializer.Serialize(addrWithZip, _options), _options).Should().Be(addrWithZip);
        JsonSerializer.Deserialize<Address>(JsonSerializer.Serialize(addrNoZip, _snakeOptions), _snakeOptions).Should().Be(addrNoZip);
        JsonSerializer.Deserialize<Address>("{\"street\":\"Calle 10\",\"city\":\"SD\",\"state\":\"DN\",\"country\":\"DO\",\"extra\":[1,2]}", _options).Should().NotBeNull();
        AssertThrowsJson<Address>("{\"street\":\"Calle 10\",\"city\":\"SD\",\"province\":\"DN\",\"country\":\"123\"}");
        AssertThrowsJson<Address>("{\"street\":\"Calle 10\",\"city\":\"SD\",\"province\":\"DN\",\"country\":\"DO\",\"postalCode\":\"!\"}");
        AssertThrowsJson<Address>("{\"street\":\"A\",\"city\":\"SD\",\"province\":\"DN\",\"country\":\"DO\"}");
        AssertThrowsJson<Address>("{\"street\":123}");
        AssertThrowsJson<Address>("{\"street\":");
        AssertThrowsJson<Address>("{\"extra\":");

        var fnWithMid = FullName.Create("Erickson", "Lopez", "J").Value;
        var fnNoMid = FullName.Create("Erickson", "Lopez", null).Value;
        JsonSerializer.Deserialize<FullName>(JsonSerializer.Serialize(fnWithMid, _options), _options).Should().Be(fnWithMid);
        JsonSerializer.Deserialize<FullName>(JsonSerializer.Serialize(fnNoMid, _snakeOptions), _snakeOptions).Should().Be(fnNoMid);
        AssertThrowsJson<FullName>("{\"firstName\":\"123\",\"lastName\":\"Lopez\"}");

        foreach (var wu in new[] { WeightUnit.Milligram, WeightUnit.Gram, WeightUnit.Kilogram, WeightUnit.MetricTon, WeightUnit.Ounce, WeightUnit.Pound })
        {
            var pdWithW = PhysicalDimensions.Create(10m, 10m, 10m, DimensionUnit.Centimeter, MassWeight.Create(5m, wu).Value).Value;
            JsonSerializer.Deserialize<PhysicalDimensions>(JsonSerializer.Serialize(pdWithW, _options), _options).Should().Be(pdWithW);
        }

        // KebabCase naming policy & domain-failure JSON payloads on Factory converters
        var kebabOpts = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.KebabCaseLower };
        kebabOpts.AddValueObjectConverters();
        var prodDims2 = ProductDimensions.Create(20m, 15m, 10m, 2m).Value;
        JsonSerializer.Deserialize<ProductDimensions>(JsonSerializer.Serialize(prodDims2, kebabOpts), kebabOpts).Should().Be(prodDims2);

        JsonSerializer.Serialize<PaymentTermSchedule?>(null, _options).Should().Be("null");
        JsonSerializer.Deserialize<PaymentTermSchedule>("null", _options).Should().BeNull();
        JsonSerializer.Deserialize<StandardPaymentTerm>("null", _options).Should().BeNull();
        JsonSerializer.Deserialize<DateDrivenPaymentTerm>("null", _options).Should().BeNull();
        JsonSerializer.Deserialize<IsoCountry>("null", _options).Should().BeNull();
        JsonSerializer.Deserialize<Address>("null", _options).Should().BeNull();
        JsonSerializer.Deserialize<FullName>("null", _options).Should().BeNull();

        using (var ms = new System.IO.MemoryStream())
        using (var writer = new Utf8JsonWriter(ms))
        {
            writer.WriteStartArray();
            new AddressJsonConverter().Write(writer, null!, _options);
            new FullNameJsonConverter().Write(writer, null!, _options);
            ((JsonConverter<IsoCountry>)_options.GetConverter(typeof(IsoCountry))).Write(writer, null!, _options);
            ((JsonConverter<StandardPaymentTerm>)_options.GetConverter(typeof(StandardPaymentTerm))).Write(writer, null!, _options);
            ((JsonConverter<DateDrivenPaymentTerm>)_options.GetConverter(typeof(DateDrivenPaymentTerm))).Write(writer, null!, _options);
            ((JsonConverter<PaymentTermSchedule>)_options.GetConverter(typeof(PaymentTermSchedule))).Write(writer, null!, _options);
            writer.WriteEndArray();
            writer.Flush();
        }

        // Built-in composite & spatial error, unknown-property, and polymorphic branches
        JsonSerializer.Deserialize<GeoCoordinate>("{\"lat\":18.4861,\"lng\":-69.9312,\"extra\":{\"nested\":1}}", _options).Latitude.Should().BeApproximately(18.4861, 1e-4);
        AssertThrowsJson<GeoCoordinate>("\"invalid-geo\"");
        AssertThrowsJson<GeoCoordinate>("123");
        AssertThrowsJson<GeoCoordinate>("{\"latitude\":18.4}");
        AssertThrowsJson<GeoCoordinate>("{\"latitude\":999,\"longitude\":0}");

        JsonSerializer.Deserialize<DateRange>("{\"start\":\"2026-01-01\",\"end\":\"2026-01-31\",\"extra\":true}", _options).Start.Year.Should().Be(2026);
        AssertThrowsJson<DateRange>("\"invalid-range\"");
        AssertThrowsJson<DateRange>("123");
        AssertThrowsJson<DateRange>("{\"start\":\"2026-01-01\"}");
        AssertThrowsJson<DateRange>("{\"start\":\"2026-12-31\",\"end\":\"2026-01-01\"}");

        var trSubSec = TimeRange.Create(new TimeOnly(9, 0, 0, 123), new TimeOnly(10, 0)).Value;
        JsonSerializer.Deserialize<TimeRange>(JsonSerializer.Serialize(trSubSec, _options), _options).Should().Be(trSubSec);
        JsonSerializer.Deserialize<TimeRange>("{\"start\":\"09:00\",\"end\":\"17:00\",\"allowOvernight\":false,\"extra\":1}", _options).Start.Hour.Should().Be(9);
        AssertThrowsJson<TimeRange>("\"invalid-time\"");
        AssertThrowsJson<TimeRange>("123");
        AssertThrowsJson<TimeRange>("{\"start\":\"09:00\"}");
        AssertThrowsJson<TimeRange>("{\"start\":\"22:00\",\"end\":\"02:00\",\"allowOvernight\":false}");

        JsonSerializer.Deserialize<IsoCountry>("{\"alpha3\":\"DOM\",\"extra\":1}", _options).Should().Be(IsoCountry.DominicanRepublic);
        JsonSerializer.Deserialize<IsoCountry>("{\"alpha2\":\"DO\",\"alpha3\":\"DOM\"}", _options).Should().Be(IsoCountry.DominicanRepublic);
        AssertThrowsJson<IsoCountry>("123");
        AssertThrowsJson<IsoCountry>("{}");
        AssertThrowsJson<IsoCountry>("{\"extra\":1}");
        AssertThrowsJson<IsoCountry>("{\"alpha2\":\"ZZ\"}");

        var ciAll = ContactInfo.Create("a@b.com", "+18095550101", "+18095550102", "https://example.com").Value;
        JsonSerializer.Deserialize<ContactInfo>(JsonSerializer.Serialize(ciAll, _options), _options).Should().Be(ciAll);
        var ciWebOnly = ContactInfo.Create(null, null, null, "https://example.com").Value;
        JsonSerializer.Deserialize<ContactInfo>(JsonSerializer.Serialize(ciWebOnly, _options), _options).Should().Be(ciWebOnly);
        JsonSerializer.Deserialize<ContactInfo>("{\"email\":\"a@b.com\",\"extra\":[1]}", _options).Email.Should().NotBeNull();
        AssertThrowsJson<ContactInfo>("null");
        AssertThrowsJson<ContactInfo>("123");
        AssertThrowsJson<ContactInfo>("{}");

        JsonSerializer.Deserialize<ProductDimensions>("{\"lengthCm\":10,\"widthCm\":10,\"heightCm\":10,\"grossWeightKg\":2,\"extra\":1}", _options).GrossWeightKg.Should().Be(2m);
        AssertThrowsJson<ProductDimensions>("null");
        AssertThrowsJson<ProductDimensions>("123");
        AssertThrowsJson<ProductDimensions>("{\"lengthCm\":10}");
        AssertThrowsJson<ProductDimensions>("{\"lengthCm\":-1,\"widthCm\":10,\"heightCm\":10,\"grossWeightKg\":2}");

        AssertThrowsJson<TripleMoney>("null");
        AssertThrowsJson<TripleMoney>("123");
        AssertThrowsJson<TripleMoney>("{}");
        JsonSerializer.Deserialize<TripleMoney>("{\"localCurrency\":{\"amount\":10,\"currency\":\"DOP\"},\"foreignCurrency\":{\"amount\":10,\"currency\":\"DOP\"},\"systemCurrency\":{\"amount\":10,\"currency\":\"USD\"},\"extra\":1}", _options).LocalCurrency.Amount.Should().Be(10m);
        AssertThrowsJson<TripleMoney>("{\"localCurrency\":null,\"foreignCurrency\":{\"amount\":10,\"currency\":\"DOP\"},\"systemCurrency\":{\"amount\":10,\"currency\":\"USD\"}}");

        JsonSerializer.Deserialize<UnitConversionFactor>("{\"numerator\":10,\"denominator\":2,\"extra\":1}", _options).Numerator.Should().Be(10m);
        AssertThrowsJson<UnitConversionFactor>("null");
        AssertThrowsJson<UnitConversionFactor>("123");
        AssertThrowsJson<UnitConversionFactor>("{}");
        AssertThrowsJson<UnitConversionFactor>("{\"numerator\":10,\"denominator\":0}");

        JsonSerializer.Deserialize<CurrencyLiteralProfile>("{\"isoCode\":\"DOP\",\"singularLabel\":\"PESO\",\"pluralLabel\":\"PESOS\",\"extra\":1}", _options).IsoCode.Should().Be("DOP");
        AssertThrowsJson<CurrencyLiteralProfile>("null");
        AssertThrowsJson<CurrencyLiteralProfile>("123");
        AssertThrowsJson<CurrencyLiteralProfile>("{}");
        AssertThrowsJson<CurrencyLiteralProfile>("{\"isoCode\":\"AB\",\"singularLabel\":\"A\",\"pluralLabel\":\"B\"}");

        var sptDisc = StandardPaymentTerm.Create(30, 10, 2m, 100m).Value;
        JsonSerializer.Deserialize<StandardPaymentTerm>(JsonSerializer.Serialize(sptDisc, _options), _options).Should().Be(sptDisc);
        JsonSerializer.Deserialize<PaymentTermSchedule>(JsonSerializer.Serialize<PaymentTermSchedule>(sptDisc, _options), _options).Should().Be(sptDisc);
        var ddpt = DateDrivenPaymentTerm.Create(15, 5, 1, 5, 2m).Value;
        JsonSerializer.Deserialize<DateDrivenPaymentTerm>(JsonSerializer.Serialize(ddpt, _options), _options).Should().Be(ddpt);
        JsonSerializer.Deserialize<PaymentTermSchedule>(JsonSerializer.Serialize<PaymentTermSchedule>(ddpt, _options), _options).Should().Be(ddpt);
        JsonSerializer.Deserialize<PaymentTermSchedule>("{\"dueDayOfMonth\":15,\"extra\":1}", _options).Should().BeOfType<DateDrivenPaymentTerm>();
        AssertThrowsJson<PaymentTermSchedule>("123");
        AssertThrowsJson<StandardPaymentTerm>("123");
        AssertThrowsJson<StandardPaymentTerm>("{}");
        AssertThrowsJson<StandardPaymentTerm>("{\"dueDays\":\"abc\"}");
        AssertThrowsJson<StandardPaymentTerm>("{\"dueDays\":-5}");
        AssertThrowsJson<DateDrivenPaymentTerm>("123");
        AssertThrowsJson<DateDrivenPaymentTerm>("{}");

        JsonSerializer.Deserialize<CustomParsableVo>("{\"code\":\"ABC-1\",\"extra\":1}", _options)!.Value.Should().Be("ABC-1");
        AssertThrowsJson<CustomParsableVo>("{\"other\":1}");
        JsonSerializer.Serialize(IsoCountry.DominicanRepublic, _options).Should().Be("\"DO\"");

        ValueObjectJsonConverterFactory.RegisterParsableConverter<RegisteredParsableProbe>();
        using (var ms2 = new System.IO.MemoryStream())
        using (var writer2 = new Utf8JsonWriter(ms2))
        {
            ((JsonConverter<RegisteredParsableProbe>)_options.GetConverter(typeof(RegisteredParsableProbe))).Write(writer2, null!, _options);
            writer2.Flush();
        }

        new ValueObjectJsonConverterFactory().CanConvert(typeof(SpanOnlyFactoryProbe)).Should().BeFalse();
        JsonSerializer.Deserialize<NullableParamCompositeProbe>("{\"code\":\"X1\"}", _options)!.Note.Should().BeNull();
        Action nonOptSvo = () => JsonSerializer.Deserialize<NonOptionalSecondParamSvo>("\"abc\"", _options);
        nonOptSvo.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // Direct Utf8JsonReader null-token & streaming incomplete-block branches (Address, FullName, StringVo, JsonReaderHelper)
        var rNull1 = new Utf8JsonReader("null"u8);
        rNull1.Read();
        new AddressJsonConverter().Read(ref rNull1, typeof(Address), _options).Should().BeNull();

        var rNull2 = new Utf8JsonReader("null"u8);
        rNull2.Read();
        new FullNameJsonConverter().Read(ref rNull2, typeof(FullName), _options).Should().BeNull();

        JsonSerializer.Deserialize<Address>("{\"\":1,\"street\":\"Calle 10\",\"city\":\"SD\",\"province\":\"DN\",\"country\":\"DO\"}", _options).Should().NotBeNull();

        Action truncPropVal = () =>
        {
            var r = new Utf8JsonReader("{\"street\":"u8, isFinalBlock: false, state: default);
            r.Read();
            new AddressJsonConverter().Read(ref r, typeof(Address), _options);
        };
        truncPropVal.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        Action truncSkipVal = () =>
        {
            var r = new Utf8JsonReader("{\"unknown\":"u8, isFinalBlock: false, state: default);
            r.Read();
            new AddressJsonConverter().Read(ref r, typeof(Address), _options);
        };
        truncSkipVal.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // Hostile Second-Pass Regression Tests (RS-001, RS-004, RS-005)
        const string leakedSecret = "MyPlaintextPasswordSubmittedByMistake!";
        Action badPwdJson = () => JsonSerializer.Deserialize<PasswordHash>($"\"{leakedSecret}\"", _options);
        badPwdJson.Should().Throw<JsonException>()
            .Which.Message.Should().Contain("[REDACTED]").And.NotContain(leakedSecret);

        const string leakedRnc = "999999999";
        Action badRncJson = () => JsonSerializer.Deserialize<EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.Rnc>($"\"{leakedRnc}\"", _options);
        badRncJson.Should().Throw<JsonException>()
            .Which.Message.Should().Contain("[REDACTED]").And.NotContain(leakedRnc);

        string longCodeInput = new('X', 200);
        Action badLongCodeJson = () => JsonSerializer.Deserialize<Code>($"\"{longCodeInput}\"", _options);
        badLongCodeJson.Should().Throw<JsonException>()
            .Which.Message.Should().Contain("...");

        var subCentMoney = Money.Create(1.234567m, CurrencyCode.USD, decimals: 6).Value;
        var rtSubCentMoney = JsonSerializer.Deserialize<Money>(JsonSerializer.Serialize(subCentMoney, _options), _options);
        rtSubCentMoney.Amount.Should().Be(1.234567m);

        var encfWithSec = EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.ElectronicNcf.Create("E310000000001Ab12Zq").Value;
        string encfJson = JsonSerializer.Serialize(encfWithSec, _options);
        encfJson.Should().Be("\"E310000000001Ab12Zq\"");
        var rtEncf = JsonSerializer.Deserialize<EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.ElectronicNcf>(encfJson, _options);
        rtEncf.Should().Be(encfWithSec);
        rtEncf!.SecurityCode.Should().Be(encfWithSec.SecurityCode);

        // Kill CanConvert, TimeRange fractional ticks, CountryCode "name" fallback, partial composite & wrong-token mutants
        var freshFactory = new ValueObjectJsonConverterFactory();
        freshFactory.CanConvert(typeof(Range<ushort>)).Should().BeTrue();
        freshFactory.CanConvert(typeof(CustomIntVo)).Should().BeTrue();
        freshFactory.CanConvert(typeof(CustomParsableVo)).Should().BeTrue();
        freshFactory.CanConvert(typeof(CustomCompositeClass)).Should().BeTrue();
        ValueObjectJsonConverterFactory.RegisterConverter(new DedicatedRegisteredPokoJsonConverter());
        freshFactory.CanConvert(typeof(DedicatedRegisteredPoko)).Should().BeTrue();

        var fracTimeRange = TimeRange.Create(new TimeOnly(8, 30, 15, 123), new TimeOnly(17, 45, 30, 456)).Value;
        string fracTrJson = JsonSerializer.Serialize(fracTimeRange, _options);
        fracTrJson.Should().Contain("08:30:15.1230000");
        JsonSerializer.Deserialize<TimeRange>(fracTrJson, _options).Should().Be(fracTimeRange);
        JsonSerializer.Deserialize<TimeRange>("{\"start\":\"08:00:00\",\"end\":\"17:00:00\"}", _options)
            .Should().Be(TimeRange.Create(new TimeOnly(8, 0), new TimeOnly(17, 0)).Value);

        JsonSerializer.Deserialize<CountryCode>("{\"value\":\"DO\"}", _options).Should().Be(CountryCode.DO);
        AssertThrowsJson<CountryCode>("{\"value\":\"   \"}");
        AssertThrowsJson<CountryCode>("{}");

        AssertThrowsJson<PhysicalDimensions>("{\"lengthCm\":10,\"widthCm\":5,\"heightCm\":2}");
        AssertThrowsJson<PhysicalDimensions>("{\"lengthCm\":10,\"widthCm\":5,\"grossWeightKg\":1}");
        AssertThrowsJson<PhysicalDimensions>("{\"lengthCm\":10,\"heightCm\":2,\"grossWeightKg\":1}");
        AssertThrowsJson<PhysicalDimensions>("{\"widthCm\":5,\"heightCm\":2,\"grossWeightKg\":1}");

        AssertThrowsJson<TripleMoney>("{\"local\":{\"amount\":10,\"currency\":\"USD\"},\"foreign\":{\"amount\":10,\"currency\":\"USD\"}}");
        AssertThrowsJson<TripleMoney>("{\"local\":{\"amount\":10,\"currency\":\"USD\"},\"system\":{\"amount\":10,\"currency\":\"USD\"}}");

        AssertThrowsJson<CurrencyLiteralProfile>("{\"isoCode\":\"USD\",\"singularLabel\":\"Dollar\"}");
        AssertThrowsJson<CurrencyLiteralProfile>("{\"isoCode\":\"USD\",\"pluralLabel\":\"Dollars\"}");
        AssertThrowsJson<CurrencyLiteralProfile>("{\"singularLabel\":\"Dollar\",\"pluralLabel\":\"Dollars\"}");

        var dateTermNoEom = DateDrivenPaymentTerm.Create(15, cutoffDays: 2, isEndOfMonth: false).Value;
        string dateTermJson = JsonSerializer.Serialize(dateTermNoEom, _options);
        JsonSerializer.Deserialize<DateDrivenPaymentTerm>(dateTermJson, _options).Should().Be(dateTermNoEom);
        AssertThrowsJson<Address>("[1,2]");
        AssertThrowsJson<Address>("{\"street\":123}");
        AssertThrowsJson<ExchangeRate>("[1,2]");
        AssertThrowsJson<FullName>("[1,2]");
    }

    private sealed class DedicatedRegisteredPoko
    {
        public int Id { get; set; }
    }

    private sealed class DedicatedRegisteredPokoJsonConverter : JsonConverter<DedicatedRegisteredPoko>
    {
        public override DedicatedRegisteredPoko? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => new();
        public override void Write(Utf8JsonWriter writer, DedicatedRegisteredPoko value, JsonSerializerOptions options) => writer.WriteStartObject();
    }

    private sealed record RegisteredParsableProbe(string Value) : IValueObject<RegisteredParsableProbe>, IParsable<RegisteredParsableProbe>
    {
        public static RegisteredParsableProbe Parse(string s, IFormatProvider? provider) => new(s);
        public static bool TryParse(string? s, IFormatProvider? provider, out RegisteredParsableProbe result)
        {
            result = new RegisteredParsableProbe(s ?? string.Empty);
            return s is not null;
        }
    }

    private sealed class SpanOnlyFactoryProbe
    {
        public static EricksonLopez.Result.Result<SpanOnlyFactoryProbe> Create(ReadOnlySpan<char> span) =>
            EricksonLopez.Result.Result<SpanOnlyFactoryProbe>.Success(new SpanOnlyFactoryProbe());
    }

    private sealed record NullableParamCompositeProbe(string Code, string? Note) : IValueObject<NullableParamCompositeProbe>
    {
        public static EricksonLopez.Result.Result<NullableParamCompositeProbe> Create(string code, string? note) =>
            EricksonLopez.Result.Result<NullableParamCompositeProbe>.Success(new NullableParamCompositeProbe(code, note));
    }

    private sealed record NonOptionalSecondParamSvo : SingleValueObject<NonOptionalSecondParamSvo, string>
    {
        private NonOptionalSecondParamSvo(string value) : base(value) { }
        public static EricksonLopez.Result.Result<NonOptionalSecondParamSvo> Create(string value, int requiredExtra) =>
            EricksonLopez.Result.Result<NonOptionalSecondParamSvo>.Success(new NonOptionalSecondParamSvo(value + requiredExtra));
    }

    private sealed record CustomParsableVo(string Value) : IValueObject<CustomParsableVo>, IParsable<CustomParsableVo>
    {
        public static CustomParsableVo Parse(string s, IFormatProvider? provider) =>
            string.IsNullOrWhiteSpace(s) ? throw new FormatException("Empty") : new CustomParsableVo(s);

        public static bool TryParse(string? s, IFormatProvider? provider, out CustomParsableVo result)
        {
            if (string.IsNullOrWhiteSpace(s))
            {
                result = null!;
                return false;
            }

            result = new CustomParsableVo(s);
            return true;
        }
    }

    private void AssertRangeRoundTrip<T>(Range<T> range)
        where T : struct, IComparable<T>, IEquatable<T>
    {
        string json = JsonSerializer.Serialize(range, _options);
        JsonSerializer.Deserialize<Range<T>>(json, _options).Should().Be(range);
    }

    private void AssertThrowsJson<T>(string json)
    {
        Action act = () => JsonSerializer.Deserialize<T>(json, _options);
        act.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    private void AssertWriteUninitializedThrows<T>(T uninitialized)
    {
        Action act = () => JsonSerializer.Serialize(uninitialized, _options);
        act.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    private sealed class PlainPoko
    {
        public int Id { get; set; }
    }

    private sealed class TrimmingStringJsonConverter : JsonConverter<string>
    {
        public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            reader.GetString()?.Trim();

        public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value);
    }

    private sealed record class CustomIntVo : SingleValueObject<CustomIntVo, int>
    {
        private CustomIntVo(int value) : base(value) { }

        public static Result<CustomIntVo> Create(int value) =>
            value > 0
                ? Result<CustomIntVo>.Success(new CustomIntVo(value))
                : Result<CustomIntVo>.Failure(Error.Validation("CustomIntVo.Invalid", "Must be positive."));
    }

    private sealed record class CustomOptionalVo : SingleValueObject<CustomOptionalVo, string>
    {
        private CustomOptionalVo(string value) : base(value) { }

        public static Result<CustomOptionalVo> Create(string value, bool upper = true) =>
            !string.IsNullOrWhiteSpace(value)
                ? Result<CustomOptionalVo>.Success(new CustomOptionalVo(upper ? value.ToUpperInvariant() : value))
                : Result<CustomOptionalVo>.Failure(Error.Validation("CustomOptionalVo.Empty", "Required."));
    }

    private sealed record class CustomNoCreateVo : SingleValueObject<CustomNoCreateVo, string>
    {
        public static readonly CustomNoCreateVo Sample = new("SAMPLE");

        private CustomNoCreateVo(string value) : base(value) { }
    }

    private sealed record class CustomRegisteredVo : SingleValueObject<CustomRegisteredVo, string>
    {
        private CustomRegisteredVo(string value) : base(value) { }

        public static Result<CustomRegisteredVo> Create(string value) =>
            !string.IsNullOrWhiteSpace(value)
                ? Result<CustomRegisteredVo>.Success(new CustomRegisteredVo(value))
                : Result<CustomRegisteredVo>.Failure(Error.Validation("CustomRegisteredVo.Empty", "Required."));
    }

    private readonly record struct CustomAotParsableStruct : IParsable<CustomAotParsableStruct>
    {
        private readonly string? _value;

        private CustomAotParsableStruct(string value) => _value = value;

        public bool IsInitialized => _value is not null;

        public string Value => _value ?? string.Empty;

        public static CustomAotParsableStruct Parse(string s, IFormatProvider? provider) =>
            TryParse(s, provider, out var res) ? res : throw new FormatException("Invalid CustomAotParsableStruct.");

        public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out CustomAotParsableStruct result)
        {
            if (!string.IsNullOrWhiteSpace(s) && s.StartsWith("AOT-", StringComparison.Ordinal))
            {
                result = new CustomAotParsableStruct(s);
                return true;
            }

            result = default;
            return false;
        }

        public override string ToString() => Value;
    }

    private readonly record struct CustomAotParsableNoPredicateStruct(string Value) : IParsable<CustomAotParsableNoPredicateStruct>
    {
        public static CustomAotParsableNoPredicateStruct Parse(string s, IFormatProvider? provider) => new(s);

        public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out CustomAotParsableNoPredicateStruct result)
        {
            result = new CustomAotParsableNoPredicateStruct(s ?? string.Empty);
            return true;
        }
    }

    private sealed record class CustomAotParsableClass(string Value) : IParsable<CustomAotParsableClass>
    {
        public static CustomAotParsableClass Parse(string s, IFormatProvider? provider) => new(s);

        public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [MaybeNullWhen(false)] out CustomAotParsableClass result)
        {
            result = new CustomAotParsableClass(s ?? string.Empty);
            return true;
        }

        public override string ToString() => Value;
    }

    [SensitiveData]
    private readonly record struct CustomSensitiveParsableStruct : IParsable<CustomSensitiveParsableStruct>
    {
        private readonly string? _value;

        private CustomSensitiveParsableStruct(string value) => _value = value;

        public bool IsInitialized => _value is not null;

        public string Value => _value ?? string.Empty;

        public static CustomSensitiveParsableStruct Parse(string s, IFormatProvider? provider) =>
            TryParse(s, provider, out var res) ? res : throw new FormatException("Invalid secret.");

        public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out CustomSensitiveParsableStruct result)
        {
            if (!string.IsNullOrWhiteSpace(s) && s.StartsWith("SEC-", StringComparison.Ordinal))
            {
                result = new CustomSensitiveParsableStruct(s);
                return true;
            }

            result = default;
            return false;
        }

        public override string ToString() => "***";
    }

    [SensitiveData]
    private sealed record class CustomSensitiveParsableClass : IParsable<CustomSensitiveParsableClass>
    {
        private CustomSensitiveParsableClass(string value) => Value = value;

        public string Value { get; }

        public static CustomSensitiveParsableClass Parse(string s, IFormatProvider? provider) =>
            TryParse(s, provider, out var res) ? res : throw new FormatException("Invalid secret.");

        public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [MaybeNullWhen(false)] out CustomSensitiveParsableClass result)
        {
            if (!string.IsNullOrWhiteSpace(s) && s.StartsWith("SEC-", StringComparison.Ordinal))
            {
                result = new CustomSensitiveParsableClass(s);
                return true;
            }

            result = null;
            return false;
        }

        public override string ToString() => "***";
    }

    private sealed record class CustomCompositeClass
    {
        private CustomCompositeClass(string label, int count, string? note)
        {
            Label = label;
            Count = count;
            Note = note;
        }

        public string Label { get; }

        public int Count { get; }

        public string? Note { get; }

        public static Result<CustomCompositeClass> Create(string label, int count = 1, string? note = null, bool validateStrict = true)
        {
            if (validateStrict && string.IsNullOrWhiteSpace(label))
            {
                return Result<CustomCompositeClass>.Failure(Error.Validation("CustomCompositeClass.Empty", "Label required."));
            }

            return Result<CustomCompositeClass>.Success(new CustomCompositeClass(label, count, note));
        }
    }

    private readonly record struct CustomCompositeStruct
    {
        private CustomCompositeStruct(int rank, string tag)
        {
            Rank = rank;
            Tag = tag;
            IsInitialized = true;
        }

        public int Rank { get; }

        public string Tag { get; }

        public bool IsInitialized { get; }

        public static Result<CustomCompositeStruct> Create(int rank, string tag) =>
            rank > 0
                ? Result<CustomCompositeStruct>.Success(new CustomCompositeStruct(rank, tag))
                : Result<CustomCompositeStruct>.Failure(Error.Validation("CustomCompositeStruct.Invalid", "Rank > 0."));
    }

    private readonly record struct SampleStructVo(string Raw)
    {
        public override string ToString() => Raw;
    }

    private sealed class SampleStructStringConverter : StructStringValueObjectJsonConverter<SampleStructVo>
    {
        protected override Result<SampleStructVo> CreateInstance(string value) =>
            !string.IsNullOrWhiteSpace(value)
                ? Result<SampleStructVo>.Success(new SampleStructVo(value))
                : Result<SampleStructVo>.Failure(Error.Validation("SampleStructVo.Empty", "Required."));
    }

    private sealed class SampleCodeStringJsonConverter : StringValueObjectJsonConverter<Code>
    {
        protected override Result<Code> CreateInstance(string value) => Code.Create(value);
    }
}
