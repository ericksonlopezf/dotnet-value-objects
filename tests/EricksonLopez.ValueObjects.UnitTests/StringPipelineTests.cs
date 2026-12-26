// Copyright © Erickson Lopez. MIT License.
using System;
using System.Text.RegularExpressions;
using AwesomeAssertions;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.UnitTests;
using Xunit;

namespace EricksonLopez.ValueObjects.UnitTests;

public sealed class StringPipelineTests
{
    [Fact]
    public void CollapseWhitespace_NullOrEmpty_ReturnsEmpty()
    {
        StringPipeline.CollapseWhitespace(null!).Should().BeEmpty();
        StringPipeline.CollapseWhitespace("").Should().BeEmpty();
        StringPipeline.CollapseWhitespace("   ").Should().BeEmpty();
    }

    [Fact]
    public void CollapseWhitespace_SingleWord_PreservesWithoutLeadingOrTrailingSpaces()
    {
        StringPipeline.CollapseWhitespace("hello").Should().Be("hello");
        StringPipeline.CollapseWhitespace("  hello").Should().Be("hello");
        StringPipeline.CollapseWhitespace("hello  ").Should().Be("hello");
        StringPipeline.CollapseWhitespace("  hello  ").Should().Be("hello");
    }

    [Fact]
    public void CollapseWhitespace_MultipleSpacesAndTabs_CollapsesToSingleSpace()
    {
        var input = "  Hello   \t  World   from   StringPipeline  ";
        var result = StringPipeline.CollapseWhitespace(input);

        result.Should().Be("Hello World from StringPipeline");
    }

    [Fact]
    public void NormalizeHumanName_And_NormalizeBusinessName_CollapseWhitespace()
    {
        StringPipeline.NormalizeHumanName("  John   Doe  ").Should().Be("John Doe");
        StringPipeline.NormalizeBusinessName("  Acme   Corp  ").Should().Be("Acme Corp");
    }

    [Fact]
    public void NormalizeTrimUpper_And_NormalizeLower_TransformCorrectly()
    {
        StringPipeline.NormalizeTrimUpper("  abc  ").Should().Be("ABC");
        StringPipeline.NormalizeLower("  XYZ  ").Should().Be("xyz");
        StringPipeline.NormalizeCode("  code   123  ").Should().Be("CODE 123");
    }

    [Fact]
    public void ContainsControlCharacters_DefaultState_DetectsControls()
    {
        StringPipeline.ContainsControlCharacters("Valid Text").Should().BeFalse();
        StringPipeline.ContainsControlCharacters("Invalid\0Text").Should().BeTrue();
        StringPipeline.ContainsControlCharacters("Invalid\u0007Text").Should().BeTrue();
    }

    [Fact]
    public void ContainsControlCharacters_WithFormatCharacters_ReturnsTrue()
    {
        // Zero-width space (U+200B, \p{Cf})
        StringPipeline.ContainsControlCharacters("User\u200BName").Should().BeTrue();
        // Right-to-left override (U+202E, \p{Cf})
        StringPipeline.ContainsControlCharacters("Admin\u202EExe").Should().BeTrue();
        // C1 Control character (U+0085 NEL)
        StringPipeline.ContainsControlCharacters("Admin\u0085Exe").Should().BeTrue();
        // Unassigned code point (U+0378)
        StringPipeline.ContainsControlCharacters("Admin\u0378Exe").Should().BeTrue();
    }

    [Fact]
    public void Required_NullOrWhitespace_FailsWithRequiredError()
    {
        var result = StringPipeline.Required<string>(
            "   ", "TestField", 1, 10, static s => s);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("TestField.Required");
        result.Error.Description.Should().Be("TestField is required.");
    }

    [Fact]
    public void Required_ContainsControlCharacters_FailsWithControlError()
    {
        var result = StringPipeline.Required<string>(
            "Bad\0Data", "TestField", 1, 10, static s => s);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("TestField.ControlCharacters");
        result.Error.Description.Should().Be("TestField cannot contain control characters.");
    }

    [Fact]
    public void Required_TooShort_FailsWithTooShortError()
    {
        var result = StringPipeline.Required<string>(
            "ab", "TestField", 5, 10, static s => s);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("TestField.TooShort");
        result.Error.Description.Should().Be("TestField must contain at least 5 characters.");
    }

    [Fact]
    public void Required_TooLong_FailsWithTooLongError()
    {
        var result = StringPipeline.Required<string>(
            "abcdefghijk", "TestField", 1, 5, static s => s);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("TestField.TooLong");
        result.Error.Description.Should().Be("TestField must contain at most 5 characters.");
    }

    [Fact]
    public void Required_PatternMismatch_FailsWithCustomMessageOrFallback()
    {
        var pattern = new Regex(@"^\d+$");
        var customRes = StringPipeline.Required<string>(
            "abc", "DigitsOnly", 1, 10, static s => s, pattern: pattern, patternMessage: "Must be digits.");

        customRes.IsFailure.Should().BeTrue();
        customRes.Error.Code.Should().Be("DigitsOnly.InvalidFormat");
        customRes.Error.Description.Should().Be("Must be digits.");

        var defaultMsgRes = StringPipeline.Required<string>(
            "abc", "DigitsOnly", 1, 10, static s => s, pattern: pattern, patternMessage: null);

        defaultMsgRes.IsFailure.Should().BeTrue();
        defaultMsgRes.Error.Code.Should().Be("DigitsOnly.InvalidFormat");
        defaultMsgRes.Error.Description.Should().Be("DigitsOnly has an invalid format.");
    }

    [Fact]
    public void Required_Valid_AppliesNormalizeAndCallsFactory()
    {
        var result = StringPipeline.Required<string>(
            "  valid  ", "Field", 1, 10, static s => s, normalize: static s => s.Trim().ToUpperInvariant());

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be("VALID");
    }

    [Fact]
    public void Required_WithoutNormalize_UsesTrimByDefault()
    {
        var result = StringPipeline.Required<string>(
            "  plain  ", "Field", 1, 10, static s => s, normalize: null);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be("plain");
    }

    [Fact]
    public void RequiredString_DefaultState_DelegatesCorrectly()
    {
        var result = StringPipeline.RequiredString(
            "  string  ", "Field", 1, 10);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be("string");
    }

    [Fact]
    public void RegexPatterns_ShouldValidateExpectedFormats()
    {
        // HumanNamePattern
        StringPipeline.HumanNamePattern.Options.Should().HaveFlag(RegexOptions.CultureInvariant);
        StringPipeline.HumanNamePattern.IsMatch("Jean-Luc D'Arcy O. Smith").Should().BeTrue();
        StringPipeline.HumanNamePattern.IsMatch("John123").Should().BeFalse();
        StringPipeline.HumanNamePattern.IsMatch("").Should().BeFalse();

        // BusinessNamePattern
        StringPipeline.BusinessNamePattern.Options.Should().HaveFlag(RegexOptions.CultureInvariant);
        StringPipeline.BusinessNamePattern.IsMatch("Acme & Co. (Global) #1/A @Main +Co.").Should().BeTrue();
        StringPipeline.BusinessNamePattern.IsMatch("Acme <Corp>").Should().BeFalse();
        StringPipeline.BusinessNamePattern.IsMatch("").Should().BeFalse();

        // CodePattern
        StringPipeline.CodePattern.Options.Should().HaveFlag(RegexOptions.CultureInvariant);
        StringPipeline.CodePattern.IsMatch("CODE_123.A-B/C").Should().BeTrue();
        StringPipeline.CodePattern.IsMatch("_INVALID").Should().BeFalse();
        StringPipeline.CodePattern.IsMatch("CODE WITH SPACE").Should().BeFalse();
        StringPipeline.CodePattern.IsMatch("").Should().BeFalse();

        // LooseIdentifierPattern
        StringPipeline.LooseIdentifierPattern.Options.Should().HaveFlag(RegexOptions.CultureInvariant);
        StringPipeline.LooseIdentifierPattern.IsMatch("CODE 123.A-B/C").Should().BeTrue();
        StringPipeline.LooseIdentifierPattern.IsMatch(" INVALID").Should().BeFalse();
        StringPipeline.LooseIdentifierPattern.IsMatch("").Should().BeFalse();
    }

    [Fact]
    public void Required_NormalizesUnicodeToFormC_EnsuringCanonicalEqualityAndHashConsistency()
    {
        // "José" using precomposed 'é' (U+00E9)
        string precomposed = "Jos\u00e9";
        // "José" using decomposed 'e' + combining acute accent (U+0301)
        string decomposed = "Jose\u0301";

        precomposed.Length.Should().Be(4);
        decomposed.Length.Should().Be(5);
        precomposed.Should().NotBe(decomposed); // Raw strings differ

        var preRes = StringPipeline.RequiredString(precomposed, "TestField", 1, 50);
        var decRes = StringPipeline.RequiredString(decomposed, "TestField", 1, 50);

        preRes.IsSuccess.Should().BeTrue();
        decRes.IsSuccess.Should().BeTrue();
        preRes.Value.Should().Be(decRes.Value);
        preRes.Value.Length.Should().Be(4);

        // Verification on domain value object (FirstName)
        var fn1 = FirstName.Create(precomposed);
        var fn2 = FirstName.Create(decomposed);

        fn1.IsSuccess.Should().BeTrue();
        fn2.IsSuccess.Should().BeTrue();
        (fn1.Value == fn2.Value).Should().BeTrue();
        fn1.Value.Equals(fn2.Value).Should().BeTrue();
        fn1.Value.GetHashCode().Should().Be(fn2.Value.GetHashCode());
    }

    [Theory]
    [InlineData("\0")]
    [InlineData("\u0001")]
    [InlineData("\u001F")]
    [InlineData("\u007F")]
    [InlineData("Prefix\u001BPostfix")]
    public void ContainsControlCharacters_SimdFastPath_DetectsAsciiControlCharacters(string input)
    {
        StringPipeline.ContainsControlCharacters(input).Should().BeTrue();
    }

    [Fact]
    public void StripFormatCharacters_SanitizesInvisibleCharacters()
    {
        StringPipeline.StripFormatCharacters(null!).Should().BeNull();
        StringPipeline.StripFormatCharacters("").Should().BeEmpty();
        StringPipeline.StripFormatCharacters("CleanText").Should().Be("CleanText");
        StringPipeline.StripFormatCharacters("User\u200B\u200CName").Should().Be("UserName");
    }

    // ── Round 2 Remediation Regression Tests (VO-DOM-008 / VO-SEC-002) ──

    [Fact]
    public void Required_DecomposedNfdInput_MatchingMaxLengthAfterFormC_Succeeds()
    {
        // FirstName (maxLength=80): NFD length 81 -> FormC length 80
        string fnNfd = "e\u0301" + new string('a', 79);
        var fnRes = FirstName.Create(fnNfd);
        fnRes.IsSuccess.Should().BeTrue();
        fnRes.Value.Value.Should().Be("\u00e9" + new string('a', 79));
        fnRes.Value.Value.Length.Should().Be(80);

        // LastName (maxLength=120): NFD length 121 -> FormC length 120
        string lnNfd = "e\u0301" + new string('a', 119);
        var lnRes = LastName.Create(lnNfd);
        lnRes.IsSuccess.Should().BeTrue();
        lnRes.Value.Value.Length.Should().Be(120);

        // CompanyName (maxLength=180): NFD length 181 -> FormC length 180
        string cnNfd = "e\u0301" + new string('a', 179);
        var cnRes = CompanyName.Create(cnNfd);
        cnRes.IsSuccess.Should().BeTrue();
        cnRes.Value.Value.Length.Should().Be(180);
    }

    [Fact]
    public void Required_WhitespaceCollapseInput_MatchingMaxLengthAfterCollapse_Succeeds()
    {
        // FirstName (maxLength=80): raw trimmed length 82 -> collapses to 80
        string fnRaw = "A   " + new string('a', 78);
        var fnRes = FirstName.Create(fnRaw);
        fnRes.IsSuccess.Should().BeTrue();
        fnRes.Value.Value.Length.Should().Be(80);

        // LastName (maxLength=120): raw trimmed length 122 -> collapses to 120
        string lnRaw = "De   " + new string('a', 117);
        var lnRes = LastName.Create(lnRaw);
        lnRes.IsSuccess.Should().BeTrue();
        lnRes.Value.Value.Length.Should().Be(120);

        // CompanyName (maxLength=180): raw trimmed length 182 -> collapses to 180
        string cnRaw = "Acme   " + new string('a', 175);
        var cnRes = CompanyName.Create(cnRaw);
        cnRes.IsSuccess.Should().BeTrue();
        cnRes.Value.Value.Length.Should().Be(180);
    }

    [Fact]
    public void Required_BoundaryPlusOne_AfterNormalization_FailsWithTooLong()
    {
        // FirstName: raw length 82 -> FormC 81 > 80
        string fnNfdTooLong = "e\u0301" + new string('a', 80);
        var fnRes1 = FirstName.Create(fnNfdTooLong);
        fnRes1.IsFailure.Should().BeTrue();
        fnRes1.Error.Code.Should().Be("FirstName.TooLong");

        // FirstName: raw length 83 -> collapsed 81 > 80
        string fnWsTooLong = "A   " + new string('a', 79);
        var fnRes2 = FirstName.Create(fnWsTooLong);
        fnRes2.IsFailure.Should().BeTrue();
        fnRes2.Error.Code.Should().Be("FirstName.TooLong");
    }

    [Fact]
    public void Required_ErrorPrecedence_ControlCharacterBeforeTooLong()
    {
        // For FirstName: raw length 85 > 80, contains \0
        string withNull = "Bad\0Name" + new string('a', 77);
        var res1 = FirstName.Create(withNull);
        res1.IsFailure.Should().BeTrue();
        res1.Error.Code.Should().Be("FirstName.ControlCharacters");

        // For FirstName: raw length 88 > 80, contains zero-width space
        string withZws = "Bad\u200BName" + new string('a', 80);
        var res2 = FirstName.Create(withZws);
        res2.IsFailure.Should().BeTrue();
        res2.Error.Code.Should().Be("FirstName.ControlCharacters");
    }

    [Fact]
    public void Required_CombinedDecompositionAndWhitespaceCollapse_Succeeds()
    {
        // LastName: raw length 123 -> collapses and composes to 120 chars
        string raw = "De   " + "e\u0301" + new string('a', 116);
        var res = LastName.Create(raw);
        res.IsSuccess.Should().BeTrue();
        res.Value.Value.Length.Should().Be(120);
    }

    [Fact]
    public void Required_PreAllocationCeiling_RejectsMassivePayloadImmediately()
    {
        // Exceeds ceiling 10,000 for FirstName
        string massive = new string('A', 10_001);
        var res = FirstName.Create(massive);
        res.IsFailure.Should().BeTrue();
        res.Error.Code.Should().Be("FirstName.TooLong");
    }
}




