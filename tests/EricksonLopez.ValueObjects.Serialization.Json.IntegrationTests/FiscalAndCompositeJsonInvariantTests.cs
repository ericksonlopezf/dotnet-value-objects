// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using System.Text.Json;
using AwesomeAssertions;
using EricksonLopez.Result;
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

public sealed class FiscalAndCompositeJsonInvariantTests
{
    private readonly JsonSerializerOptions _options;

    public FiscalAndCompositeJsonInvariantTests()
    {
        _options = new JsonSerializerOptions();
        _options.Converters.Add(new ValueObjectJsonConverterFactory());
    }

    // SECTION 1: Cae, Caea, Cai Expiration Date Parsing & Format Stress Tests

    [Theory]
    [InlineData("2026-12-31", 2026, 12, 31)]
    [InlineData("2024-02-29", 2024, 2, 29)] // Leap year valid
    [InlineData("2000-01-01", 2000, 1, 1)]
    [InlineData("2099-12-31", 2099, 12, 31)]
    [InlineData("20261231", 2026, 12, 31)] // Compact yyyyMMdd
    [InlineData("20240229", 2024, 2, 29)] // Compact leap year
    public void Cae_Caea_Cai_CanonicalParsing_PreservesExactExpirationDate(string dateStr, int y, int m, int d)
    {
        var expectedDate = new DateOnly(y, m, d);
        string code = "12345678901234";
        string formatted = $"{code} (Vto: {dateStr})";

        // 1. Cae
        var cae = Cae.Parse(formatted, CultureInfo.InvariantCulture);
        cae.Code.Should().Be(code);
        cae.ExpirationDate.Should().Be(expectedDate);
        cae.IsInitialized.Should().BeTrue();
        Cae.TryParse(formatted, CultureInfo.InvariantCulture, out var tryCae).Should().BeTrue();
        tryCae.Should().Be(cae);

        // Span overloads
        var caeSpan = Cae.Parse(formatted.AsSpan(), CultureInfo.InvariantCulture);
        caeSpan.Should().Be(cae);
        Cae.TryParse(formatted.AsSpan(), CultureInfo.InvariantCulture, out var tryCaeSpan).Should().BeTrue();
        tryCaeSpan.Should().Be(cae);

        // 2. Caea
        var caea = Caea.Parse(formatted, CultureInfo.InvariantCulture);
        caea.Code.Should().Be(code);
        caea.ExpirationDate.Should().Be(expectedDate);
        caea.IsInitialized.Should().BeTrue();
        Caea.TryParse(formatted, CultureInfo.InvariantCulture, out var tryCaea).Should().BeTrue();
        tryCaea.Should().Be(caea);

        // 3. Cai
        var cai = Cai.Parse(formatted, CultureInfo.InvariantCulture);
        cai.Code.Should().Be(code);
        cai.ExpirationDate.Should().Be(expectedDate);
        cai.IsInitialized.Should().BeTrue();
        Cai.TryParse(formatted, CultureInfo.InvariantCulture, out var tryCai).Should().BeTrue();
        tryCai.Should().Be(cai);

        // Roundtrip Parse(ToString(x)) == x
        Cae.Parse(cae.ToString(), CultureInfo.InvariantCulture).Should().Be(cae);
        Caea.Parse(caea.ToString(), CultureInfo.InvariantCulture).Should().Be(caea);
        Cai.Parse(cai.ToString(), CultureInfo.InvariantCulture).Should().Be(cai);
    }

    [Theory]
    [InlineData("12345678901234 (vto: 2026-12-31)")]       // lowercase vto
    [InlineData("12345678901234 (VTO: 2026-12-31)")]       // uppercase VTO
    [InlineData(" 12345678901234 (Vto: 2026-12-31) ")]     // leading and trailing spaces
    [InlineData("12345678901234   (Vto: 2026-12-31)")]     // spaces between code and paren
    [InlineData("12345678901234 (Vto:  2026-12-31 )")]     // internal whitespace
    [InlineData("12345678901234 (VTO: 20261231)")]         // uppercase VTO compact
    public void Cae_Caea_Cai_FormattingVariations_Succeed(string input)
    {
        var expectedDate = new DateOnly(2026, 12, 31);
        string expectedCode = "12345678901234";

        var cae = Cae.Parse(input, CultureInfo.InvariantCulture);
        cae.Code.Should().Be(expectedCode);
        cae.ExpirationDate.Should().Be(expectedDate);

        var caea = Caea.Parse(input, CultureInfo.InvariantCulture);
        caea.Code.Should().Be(expectedCode);
        caea.ExpirationDate.Should().Be(expectedDate);

        var cai = Cai.Parse(input, CultureInfo.InvariantCulture);
        cai.Code.Should().Be(expectedCode);
        cai.ExpirationDate.Should().Be(expectedDate);
    }

    [Fact]
    public void Cae_Caea_Cai_Bare14Digits_SucceedsWithDateOnlyMaxValue()
    {
        string bare = "12345678901234";

        var cae = Cae.Parse(bare, CultureInfo.InvariantCulture);
        cae.Code.Should().Be(bare);
        cae.ExpirationDate.Should().Be(DateOnly.MaxValue);
        cae.IsInitialized.Should().BeTrue();

        var caea = Caea.Parse(bare, CultureInfo.InvariantCulture);
        caea.Code.Should().Be(bare);
        caea.ExpirationDate.Should().Be(DateOnly.MaxValue);
        caea.IsInitialized.Should().BeTrue();

        var cai = Cai.Parse(bare, CultureInfo.InvariantCulture);
        cai.Code.Should().Be(bare);
        cai.ExpirationDate.Should().Be(DateOnly.MaxValue);
        cai.IsInitialized.Should().BeTrue();

        // Roundtrip Parse(ToString(bare))
        // bare.ToString() formats as "12345678901234 (Vto: 9999-12-31)"
        cae.ToString().Should().Be("12345678901234 (Vto: 9999-12-31)");
        Cae.Parse(cae.ToString(), CultureInfo.InvariantCulture).Should().Be(cae);
        Caea.Parse(caea.ToString(), CultureInfo.InvariantCulture).Should().Be(caea);
        Cai.Parse(cai.ToString(), CultureInfo.InvariantCulture).Should().Be(cai);
    }

    [Theory]
    [InlineData("")]                                        // Empty
    [InlineData("   ")]                                     // Whitespace
    [InlineData("1234567890123")]                           // 13 digits (too short)
    [InlineData("123456789012345")]                         // 15 digits (too long)
    [InlineData("1234567890123A")]                          // Non-digit in bare
    [InlineData("123456-7890123")]                          // Hyphen in bare
    [InlineData("12345678901234 (Vto: bad-date)")]          // Malformed date string
    [InlineData("12345678901234 (Vto: )")]                  // Empty date span
    [InlineData("12345678901234 (Vto:)")]                   // Empty date span no space
    [InlineData("12345678901234 ()")]                       // Empty parens
    [InlineData("12345678901234 (Vto)")]                    // Missing colon and date
    [InlineData("12345678901234 (Vto: 2026-12-31")]        // Missing closing paren
    [InlineData("12345678901234 Vto: 2026-12-31)")]        // Missing opening paren
    [InlineData("12345678901234 (Exp: 2026-12-31)")]        // Wrong prefix
    [InlineData("12345678901234 (Vto: 2023-02-29)")]        // Invalid leap year (2023 not leap)
    [InlineData("12345678901234 (Vto: 2026-13-01)")]        // Invalid month 13
    [InlineData("12345678901234 (Vto: 2026-04-31)")]        // April 31 does not exist
    [InlineData("12345678901234 (Vto: 2026-12-31) extra")]  // Trailing junk
    [InlineData("prefix 12345678901234 (Vto: 2026-12-31)")] // Leading junk
    [InlineData("1234567890123A (Vto: 2026-12-31)")]        // Non-digit code with valid date
    public void Cae_Caea_Cai_MalformedInputs_SafelyFailWithoutUnhandledExceptions(string malformed)
    {
        // 1. Cae
        Action actCae = () => Cae.Parse(malformed, CultureInfo.InvariantCulture);
        actCae.Should().Throw<FormatException>();

        Cae.TryParse(malformed, CultureInfo.InvariantCulture, out var tryCae).Should().BeFalse();
        tryCae.Should().Be(default(Cae));

        var createCae = Cae.Create(malformed);
        createCae.IsFailure.Should().BeTrue();

        // 2. Caea
        Action actCaea = () => Caea.Parse(malformed, CultureInfo.InvariantCulture);
        actCaea.Should().Throw<FormatException>();

        Caea.TryParse(malformed, CultureInfo.InvariantCulture, out var tryCaea).Should().BeFalse();
        tryCaea.Should().Be(default(Caea));

        var createCaea = Caea.Create(malformed);
        createCaea.IsFailure.Should().BeTrue();

        // 3. Cai
        Action actCai = () => Cai.Parse(malformed, CultureInfo.InvariantCulture);
        actCai.Should().Throw<FormatException>();

        Cai.TryParse(malformed, CultureInfo.InvariantCulture, out var tryCai).Should().BeFalse();
        tryCai.Should().Be(default(Cai));

        var createCai = Cai.Create(malformed);
        createCai.IsFailure.Should().BeTrue();
    }

    [Fact]
    public void Cae_Caea_Cai_DefaultStructInvariants()
    {
        // CAE
        var defaultCae = default(Cae);
        defaultCae.IsInitialized.Should().BeFalse();
        defaultCae.Code.Should().Be(string.Empty);
        defaultCae.ToString().Should().Be(string.Empty);
        defaultCae.ExpirationDate.Should().Be(DateOnly.MinValue);
        defaultCae.IsExpired(DateOnly.FromDateTime(DateTime.UtcNow)).Should().BeTrue();

        // CAEA
        var defaultCaea = default(Caea);
        defaultCaea.IsInitialized.Should().BeFalse();
        defaultCaea.Code.Should().Be(string.Empty);
        defaultCaea.ToString().Should().Be(string.Empty);
        defaultCaea.ExpirationDate.Should().Be(DateOnly.MinValue);
        defaultCaea.IsExpired(DateOnly.FromDateTime(DateTime.UtcNow)).Should().BeTrue();

        // CAI
        var defaultCai = default(Cai);
        defaultCai.IsInitialized.Should().BeFalse();
        defaultCai.Code.Should().Be(string.Empty);
        defaultCai.ToString().Should().Be(string.Empty);
        defaultCai.ExpirationDate.Should().Be(DateOnly.MinValue);
        defaultCai.IsExpired(DateOnly.FromDateTime(DateTime.UtcNow)).Should().BeTrue();
    }

    [Fact]
    public void Cae_Create_ConflictingExpirationDate_Fails()
    {
        var input = "12345678901234 (Vto: 2026-12-31)";
        var conflictingDate = new DateOnly(2027, 1, 1);
        var res = Cae.Create(input, conflictingDate);
        res.IsFailure.Should().BeTrue();
        res.Error.Code.Should().Be("Cae.ConflictingExpirationDates");

        var resA = Caea.Create(input, conflictingDate);
        resA.IsFailure.Should().BeTrue();
        resA.Error.Code.Should().Be("Caea.ConflictingExpirationDates");

        var resI = Cai.Create(input, conflictingDate);
        resI.IsFailure.Should().BeTrue();
        resI.Error.Code.Should().Be("Cai.ConflictingExpirationDates");
    }

    // SECTION 2: ValueObjectJsonConverterFactory Invariant Enforcement on "{}"

    [Fact]
    public void ValueObjectJsonConverterFactory_EmptyJson_ThrowsJsonException_AcrossAllTargetTypes()
    {
        string emptyJson = "{}";

        // ExchangeRate
        Action actExchange = () => JsonSerializer.Deserialize<ExchangeRate>(emptyJson, _options);
        actExchange.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // FiscalPeriod
        Action actFiscal = () => JsonSerializer.Deserialize<FiscalPeriod>(emptyJson, _options);
        actFiscal.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // NcfExpirationDate
        Action actNcfExp = () => JsonSerializer.Deserialize<NcfExpirationDate>(emptyJson, _options);
        actNcfExp.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // AuthorizationRange
        Action actAuthRange = () => JsonSerializer.Deserialize<AuthorizationRange>(emptyJson, _options);
        actAuthRange.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // DocumentReference
        Action actDocRef = () => JsonSerializer.Deserialize<DocumentReference>(emptyJson, _options);
        actDocRef.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // EcfInformationalSubtotal
        Action actSubtotal = () => JsonSerializer.Deserialize<EcfInformationalSubtotal>(emptyJson, _options);
        actSubtotal.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // EcfAuthSeed
        Action actSeed = () => JsonSerializer.Deserialize<EcfAuthSeed>(emptyJson, _options);
        actSeed.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // Address
        Action actAddress = () => JsonSerializer.Deserialize<Address>(emptyJson, _options);
        actAddress.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // FullName
        Action actFullName = () => JsonSerializer.Deserialize<FullName>(emptyJson, _options);
        actFullName.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // TaxpayerId
        Action actTaxpayerId = () => JsonSerializer.Deserialize<TaxpayerId>(emptyJson, _options);
        actTaxpayerId.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // EcfType
        Action actEcfType = () => JsonSerializer.Deserialize<EcfType>(emptyJson, _options);
        actEcfType.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // NcfType
        Action actNcfType = () => JsonSerializer.Deserialize<NcfType>(emptyJson, _options);
        actNcfType.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // Cae
        Action actCae = () => JsonSerializer.Deserialize<Cae>(emptyJson, _options);
        actCae.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // Caea
        Action actCaea = () => JsonSerializer.Deserialize<Caea>(emptyJson, _options);
        actCaea.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // Cai
        Action actCai = () => JsonSerializer.Deserialize<Cai>(emptyJson, _options);
        actCai.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // Money
        Action actMoney = () => JsonSerializer.Deserialize<Money>(emptyJson, _options);
        actMoney.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    // SECTION 3: Corrupted / Invalid Payloads Rejection across Types

    [Theory]
    [InlineData("{\"fromCurrency\":\"USD\",\"toCurrency\":\"EUR\",\"rate\":-1}")]       // Negative rate
    [InlineData("{\"fromCurrency\":\"USD\",\"toCurrency\":\"EUR\",\"rate\":0}")]        // Zero rate
    [InlineData("{\"fromCurrency\":\"USD\",\"toCurrency\":\"USD\",\"rate\":1.0}")]      // Same currency
    [InlineData("{\"fromCurrency\":\"INVALID\",\"toCurrency\":\"EUR\",\"rate\":1.0}")]  // Invalid currency
    [InlineData("{\"fromCurrency\":\"USD\",\"toCurrency\":\"12\",\"rate\":1.0}")]       // Invalid currency (digits/length)
    [InlineData("{\"fromCurrency\":\"USD\",\"rate\":1.0}")]                             // Missing toCurrency
    [InlineData("{\"toCurrency\":\"EUR\",\"rate\":1.0}")]                               // Missing fromCurrency
    [InlineData("{\"fromCurrency\":\"USD\",\"toCurrency\":\"EUR\"}")]                   // Missing rate
    public void ExchangeRate_CorruptedPayloads_ThrowsJsonException(string json)
    {
        Action act = () => JsonSerializer.Deserialize<ExchangeRate>(json, _options);
        act.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Theory]
    [InlineData("\"199912\"")]   // Year 1999 out of range
    [InlineData("\"210101\"")]   // Year 2101 out of range
    [InlineData("\"202600\"")]   // Month 0
    [InlineData("\"202613\"")]   // Month 13
    [InlineData("\"2026-1\"")]   // Malformed
    [InlineData("\"ABCDEF\"")]   // Non-numeric
    [InlineData("12345")]        // Numeric token instead of string
    public void FiscalPeriod_CorruptedPayloads_ThrowsJsonException(string json)
    {
        Action act = () => JsonSerializer.Deserialize<FiscalPeriod>(json, _options);
        act.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Theory]
    [InlineData("\"0001-01-01\"")] // MinValue
    [InlineData("\"9999-12-31\"")] // MaxValue
    [InlineData("\"not-a-date\"")] // Not a date
    [InlineData("\"2026-02-30\"")] // Invalid date
    public void NcfExpirationDate_CorruptedPayloads_ThrowsJsonException(string json)
    {
        Action act = () => JsonSerializer.Deserialize<NcfExpirationDate>(json, _options);
        act.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Theory]
    [InlineData("\"[0..100]\"")]    // From <= 0
    [InlineData("\"[-5..100]\"")]   // Negative from
    [InlineData("\"[100..50]\"")]   // To < From
    [InlineData("\"[100]\"")]       // Malformed format
    [InlineData("\"100..abc\"")]    // Alpha
    public void AuthorizationRange_CorruptedPayloads_ThrowsJsonException(string json)
    {
        Action act = () => JsonSerializer.Deserialize<AuthorizationRange>(json, _options);
        act.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Theory]
    [InlineData("{\"targetType\":33,\"folio\":1,\"date\":\"2026-01-01\",\"referenceCode\":99}")] // Invalid ref code 99
    [InlineData("{\"targetType\":33,\"folio\":0,\"date\":\"2026-01-01\",\"referenceCode\":1}")]  // Folio 0
    [InlineData("{\"targetType\":999,\"folio\":1,\"date\":\"2026-01-01\",\"referenceCode\":1}")] // Invalid DteTypeCode
    public void DocumentReference_CorruptedPayloads_ThrowsJsonException(string json)
    {
        Action act = () => JsonSerializer.Deserialize<DocumentReference>(json, _options);
        act.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Theory]
    [InlineData("{\"seedValue\":\"short\",\"receiverRnc\":\"101000015\",\"generatedAt\":\"2026-01-01T00:00:00Z\",\"expiresAt\":\"2026-01-01T00:05:00Z\"}")] // Seed < 8 chars
    [InlineData("{\"seedValue\":\"validseedtoken\",\"receiverRnc\":\"\",\"generatedAt\":\"2026-01-01T00:00:00Z\",\"expiresAt\":\"2026-01-01T00:05:00Z\"}")] // Missing RNC
    [InlineData("{\"seedValue\":\"validseedtoken\",\"receiverRnc\":\"101000015\",\"generatedAt\":\"2026-01-01T00:05:00Z\",\"expiresAt\":\"2026-01-01T00:00:00Z\"}")] // expiresAt <= generatedAt
    public void EcfAuthSeed_CorruptedPayloads_ThrowsJsonException(string json)
    {
        Action act = () => JsonSerializer.Deserialize<EcfAuthSeed>(json, _options);
        act.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Theory]
    [InlineData("\"\"")]            // Empty string
    [InlineData("\"99\"")]          // Non-existent e-CF code
    [InlineData("\"01\"")]          // NCF code used in ECF
    public void EcfType_CorruptedPayloads_ThrowsJsonException(string json)
    {
        Action act = () => JsonSerializer.Deserialize<EcfType>(json, _options);
        act.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Theory]
    [InlineData("\"\"")]            // Empty string
    [InlineData("\"99\"")]          // Non-existent NCF code
    [InlineData("\"31\"")]          // e-CF code used in traditional NCF
    public void NcfType_CorruptedPayloads_ThrowsJsonException(string json)
    {
        Action act = () => JsonSerializer.Deserialize<NcfType>(json, _options);
        act.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Theory]
    [InlineData("\"101000016\"")]   // Invalid RNC checksum
    [InlineData("\"00112345674\"")]   // Invalid Cedula checksum
    [InlineData("\"12345\"")]         // Invalid length
    public void TaxpayerId_CorruptedPayloads_ThrowsJsonException(string json)
    {
        Action act = () => JsonSerializer.Deserialize<TaxpayerId>(json, _options);
        act.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    // SECTION 4: 100% Roundtrip Data Preservation

    [Fact]
    public void Address_RoundtripDataPreservation_100Percent()
    {
        // Address with postal code & special characters
        var countryUS = Country.Create("US").Value;
        var postalUS = PostalCode.Create("10001").Value;
        var addr1 = Address.Create("350 5th Ave, Fl 42", "New York", "NY", countryUS, postalUS).Value;

        string json1 = JsonSerializer.Serialize(addr1, _options);
        var des1 = JsonSerializer.Deserialize<Address>(json1, _options);
        des1.Should().NotBeNull();
        des1.Street.Should().Be("350 5th Ave, Fl 42");
        des1.City.Should().Be("New York");
        des1.Province.Should().Be("NY");
        des1.Country.Should().Be(countryUS);
        des1.PostalCode.Should().Be(postalUS);
        des1.Should().Be(addr1);

        // Address without postal code & Spanish accents
        var countryDO = Country.Create("DO").Value;
        var addr2 = Address.Create("Av. Winston Churchill #1099, Ens. Piantini", "Santo Domingo", "Distrito Nacional", countryDO).Value;

        string json2 = JsonSerializer.Serialize(addr2, _options);
        var des2 = JsonSerializer.Deserialize<Address>(json2, _options);
        des2.Should().NotBeNull();
        des2.PostalCode.Should().BeNull();
        des2.Street.Should().Be("Av. Winston Churchill #1099, Ens. Piantini");
        des2.City.Should().Be("Santo Domingo");
        des2.Province.Should().Be("Distrito Nacional");
        des2.Country.Should().Be(countryDO);
        des2.Should().Be(addr2);
    }

    [Fact]
    public void FullName_RoundtripDataPreservation_100Percent()
    {
        // With middle name & accents
        var first = FirstName.Create("Jos\u00E9").Value;
        var middle = MiddleName.Create("Mar\u00EDa").Value;
        var last = LastName.Create("Pe\u00F1a").Value;
        var fullName1 = FullName.Create(first, last, middle).Value;

        string json1 = JsonSerializer.Serialize(fullName1, _options);
        var des1 = JsonSerializer.Deserialize<FullName>(json1, _options);
        des1.Should().NotBeNull();
        des1.FirstName.Should().Be(first);
        des1.MiddleName.Should().Be(middle);
        des1.LastName.Should().Be(last);
        des1.Value.Should().Be("Jos\u00E9 Mar\u00EDa Pe\u00F1a");
        des1.Should().Be(fullName1);

        // Without middle name
        var fullName2 = FullName.Create(FirstName.Create("Erickson").Value, LastName.Create("Lopez").Value).Value;
        string json2 = JsonSerializer.Serialize(fullName2, _options);
        var des2 = JsonSerializer.Deserialize<FullName>(json2, _options);
        des2.Should().NotBeNull();
        des2.MiddleName.Should().BeNull();
        des2.FirstName.Value.Should().Be("Erickson");
        des2.LastName.Value.Should().Be("Lopez");
        des2.Value.Should().Be("Erickson Lopez");
        des2.Should().Be(fullName2);
    }

    [Fact]
    public void TaxpayerId_RoundtripDataPreservation_100Percent()
    {
        // Valid 9-digit RNC
        var rnc = TaxpayerId.Create("101000015").Value;
        string jsonRnc = JsonSerializer.Serialize(rnc, _options);
        var desRnc = JsonSerializer.Deserialize<TaxpayerId>(jsonRnc, _options);
        Assert.NotNull(desRnc);
        desRnc.Value.Should().Be("101000015");
        desRnc.Type.Should().Be(TaxpayerIdType.Rnc);
        desRnc.Should().Be(rnc);

        // Valid 11-digit Cedula
        var cedula = TaxpayerId.Create("00112345673").Value;
        string jsonCed = JsonSerializer.Serialize(cedula, _options);
        var desCed = JsonSerializer.Deserialize<TaxpayerId>(jsonCed, _options);
        Assert.NotNull(desCed);
        desCed.Value.Should().Be("00112345673");
        desCed.Type.Should().Be(TaxpayerIdType.Cedula);
        desCed.Should().Be(cedula);
    }

    [Fact]
    public void EcfAuthSeed_RoundtripDataPreservation_100Percent()
    {
        var gen = new DateTimeOffset(2026, 10, 31, 12, 0, 0, TimeSpan.Zero);
        var exp = new DateTimeOffset(2026, 10, 31, 12, 5, 0, TimeSpan.Zero);
        var seed = EcfAuthSeed.Create("CryptoSecureSeedToken12345", "101000015", gen, exp).Value;

        string json = JsonSerializer.Serialize(seed, _options);
        var des = JsonSerializer.Deserialize<EcfAuthSeed>(json, _options);
        des.Should().NotBeNull();
        des.SeedValue.Should().Be("CryptoSecureSeedToken12345");
        des.ReceiverRnc.Should().Be("101000015");
        des.GeneratedAt.Should().Be(gen);
        des.ExpiresAt.Should().Be(exp);
        des.Should().Be(seed);
    }

    [Fact]
    public void EcfInformationalSubtotal_RoundtripDataPreservation_100Percent()
    {
        var cur = CurrencyCode.DOP;
        var taxed18 = Money.Create(1000.00m, cur).Value;
        var taxed16 = Money.Create(500.00m, cur).Value;
        var exempt = Money.Create(200.00m, cur).Value;
        var itbis18 = Money.Create(180.00m, cur).Value;
        var itbis16 = Money.Create(80.00m, cur).Value;
        var nonBillable = Money.Create(50.00m, cur).Value;
        var nonTaxable = Money.Create(100.00m, cur).Value;
        var isc = Money.Create(30.00m, cur).Value;
        var otherTaxes = Money.Create(20.00m, cur).Value;

        // Total = 1000 + 500 + 200 + 100 + 180 + 80 + 30 + 20 + 50 = 2160.00
        var total = Money.Create(2160.00m, cur).Value;

        var subtotal = EcfInformationalSubtotal.Create(
            taxed18, taxed16, exempt, itbis18, itbis16, nonBillable, total, nonTaxable, isc, otherTaxes).Value;

        string json = JsonSerializer.Serialize(subtotal, _options);
        var des = JsonSerializer.Deserialize<EcfInformationalSubtotal>(json, _options);
        des.Should().NotBeNull();
        des.TaxedAmountTotal.Should().Be(taxed18);
        des.TaxedAmountReduced.Should().Be(taxed16);
        des.ExemptAmount.Should().Be(exempt);
        des.TotalItbis.Should().Be(itbis18);
        des.TotalItbisReduced.Should().Be(itbis16);
        des.NonBillableAmount.Should().Be(nonBillable);
        des.TotalAmount.Should().Be(total);
        des.NonTaxableAmount.Should().Be(nonTaxable);
        des.IscAmount.Should().Be(isc);
        des.OtherTaxesAmount.Should().Be(otherTaxes);
        des.Should().Be(subtotal);
    }

    [Fact]
    public void EcfType_AllValues_RoundtripPreservation_100Percent()
    {
        var types = new[]
        {
            EcfType.ElectronicCreditFiscal,
            EcfType.ElectronicConsumer,
            EcfType.ElectronicDebitNote,
            EcfType.ElectronicCreditNote,
            EcfType.ElectronicSpecialRegimes,
            EcfType.ElectronicGovernmental,
            EcfType.ElectronicMinorExpenses,
            EcfType.ElectronicPurchases,
            EcfType.ElectronicExports,
            EcfType.ElectronicForeignPayments
        };

        foreach (var ecf in types)
        {
            string json = JsonSerializer.Serialize(ecf, _options);
            var des = JsonSerializer.Deserialize<EcfType>(json, _options);
            des.Should().Be(ecf);
            des.Code.Should().Be(ecf.Code);
            des.Name.Should().Be(ecf.Name);
        }
    }

    [Fact]
    public void NcfType_AllValues_RoundtripPreservation_100Percent()
    {
        var types = new[]
        {
            NcfType.CreditFiscal,
            NcfType.Consumer,
            NcfType.DebitNote,
            NcfType.CreditNote,
            NcfType.SpecialRegimes,
            NcfType.Governmental,
            NcfType.MinorExpenses,
            NcfType.InformalSuppliers,
            NcfType.SingleIncomeRegister,
            NcfType.Exports,
            NcfType.ForeignPayments
        };

        foreach (var ncf in types)
        {
            string json = JsonSerializer.Serialize(ncf, _options);
            var des = JsonSerializer.Deserialize<NcfType>(json, _options);
            des.Should().Be(ncf);
            des.Code.Should().Be(ncf.Code);
            des.Name.Should().Be(ncf.Name);
        }
    }

    [Fact]
    public void ExchangeRate_RoundtripPreservation_100Percent()
    {
        var rate1 = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.EUR, 0.8523m).Value;
        string json1 = JsonSerializer.Serialize(rate1, _options);
        var des1 = JsonSerializer.Deserialize<ExchangeRate>(json1, _options);
        des1.Should().Be(rate1);
        des1.FromCurrency.Should().Be(CurrencyCode.USD);
        des1.ToCurrency.Should().Be(CurrencyCode.EUR);
        des1.Rate.Should().Be(0.8523m);

        var rate2 = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 60.155m).Value;
        string json2 = JsonSerializer.Serialize(rate2, _options);
        var des2 = JsonSerializer.Deserialize<ExchangeRate>(json2, _options);
        des2.Should().Be(rate2);
    }

    [Fact]
    public void Cae_Caea_Cai_JsonRoundtripPreservation_100Percent()
    {
        var exp = new DateOnly(2026, 12, 31);
        string code = "12345678901234";

        var cae = Cae.Create(code, exp).Value;
        string jsonCae = JsonSerializer.Serialize(cae, _options);
        jsonCae.Should().Be("\"12345678901234 (Vto: 2026-12-31)\"");
        var desCae = JsonSerializer.Deserialize<Cae>(jsonCae, _options);
        desCae.Should().Be(cae);
        desCae.Code.Should().Be(code);
        desCae.ExpirationDate.Should().Be(exp);

        var caea = Caea.Create(code, exp).Value;
        string jsonCaea = JsonSerializer.Serialize(caea, _options);
        var desCaea = JsonSerializer.Deserialize<Caea>(jsonCaea, _options);
        desCaea.Should().Be(caea);
        desCaea.ExpirationDate.Should().Be(exp);

        var cai = Cai.Create(code, exp).Value;
        string jsonCai = JsonSerializer.Serialize(cai, _options);
        var desCai = JsonSerializer.Deserialize<Cai>(jsonCai, _options);
        desCai.Should().Be(cai);
        desCai.ExpirationDate.Should().Be(exp);
    }

    // SECTION 5: Additional Adversarial & Boundary Stress Tests

    [Theory]
    [InlineData("es-AR")]
    [InlineData("es-ES")]
    [InlineData("en-US")]
    [InlineData("tr-TR")]
    [InlineData("ja-JP")]
    [InlineData("de-DE")]
    [InlineData("fr-FR")]
    public void Cae_Caea_Cai_AcrossMultipleCultures_Succeeds(string cultureName)
    {
        var culture = CultureInfo.GetCultureInfo(cultureName);
        string formatted = "12345678901234 (Vto: 2026-12-31)";
        var expectedDate = new DateOnly(2026, 12, 31);

        var cae = Cae.Parse(formatted, culture);
        cae.ExpirationDate.Should().Be(expectedDate);

        var caea = Caea.Parse(formatted, culture);
        caea.ExpirationDate.Should().Be(expectedDate);

        var cai = Cai.Parse(formatted, culture);
        cai.ExpirationDate.Should().Be(expectedDate);
    }

    [Theory]
    [InlineData("{\n  \r\n  \t  }")]
    [InlineData("{ }")]
    public void ValueObjectJsonConverterFactory_WhitespaceEmptyJson_ThrowsJsonException(string json)
    {
        Action actExchange = () => JsonSerializer.Deserialize<ExchangeRate>(json, _options);
        actExchange.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        Action actFiscal = () => JsonSerializer.Deserialize<FiscalPeriod>(json, _options);
        actFiscal.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        Action actNcfExp = () => JsonSerializer.Deserialize<NcfExpirationDate>(json, _options);
        actNcfExp.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        Action actAuthRange = () => JsonSerializer.Deserialize<AuthorizationRange>(json, _options);
        actAuthRange.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        Action actDocRef = () => JsonSerializer.Deserialize<DocumentReference>(json, _options);
        actDocRef.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        Action actSubtotal = () => JsonSerializer.Deserialize<EcfInformationalSubtotal>(json, _options);
        actSubtotal.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void EcfInformationalSubtotal_DgiiToleranceBoundary_TestedEmpirically()
    {
        var cur = CurrencyCode.DOP;
        var taxed18 = Money.Create(1000.00m, cur).Value;
        var zero = Money.Create(0.00m, cur).Value;

        // Base total is 1000.00.
        // Difference = 0.50 (exact limit) -> should succeed
        var totalExactLimit = Money.Create(1000.50m, cur).Value;
        var subtotalValid = EcfInformationalSubtotal.Create(
            taxed18, zero, zero, zero, zero, zero, totalExactLimit, zero, zero, zero);
        subtotalValid.IsSuccess.Should().BeTrue();

        string jsonValid = JsonSerializer.Serialize(subtotalValid.Value, _options);
        var desValid = JsonSerializer.Deserialize<EcfInformationalSubtotal>(jsonValid, _options);
        desValid.Should().Be(subtotalValid.Value);

        // Difference = 0.51 (exceeds 0.50 limit) -> should fail with BalanceMismatch
        var totalExceeds = Money.Create(1000.51m, cur).Value;
        var subtotalInvalid = EcfInformationalSubtotal.Create(
            taxed18, zero, zero, zero, zero, zero, totalExceeds, zero, zero, zero);
        subtotalInvalid.IsFailure.Should().BeTrue();
        subtotalInvalid.Error.Code.Should().Be("EcfInformationalSubtotal.BalanceMismatch");

        // And in JSON deserialization, difference > 0.50 throws JsonException
        string jsonExceeds = jsonValid.Replace("1000.5", "1000.51");
        Action actExceeds = () => JsonSerializer.Deserialize<EcfInformationalSubtotal>(jsonExceeds, _options);
        actExceeds.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }
}
