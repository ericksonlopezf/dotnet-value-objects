// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using AwesomeAssertions;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Fiscal.Mexico;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Mexico.UnitTests;

public sealed class IdCcpTests
{
    private const string SourceUuidStr = "a3bb189e-8bf9-4888-9912-ace4e6543002";
    private const string ExpectedIdCcpStr = "CCCB189E-8BF9-4888-9912-ACE4E6543002";
    private const string ValidIdCcpStr = "CCCeafcc-de9d-46bd-a2fc-1b2e4727d1e5";
    private static readonly Guid SourceGuid = Guid.Parse(SourceUuidStr);

    [Fact]
    public void Create_And_FromUuid_ReplacesFirst3HexCharsWithCCC_Yielding36Chars()
    {
        var uuid = FiscalUuid.Create(SourceGuid).Value;
        var result = IdCcp.Create(uuid);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeAssignableTo<IValueObject<IdCcp>>();
        result.Value.Formatted.Length.Should().Be(36);
        result.Value.Formatted.Should().Be(ExpectedIdCcpStr);
        result.Value.ToString().Should().Be(ExpectedIdCcpStr);
        result.Value.Uuid.Formatted.Should().Be(ExpectedIdCcpStr);

        var fromUuid = IdCcp.FromUuid(uuid);
        fromUuid.Should().Be(result.Value);
        fromUuid.ToString().Should().Be(ExpectedIdCcpStr);
    }

    [Fact]
    public void Create_And_FromUuid_RejectUninitializedFiscalUuid()
    {
        var createRes = IdCcp.Create(default(FiscalUuid));
        createRes.IsFailure.Should().BeTrue();
        createRes.Error.Code.Should().Be("IdCcp.Empty");

        Action fromDefault = () => IdCcp.FromUuid(default);
        fromDefault.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("CCCeafcc-de9d-46bd-a2fc-1b2e4727d1e5")]
    [InlineData("ccceafcc-de9d-46bd-a2fc-1b2e4727d1e5")]
    [InlineData("  CCCeafcc-de9d-46bd-a2fc-1b2e4727d1e5  ")]
    public void Create_FromValid36CharString_Succeeds(string input)
    {
        var result = IdCcp.Create(input);

        result.IsSuccess.Should().BeTrue();
        result.Value.Formatted.Length.Should().Be(36);
        result.Value.Formatted.Should().Be("CCCEAFCC-DE9D-46BD-A2FC-1B2E4727D1E5");
    }

    [Theory]
    [InlineData("CCCa3bb189e-8bf9-4888-9912-ace4e6543002")] // 39 (legacy buggy format)
    [InlineData("CCCeafcc-de9d-46bd-a2fc-1b2e4727d1e")]     // 35
    [InlineData("CCCeafcc-de9d-46bd-a2fc-1b2e4727d1e55")]   // 37
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_InvalidLength_ReturnsError(string? input)
    {
        var result = IdCcp.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("IdCcp.InvalidLength");
    }

    [Fact]
    public void Create_OversizedLohInput_ReturnsInvalidLength()
    {
        var result = IdCcp.Create(new string('C', 200));
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("IdCcp.InvalidLength");
    }

    [Theory]
    [InlineData("ABCeafcc-de9d-46bd-a2fc-1b2e4727d1e5")]
    [InlineData("123eafcc-de9d-46bd-a2fc-1b2e4727d1e5")]
    public void Create_InvalidPrefix_ReturnsError(string input)
    {
        var result = IdCcp.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("IdCcp.InvalidPrefix");
    }

    [Theory]
    [InlineData("CCCzzzzz-zzzz-zzzz-zzzz-zzzzzzzzzzzz")]
    [InlineData("CCC    0123456789abcdef0123456789abc")]
    [InlineData("CCCeafccde9d46bda2fc1b2e4727d1e5----")]
    public void Create_InvalidUuidFormat_ReturnsOwnInvalidFormatError(string input)
    {
        var result = IdCcp.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("IdCcp.InvalidFormat");
    }

    [Fact]
    public void IdCcp_DefaultState_ComparisonOperatorsAndNonGenericComparable()
    {
        var id1 = IdCcp.Create("CCC00000-0000-0000-0000-000000000001").Value;
        var id2 = IdCcp.Create("CCC00000-0000-0000-0000-000000000002").Value;
        var id1Clone = IdCcp.Create("ccc00000-0000-0000-0000-000000000001").Value;
        IdCcp def = default;

        (id1 < id2).Should().BeTrue();
        (id1 <= id2).Should().BeTrue();
        (id2 > id1).Should().BeTrue();
        (id2 >= id1).Should().BeTrue();

        (id1 < id1Clone).Should().BeFalse();
        (id1 > id1Clone).Should().BeFalse();
        (id1 <= id1Clone).Should().BeTrue();
        (id1 >= id1Clone).Should().BeTrue();
        id1.CompareTo(id2).Should().BeNegative();
        id2.CompareTo(id1).Should().BePositive();
        id1.CompareTo(id1Clone).Should().Be(0);

        def.CompareTo(default).Should().Be(0);
        def.CompareTo(id1).Should().BeNegative();
        id1.CompareTo(def).Should().BePositive();

        ((IComparable)id1).CompareTo(null).Should().Be(1);
        ((IComparable)id1).CompareTo(id2).Should().BeNegative();
        Action wrongType = () => ((IComparable)id1).CompareTo(123);
        wrongType.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void IdCcp_DefaultState_ParseAndTryParse()
    {
        string expected = ValidIdCcpStr.ToUpperInvariant();
        var parsed1 = IdCcp.Parse(ValidIdCcpStr, CultureInfo.InvariantCulture);
        parsed1.Formatted.Should().Be(expected);

        var parsed2 = IdCcp.Parse(ValidIdCcpStr.AsSpan(), CultureInfo.InvariantCulture);
        parsed2.Formatted.Should().Be(expected);

        IdCcp.TryParse(ValidIdCcpStr, null, out var tryRes1).Should().BeTrue();
        tryRes1.Formatted.Should().Be(expected);

        IdCcp.TryParse(ValidIdCcpStr.AsSpan(), null, out var tryRes2).Should().BeTrue();
        tryRes2.Formatted.Should().Be(expected);

        Action nullParse = () => IdCcp.Parse(null!, CultureInfo.InvariantCulture);
        nullParse.Should().Throw<ArgumentNullException>();

        Action invalidParseStr = () => IdCcp.Parse("secret-invalid", CultureInfo.InvariantCulture);
        invalidParseStr.Should().Throw<FormatException>()
            .Which.Message.Should().NotContain("secret-invalid");

        Action invalidParseSpan = () => IdCcp.Parse("secret-invalid".AsSpan(), CultureInfo.InvariantCulture);
        invalidParseSpan.Should().Throw<FormatException>()
            .Which.Message.Should().NotContain("secret-invalid");

        IdCcp.TryParse("invalid", null, out var tryFail1).Should().BeFalse();
        tryFail1.Should().Be(default(IdCcp));

        IdCcp.TryParse((string?)null, null, out var tryFailNull).Should().BeFalse();
        tryFailNull.Should().Be(default(IdCcp));

        IdCcp.TryParse("invalid".AsSpan(), null, out var tryFail2).Should().BeFalse();
        tryFail2.Should().Be(default(IdCcp));
    }

    [Fact]
    public void IdCcp_DefaultStruct_ExposesIsInitializedSafely()
    {
        IdCcp defaultIdCcp = default;
        defaultIdCcp.IsInitialized.Should().BeFalse();
        defaultIdCcp.Formatted.Should().Be(string.Empty);
        defaultIdCcp.ToString().Should().Be(string.Empty);

        var initialized = IdCcp.Create(ValidIdCcpStr).Value;
        initialized.IsInitialized.Should().BeTrue();
    }
}
