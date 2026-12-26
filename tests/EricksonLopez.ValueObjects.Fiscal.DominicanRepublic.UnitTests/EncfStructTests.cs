// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.UnitTests;

public sealed class EncfStructTests
{
    [Theory]
    [InlineData("E310000000001", "31", 1L)]
    [InlineData("E320000000042", "32", 42L)]
    [InlineData("E330000000100", "33", 100L)]
    [InlineData("E340000000001", "34", 1L)]
    [InlineData("E410000000005", "41", 5L)]
    [InlineData("E430000000010", "43", 10L)]
    [InlineData("E440000000020", "44", 20L)]
    [InlineData("E450000000001", "45", 1L)]
    [InlineData("E460000000002", "46", 2L)]
    [InlineData("E470000000003", "47", 3L)]
    public void Create_ValidEncf_AcrossAllDgiiTypes_Succeeds(string raw, string expectedType, long expectedSeq)
    {
        var result = EncfStruct.Create(raw);

        result.IsSuccess.Should().BeTrue();
        EncfStruct encf = result.Value;
        encf.Value.Should().Be(raw);
        encf.TypeCode.Should().Be(expectedType);
        encf.Sequence.Should().Be(expectedSeq);
        encf.Type.HasValue.Should().BeTrue();
        encf.Type!.Value.Code.Should().Be(expectedType);
        encf.IsEmpty.Should().BeFalse();
        encf.HasValue.Should().BeTrue();
        encf.IsInitialized.Should().BeTrue();
    }

    [Theory]
    [InlineData("e310000000001", "E310000000001")] // lowercase normalized to uppercase
    [InlineData("  E310000000001  ", "E310000000001")]
    public void Create_TrimsAndNormalizesCase(string input, string expected)
    {
        var result = EncfStruct.Create(input);

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_NullOrWhitespace_ReturnsRequiredError(string? invalid)
    {
        var result = EncfStruct.Create(invalid);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ElectronicNcf.Required");
    }

    [Theory]
    [InlineData("B0100000001")]       // Traditional NCF Series B (not E)
    [InlineData("E3100000001")]        // 11 characters instead of 13
    [InlineData("E31000000000001")]    // 14 characters
    [InlineData("E990000000001")]      // Invalid e-CF type 99
    [InlineData("E31000000000A")]      // Non-digit sequence
    public void Create_InvalidFormat_ReturnsFormatError(string invalid)
    {
        var result = EncfStruct.Create(invalid);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ElectronicNcf.InvalidFormat");
    }

    [Fact]
    public void Create_ZeroSequence_ReturnsSequenceError()
    {
        var result = EncfStruct.Create("E310000000000");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ElectronicNcf.InvalidSequence");
    }

    [Fact]
    public void Create_WithTypeAndSequence_Succeeds()
    {
        var ecfType = EcfType.ElectronicCreditFiscal;
        var result = EncfStruct.Create(ecfType, 42);

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("E310000000042");
        result.Value.Sequence.Should().Be(42);
        result.Value.TypeCode.Should().Be("31");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(10_000_000_000L)]
    public void Create_WithTypeAndSequence_OutOfRange_ReturnsError(long invalidSeq)
    {
        var ecfType = EcfType.ElectronicCreditFiscal;
        var result = EncfStruct.Create(ecfType, invalidSeq);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ElectronicNcf.SequenceOutOfRange");
    }

    [Fact]
    public void BidirectionalConversion_ElectronicNcfClass_And_EncfStruct_PreservesValuesViaMethods()
    {
        // 1. ElectronicNcf class -> EncfStruct
        var ncfClass = ElectronicNcf.Create("E310000000042").Value;
        EncfStruct structFromClass = EncfStruct.FromClass(ncfClass);
        structFromClass.Value.Should().Be(ncfClass.Value);

        EncfStruct structFromMethod = ncfClass.ToStruct();
        structFromMethod.Value.Should().Be(ncfClass.Value);

        // 2. EncfStruct -> ElectronicNcf class
        ElectronicNcf? classFromStruct = structFromClass.ToClass();
        classFromStruct.Should().NotBeNull();
        classFromStruct!.Value.Should().Be(structFromClass.Value);

        ElectronicNcf classFromFactory = ElectronicNcf.FromStruct(structFromClass);
        classFromFactory.Value.Should().Be(structFromClass.Value);

        // Null handling
        EncfStruct nullClassConverted = EncfStruct.FromClass(null);
        nullClassConverted.IsEmpty.Should().BeTrue();

        default(EncfStruct).ToClass().Should().BeNull();
    }

    [Fact]
    public void TryParse_And_Unsafe_BehaveExpectedly()
    {
        bool success = EncfStruct.TryParse("E310000000001", out var parsed);
        success.Should().BeTrue();
        parsed.Value.Should().Be("E310000000001");

        bool failure = EncfStruct.TryParse("invalid", out var badParsed);
        failure.Should().BeFalse();
        badParsed.IsEmpty.Should().BeTrue();

        var unsafeStruct = EncfStruct.Unsafe("e310000000001");
        unsafeStruct.Value.Should().Be("E310000000001");
    }

    [Fact]
    public void RelationalAndEqualityOperators_WorkCorrectly()
    {
        var a = EncfStruct.Create("E310000000001").Value;
        var b = EncfStruct.Create("E310000000002").Value;
        var aSame = EncfStruct.Create("E310000000001").Value;

        (a == aSame).Should().BeTrue();
        (a != b).Should().BeTrue();
        (a < b).Should().BeTrue();
        (a <= b).Should().BeTrue();
        (b > a).Should().BeTrue();
        (b >= a).Should().BeTrue();
    }
}
