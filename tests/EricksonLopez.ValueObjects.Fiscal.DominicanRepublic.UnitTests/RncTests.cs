// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;
using EricksonLopez.ValueObjects.UnitTests;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.UnitTests;

public sealed class RncTests
{
    [Fact]
    public void Create_ValidFormattedRnc_StripsFormattingAndSucceeds()
    {
        var result = Rnc.Create("1-31-88073-8");

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("131880738");
        result.Value.Formatted.Should().Be("1-31-88073-8");
    }

    [Fact]
    public void Create_InvalidCheckDigit_ReturnsValidationFailure()
    {
        var result = Rnc.Create("1-31-88073-9");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.InvalidCheckDigit");
        result.Error.Description.Should().Contain("invalid DGII Modulo 11 check digit");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_NullOrWhitespace_ReturnsRequiredError(string? invalid)
    {
        var result = Rnc.Create(invalid);
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.Required");
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("1-31-88073-88")]
    public void Create_InvalidLength_ReturnsValidationFailure(string invalid)
    {
        var result = Rnc.Create(invalid);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.InvalidLength");
        result.Error.Description.Should().Be("RNC/Cédula must contain exactly 9 or 11 numeric digits.");
    }

    [Fact]
    public void Create_ValidFormattedCedula_StripsFormattingAndSucceeds()
    {
        var result = Rnc.Create("001-1234567-3");

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("00112345673");
        result.Value.Formatted.Should().Be("001-1234567-3");
        result.Value.IsCedula.Should().BeTrue();
        result.Value.IsRnc.Should().BeFalse();
        result.Value.IsPhysicalPerson.Should().BeTrue();
        result.Value.IsLegalEntity.Should().BeFalse();
    }

    [Fact]
    public void Create_ValidForeignerSeries402Cedula_Succeeds()
    {
        var result = Rnc.Create("40200000004");

        result.IsSuccess.Should().BeTrue();
        result.Value.IsCedula.Should().BeTrue();
        result.Value.Formatted.Should().Be("402-0000000-4");
    }

    [Fact]
    public void Create_ValidCedula_CheckPropertiesMatchTaxpayerClassifications()
    {
        var rnc = Rnc.Create("1-31-88073-8").Value;
        rnc.IsRnc.Should().BeTrue();
        rnc.IsCedula.Should().BeFalse();
        rnc.IsLegalEntity.Should().BeTrue();
        rnc.IsPhysicalPerson.Should().BeFalse();

        var cedula = Rnc.Create("001-0000000-9").Value;
        cedula.IsCedula.Should().BeTrue();
        cedula.IsRnc.Should().BeFalse();
        cedula.IsPhysicalPerson.Should().BeTrue();
        cedula.IsLegalEntity.Should().BeFalse();
    }

    [Theory]
    [InlineData("00000000018")] // Series 000 invalid
    [InlineData("15600000002")] // Series 156 out of 001..155 range
    [InlineData("99900000000")] // Series 999 invalid
    public void Create_Cedula_InvalidJceSeries_ReturnsCheckDigitError(string invalidSeries)
    {
        var result = Rnc.Create(invalidSeries);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.InvalidCheckDigit");
        result.Error.Description.Should().Contain("invalid JCE series");
    }

    [Theory]
    [InlineData("00100000001")] // Wrong check digit (should be 9)
    [InlineData("40200000008")] // Wrong check digit (should be 4)
    public void Create_Cedula_InvalidLuhnCheckDigit_ReturnsCheckDigitError(string corruptedCedula)
    {
        var result = Rnc.Create(corruptedCedula);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.InvalidCheckDigit");
        result.Error.Description.Should().Contain("invalid Modulo 10 check digit");
    }

    [Theory]
    [InlineData("000000000")]
    [InlineData("111111111")]
    [InlineData("999999999")]
    [InlineData("00000000000")]
    [InlineData("11111111111")]
    public void Create_UniformRepeatedDigits_ReturnsInvalidPatternError(string repeated)
    {
        var result = Rnc.Create(repeated);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.InvalidPattern");
        result.Error.Description.Should().Contain("repeated identical digits");
    }

    [Theory]
    [InlineData("10101010")]     // 8 digits
    [InlineData("1010101010")]   // 10 digits
    [InlineData("101010101010")] // 12 digits
    public void Create_LengthBoundaries_ReturnsInvalidLengthError(string badLength)
    {
        var result = Rnc.Create(badLength);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.InvalidLength");
    }

    [Fact]
    public void TryCreate_And_Hydrate_ProvideFullCompatibility()
    {
        var tryRnc = Rnc.TryCreate("1-31-88073-8");
        tryRnc.IsSuccess.Should().BeTrue();
        tryRnc.Value.Value.Should().Be("131880738");

        var tryCedula = Rnc.TryCreate("001-1234567-3");
        tryCedula.IsSuccess.Should().BeTrue();
        tryCedula.Value.Value.Should().Be("00112345673");

        var hydratedRnc = Rnc.Hydrate("1-31-88073-8");
        hydratedRnc.Value.Should().Be("131880738");

        var hydratedCedula = Rnc.Hydrate("001-1234567-3");
        hydratedCedula.Value.Should().Be("00112345673");
    }

    [Fact]
    public void Rnc_Equality_AndToString()
    {
        var a = Rnc.Create("1-31-88073-8").Value;
        var b = Rnc.Create("131880738").Value;
        var c = Rnc.Create("101000015").Value;

        (a == b).Should().BeTrue();
        (a != c).Should().BeTrue();
        a.ToString().Should().Be("131880738");
    }

    [Fact]
    public void Create_HugePayload_DoesNotCauseStackOverflow_AndReturnsValidationFailure()
    {
        string hugeString = new string('1', 500_000);
        var result = Rnc.Create(hugeString);
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.InvalidLength");
    }
}




