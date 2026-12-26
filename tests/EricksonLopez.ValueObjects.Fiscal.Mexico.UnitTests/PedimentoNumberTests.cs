// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using AwesomeAssertions;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Fiscal.Mexico;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Mexico.UnitTests;

public sealed class PedimentoNumberTests
{
    [Theory]
    [InlineData("244739990001234", "24", "47", "3999", "0001234")]
    [InlineData("24 47 3999 0001234", "24", "47", "3999", "0001234")]
    [InlineData("24  47  3999  0001234", "24", "47", "3999", "0001234")]
    [InlineData("  244739990001234  ", "24", "47", "3999", "0001234")]
    public void Create_ValidPedimento_ExtractsComponents(
        string input,
        string expectedYear,
        string expectedCustoms,
        string expectedPatent,
        string expectedSequential)
    {
        var result = PedimentoNumber.Create(input);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeAssignableTo<IValueObject<PedimentoNumber>>();
        result.Value.Digits.Should().Be("244739990001234");
        result.Value.Year.Should().Be(expectedYear);
        result.Value.CustomsOffice.Should().Be(expectedCustoms);
        result.Value.Patent.Should().Be(expectedPatent);
        result.Value.Sequential.Should().Be(expectedSequential);
        result.Value.Formatted.Should().Be("24  47  3999  0001234");
        result.Value.ToString().Should().Be("24  47  3999  0001234");
    }

    [Theory]
    [InlineData("24473999000123")]    // 14
    [InlineData("2447399900012345")]  // 16
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_InvalidLength_ReturnsError(string? input)
    {
        var result = PedimentoNumber.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("PedimentoNumber.InvalidLength");
    }

    [Fact]
    public void Create_OversizedInputs_ReturnInvalidLength()
    {
        PedimentoNumber.Create(new string('1', 200)).Error.Code.Should().Be("PedimentoNumber.InvalidLength");
        PedimentoNumber.Create(new string('1', 35)).Error.Code.Should().Be("PedimentoNumber.InvalidLength");
    }

    [Theory]
    [InlineData("24473999000123A")]
    [InlineData("24-47-3999-0001234")]
    [InlineData("24#47#3999#0001234")]
    [InlineData("24\t47\t3999\t0001234")]
    [InlineData("١٥٢٤٣٧٢١٧٠٠٠٠٠١")]
    [InlineData("１５٢٤٣７٢１７０００００１")]
    public void Create_InvalidCharacters_ReturnsError(string input)
    {
        var result = PedimentoNumber.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("PedimentoNumber.InvalidCharacters");
    }

    [Theory]
    [InlineData("2 44739990001234")]
    [InlineData("24   47  3999  0001234")]
    public void Create_MisplacedSpaces_ReturnsInvalidFormat(string input)
    {
        var result = PedimentoNumber.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("PedimentoNumber.InvalidFormat");
    }

    [Theory]
    [InlineData("240039990001234", "PedimentoNumber.InvalidCustomsOffice")]
    [InlineData("244700000001234", "PedimentoNumber.InvalidPatent")]
    [InlineData("244739990000000", "PedimentoNumber.InvalidSequential")]
    [InlineData("000000000000000", "PedimentoNumber.InvalidCustomsOffice")]
    public void Create_ZeroSubcomponents_RejectedByAnexo22(string input, string expectedCode)
    {
        var result = PedimentoNumber.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(expectedCode);
    }

    [Fact]
    public void PedimentoNumber_DefaultState_ComparisonOperatorsAndNonGenericComparable()
    {
        var p1 = PedimentoNumber.Create("234739990001234").Value;
        var p2 = PedimentoNumber.Create("244739990001234").Value;
        var p1Clone = PedimentoNumber.Create("23  47  3999  0001234").Value;
        PedimentoNumber def = default;

        def.IsInitialized.Should().BeFalse();
        def.Digits.Should().Be(string.Empty);
        def.Year.Should().Be(string.Empty);
        def.CustomsOffice.Should().Be(string.Empty);
        def.Patent.Should().Be(string.Empty);
        def.Sequential.Should().Be(string.Empty);
        def.Formatted.Should().Be(string.Empty);
        def.ToString().Should().Be(string.Empty);

        (p1 < p2).Should().BeTrue();
        (p1 <= p2).Should().BeTrue();
        (p2 > p1).Should().BeTrue();
        (p2 >= p1).Should().BeTrue();

        (p1 < p1Clone).Should().BeFalse();
        (p1 > p1Clone).Should().BeFalse();
        (p1 <= p1Clone).Should().BeTrue();
        (p1 >= p1Clone).Should().BeTrue();
        p1.CompareTo(p2).Should().BeNegative();
        p2.CompareTo(p1).Should().BePositive();
        p1.CompareTo(p1Clone).Should().Be(0);

        def.CompareTo(default).Should().Be(0);
        def.CompareTo(p1).Should().BeNegative();
        p1.CompareTo(def).Should().BePositive();

        ((IComparable)p1).CompareTo(null).Should().Be(1);
        ((IComparable)p1).CompareTo(p2).Should().BeNegative();
        Action wrongType = () => ((IComparable)p1).CompareTo(42);
        wrongType.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void PedimentoNumber_DefaultState_ParseAndTryParse()
    {
        var validStr = "244739990001234";
        var parsed1 = PedimentoNumber.Parse(validStr, CultureInfo.InvariantCulture);
        parsed1.Digits.Should().Be(validStr);

        var parsed2 = PedimentoNumber.Parse(parsed1.ToString().AsSpan(), CultureInfo.InvariantCulture);
        parsed2.Digits.Should().Be(validStr);

        PedimentoNumber.TryParse(validStr, null, out var tryRes1).Should().BeTrue();
        tryRes1.Digits.Should().Be(validStr);

        PedimentoNumber.TryParse(validStr.AsSpan(), null, out var tryRes2).Should().BeTrue();
        tryRes2.Digits.Should().Be(validStr);

        Action nullParse = () => PedimentoNumber.Parse(null!, CultureInfo.InvariantCulture);
        nullParse.Should().Throw<ArgumentNullException>();

        Action invalidParseStr = () => PedimentoNumber.Parse("secret-pedimento", CultureInfo.InvariantCulture);
        invalidParseStr.Should().Throw<FormatException>()
            .Which.Message.Should().NotContain("secret-pedimento");

        Action invalidParseSpan = () => PedimentoNumber.Parse("secret-pedimento".AsSpan(), CultureInfo.InvariantCulture);
        invalidParseSpan.Should().Throw<FormatException>()
            .Which.Message.Should().NotContain("secret-pedimento");

        PedimentoNumber.TryParse("invalid", null, out var tryFail1).Should().BeFalse();
        tryFail1.Should().Be(default(PedimentoNumber));

        PedimentoNumber.TryParse((string?)null, null, out var tryFailNull).Should().BeFalse();
        tryFailNull.Should().Be(default(PedimentoNumber));

        PedimentoNumber.TryParse("invalid".AsSpan(), null, out var tryFail2).Should().BeFalse();
        tryFail2.Should().Be(default(PedimentoNumber));
    }
}
