// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;
using EricksonLopez.ValueObjects.UnitTests;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.UnitTests;

public sealed class SecurityCodeTests
{
    [Fact]
    public void Create_6Alphanumeric_Succeeds()
    {
        var result = SecurityCode.Create("aB39Zq");

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("aB39Zq");
        result.Value.ToString().Should().Be("aB39Zq");
        result.Value.IsEmpty.Should().BeFalse();
        default(SecurityCode).IsEmpty.Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_NullOrWhitespace_ReturnsRequiredError(string? invalid)
    {
        var result = SecurityCode.Create(invalid);
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("SecurityCode.Required");
    }

    [Fact]
    public void Create_InvalidLength_Fails()
    {
        SecurityCode.Create("12345").Error.Code.Should().Be("SecurityCode.TooShort");
        SecurityCode.Create("1234567").Error.Code.Should().Be("SecurityCode.TooLong");
    }

    [Theory]
    [InlineData("123456")]
    [InlineData("ABCDEF")]
    [InlineData("abcdef")]
    [InlineData("aB39Zq")]
    [InlineData("  aB39Zq  ")]
    [InlineData("a+B/9=")]
    [InlineData("+/=A1z")]
    [InlineData("9/8+7=")]
    public void Create_ValidBase64Patterns_Succeeds(string input)
    {
        var result = SecurityCode.Create(input);
        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be(input.Trim());
    }

    [Fact]
    public void FromSignatureValue_ExtractsFirstSixBase64CharsIgnoringXmlWhitespace()
    {
        ReadOnlySpan<char> xmlSig = " \r\n\t +/9aBcXYZ1234567890== \r\n ".AsSpan();
        var result = SecurityCode.FromSignatureValue(xmlSig);

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("+/9aBc");
    }

    [Fact]
    public void FromSignatureValue_RejectsShortOrCorruptedSignatures()
    {
        SecurityCode.FromSignatureValue("  ").Error.Code.Should().Be("SecurityCode.SignatureEmpty");
        SecurityCode.FromSignatureValue("abc+").Error.Code.Should().Be("SecurityCode.InsufficientChars");
        SecurityCode.FromSignatureValue("abcde$fghij").Error.Code.Should().Be("SecurityCode.InvalidFormat");
    }

    [Theory]
    [InlineData("ABCDE#")]
    [InlineData("AB CDE")]
    [InlineData("ABCDEá")]
    [InlineData("12345!")]
    [InlineData("$$$$$$")]
    [InlineData("AB_CD-")]
    public void Create_InvalidCharacters_FailsWithInvalidFormat(string input)
    {
        var result = SecurityCode.Create(input);
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("SecurityCode.InvalidFormat");
        result.Error.Description.Should().Be("Security code must be exactly 6 valid Base64 characters [A-Za-z0-9+/=].");
    }

    [Fact]
    public void SecurityCode_Equality_AndSpanParsable_EvaluatesCorrectly()
    {
        var a = SecurityCode.Create("AB+2/=").Value;
        var b = SecurityCode.Parse("  AB+2/=  ".AsSpan(), null);
        var c = SecurityCode.Create("ZZ99XX").Value;

        (a == b).Should().BeTrue();
        (a != c).Should().BeTrue();
        SecurityCode.TryParse("bad!".AsSpan(), null, out _).Should().BeFalse();
    }
}
