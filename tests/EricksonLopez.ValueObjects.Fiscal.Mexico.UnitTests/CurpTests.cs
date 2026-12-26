// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using AwesomeAssertions;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Fiscal.Mexico;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Mexico.UnitTests;

public sealed class CurpTests
{
    [Theory]
    [InlineData("GODE561231HDFRRN00", 'H', "DF", "**************RN00")]
    [InlineData("gode561231hdfrrn00", 'H', "DF", "**************RN00")]
    [InlineData("MAMR800101MDFRRN02", 'M', "DF", "**************RN02")]
    [InlineData("GODE000229XDFRRCA5", 'X', "DF", "**************RCA5")] // 2000 leap day (century 'A' -> 2000)
    [InlineData("  GODE561231HDFRRN00  ", 'H', "DF", "**************RN00")]
    public void Create_ValidCurp_ExtractsGenderStateAndMasking(
        string input,
        char expectedGender,
        string expectedState,
        string expectedMask)
    {
        var result = Curp.Create(input);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeAssignableTo<IValueObject<Curp>>();
        result.Value.Value.Should().Be(input.Trim().ToUpperInvariant());
        result.Value.Gender.Should().Be(expectedGender);
        result.Value.StateCode.Should().Be(expectedState);
        result.Value.ToString().Should().Be(input.Trim().ToUpperInvariant());
        result.Value.ToMaskedString().Should().Be(expectedMask);
    }

    [Fact]
    public void SensitiveDataAttribute_And_CalculateVerificationDigit_Guards()
    {
        typeof(Curp).IsDefined(typeof(SensitiveDataAttribute), false).Should().BeTrue();

        Curp.CalculateVerificationDigit("GODE561231HDFRRN0").Should().Be(0);
        Curp.CalculateVerificationDigit("GODE561231HDFRRN1").Should().Be(8);
        Curp.CalculateVerificationDigit("ÑODE561231HDFRRN0").Should().BeInRange(0, 9);

        Action shortSpan = () => Curp.CalculateVerificationDigit("GODE561231");
        shortSpan.Should().Throw<ArgumentException>();

        Action invalidChar = () => Curp.CalculateVerificationDigit("GODE561231HDFRRN#");
        invalidChar.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("GODE561231HDFRRN0")]    // 17
    [InlineData("GODE561231HDFRRN009")]  // 19
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_InvalidLength_ReturnsError(string? input)
    {
        var result = Curp.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Curp.InvalidLength");
    }

    [Fact]
    public void Create_OversizedLohInput_ReturnsInvalidLength()
    {
        var result = Curp.Create(new string('A', 200));
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Curp.InvalidLength");
    }

    [Theory]
    [InlineData("GODE561231HDFRRN0#")]
    [InlineData("GODE 561231HDFRRN0")]
    [InlineData("GODE561231HDFRRN0!")]
    [InlineData("GODE561231HDFRRN0\u0660")]
    [InlineData("GODE561231HDFRRN0\uFF10")]
    public void Create_InvalidCharacters_ReturnsError(string input)
    {
        var result = Curp.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Curp.InvalidCharacters");
    }

    [Theory]
    [InlineData("1ODE561231HDFRRN00")]
    [InlineData("G1DE561231HDFRRN00")]
    [InlineData("GO1E561231HDFRRN00")]
    [InlineData("GOD1561231HDFRRN00")]
    public void Create_InvalidInitialLetters_ReturnsError(string input)
    {
        var result = Curp.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Curp.InvalidInitialLetters");
    }

    [Theory]
    [InlineData("BUEY800101HDFRRN00")]
    [InlineData("CACA800101HDFRRN00")]
    [InlineData("LOCA800101MDFRRN00")]
    [InlineData("VACA800101MDFRRN00")]
    public void Create_InconvenientPrefix_ReturnsError(string input)
    {
        var result = Curp.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Curp.InconvenientWord");
    }

    [Theory]
    [InlineData("GODE5A1231HDFRRN00")]
    [InlineData("GODE561A31HDFRRN00")]
    [InlineData("GODE56123AHDFRRN00")]
    [InlineData("GODE999999HDFRRN00")]
    [InlineData("GODE000229HDFRRC05")] // 1900 is NOT a leap year (pos 16 = '0' -> 1900)
    [InlineData("GODE230229HDFRRCA5")] // 2023 is NOT a leap year
    [InlineData("GODE560010HDFRRN00")] // month 00
    [InlineData("GODE561310HDFRRN00")] // month 13
    [InlineData("GODE561200HDFRRN00")] // day 00
    public void Create_InvalidBirthDate_ReturnsError(string input)
    {
        var result = Curp.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Curp.InvalidBirthDate");
    }

    [Theory]
    [InlineData("GODE561231ZDFRRN00")]
    [InlineData("GODE561231ADFRRN00")]
    public void Create_InvalidGender_ReturnsError(string input)
    {
        var result = Curp.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Curp.InvalidGender");
    }

    [Theory]
    [InlineData("GODE561231HZZRRN00")]
    [InlineData("GODE561231HXXRRN00")]
    public void Create_InvalidStateCode_ReturnsErrorWithoutEcho(string input)
    {
        var result = Curp.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Curp.InvalidStateCode");
        result.Error.Description.Should().NotContain("ZZ");
        result.Error.Description.Should().NotContain("XX");
    }

    [Theory]
    [InlineData("GODE561231HDFAEN00")]
    [InlineData("GODE561231HDFRIN00")]
    [InlineData("GODE561231HDFR1N00")]
    [InlineData("GODE561231HDFRON00")]
    [InlineData("GODE561231HDFRUN00")]
    public void Create_InvalidConsonants_ReturnsError(string input)
    {
        var result = Curp.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Curp.InvalidConsonants");
    }

    [Theory]
    [InlineData("GODE561231HDFRRN0Z")] // Non-digit at index 17
    [InlineData("GODE561231HDFRRN08")] // Wrong Modulo-10 check digit (expected 0)
    [InlineData("MAMR800101MDFRRN01")] // Wrong Modulo-10 check digit (expected 2)
    public void Create_InvalidVerificationDigit_ReturnsErrorWithoutOracle(string input)
    {
        var result = Curp.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Curp.InvalidVerificationDigit");
        result.Error.Description.Should().NotContain("expected");
    }

    [Fact]
    public void DefaultCurp_DoesNotThrow_AndReturnsDefaultValues()
    {
        var curp = default(Curp);
        curp.IsInitialized.Should().BeFalse();
        curp.Value.Should().Be(string.Empty);
        curp.StateCode.Should().Be(string.Empty);
        curp.Gender.Should().Be('\0');
        curp.ToString().Should().Be(string.Empty);
        curp.ToMaskedString().Should().Be(string.Empty);
    }

    [Fact]
    public void Curp_DefaultState_ComparisonOperatorsAndNonGenericComparable()
    {
        var c1 = Curp.Create("GODE561231HDFRRN00").Value;
        var c2 = Curp.Create("MAMR800101MDFRRN02").Value;
        var c1Clone = Curp.Create("gode561231hdfrrn00").Value;
        Curp def = default;

        (c1 < c2).Should().BeTrue();
        (c1 <= c2).Should().BeTrue();
        (c2 > c1).Should().BeTrue();
        (c2 >= c1).Should().BeTrue();

        (c1 < c1Clone).Should().BeFalse();
        (c1 > c1Clone).Should().BeFalse();
        (c1 <= c1Clone).Should().BeTrue();
        (c1 >= c1Clone).Should().BeTrue();
        c1.CompareTo(c2).Should().BeNegative();
        c2.CompareTo(c1).Should().BePositive();
        c1.CompareTo(c1Clone).Should().Be(0);

        def.CompareTo(default).Should().Be(0);
        def.CompareTo(c1).Should().BeNegative();
        c1.CompareTo(def).Should().BePositive();

        ((IComparable)c1).CompareTo(null).Should().Be(1);
        ((IComparable)c1).CompareTo(c2).Should().BeNegative();
        Action wrongType = () => ((IComparable)c1).CompareTo("wrong");
        wrongType.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Curp_DefaultState_ParseAndTryParse_DoNotLeakPii()
    {
        var validStr = "GODE561231HDFRRN00";
        var parsed1 = Curp.Parse(validStr, CultureInfo.InvariantCulture);
        parsed1.Value.Should().Be(validStr);

        var parsed2 = Curp.Parse(validStr.AsSpan(), CultureInfo.InvariantCulture);
        parsed2.Value.Should().Be(validStr);

        Curp.TryParse(validStr, null, out var tryRes1).Should().BeTrue();
        tryRes1.Value.Should().Be(validStr);

        Curp.TryParse(validStr.AsSpan(), null, out var tryRes2).Should().BeTrue();
        tryRes2.Value.Should().Be(validStr);

        Action nullParse = () => Curp.Parse(null!, CultureInfo.InvariantCulture);
        nullParse.Should().Throw<ArgumentNullException>();

        Action invalidParseStr = () => Curp.Parse("SECRET_CURP_PII", CultureInfo.InvariantCulture);
        invalidParseStr.Should().Throw<FormatException>()
            .Which.Message.Should().NotContain("SECRET_CURP_PII");

        Action invalidParseSpan = () => Curp.Parse("SECRET_CURP_PII".AsSpan(), CultureInfo.InvariantCulture);
        invalidParseSpan.Should().Throw<FormatException>()
            .Which.Message.Should().NotContain("SECRET_CURP_PII");

        Curp.TryParse("invalid", null, out var tryFail1).Should().BeFalse();
        tryFail1.Should().Be(default(Curp));

        Curp.TryParse((string?)null, null, out var tryFailNull).Should().BeFalse();
        tryFailNull.Should().Be(default(Curp));

        Curp.TryParse("invalid".AsSpan(), null, out var tryFail2).Should().BeFalse();
        tryFail2.Should().Be(default(Curp));
    }

    [Theory]
    [InlineData("AS"), InlineData("BC"), InlineData("BS"), InlineData("CC"), InlineData("CL"),
     InlineData("CM"), InlineData("CS"), InlineData("CH"), InlineData("DF"), InlineData("DG"),
     InlineData("GT"), InlineData("GR"), InlineData("HG"), InlineData("JC"), InlineData("MC"),
     InlineData("MN"), InlineData("MS"), InlineData("NT"), InlineData("NL"), InlineData("OC"),
     InlineData("PL"), InlineData("QT"), InlineData("QR"), InlineData("SP"), InlineData("SL"),
     InlineData("SR"), InlineData("TC"), InlineData("TS"), InlineData("TL"), InlineData("VZ"),
     InlineData("YN"), InlineData("ZS"), InlineData("NE")]
    public void Curp_All33StateCodes_Accepted(string stateCode)
    {
        string prefix17 = $"GODE561231H{stateCode}RRN0";
        int dv = Curp.CalculateVerificationDigit(prefix17);
        var curpStr = $"{prefix17}{dv.ToString(CultureInfo.InvariantCulture)}";
        var result = Curp.Create(curpStr);
        result.IsSuccess.Should().BeTrue();
        result.Value.StateCode.Should().Be(stateCode);
    }
}
