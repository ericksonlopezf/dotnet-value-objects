// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using System.Text.Json;
using AwesomeAssertions;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Fiscal.Chile;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;
using EricksonLopez.ValueObjects.Fiscal.Peru;
using EricksonLopez.ValueObjects.Serialization.Json;
using Xunit;

namespace EricksonLopez.ValueObjects.Serialization.Json.IntegrationTests;

/// <summary>
/// Empirical challenge tests attacking:
/// 1. Invisible Unicode Format (Cf) and OtherNotAssigned (Cn) characters in Comment, MessageBody, Note, and SunatProductCode.
/// 2. ValueObjectJsonConverterFactory and MoneyJsonConverter Invariant &amp; Exception contracts.
/// </summary>
public sealed class ValueObjectJsonConverterAdversarialTests
{
    private readonly JsonSerializerOptions _options;

    public ValueObjectJsonConverterAdversarialTests()
    {
        _options = new JsonSerializerOptions();
        _options.Converters.Add(new ValueObjectJsonConverterFactory());
    }

    // SECTION 1: Invisible Unicode Format (Cf) and OtherNotAssigned (Cn) Attacks

    [Theory]
    // BiDi overrides
    [InlineData("Trojan\u202Etxt.exe")]     // Right-to-Left Override (RTLO)
    [InlineData("Spoof\u202BDir")]          // Right-to-Left Embedding (RLE)
    [InlineData("Force\u202DDir")]          // Left-to-Right Override (LTRO)
    // Zero-width joiners / spaces / word joiner / BOM
    [InlineData("Zero\u200BWidth")]         // Zero Width Space (ZWSP)
    [InlineData("Non\u200CJoiner")]         // Zero Width Non-Joiner (ZWNJ)
    [InlineData("Word\u200DJoiner")]        // Zero Width Joiner (ZWJ)
    [InlineData("Word\u2060Joiner")]        // Word Joiner (WJ)
    [InlineData("Bom\uFEFFPrefix")]         // Byte Order Mark (BOM / ZWNBSP)
    // Unassigned codepoints (OtherNotAssigned)
    [InlineData("Unassigned\u0378Char")]    // Greek unassigned
    [InlineData("Unassigned\u088FChar")]    // Arabic Extended-B unassigned
    public void Comment_FormatAndUnassignedUnicode_AllRejected(string maliciousInput)
    {
        var result = Comment.Create(maliciousInput);
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Comment.ControlCharacters");
    }

    [Theory]
    // BiDi overrides
    [InlineData("Body\u202Ertlo.exe")]
    [InlineData("Body\u202Brle.dir")]
    [InlineData("Body\u202Dltro.dir")]
    // Zero-width joiners / spaces / word joiner / BOM
    [InlineData("Body\u200Bzwsp")]
    [InlineData("Body\u200Czwnj")]
    [InlineData("Body\u200Dzwj")]
    [InlineData("Body\u2060wj")]
    [InlineData("Body\uFEFFbom")]
    // Unassigned codepoints (OtherNotAssigned)
    [InlineData("Body\u0378unassigned")]
    [InlineData("Body\u088Funassigned")]
    public void MessageBody_FormatAndUnassignedUnicode_AllRejected(string maliciousInput)
    {
        var result = MessageBody.Create(maliciousInput);
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MessageBody.ControlCharacters");
    }

    [Theory]
    // BiDi overrides
    [InlineData("Note\u202Ertlo.exe")]
    [InlineData("Note\u202Brle.dir")]
    [InlineData("Note\u202Dltro.dir")]
    // Zero-width joiners / spaces / word joiner / BOM
    [InlineData("Note\u200Bzwsp")]
    [InlineData("Note\u200Czwnj")]
    [InlineData("Note\u200Dzwj")]
    [InlineData("Note\u2060wj")]
    [InlineData("Note\uFEFFbom")]
    // Unassigned codepoints (OtherNotAssigned)
    [InlineData("Note\u0378unassigned")]
    [InlineData("Note\u088Funassigned")]
    public void Note_FormatAndUnassignedUnicode_AllRejected(string maliciousInput)
    {
        var result = Note.Create(maliciousInput);
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Note.ControlCharacters");
    }

    [Theory]
    // BiDi overrides
    [InlineData("PROD\u202E1")]
    [InlineData("PROD\u202B1")]
    [InlineData("PROD\u202D1")]
    // Zero-width joiners / spaces / word joiner / BOM
    [InlineData("1234\u200B56")]
    [InlineData("SKU\u200C99")]
    [InlineData("SKU\u200D99")]
    [InlineData("SKU\u206099")]
    [InlineData("SKU\uFEFF99")]
    // Unassigned codepoints (OtherNotAssigned)
    [InlineData("SKU\u037899")]
    [InlineData("ITEM\u088F01")]
    public void SunatProductCode_Pre2027Lenient_FormatAndUnassignedUnicode_Rejected(string maliciousInput)
    {
        var pre2027Date = new DateOnly(2026, 12, 31);
        var result = SunatProductCode.Create(maliciousInput, pre2027Date);
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("SunatProductCode.InvalidCharacters");
    }

    [Theory]
    // BiDi overrides
    [InlineData("1010\u202E001")]
    [InlineData("1010\u202B001")]
    [InlineData("1010\u202D001")]
    // Zero-width joiners / spaces / word joiner / BOM
    [InlineData("1010\u200B001")]
    [InlineData("1010\u200C001")]
    [InlineData("1010\u200D001")]
    [InlineData("1010\u2060001")]
    [InlineData("1010\uFEFF001")]
    // Unassigned codepoints (OtherNotAssigned)
    [InlineData("1010\u0378001")]
    [InlineData("1010\u088F001")]
    public void SunatProductCode_Strict_FormatAndUnassignedUnicode_Rejected(string maliciousInput)
    {
        var result = SunatProductCode.Create(maliciousInput);
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("SunatProductCode.InvalidCharacters");
    }

    // SECTION 2: False Positive Invariant Verification (Legitimate Content)

    [Fact]
    public void Comment_LegitimateRichInputs_EmojisSpanishAccentsMultiline_Accepted()
    {
        // 1. Emojis (surrogate pairs)
        var emojiInput = "Sprint task completed! \uD83D\uDE00 \uD83D\uDE80 \uD83C\uDF89";
        var resEmoji = Comment.Create(emojiInput);
        resEmoji.IsSuccess.Should().BeTrue();
        resEmoji.Value.Value.Should().Be(emojiInput);

        // 2. Spanish accents and special punctuation
        var spanishInput = "\u00BFEst\u00E1 lista la verificaci\u00F3n del a\u00F1o 2026? \u00A1S\u00ED, se\u00F1ores! \u00C9xito total: cami\u00F3n, avi\u00F3n, canci\u00F3n.";
        var resSpanish = Comment.Create(spanishInput);
        resSpanish.IsSuccess.Should().BeTrue();
        resSpanish.Value.Value.Should().Be(spanishInput);

        // 3. Multiline whitespace (newlines, tabs)
        var multilineInput = "Line 1\r\n\tIndented Line 2\r\nLine 3\n\tTabbed again";
        var resMultiline = Comment.Create(multilineInput);
        resMultiline.IsSuccess.Should().BeTrue();
        resMultiline.Value.Value.Should().Be(multilineInput);
    }

    [Fact]
    public void MessageBody_LegitimateRichInputs_EmojisSpanishAccentsMultiline_Accepted()
    {
        // 1. Emojis (surrogate pairs)
        var emojiInput = "Official communication: \uD83D\uDE00 milestone reached! \uD83D\uDE80";
        var resEmoji = MessageBody.Create(emojiInput);
        resEmoji.IsSuccess.Should().BeTrue();
        resEmoji.Value.Value.Should().Be(emojiInput);

        // 2. Spanish accents
        var spanishInput = "Accented body text: recepci\u00F3n, atenci\u00F3n, n\u00FAmero #44321.";
        var resSpanish = MessageBody.Create(spanishInput);
        resSpanish.IsSuccess.Should().BeTrue();
        resSpanish.Value.Value.Should().Be(spanishInput);

        // 3. Multiline whitespace
        var multilineInput = "Team update:\r\n\r\n\tItem 1: Revisi\u00F3n\r\n\tItem 2: Deployment\r\n\r\nBest regards.";
        var resMultiline = MessageBody.Create(multilineInput);
        resMultiline.IsSuccess.Should().BeTrue();
        resMultiline.Value.Value.Should().Be(multilineInput);
    }

    [Fact]
    public void Note_LegitimateRichInputs_EmojisSpanishAccentsMultiline_Accepted()
    {
        // 1. Emojis (surrogate pairs)
        var emojiInput = "Internal review note \uD83D\uDE00 approved";
        var resEmoji = Note.Create(emojiInput);
        resEmoji.IsSuccess.Should().BeTrue();
        resEmoji.Value.Value.Should().Be(emojiInput);

        // 2. Spanish accents
        var spanishInput = "Audit note: verification of cr\u00E9ditos for Fern\u00E1ndez in Pac\u00EDfico.";
        var resSpanish = Note.Create(spanishInput);
        resSpanish.IsSuccess.Should().BeTrue();
        resSpanish.Value.Value.Should().Be(spanishInput);

        // 3. Multiline whitespace
        var multilineInput = "Confidential note:\n\t- Observaci\u00F3n A\n\t- Observaci\u00F3n B\nEnd of note.";
        var resMultiline = Note.Create(multilineInput);
        resMultiline.IsSuccess.Should().BeTrue();
        resMultiline.Value.Value.Should().Be(multilineInput);
    }

    // SECTION 3: CurrencyCode JSON Invariant & Exception Contracts

    [Theory]
    [InlineData("null")]
    [InlineData("\"\"")]
    [InlineData("\"   \"")]
    [InlineData("\"INVALID\"")]
    [InlineData("\"XY\"")]
    [InlineData("\"123\"")]
    [InlineData("\"US$\"")]
    [InlineData("123")]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("45.67")]
    [InlineData("true")]
    [InlineData("false")]
    [InlineData("{}")]
    [InlineData("{\"value\": \"USD\"}")]
    [InlineData("[]")]
    [InlineData("[\"USD\"]")]
    public void CurrencyCode_InvalidOrNullOrStructuralPayloads_ThrowsJsonExceptionAndNeverReturnsDefault(string payload)
    {
        CurrencyCode? result = null;
        Action act = () =>
        {
            result = JsonSerializer.Deserialize<CurrencyCode>(payload, _options);
        };

        act.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        result.Should().BeNull();
    }

    [Theory]
    [InlineData("\"USD\"", "USD")]
    [InlineData("\"EUR\"", "EUR")]
    [InlineData("\"DOP\"", "DOP")]
    [InlineData("\"MXN\"", "MXN")]
    [InlineData("\"CLP\"", "CLP")]
    [InlineData("\"PEN\"", "PEN")]
    public void CurrencyCode_ValidInputs_DeserializesSuccessfully(string json, string expectedCode)
    {
        var currency = JsonSerializer.Deserialize<CurrencyCode>(json, _options);
        currency.IsInitialized.Should().BeTrue();
        currency.Value.Should().Be(expectedCode);
    }

    // SECTION 4: Composite Value Objects Null Deserialization Contract

    [Fact]
    public void CompositeValueObject_Struct_DocumentReference_Null_ThrowsJsonException()
    {
        Action act = () => JsonSerializer.Deserialize<DocumentReference>("null", _options);
        act.Should().Throw<JsonException>()
            .WithMessage("*Cannot deserialize null into non-nullable struct 'DocumentReference'*");
    }

    [Fact]
    public void CompositeValueObject_ReferenceType_EcfInformationalSubtotal_Null_ReturnsNullWithoutCrash()
    {
        var result = JsonSerializer.Deserialize<EcfInformationalSubtotal>("null", _options);
        result.Should().BeNull();
    }

    [Fact]
    public void CompositeValueObject_ReferenceType_EcfAuthSeed_Null_ReturnsNullWithoutCrash()
    {
        var result = JsonSerializer.Deserialize<EcfAuthSeed>("null", _options);
        result.Should().BeNull();
    }

    // SECTION 5: Money JSON Invariant & Exception Contracts

    [Theory]
    [InlineData("\"\"")]
    [InlineData("\"   \"")]
    [InlineData("\"INVALID\"")]
    [InlineData("\"100\"")]
    [InlineData("\"USD\"")]
    [InlineData("\"100.50 INVALID\"")]
    [InlineData("\"   USD\"")]
    public void Money_InvalidStringFormats_ThrowsJsonException(string json)
    {
        Action act = () => JsonSerializer.Deserialize<Money>(json, _options);
        act.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Theory]
    [InlineData("null")]
    [InlineData("123")]
    [InlineData("true")]
    [InlineData("false")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("{\"currency\": \"USD\"}")]
    [InlineData("{\"amount\": 100}")]
    [InlineData("{\"amount\": 100, \"currency\": \"\"}")]
    [InlineData("{\"amount\": 100, \"currency\": \"   \"}")]
    [InlineData("{\"amount\": 100, \"currency\": \"INVALID\"}")]
    public void Money_InvalidTokensAndIncompleteObjects_ThrowsJsonException(string json)
    {
        Action act = () => JsonSerializer.Deserialize<Money>(json, _options);
        act.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void Money_ValidPayloads_DeserializesSuccessfully()
    {
        // Object format
        var fromObj = JsonSerializer.Deserialize<Money>("{\"amount\": 250.75, \"currency\": \"USD\"}", _options);
        fromObj.Amount.Should().Be(250.75m);
        fromObj.Currency.Should().Be(CurrencyCode.USD);

        // String format
        var fromStr = JsonSerializer.Deserialize<Money>("\"250.75 USD\"", _options);
        fromStr.Amount.Should().Be(250.75m);
        fromStr.Currency.Should().Be(CurrencyCode.USD);
    }

    // SECTION 6: Extended Boundary Unicode Format (Cf) & Noncharacter (Cn) Attacks

    [Theory]
    [InlineData("Extended\u202AEmbedding")]    // Left-to-Right Embedding (LRE)
    [InlineData("Extended\u202CPDF")]          // Pop Directional Formatting (PDF)
    [InlineData("Extended\u2066LRI")]          // Left-to-Right Isolate (LRI)
    [InlineData("Extended\u2067RLI")]          // Right-to-Left Isolate (RLI)
    [InlineData("Extended\u2068FSI")]          // First Strong Isolate (FSI)
    [InlineData("Extended\u2069PDI")]          // Pop Directional Isolate (PDI)
    [InlineData("Extended\u061CALM")]          // Arabic Letter Mark (ALM)
    [InlineData("Extended\u00ADSoftHyphen")]   // Soft Hyphen (Cf)
    [InlineData("Extended\uFFFFNonChar")]      // Noncharacter (Cn)
    [InlineData("Extended\uFFFBNonChar")]      // Noncharacter (Cn)
    public void ExtendedUnicodeAttacks_Comment_MessageBody_Note_AllRejected(string maliciousInput)
    {
        var resComment = Comment.Create(maliciousInput);
        resComment.IsFailure.Should().BeTrue();
        resComment.Error.Code.Should().Be("Comment.ControlCharacters");

        var resMsg = MessageBody.Create(maliciousInput);
        resMsg.IsFailure.Should().BeTrue();
        resMsg.Error.Code.Should().Be("MessageBody.ControlCharacters");

        var resNote = Note.Create(maliciousInput);
        resNote.IsFailure.Should().BeTrue();
        resNote.Error.Code.Should().Be("Note.ControlCharacters");
    }

    // SECTION 7: Multi-Threaded High-Concurrency JSON Converter Stress Test

    [Fact]
    public void JsonConverters_ConcurrentMultiThreadedStress_MaintainsThreadSafetyAndInvariants()
    {
        const int threadCount = 64;
        const int iterationsPerThread = 50;

        System.Threading.Tasks.Parallel.For(0, threadCount, _ =>
        {
            for (int i = 0; i < iterationsPerThread; i++)
            {
                // 1. CurrencyCode valid
                var curr = JsonSerializer.Deserialize<CurrencyCode>("\"USD\"", _options);
                curr.IsInitialized.Should().BeTrue();
                curr.Value.Should().Be("USD");

                // 2. CurrencyCode invalid throws
                Action actCurr = () => JsonSerializer.Deserialize<CurrencyCode>("\"INVALID\"", _options);
                actCurr.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

                // 3. DocumentReference null throws
                Action actDocRef = () => JsonSerializer.Deserialize<DocumentReference>("null", _options);
                actDocRef.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();

                // 4. EcfInformationalSubtotal null returns null
                var subtotal = JsonSerializer.Deserialize<EcfInformationalSubtotal>("null", _options);
                subtotal.Should().BeNull();

                // 5. EcfAuthSeed null returns null
                var seed = JsonSerializer.Deserialize<EcfAuthSeed>("null", _options);
                seed.Should().BeNull();

                // 6. Money valid
                var money = JsonSerializer.Deserialize<Money>("{\"amount\": 123.45, \"currency\": \"USD\"}", _options);
                money.Amount.Should().Be(123.45m);
                money.Currency.Should().Be(CurrencyCode.USD);

                // 7. Money invalid throws
                Action actMoney = () => JsonSerializer.Deserialize<Money>("\"INVALID\"", _options);
                actMoney.Should().Throw<JsonException>().Which.Message.Should().NotBeNullOrWhiteSpace();
            }
        });
    }
}

