// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.UnitTests;

public sealed class RncStructTests
{
    [Theory]
    [InlineData("1-31-88073-8", "131880738", "1-31-88073-8")]
    [InlineData("131880738", "131880738", "1-31-88073-8")]
    [InlineData("101000015", "101000015", "1-01-00001-5")]
    public void Create_Valid9DigitRnc_SucceedsWithProperClassification(string input, string expectedValue, string expectedFormatted)
    {
        var result = RncStruct.Create(input);

        result.IsSuccess.Should().BeTrue();
        RncStruct rnc = result.Value;
        rnc.Value.Should().Be(expectedValue);
        rnc.Formatted.Should().Be(expectedFormatted);
        rnc.IsRnc.Should().BeTrue();
        rnc.IsCedula.Should().BeFalse();
        rnc.IsLegalEntity.Should().BeTrue();
        rnc.IsPhysicalPerson.Should().BeFalse();
        rnc.IsInitialized.Should().BeTrue();
        rnc.IsEmpty.Should().BeFalse();
        rnc.HasValue.Should().BeTrue();
    }

    [Theory]
    [InlineData("001-1234567-3", "00112345673", "001-1234567-3")]
    [InlineData("00112345673", "00112345673", "001-1234567-3")]
    [InlineData("40200000004", "40200000004", "402-0000000-4")]
    [InlineData("001-0000000-9", "00100000009", "001-0000000-9")]
    public void Create_Valid11DigitCedula_SucceedsWithProperClassification(string input, string expectedValue, string expectedFormatted)
    {
        var result = RncStruct.Create(input);

        result.IsSuccess.Should().BeTrue();
        RncStruct cedula = result.Value;
        cedula.Value.Should().Be(expectedValue);
        cedula.Formatted.Should().Be(expectedFormatted);
        cedula.IsCedula.Should().BeTrue();
        cedula.IsRnc.Should().BeFalse();
        cedula.IsPhysicalPerson.Should().BeTrue();
        cedula.IsLegalEntity.Should().BeFalse();
        cedula.IsInitialized.Should().BeTrue();
        cedula.IsEmpty.Should().BeFalse();
    }

    [Fact]
    public void Create_InvalidCheckDigit_9DigitRnc_ReturnsCheckDigitError()
    {
        var result = RncStruct.Create("1-31-88073-9"); // valid is 8

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.InvalidCheckDigit");
        result.Error.Description.Should().Contain("invalid DGII Modulo 11 check digit");
    }

    [Fact]
    public void Create_InvalidCheckDigit_11DigitCedula_ReturnsCheckDigitError()
    {
        var result = RncStruct.Create("001-1234567-4"); // valid is 3

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.InvalidCheckDigit");
        result.Error.Description.Should().Contain("invalid Modulo 10 check digit");
    }

    [Theory]
    [InlineData("00000000018")] // Series 000 invalid
    [InlineData("15600000002")] // Series 156 out of range
    [InlineData("99900000000")] // Series 999 invalid
    public void Create_Cedula_InvalidJceSeries_ReturnsCheckDigitError(string invalidSeries)
    {
        var result = RncStruct.Create(invalidSeries);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.InvalidCheckDigit");
        result.Error.Description.Should().Contain("invalid JCE series");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_NullOrWhitespace_ReturnsRequiredError(string? invalid)
    {
        var result = RncStruct.Create(invalid);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.Required");
    }

    [Theory]
    [InlineData("12345678")]     // 8 digits
    [InlineData("1234567890")]   // 10 digits
    [InlineData("123456789012")] // 12 digits
    public void Create_InvalidLength_ReturnsInvalidLengthError(string badLength)
    {
        var result = RncStruct.Create(badLength);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.InvalidLength");
    }

    [Theory]
    [InlineData("000000000")]
    [InlineData("111111111")]
    [InlineData("00000000000")]
    public void Create_UniformRepeatedDigits_ReturnsInvalidPatternError(string repeated)
    {
        var result = RncStruct.Create(repeated);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.InvalidPattern");
    }

    [Fact]
    public void BidirectionalConversion_RncClass_And_RncStruct_PreservesValuesAccuratelyViaMethods()
    {
        // 1. Rnc class -> RncStruct
        var rncClass = Rnc.Create("1-31-88073-8").Value;
        RncStruct rncStructFromClass = RncStruct.FromClass(rncClass);
        rncStructFromClass.Value.Should().Be(rncClass.Value);
        rncStructFromClass.Formatted.Should().Be(rncClass.Formatted);

        RncStruct rncStructFromMethod = rncClass.ToStruct();
        rncStructFromMethod.Value.Should().Be(rncClass.Value);

        // 2. RncStruct -> Rnc class
        Rnc? classFromStructMethod = rncStructFromClass.ToClass();
        classFromStructMethod.Should().NotBeNull();
        classFromStructMethod!.Value.Should().Be(rncStructFromClass.Value);

        Rnc classFromFactory = Rnc.FromStruct(rncStructFromClass);
        classFromFactory.Value.Should().Be(rncStructFromClass.Value);

        // Null handling
        RncStruct nullClassConverted = RncStruct.FromClass(null);
        nullClassConverted.IsEmpty.Should().BeTrue();
        nullClassConverted.IsInitialized.Should().BeFalse();

        default(RncStruct).ToClass().Should().BeNull();
    }

    [Fact]
    public void TryParse_And_Unsafe_BehaveExpectedly()
    {
        bool success = RncStruct.TryParse("131880738", out var parsed);
        success.Should().BeTrue();
        parsed.Value.Should().Be("131880738");

        bool failure = RncStruct.TryParse("131880739", out var badParsed);
        failure.Should().BeFalse();
        badParsed.IsEmpty.Should().BeTrue();

        var unsafeStruct = RncStruct.Unsafe("1-31-88073-8");
        unsafeStruct.Value.Should().Be("131880738");
    }

    [Fact]
    public void RelationalAndEqualityOperators_WorkCorrectly()
    {
        var a = RncStruct.Create("101000015").Value;
        var b = RncStruct.Create("131880738").Value;
        var aSame = RncStruct.Create("1-01-00001-5").Value;

        (a == aSame).Should().BeTrue();
        (a != b).Should().BeTrue();
        (a < b).Should().BeTrue();
        (a <= b).Should().BeTrue();
        (b > a).Should().BeTrue();
        (b >= a).Should().BeTrue();
        (a.CompareTo(b)).Should().BeNegative();
    }

    [Fact]
    public void Implements_IValueObject_MarkerInterface()
    {
        typeof(IValueObject).IsAssignableFrom(typeof(RncStruct)).Should().BeTrue();
        var rnc = RncStruct.Create("131880738").Value;
        IValueObject valueObject = rnc;
        valueObject.Should().NotBeNull();
        ((object)rnc is IValueObject).Should().BeTrue();
    }

    [Fact]
    public void Constructor_PublicHydration_SetsUnderlyingValueWithoutCheckDigitVerification()
    {
        var rnc = new RncStruct("131880738");
        rnc.Value.Should().Be("131880738");
        rnc.IsInitialized.Should().BeTrue();
        rnc.HasValue.Should().BeTrue();
        rnc.IsEmpty.Should().BeFalse();
        rnc.IsRnc.Should().BeTrue();

        var empty = new RncStruct(string.Empty);
        empty.Value.Should().Be(string.Empty);
        empty.IsEmpty.Should().BeTrue();
        empty.IsInitialized.Should().BeFalse();
    }

    [Theory]
    [InlineData(" 401-50001-1 ", "401500011", true, false)]
    [InlineData(" 001-0123456-7 ", "00101234567", false, true)]
    [InlineData("123456789", "123456789", true, false)]
    public void CreateFormatOnly_And_CreateWithCheckDigitDisabled_NormalizesAndSucceeds(
        string input, string expectedDigits, bool expectedIsRnc, bool expectedIsCedula)
    {
        // 1. CreateFormatOnly
        var result1 = RncStruct.CreateFormatOnly(input);
        result1.IsSuccess.Should().BeTrue();
        result1.Value.Value.Should().Be(expectedDigits);
        result1.Value.IsRnc.Should().Be(expectedIsRnc);
        result1.Value.IsCedula.Should().Be(expectedIsCedula);

        // 2. Create with validateCheckDigit: false
        var result2 = RncStruct.Create(input, validateCheckDigit: false);
        result2.IsSuccess.Should().BeTrue();
        result2.Value.Value.Should().Be(expectedDigits);
        result2.Value.IsRnc.Should().Be(expectedIsRnc);
        result2.Value.IsCedula.Should().Be(expectedIsCedula);

        // 3. Create with validateCheckDigit: true fails for mathematically invalid check digits
        var resultStrict = RncStruct.Create(input, validateCheckDigit: true);
        resultStrict.IsFailure.Should().BeTrue();
        resultStrict.Error.Code.Should().Be("Rnc.InvalidCheckDigit");
    }

    #region Ported ClearFunds RncTests (10 Test Cases)

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void PortedClearFunds_Create_WhenNullOrWhitespace_ShouldReturnFailure(string? input)
    {
        var result = RncStruct.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.Required");
    }

    [Theory]
    [InlineData("12345678")]
    [InlineData("1234567890")]
    [InlineData("123456789012")]
    public void PortedClearFunds_Create_WhenInvalidFormat_ShouldReturnFailure(string invalidRnc)
    {
        var result = RncStruct.Create(invalidRnc);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.InvalidLength");
    }

    [Fact]
    public void PortedClearFunds_Create_WhenNonAsciiDigits_ShouldReturnInvalidCharacters()
    {
        var result = RncStruct.Create("ABC123456");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.InvalidCharacters");
    }

    [Fact]
    public void PortedClearFunds_Create_WhenValid9DigitRncWithHyphens_ShouldNormalizeAndIdentifyAsRnc()
    {
        var result = RncStruct.CreateFormatOnly(" 401-50001-1 ");

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("401500011");
        result.Value.ToString().Should().Be("401500011");
        result.Value.IsRnc.Should().BeTrue();
        result.Value.IsCedula.Should().Be(false);
    }

    [Fact]
    public void PortedClearFunds_Create_WhenValid11DigitCedulaWithHyphens_ShouldNormalizeAndIdentifyAsCedula()
    {
        var result = RncStruct.CreateFormatOnly(" 001-0123456-7 ");

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("00101234567");
        result.Value.ToString().Should().Be("00101234567");
        result.Value.IsCedula.Should().Be(true);
        result.Value.IsRnc.Should().Be(false);
    }

    [Fact]
    public void PortedClearFunds_Equality_AndGetHashCode_ShouldFollowRecordStructSemantics()
    {
        var rnc1 = RncStruct.CreateFormatOnly("401500011").Value;
        var rnc2 = RncStruct.CreateFormatOnly("401-50001-1").Value;
        var rnc3 = RncStruct.CreateFormatOnly("00101234567").Value;

        rnc1.Should().Be(rnc2);
        (rnc1 == rnc2).Should().BeTrue();
        (rnc1 != rnc3).Should().BeTrue();
        rnc1.Equals((object)rnc2).Should().BeTrue();
        rnc1.Equals("not rnc").Should().BeFalse();
        rnc1.GetHashCode().Should().Be(rnc2.GetHashCode());
    }

    #endregion
}
