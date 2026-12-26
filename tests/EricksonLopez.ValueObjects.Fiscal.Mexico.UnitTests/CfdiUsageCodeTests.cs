// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using AwesomeAssertions;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Fiscal.Mexico;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Mexico.UnitTests;

public sealed class CfdiUsageCodeTests
{
    [Theory]
    [InlineData("G01", "Adquisición de mercancías")]
    [InlineData("G02", "Devoluciones, descuentos o bonificaciones")]
    [InlineData("G03", "Gastos en general")]
    [InlineData("CP01", "Pagos")]
    [InlineData("CN01", "Nómina")]
    [InlineData("S01", "Sin efectos fiscales")]
    [InlineData("  G01  ", "Adquisición de mercancías")]
    public void Create_ValidOfficialCodes_ExtractsAllProperties(string input, string expectedDescription)
    {
        var result = CfdiUsageCode.Create(input);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeAssignableTo<IValueObject<CfdiUsageCode>>();
        result.Value.Code.Should().Be(input.Trim());
        result.Value.Description.Should().Be(expectedDescription);
        result.Value.ToString().Should().Be($"{input.Trim()} - {expectedDescription}");
    }

    [Fact]
    public void StaticFields_DefaultState_ExhaustiveVerification()
    {
        CfdiUsageCode.GoodsAcquisition.Code.Should().Be("G01");
        CfdiUsageCode.ReturnsDiscounts.Code.Should().Be("G02");
        CfdiUsageCode.GeneralExpenses.Code.Should().Be("G03");
        CfdiUsageCode.Payments.Code.Should().Be("CP01");
        CfdiUsageCode.Payroll.Code.Should().Be("CN01");
        CfdiUsageCode.WithoutTaxEffects.Code.Should().Be("S01");
    }

    [Theory]
    [InlineData("G0")]
    [InlineData("G0422")]
    [InlineData("---")]
    [InlineData("9999")]
    [InlineData("999")]
    [InlineData("XXX")]
    [InlineData("G00")]
    [InlineData("CP00")]
    [InlineData("G0A")]
    [InlineData("invalid")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_InvalidFormat_ReturnsError(string? input)
    {
        var result = CfdiUsageCode.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().StartWith("CfdiUsageCode.Invalid");
    }

    [Fact]
    public void Create_OversizedOrControlDescription_ReturnsError()
    {
        CfdiUsageCode.Create("I01 - " + new string('X', 200)).Error.Code.Should().Be("CfdiUsageCode.InvalidLength");
        CfdiUsageCode.Create("I01 - ").Error.Code.Should().Be("CfdiUsageCode.InvalidDescription");
        CfdiUsageCode.Create("I01 - Bad\0Desc").Error.Code.Should().Be("CfdiUsageCode.InvalidDescription");
        CfdiUsageCode.Create("I01 - Bad\uD800Desc").Error.Code.Should().Be("CfdiUsageCode.InvalidDescription");
    }

    [Theory]
    [InlineData("G04")]
    [InlineData("I01")]
    [InlineData("D04")]
    public void Create_UnknownButValidFormatCode_ReturnsDynamicCatalog_WithCodeBasedEquality(string input)
    {
        var bare = CfdiUsageCode.Create(input).Value;
        var withDesc = CfdiUsageCode.Create($"{input} - Custom Description").Value;

        bare.Code.Should().Be(input);
        bare.Description.Should().Be("CFDI Usage (Dynamic Catalog)");
        withDesc.Description.Should().Be("Custom Description");

        (bare == withDesc).Should().BeTrue();
        bare.Equals(withDesc).Should().BeTrue();
        bare.GetHashCode().Should().Be(withDesc.GetHashCode());
        bare.CompareTo(withDesc).Should().Be(0);
    }

    [Fact]
    public void CfdiUsageCode_DefaultState_ComparisonOperatorsAndNonGenericComparable()
    {
        var u1 = CfdiUsageCode.GoodsAcquisition;
        var u2 = CfdiUsageCode.GeneralExpenses;
        var u1Clone = CfdiUsageCode.Create("G01").Value;
        CfdiUsageCode def = default;

        (u1 < u2).Should().BeTrue();
        (u1 <= u2).Should().BeTrue();
        (u2 > u1).Should().BeTrue();
        (u2 >= u1).Should().BeTrue();

        (u1 < u1Clone).Should().BeFalse();
        (u1 > u1Clone).Should().BeFalse();
        (u1 <= u1Clone).Should().BeTrue();
        (u1 >= u1Clone).Should().BeTrue();
        u1.CompareTo(u2).Should().BeNegative();
        u2.CompareTo(u1).Should().BePositive();
        u1.CompareTo(u1Clone).Should().Be(0);

        def.CompareTo(default).Should().Be(0);
        def.Equals(default).Should().BeTrue();
        def.GetHashCode().Should().Be(0);
        def.CompareTo(u1).Should().BeNegative();
        u1.CompareTo(def).Should().BePositive();

        ((IComparable)u1).CompareTo(null).Should().Be(1);
        ((IComparable)u1).CompareTo(u2).Should().BeNegative();
        Action wrongType = () => ((IComparable)u1).CompareTo(123);
        wrongType.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void CfdiUsageCode_DefaultState_ParseAndTryParse()
    {
        var parsed1 = CfdiUsageCode.Parse("G01", CultureInfo.InvariantCulture);
        parsed1.Code.Should().Be("G01");

        var parsed2 = CfdiUsageCode.Parse("G01".AsSpan(), CultureInfo.InvariantCulture);
        parsed2.Code.Should().Be("G01");

        CfdiUsageCode.TryParse("G01", null, out var tryRes1).Should().BeTrue();
        tryRes1.Code.Should().Be("G01");

        CfdiUsageCode.TryParse("G01".AsSpan(), null, out var tryRes2).Should().BeTrue();
        tryRes2.Code.Should().Be("G01");

        Action nullParse = () => CfdiUsageCode.Parse(null!, CultureInfo.InvariantCulture);
        nullParse.Should().Throw<ArgumentNullException>();

        Action invalidParseStr = () => CfdiUsageCode.Parse("secret-usage", CultureInfo.InvariantCulture);
        invalidParseStr.Should().Throw<FormatException>()
            .Which.Message.Should().NotContain("secret-usage");

        Action invalidParseSpan = () => CfdiUsageCode.Parse("secret-usage".AsSpan(), CultureInfo.InvariantCulture);
        invalidParseSpan.Should().Throw<FormatException>()
            .Which.Message.Should().NotContain("secret-usage");

        CfdiUsageCode.TryParse("invalid", null, out var tryFail1).Should().BeFalse();
        tryFail1.Should().Be(default(CfdiUsageCode));

        CfdiUsageCode.TryParse((string?)null, null, out var tryFailNull).Should().BeFalse();
        tryFailNull.Should().Be(default(CfdiUsageCode));

        CfdiUsageCode.TryParse("invalid".AsSpan(), null, out var tryFail2).Should().BeFalse();
        tryFail2.Should().Be(default(CfdiUsageCode));
    }

    [Theory]
    [InlineData("g01", "G01")]
    [InlineData("g02", "G02")]
    [InlineData("g03", "G03")]
    [InlineData("cp01", "CP01")]
    [InlineData("cn01", "CN01")]
    [InlineData("s01", "S01")]
    [InlineData("g01 - Adquisición de mercancías", "G01")]
    [InlineData("d01", "D01")]
    public void CfdiUsageCode_CaseNormalization_WorksCorrectly(string input, string expectedCode)
    {
        var parsed = CfdiUsageCode.Parse(input, CultureInfo.InvariantCulture);
        parsed.Code.Should().Be(expectedCode);
    }

    [Fact]
    public void CfdiUsageCode_CanonicalRoundTrip_PreservesInstance()
    {
        var original = CfdiUsageCode.GoodsAcquisition;
        var canonical = original.ToString();
        canonical.Should().Be("G01 - Adquisición de mercancías");

        var parsed = CfdiUsageCode.Parse(canonical, CultureInfo.InvariantCulture);
        parsed.Should().Be(original);
    }

    [Fact]
    public void CfdiUsageCode_MismatchedDescription_ThrowsFormatException()
    {
        Action act = () => CfdiUsageCode.Parse("G01 - Wrong Description", CultureInfo.InvariantCulture);
        act.Should().Throw<FormatException>();

        var res = CfdiUsageCode.Create("G01 - Wrong Description");
        res.IsFailure.Should().BeTrue();
        res.Error.Code.Should().Be("CfdiUsageCode.InvalidDescription");
        res.Error.Description.Should().NotContain("Wrong Description");
    }

    [Fact]
    public void DefaultState_ToStringAndIsInitialized()
    {
        default(CfdiUsageCode).Code.Should().Be(string.Empty);
        default(CfdiUsageCode).Description.Should().Be(string.Empty);
        default(CfdiUsageCode).ToString().Should().Be(string.Empty);
        default(CfdiUsageCode).IsInitialized.Should().BeFalse();
        CfdiUsageCode.GoodsAcquisition.IsInitialized.Should().BeTrue();
    }
}
