// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using System.Text;
using AwesomeAssertions;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Fiscal.Mexico;
using EricksonLopez.ValueObjects.UnitTests;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Mexico.UnitTests;

public sealed class RfcTests
{
    [Theory]
    [InlineData("ABC680524P76", true, false, false, false, "*********P76")]
    [InlineData("Ñ&A680524P76", true, false, false, false, "*********P76")]
    [InlineData("abc680524p76", true, false, false, false, "*********P76")]
    [InlineData("GODE561231GR8", false, true, false, false, "**********GR8")]
    [InlineData("GODE000229GR8", false, true, false, false, "**********GR8")] // Year 2000 leap day
    [InlineData("XAXX010101000", false, true, true, false, "**********000")]
    [InlineData("XEXX010101000", false, true, false, true, "**********000")]
    [InlineData("  GODE561231GR8  ", false, true, false, false, "**********GR8")]
    public void Create_ValidRfc_ExtractsAllPropertiesAndMasking(
        string input,
        bool isCompany,
        bool isIndividual,
        bool isGenericNational,
        bool isGenericForeigner,
        string expectedMask)
    {
        var result = Rfc.Create(input);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeAssignableTo<IValueObject<Rfc>>();
        result.Value.Value.Should().Be(input.Trim().ToUpperInvariant());
        result.Value.IsCompany.Should().Be(isCompany);
        result.Value.IsIndividual.Should().Be(isIndividual);
        result.Value.IsGenericNational.Should().Be(isGenericNational);
        result.Value.IsGenericForeigner.Should().Be(isGenericForeigner);
        result.Value.ToString().Should().Be(input.Trim().ToUpperInvariant());
        result.Value.ToMaskedString().Should().Be(expectedMask);
    }

    [Fact]
    public void SensitiveDataAttribute_And_DefaultMasking_ArePresent()
    {
        typeof(Rfc).IsDefined(typeof(SensitiveDataAttribute), false).Should().BeTrue();

        Rfc def = default;
        def.IsInitialized.Should().BeFalse();
        def.ToMaskedString().Should().Be(string.Empty);
        def.ToString().Should().Be(string.Empty);
        def.VerifyChecksum().Should().BeFalse();
        def.IsIndividual.Should().BeFalse();
        def.IsCompany.Should().BeFalse();
    }

    [Theory]
    [InlineData("GODE561231GR8", true)]
    [InlineData("SAT970701NN3", true)]
    [InlineData("Ñ&A680524P76", true)]
    [InlineData("GODE561231GQA", true)] // Remainder 1 -> 'A'
    [InlineData("GODE561231GV0", true)] // Remainder 0 -> '0'
    [InlineData("XAXX010101000", true)]
    [InlineData("XEXX010101000", true)]
    [InlineData("GODE561231GR0", false)]
    [InlineData("ABC680524P76", false)]
    public void VerifyChecksum_EvaluatesSatAnexo20Base37Modulo11(string input, bool expectedValid)
    {
        var rfc = Rfc.Create(input).Value;
        rfc.VerifyChecksum().Should().Be(expectedValid);
    }

    [Theory]
    [InlineData("ABC680524P7")]    // 11
    [InlineData("GODE561231GR89")]  // 14
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_InvalidLength_ReturnsError(string? input)
    {
        var result = Rfc.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rfc.InvalidLength");
    }

    [Fact]
    public void Create_OversizedLohInput_ReturnsInvalidLength()
    {
        var result = Rfc.Create(new string('A', 200));
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rfc.InvalidLength");
    }

    [Theory]
    [InlineData("ABC680524P#6")]
    [InlineData("ABC 680524P76")]
    [InlineData("GODE561231GR!")]
    [InlineData("ABC680524P\u06606")]
    [InlineData("ABC680524P\uFF176")]
    [InlineData("\u0410BC680524P76")]
    public void Create_InvalidCharacters_ReturnsError(string input)
    {
        var result = Rfc.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rfc.InvalidCharacters");
    }

    [Theory]
    [InlineData("1BC680524P76")]
    [InlineData("A1C680524P76")]
    [InlineData("AB1680524P76")]
    [InlineData("1234567890123")]
    [InlineData("G1DE561231GR8")]
    public void Create_InvalidInitialLetters_ReturnsError(string input)
    {
        var result = Rfc.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rfc.InvalidInitialLetters");
    }

    [Theory]
    [InlineData("BUEY800101AB1")]
    [InlineData("CACA800101AB1")]
    [InlineData("PUTO800101AB1")]
    [InlineData("RATA800101AB1")]
    public void Create_InconvenientFourLetterPrefix_ReturnsError(string input)
    {
        var result = Rfc.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rfc.InconvenientWord");
    }

    [Theory]
    [InlineData("ABC680A24P76")]
    [InlineData("ABC68052AP76")]
    [InlineData("GODE561B31GR8")]
    [InlineData("GODEA61231GR8")]
    public void Create_InvalidDateDigits_ReturnsError(string input)
    {
        var result = Rfc.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rfc.InvalidDateDigits");
    }

    [Theory]
    [InlineData("GODE999999GR8")]
    [InlineData("GODE230229GR8")] // 2023 not a leap year
    [InlineData("GODE230010GR8")] // month 00
    [InlineData("GODE231301GR8")] // month 13
    [InlineData("GODE230100GR8")] // day 00
    [InlineData("GODE230431GR8")] // April 31
    public void Create_InvalidCalendarDate_ReturnsError(string input)
    {
        var result = Rfc.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rfc.InvalidDate");
    }

    [Theory]
    [InlineData("GODE561231&&1")]
    [InlineData("GODE561231GÑ1")]
    [InlineData("GODE561231ÑG1")]
    [InlineData("GODE561231GRB")] // Check char can only be [0-9A]
    [InlineData("GODE561231GRÑ")]
    [InlineData("GODE561231GR&")]
    public void Create_InvalidHomoclaveOrCheckChar_ReturnsError(string input)
    {
        var result = Rfc.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rfc.InvalidHomoclave");
    }

    [Fact]
    public void Rfc_DefaultState_ComparisonOperatorsAndNonGenericComparable()
    {
        var rfc1 = Rfc.Create("ABC680524P76").Value;
        var rfc2 = Rfc.Create("GODE561231GR8").Value;
        var rfc1Clone = Rfc.Create("abc680524p76").Value;
        Rfc def = default;

        (rfc1 < rfc2).Should().BeTrue();
        (rfc1 <= rfc2).Should().BeTrue();
        (rfc2 > rfc1).Should().BeTrue();
        (rfc2 >= rfc1).Should().BeTrue();

        (rfc1 < rfc1Clone).Should().BeFalse();
        (rfc1 > rfc1Clone).Should().BeFalse();
        (rfc1 <= rfc1Clone).Should().BeTrue();
        (rfc1 >= rfc1Clone).Should().BeTrue();
        rfc1.CompareTo(rfc2).Should().BeNegative();
        rfc2.CompareTo(rfc1).Should().BePositive();
        rfc1.CompareTo(rfc1Clone).Should().Be(0);

        def.CompareTo(default).Should().Be(0);
        def.CompareTo(rfc1).Should().BeNegative();
        rfc1.CompareTo(def).Should().BePositive();

        ((IComparable)rfc1).CompareTo(null).Should().Be(1);
        ((IComparable)rfc1).CompareTo(rfc2).Should().BeNegative();
        Action wrongType = () => ((IComparable)rfc1).CompareTo(42);
        wrongType.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Rfc_ParseAndTryParse_StringAndSpan_DoNotLeakPii()
    {
        var validStr = "ABC680524P76";
        var parsed1 = Rfc.Parse(validStr, CultureInfo.InvariantCulture);
        parsed1.Value.Should().Be(validStr);

        var parsed2 = Rfc.Parse(validStr.AsSpan(), CultureInfo.InvariantCulture);
        parsed2.Value.Should().Be(validStr);

        Rfc.TryParse(validStr, null, out var tryRes1).Should().BeTrue();
        tryRes1.Value.Should().Be(validStr);

        Rfc.TryParse(validStr.AsSpan(), null, out var tryRes2).Should().BeTrue();
        tryRes2.Value.Should().Be(validStr);

        Action nullParse = () => Rfc.Parse((string)null!, CultureInfo.InvariantCulture);
        nullParse.Should().Throw<ArgumentNullException>();

        Action invalidParseStr = () => Rfc.Parse("SECRET_RFC_PII", CultureInfo.InvariantCulture);
        invalidParseStr.Should().Throw<FormatException>()
            .Which.Message.Should().NotContain("SECRET_RFC_PII");

        Action invalidParseSpan = () => Rfc.Parse("SECRET_RFC_PII".AsSpan(), CultureInfo.InvariantCulture);
        invalidParseSpan.Should().Throw<FormatException>()
            .Which.Message.Should().NotContain("SECRET_RFC_PII");

        Rfc.TryParse("invalid", null, out var tryFail1).Should().BeFalse();
        tryFail1.Should().Be(default(Rfc));

        Rfc.TryParse((string?)null, null, out var tryFailNull).Should().BeFalse();
        tryFailNull.Should().Be(default(Rfc));

        Rfc.TryParse("invalid".AsSpan(), null, out var tryFail2).Should().BeFalse();
        tryFail2.Should().Be(default(Rfc));
    }

    [Fact]
    public void Rfc_ParseAndTryParse_Utf8()
    {
        byte[] validUtf8 = Encoding.UTF8.GetBytes("ABC680524P76");
        var parsed = Rfc.Parse(validUtf8, CultureInfo.InvariantCulture);
        parsed.Value.Should().Be("ABC680524P76");

        Rfc.TryParse(validUtf8, null, out var tryRes).Should().BeTrue();
        tryRes.Value.Should().Be("ABC680524P76");

        byte[] invalidUtf8 = Encoding.UTF8.GetBytes("invalid");
        Action invalidParseUtf8 = () => Rfc.Parse(invalidUtf8, CultureInfo.InvariantCulture);
        invalidParseUtf8.Should().Throw<FormatException>().WithMessage("Invalid UTF-8 RFC representation.");

        Rfc.TryParse(invalidUtf8, null, out var tryFail).Should().BeFalse();
        tryFail.Should().Be(default(Rfc));

        byte[] brokenUtf8 = [0xFF, 0xFE, 0xFD];
        Rfc.TryParse(brokenUtf8, null, out var tryBroken).Should().BeFalse();
        tryBroken.Should().Be(default(Rfc));
    }

    [Fact]
    public void Rfc_ComparisonsAndOperators_Exhaustive()
    {
        var a = Rfc.Create("ABC680524P76").Value;
        var aCopy = Rfc.Create("ABC680524P76").Value;
        var b = Rfc.Create("XAXX010101000").Value;

        a.ShouldSatisfyEqualityContract(aCopy, b, (x, y) => x == y, (x, y) => x != y);
        a.ShouldSatisfyComparisonContract(aCopy, b,
            (x, y) => x < y,
            (x, y) => x <= y,
            (x, y) => x > y,
            (x, y) => x >= y);
    }

    [Fact]
    public void Utf8Parsing_WorksCorrectly()
    {
        var rfc = Rfc.Parse("ABC680524P76"u8);
        rfc.Value.Should().Be("ABC680524P76");
        Rfc.TryParse("ABC680524P76"u8, null, out var parsed).Should().BeTrue();
        parsed.Value.Should().Be("ABC680524P76");
        Rfc.TryParse("invalid"u8, null, out _).Should().BeFalse();
        Rfc.TryParse(new byte[100], null, out _).Should().BeFalse();

        Action actInvalid = () => Rfc.Parse("invalid"u8);
        actInvalid.Should().Throw<FormatException>();

        // RS-003 regression: Rfc and Curp IFormattable :M support
        $"{rfc:M}".Should().Be(rfc.ToMaskedString());
        $"{rfc:G}".Should().Be(rfc.ToString());
        rfc.ToString(null, CultureInfo.InvariantCulture).Should().Be(rfc.ToString());
        Action badRfcFmt = () => _ = rfc.ToString("X", CultureInfo.InvariantCulture);
        badRfcFmt.Should().Throw<FormatException>();

        var curp = Curp.Create("GODE561231HDFRRN00").Value;
        $"{curp:M}".Should().Be(curp.ToMaskedString());
        $"{curp:G}".Should().Be(curp.ToString());
        curp.ToString(null, CultureInfo.InvariantCulture).Should().Be(curp.ToString());
        Action badCurpFmt = () => _ = curp.ToString("X", CultureInfo.InvariantCulture);
        badCurpFmt.Should().Throw<FormatException>();
    }
}
