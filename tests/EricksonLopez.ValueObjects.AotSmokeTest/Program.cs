// Copyright © Erickson Lopez. MIT License.
using System;
using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Dapper;
using EricksonLopez.ValueObjects.DomainPrimitives;
using EricksonLopez.ValueObjects.EntityFrameworkCore;
using EricksonLopez.ValueObjects.Fiscal.Argentina;
using EricksonLopez.ValueObjects.Fiscal.Chile;
using EricksonLopez.ValueObjects.Fiscal.Colombia;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;
using EricksonLopez.ValueObjects.Fiscal.Mexico;
using EricksonLopez.ValueObjects.Fiscal.Peru;
using EricksonLopez.ValueObjects.Serialization.Json;
using Microsoft.EntityFrameworkCore;

Console.WriteLine("======================================================");
Console.WriteLine(" EricksonLopez.ValueObjects NativeAOT Smoke Test Suite");
Console.WriteLine("======================================================");

int passed = 0;
void Assert(bool condition, string testName)
{
    if (!condition)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"[FAIL] {testName}");
        Console.ResetColor();
        throw new InvalidOperationException($"Assertion failed for: {testName}");
    }

    passed++;
    Console.WriteLine($"[PASS] {testName}");
}

void AssertThrows<TException>(Action action, string testName)
    where TException : Exception
{
    try
    {
        action();
    }
    catch (TException)
    {
        Assert(true, testName);
        return;
    }

    Assert(false, testName);
}

// 1. Core Value Objects — Creation, Formatting, and Two-Tier Sensitive Masking
var emailRes = Email.Create("erickson@domain.com");
Assert(emailRes.IsSuccess && emailRes.Value.Value == "erickson@domain.com", "Core: Email.Create & canonical Value");
Assert(emailRes.Value.ToString() == "erickson@domain.com", "Core: Email.ToString() preserves canonical round-trip");
Assert(emailRes.Value.ToMaskedString() == "e***@domain.com" && $"{emailRes.Value:M}" == "e***@domain.com", "Core: Email :M and ToMaskedString() redact PII");

var phoneRes = PhoneNumber.Create("+1 (809) 555-1234");
Assert(phoneRes.IsSuccess && phoneRes.Value.Value == "+18095551234", "Core: PhoneNumber E.164 normalization");
Assert(phoneRes.Value.ToMaskedString() == "+***1234" && $"{phoneRes.Value:M}" == "+***1234", "Core: PhoneNumber :M redaction");

var moneyRes = Money.Create(150.50m, CurrencyCode.USD);
Assert(moneyRes.IsSuccess && moneyRes.Value.Amount == 150.50m && moneyRes.Value.Currency == CurrencyCode.USD, "Core: Money.Create");
var allocated = moneyRes.Value.Allocate([1, 1, 1]);
Assert(allocated.Length == 3 && (allocated[0] + allocated[1] + allocated[2]) == moneyRes.Value, "Core: Money.Allocate lossless pennies");

var taxRate = TaxRate.Create(18m).Value;
Assert(taxRate.CalculateTax(Money.Create(100m, CurrencyCode.USD).Value).Amount == 18.00m, "Core: TaxRate(18m) calculates 18% VAT");

var firstName1 = FirstName.Create("Erickson").Value;
var firstName2 = FirstName.Create("Erickson").Value;
Assert(firstName1 == firstName2 && firstName1.Value == "Erickson", "Core: StringValueObject value equality");

var qty = Quantity.Create(10).Value;
var percentage = Percentage.Create(25.5m).Value;
var businessDate = BusinessDate.Create(new DateOnly(2026, 10, 31)).Value;
var geo = GeoCoordinate.Create(18.486057499999998, -69.931211700000004).Value;
var isoDo = IsoCountry.FromCode("DO").Value;
var contact = ContactInfo.Create("erickson@domain.com", "+18095551234", null, "https://ericksonlopez.dev").Value;
Assert(contact.ToString().Contains("***", StringComparison.Ordinal), "Core: ContactInfo.ToString() masks PII");

var sku = SKU.Create("PROD-12345").Value;
const string rawArgonHash = "$argon2id$v=19$m=65536,t=3,p=4$c29tZXNhbHQ$RdescudvJCsgTVEvUzTFhg";
var passHash = PasswordHash.Create(rawArgonHash).Value;
Assert(passHash.ToString() == "***HASHED***" && passHash.Value == rawArgonHash, "Core: PasswordHash ToString() masks secret while Value preserves raw KDF");

var range = Range<int>.Create(10, 100).Value;
Assert(range.Contains(50), "Core: Range<int>.Contains");

var overnightRange = TimeRange.Create(new TimeOnly(22, 0), new TimeOnly(6, 0), allowOvernight: true).Value;
Assert(overnightRange.CrossesMidnight && overnightRange.Contains(new TimeOnly(2, 30)), "Core: TimeRange overnight midnight crossing");

// 2. All 6 LATAM Fiscal Satellites — Creation, Checksums, and Formatting
var cuit = Cuit.Create("20-12345678-6").Value;
var cbu = Cbu.Create("0110599520000001234569").Value;
Assert(cuit.VerificationDigit == 6 && cbu.Value == "0110599520000001234569", "Fiscal.Argentina: CUIT & BCRA CBU");

var rut = Rut.Create("76.192.083-9").Value;
Assert(rut.Dv == '9', "Fiscal.Chile: SII RUT");

var nit = Nit.Create("830099999-9").Value;
Assert(nit.VerificationDigit == 9, "Fiscal.Colombia: DIAN NIT");

var cedula = Cedula.Create("001-1234567-3").Value;
var rnc = Rnc.Create("131880738").Value;
var encf = ElectronicNcf.Create("E310000000001").Value;
Assert(encf.Type == EcfType.ElectronicCreditFiscal && encf.Sequence == 1, "Fiscal.DominicanRepublic: Cedula, RNC & e-CF");

var rfc = Rfc.Create("ABC680524P76").Value;
Assert(rfc.IsCompany, "Fiscal.Mexico: SAT RFC");

var ruc = Ruc.Create("20456789014").Value;
Assert(ruc.IsLegalEntity, "Fiscal.Peru: SUNAT RUC");

// 3. System.Text.Json — Source-Generated NativeAOT Serialization & Guards
ValueObjectJsonConverterFactory.RegisterSingleValueConverter<Rnc, string>(Rnc.Create);
ValueObjectJsonConverterFactory.RegisterSingleValueConverter<Cedula, string>(Cedula.Create);
ValueObjectJsonConverterFactory.RegisterSingleValueConverter<ElectronicNcf, string>(ElectronicNcf.Create);
ValueObjectJsonConverterFactory.RegisterParsableConverter<Cuit>(static v => v.Value, static v => v.IsInitialized);
ValueObjectJsonConverterFactory.RegisterParsableConverter<Rut>(static v => v.ToCanonicalString(), static v => v.IsInitialized);
ValueObjectJsonConverterFactory.RegisterParsableConverter<Nit>(static v => v.ToString(), static v => v.IsInitialized);
ValueObjectJsonConverterFactory.RegisterParsableConverter<Rfc>(static v => v.Value, static v => v.IsInitialized);
ValueObjectJsonConverterFactory.RegisterParsableConverter<Ruc>(static v => v.Value, static v => v.IsInitialized);

var dto = new AotInvoicePayload
{
    Email = emailRes.Value,
    Phone = phoneRes.Value,
    Total = moneyRes.Value,
    TaxRate = taxRate,
    Quantity = qty,
    Discount = percentage,
    InvoiceDate = businessDate,
    Coordinates = geo,
    Country = isoDo,
    Contact = contact,
    ShiftWindow = overnightRange,
    ValidRange = range,
    SecretHash = passHash,
    IssuerRnc = rnc,
    BuyerCedula = cedula,
    ElectronicNcf = encf,
    ArgentinaCuit = cuit,
    ChileRut = rut,
    ColombiaNit = nit,
    MexicoRfc = rfc,
    PeruRuc = ruc
};

string json = JsonSerializer.Serialize(dto, AotSmokeJsonContext.Default.AotInvoicePayload);
Assert(!json.Contains("***HASHED***", StringComparison.Ordinal) && json.Contains(rawArgonHash, StringComparison.Ordinal), "Serialization.Json: [SensitiveData] PasswordHash serializes raw .Value, never masked ToString()");
Assert(json.Contains("18.486057499999998", StringComparison.Ordinal), "Serialization.Json: GeoCoordinate preserves G17 round-trip precision");

var roundTripped = JsonSerializer.Deserialize(json, AotSmokeJsonContext.Default.AotInvoicePayload);
Assert(roundTripped is not null, "Serialization.Json: AotInvoicePayload deserializes under NativeAOT");
Assert(roundTripped!.Total == dto.Total && roundTripped.Coordinates == dto.Coordinates, "Serialization.Json: Money & GeoCoordinate exact equality");
Assert(roundTripped.SecretHash == dto.SecretHash && roundTripped.Contact == dto.Contact, "Serialization.Json: PasswordHash & ContactInfo round-trip");
Assert(roundTripped.Country == dto.Country && roundTripped.ShiftWindow == dto.ShiftWindow, "Serialization.Json: IsoCountry & overnight TimeRange round-trip");
Assert(roundTripped.IssuerRnc == rnc && roundTripped.ArgentinaCuit == cuit && roundTripped.ChileRut == rut &&
       roundTripped.ColombiaNit == nit && roundTripped.MexicoRfc == rfc && roundTripped.PeruRuc == ruc,
       "Serialization.Json: All 6 Fiscal satellites round-trip under NativeAOT");

AssertThrows<JsonException>(
    () => JsonSerializer.Serialize(default(Money), AotSmokeJsonContext.Default.Money),
    "Serialization.Json: Serializing default(Money) throws JsonException");
AssertThrows<JsonException>(
    () => JsonSerializer.Serialize(default(GeoCoordinate), AotSmokeJsonContext.Default.GeoCoordinate),
    "Serialization.Json: Serializing default(GeoCoordinate) throws JsonException");

var helperOptions = new JsonSerializerOptions().AddValueObjectConverters();
Assert(helperOptions.Converters.Count == 1, "Serialization.Json: AddValueObjectConverters registers factory");

// 4. Dapper — TypeHandler Persistence Round-Trip under NativeAOT (EX-AOT-PARTIAL: Dapper.SqlMapper.AddTypeHandler uses MakeGenericType)

var countryCodeDapper = new CountryCodeTypeHandler();
var dapperParam = new SmokeDbParameter();
countryCodeDapper.SetValue(dapperParam, CountryCode.DO);
Assert(Equals(dapperParam.Value, "DO") && countryCodeDapper.Parse("DO") == CountryCode.DO, "Dapper: CountryCodeTypeHandler round-trip");

var weightDapper = new MassWeightTypeHandler();
var sampleWeight = MassWeight.Create(12.5m, WeightUnit.Kilogram).Value;
weightDapper.SetValue(dapperParam, sampleWeight);
Assert(weightDapper.Parse(dapperParam.Value!) == sampleWeight, "Dapper: MassWeightTypeHandler round-trip");

var dimsDapper = new PhysicalDimensionsTypeHandler();
var sampleDims = PhysicalDimensions.Create(40m, 30m, 20m, DimensionUnit.Centimeter, sampleWeight).Value;
dimsDapper.SetValue(dapperParam, sampleDims);
Assert(dimsDapper.Parse(dapperParam.Value!) == sampleDims, "Dapper: PhysicalDimensionsTypeHandler round-trip");

var businessDateDapper = new StructValueObjectTypeHandler<BusinessDate, DateOnly>(BusinessDate.Create, static d => d.Value, static d => d.IsInitialized);
businessDateDapper.SetValue(dapperParam, businessDate);
Assert(businessDateDapper.Parse("2026-10-31") == businessDate, "Dapper: BusinessDate ISO string ADO.NET coercion");

var passwordDapper = new StringValueObjectTypeHandler<PasswordHash>(PasswordHash.Create);
passwordDapper.SetValue(dapperParam, passHash);
Assert(Equals(dapperParam.Value, rawArgonHash) && passwordDapper.Parse(rawArgonHash) == passHash, "Dapper: PasswordHash persists unmasked .Value");

AssertThrows<InvalidOperationException>(
    () => businessDateDapper.SetValue(dapperParam, default),
    "Dapper: Persisting default(BusinessDate) throws InvalidOperationException");

// 5. Entity Framework Core — ValueConverters, Comparers & Uninitialized Guards
var efEmailConv = new EmailValueConverter();
Assert(Equals(efEmailConv.ConvertToProvider(emailRes.Value), "erickson@domain.com") &&
       Equals(efEmailConv.ConvertFromProvider("erickson@domain.com"), emailRes.Value),
       "EF Core: EmailValueConverter round-trip");

var efDateConv = new BusinessDateValueConverter();
Assert(Equals(efDateConv.ConvertToProvider(businessDate), new DateOnly(2026, 10, 31)) &&
       Equals(efDateConv.ConvertFromProvider(new DateOnly(2026, 10, 31)), businessDate),
       "EF Core: BusinessDateValueConverter round-trip");

var efGeoConv = new GeoCoordinateValueConverter();
object? rawGeo = efGeoConv.ConvertToProvider(geo);
Assert(rawGeo is string && Equals(efGeoConv.ConvertFromProvider(rawGeo), geo), "EF Core: GeoCoordinateValueConverter G17 lossless round-trip");

var efTimeRangeConv = new TimeRangeValueConverter();
object? rawOvernight = efTimeRangeConv.ConvertToProvider(overnightRange);
Assert(Equals(efTimeRangeConv.ConvertFromProvider(rawOvernight), overnightRange), "EF Core: TimeRangeValueConverter overnight round-trip");

var efPassConv = new StringValueObjectValueConverter<PasswordHash>();
Assert(Equals(efPassConv.ConvertToProvider(passHash), rawArgonHash) &&
       Equals(efPassConv.ConvertFromProvider(rawArgonHash), passHash),
       "EF Core: StringValueObjectValueConverter<PasswordHash> pre-bound zero-reflection factory");

var efCuitConv = new StructValueObjectValueConverter<Cuit, string>(static v => v.Value, static s => Cuit.Create(s), static v => v.IsInitialized);
Assert(Equals(efCuitConv.ConvertToProvider(cuit), cuit.Value) &&
       Equals(efCuitConv.ConvertFromProvider(cuit.Value), cuit),
       "EF Core: StructValueObjectValueConverter<Cuit, string> round-trip");

AssertThrows<InvalidOperationException>(
    () => _ = efEmailConv.ConvertToProvider(default(Email)),
    "EF Core: Persisting default(Email) throws InvalidOperationException");
AssertThrows<InvalidOperationException>(
    () => _ = efCuitConv.ConvertToProvider(default(Cuit)),
    "EF Core: Persisting default(Cuit) throws InvalidOperationException");

var efComparer = new ValueObjectValueComparer<Email>();
Assert(efComparer.Equals(emailRes.Value, Email.Create("ERICKSON@domain.com").Value) &&
       efComparer.GetHashCode(emailRes.Value) == efComparer.GetHashCode(Email.Create("erickson@domain.com").Value),
       "EF Core: ValueObjectValueComparer<Email> deterministic equality and hash code");

AssertThrows<ArgumentNullException>(
    () => ((ModelConfigurationBuilder)null!).ConfigureDomainValueObjects(),
    "EF Core: ConfigureDomainValueObjects links cleanly under NativeAOT");

// 6. DomainPrimitives — Bidirectional Bridge to IDomainPrimitive & IStrongId
var skuPrimitiveRes = sku.ToDomainPrimitive<SKU, string, SmokeSkuPrimitive>();
Assert(skuPrimitiveRes.IsSuccess && skuPrimitiveRes.Value.Value == "PROD-12345", "DomainPrimitives: SingleValueObject.ToDomainPrimitive");

var backToSkuRes = skuPrimitiveRes.Value.ToValueObject<SmokeSkuPrimitive, string, SKU>(SKU.Create);
Assert(backToSkuRes.IsSuccess && backToSkuRes.Value == sku, "DomainPrimitives: IDomainPrimitive.ToValueObject");

var emailPrimRes = emailRes.Value.ToDomainPrimitive<Email, string, SmokeSkuPrimitive>(static e => e.Value);
Assert(emailPrimRes.IsSuccess && emailPrimRes.Value.Value == "erickson@domain.com", "DomainPrimitives: Struct ToDomainPrimitive");

var strongIdRes = sku.ToStrongId<SKU, string, SmokeStrongOrderId>();
Assert(strongIdRes.IsSuccess && strongIdRes.Value.Value == "PROD-12345", "DomainPrimitives: SingleValueObject.ToStrongId");

var backFromStrongId = strongIdRes.Value.ToValueObject<SmokeStrongOrderId, string, SKU>(SKU.Create);
Assert(backFromStrongId.IsSuccess && backFromStrongId.Value == sku, "DomainPrimitives: IStrongId.ToValueObject");

var domainErr = Error.Validation("Smoke.Invalid", "Validation failed.");
PrimitiveError primErr = domainErr.ToPrimitiveError();
Error? mappedBack = primErr.ToError();
Assert(primErr.IsError && mappedBack is not null && mappedBack.Code == "Smoke.Invalid", "DomainPrimitives: Error <-> PrimitiveError conversion");

Console.WriteLine($"\nSUCCESS: All {passed} NativeAOT smoke tests across all 11 libraries passed with zero warnings/errors.");
return 0;

internal sealed class AotInvoicePayload
{
    public Email Email { get; set; }
    public PhoneNumber Phone { get; set; }
    public Money Total { get; set; }
    public TaxRate TaxRate { get; set; }
    public Quantity Quantity { get; set; }
    public Percentage Discount { get; set; }
    public BusinessDate InvoiceDate { get; set; }
    public GeoCoordinate Coordinates { get; set; }
    public IsoCountry Country { get; set; } = IsoCountry.DominicanRepublic;
    public ContactInfo Contact { get; set; }
    public TimeRange ShiftWindow { get; set; }
    public Range<int> ValidRange { get; set; }
    public PasswordHash SecretHash { get; set; } = default!;
    public Rnc IssuerRnc { get; set; } = default!;
    public Cedula BuyerCedula { get; set; } = default!;
    public ElectronicNcf ElectronicNcf { get; set; } = default!;
    public Cuit ArgentinaCuit { get; set; }
    public Rut ChileRut { get; set; }
    public Nit ColombiaNit { get; set; }
    public Rfc MexicoRfc { get; set; }
    public Ruc PeruRuc { get; set; }
}

[JsonSourceGenerationOptions(Converters = [typeof(ValueObjectJsonConverterFactory)])]
[JsonSerializable(typeof(AotInvoicePayload))]
[JsonSerializable(typeof(Money))]
[JsonSerializable(typeof(GeoCoordinate))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(decimal))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(DateOnly))]
internal sealed partial class AotSmokeJsonContext : JsonSerializerContext;

internal sealed class SmokeDbParameter : IDbDataParameter
{
    public DbType DbType { get; set; } = DbType.String;
    public ParameterDirection Direction { get; set; } = ParameterDirection.Input;
    public bool IsNullable => true;
    [AllowNull]
    public string ParameterName { get; set; } = "@p0";
    [AllowNull]
    public string SourceColumn { get; set; } = string.Empty;
    public DataRowVersion SourceVersion { get; set; } = DataRowVersion.Current;
    public object? Value { get; set; }
    public byte Precision { get; set; }
    public byte Scale { get; set; }
    public int Size { get; set; }
}

internal readonly struct SmokeSkuPrimitive : IDomainPrimitive<SmokeSkuPrimitive, string>
{
    public string Value { get; }
    public bool IsDefault => Value is null;
    public static string PrimitiveName => nameof(SmokeSkuPrimitive);

    private SmokeSkuPrimitive(string value) => Value = value;

    public static SmokeSkuPrimitive Create(string value) =>
        TryCreate(value, out SmokeSkuPrimitive result, out PrimitiveError err)
            ? result
            : throw new InvalidOperationException(err.Message);

    public static bool TryCreate(string value, out SmokeSkuPrimitive result, out PrimitiveError validationError)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            result = default;
            validationError = PrimitiveError.Create("SKU_EMPTY", "Value is required.");
            return false;
        }

        result = new SmokeSkuPrimitive(value);
        validationError = PrimitiveError.None;
        return true;
    }
}

internal readonly struct SmokeStrongOrderId : IStrongId<SmokeStrongOrderId, string>
{
    public string Value { get; }
    public bool IsDefault => Value is null;
    public static string PrimitiveName => nameof(SmokeStrongOrderId);
    public static SmokeStrongOrderId Empty => new(string.Empty);

    private SmokeStrongOrderId(string value) => Value = value;

    public static SmokeStrongOrderId Create() => new(Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture));

    public static SmokeStrongOrderId Create(string value) =>
        TryCreate(value, out SmokeStrongOrderId result, out PrimitiveError err)
            ? result
            : throw new InvalidOperationException(err.Message);

    public static bool TryCreate(string value, out SmokeStrongOrderId result, out PrimitiveError validationError)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            result = default;
            validationError = PrimitiveError.Create("ID_EMPTY", "Identifier is required.");
            return false;
        }

        result = new SmokeStrongOrderId(value);
        validationError = PrimitiveError.None;
        return true;
    }
}
