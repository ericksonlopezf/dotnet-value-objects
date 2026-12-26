// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using AwesomeAssertions;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.UnitTests;

/// <summary>
/// Empirical adversarial stress tests for Feature F01:
/// Dominican Republic Fiscal Cédula validation, series verification, Luhn algorithm,
/// repeated dummy digits, discriminator properties, and format normalization.
/// </summary>
public sealed class AdversarialEmpiricalRncTests
{
    private static int CalculateCedulaCheckDigit(string tenDigits)
    {
        ReadOnlySpan<int> weights = [1, 2, 1, 2, 1, 2, 1, 2, 1, 2];
        int sum = 0;
        for (int i = 0; i < 10; i++)
        {
            int product = (tenDigits[i] - '0') * weights[i];
            sum += (product / 10) + (product % 10);
        }

        int remainder = sum % 10;
        return (10 - remainder) % 10;
    }

    private static string BuildValidCedula(string series3Digits, string sequence7Digits)
    {
        var first10 = series3Digits + sequence7Digits;
        int checkDigit = CalculateCedulaCheckDigit(first10);
        return first10 + checkDigit;
    }

    [Theory]
    [InlineData("001", "1234567")] // Distrito Nacional
    [InlineData("001", "0000000")] // Distrito Nacional zero sequence
    [InlineData("031", "0000001")] // Santiago
    [InlineData("031", "1234567")] // Santiago sequence
    [InlineData("047", "0000001")] // La Vega
    [InlineData("047", "9876543")] // La Vega high sequence
    [InlineData("155", "0000001")] // Upper boundary series 155
    [InlineData("155", "7654321")] // Upper boundary series 155
    [InlineData("402", "0000000")] // Foreigners / Diaspora series 402
    [InlineData("402", "1234567")] // Foreigners / Diaspora series 402
    public void Create_ValidCedulas_AcrossSpecifiedJceSeries_Succeeds(string series, string sequence)
    {
        string rawCedula = BuildValidCedula(series, sequence);

        var result = Rnc.Create(rawCedula);

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be(rawCedula);
        result.Value.IsCedula.Should().BeTrue();
        result.Value.IsRnc.Should().BeFalse();
        result.Value.IsPhysicalPerson.Should().BeTrue();
        result.Value.IsLegalEntity.Should().BeFalse();
        result.Value.Formatted.Should().Be($"{series}-{sequence}-{rawCedula[^1]}");
    }

    [Theory]
    [InlineData("000", "0000001")] // Series 000 is invalid
    [InlineData("000", "1234567")] // Series 000 is invalid
    [InlineData("156", "0000001")] // Series 156 (immediate upper boundary violation)
    [InlineData("156", "1234567")] // Series 156
    [InlineData("200", "1234567")] // Series 200 out of range
    [InlineData("401", "1234567")] // Series 401 out of range
    [InlineData("403", "1234567")] // Series 403 out of range
    [InlineData("999", "0000001")] // Series 999 is invalid
    [InlineData("999", "1234567")] // Series 999 is invalid
    public void Create_InvalidJceSeries_ReturnsInvalidCheckDigitFailure(string series, string sequence)
    {
        // Even with mathematically valid Modulo 10 check digit, JCE series must be rejected
        string cedulaWithValidLuhn = BuildValidCedula(series, sequence);

        var result = Rnc.Create(cedulaWithValidLuhn);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.InvalidCheckDigit");
        result.Error.Description.Should().Contain("invalid JCE series");
    }

    [Theory]
    [InlineData("001", "1234567")]
    [InlineData("031", "0000001")]
    [InlineData("047", "0000001")]
    [InlineData("155", "0000001")]
    [InlineData("402", "0000000")]
    public void Create_InvalidCheckDigit_LuhnFailure_ReturnsInvalidCheckDigitFailure(string series, string sequence)
    {
        string validCedula = BuildValidCedula(series, sequence);
        int correctCheckDigit = validCedula[^1] - '0';
        int corruptedCheckDigit = (correctCheckDigit + 1) % 10;
        string corruptedCedula = validCedula[..10] + corruptedCheckDigit;

        var result = Rnc.Create(corruptedCedula);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.InvalidCheckDigit");
        result.Error.Description.Should().Contain("invalid Modulo 10 check digit");
    }

    [Theory]
    [InlineData("00000000000")]
    [InlineData("11111111111")]
    [InlineData("22222222222")]
    [InlineData("33333333333")]
    [InlineData("44444444444")]
    [InlineData("55555555555")]
    [InlineData("66666666666")]
    [InlineData("77777777777")]
    [InlineData("88888888888")]
    [InlineData("99999999999")]
    public void Create_11DigitRepeatedDummyDigits_ReturnsInvalidPatternFailure(string dummyCedula)
    {
        var result = Rnc.Create(dummyCedula);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.InvalidPattern");
        result.Error.Description.Should().Contain("repeated identical digits");
    }

    [Theory]
    [InlineData("000000000")]
    [InlineData("111111111")]
    [InlineData("222222222")]
    [InlineData("333333333")]
    [InlineData("444444444")]
    [InlineData("555555555")]
    [InlineData("666666666")]
    [InlineData("777777777")]
    [InlineData("888888888")]
    [InlineData("999999999")]
    public void Create_9DigitRepeatedDummyDigits_ReturnsInvalidPatternFailure(string dummyRnc)
    {
        var result = Rnc.Create(dummyRnc);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.InvalidPattern");
        result.Error.Description.Should().Contain("repeated identical digits");
    }

    [Fact]
    public void Discriminators_9DigitRncVs11DigitCedula_VerifyAllDiscriminatorProperties()
    {
        // 9-digit RNC (Corporate legal entity)
        var corporateResult = Rnc.Create("1-31-88073-8");
        corporateResult.IsSuccess.Should().BeTrue();
        var corporate = corporateResult.Value;

        corporate.IsRnc.Should().BeTrue();
        corporate.IsCedula.Should().BeFalse();
        corporate.IsLegalEntity.Should().BeTrue();
        corporate.IsPhysicalPerson.Should().BeFalse();
        corporate.Value.Should().Be("131880738");
        corporate.Formatted.Should().Be("1-31-88073-8");

        // 11-digit Cédula (Physical person)
        var personalResult = Rnc.Create("001-1234567-3");
        personalResult.IsSuccess.Should().BeTrue();
        var personal = personalResult.Value;

        personal.IsRnc.Should().BeFalse();
        personal.IsCedula.Should().BeTrue();
        personal.IsLegalEntity.Should().BeFalse();
        personal.IsPhysicalPerson.Should().BeTrue();
        personal.Value.Should().Be("00112345673");
        personal.Formatted.Should().Be("001-1234567-3");
    }

    [Theory]
    [InlineData("001-1234567-3")]
    [InlineData("00112345673")]
    [InlineData("  001-1234567-3  ")]
    [InlineData("001 1234567 3")]
    [InlineData(" 001 - 1234567 - 3 ")]
    [InlineData("\t001-1234567-3\r\n")]
    public void Create_WhitespaceAndHyphenTolerance_NormalizesCorrectly(string formattedInput)
    {
        var result = Rnc.Create(formattedInput);

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("00112345673");
        result.Value.Formatted.Should().Be("001-1234567-3");
        result.Value.IsCedula.Should().BeTrue();
    }

    [Theory]
    [InlineData("1-31-88073-8")]
    [InlineData("131880738")]
    [InlineData("  1-31-88073-8  ")]
    [InlineData("1 31 88073 8")]
    [InlineData(" 1 - 31 - 88073 - 8 ")]
    public void Create_RncWhitespaceAndHyphenTolerance_NormalizesCorrectly(string formattedInput)
    {
        var result = Rnc.Create(formattedInput);

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("131880738");
        result.Value.Formatted.Should().Be("1-31-88073-8");
        result.Value.IsRnc.Should().BeTrue();
    }

    [Theory]
    [InlineData("1")]
    [InlineData("12345678")]      // 8 digits
    [InlineData("1234567890")]    // 10 digits
    [InlineData("123456789012")]  // 12 digits
    public void Create_InvalidDigitCounts_ReturnsInvalidLengthFailure(string invalidCount)
    {
        var result = Rnc.Create(invalidCount);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.InvalidLength");
    }
}
