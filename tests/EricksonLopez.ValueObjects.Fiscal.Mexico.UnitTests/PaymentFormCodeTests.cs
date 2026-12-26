// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using AwesomeAssertions;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Fiscal.Mexico;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Mexico.UnitTests;

public sealed class PaymentFormCodeTests
{
    [Theory]
    [InlineData("01", "Efectivo", false)]
    [InlineData("02", "Cheque nominativo", false)]
    [InlineData("03", "Transferencia electrónica de fondos", false)]
    [InlineData("04", "Tarjeta de crédito", false)]
    [InlineData("28", "Tarjeta de débito", false)]
    [InlineData("99", "Por definir", true)]
    [InlineData("  01  ", "Efectivo", false)]
    public void Create_ValidOfficialCodes_ExtractsAllProperties(string input, string expectedDescription, bool isDeferred)
    {
        var result = PaymentFormCode.Create(input);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeAssignableTo<IValueObject<PaymentFormCode>>();
        result.Value.Code.Should().Be(input.Trim());
        result.Value.Description.Should().Be(expectedDescription);
        result.Value.IsDeferred.Should().Be(isDeferred);
        result.Value.ToString().Should().Be($"{input.Trim()} - {expectedDescription}");
    }

    [Fact]
    public void StaticFields_DefaultState_ExhaustiveVerification()
    {
        PaymentFormCode.Cash.Code.Should().Be("01");
        PaymentFormCode.Check.Code.Should().Be("02");
        PaymentFormCode.WireTransfer.Code.Should().Be("03");
        PaymentFormCode.CreditCard.Code.Should().Be("04");
        PaymentFormCode.DebitCard.Code.Should().Be("28");
        PaymentFormCode.ToBeDefined.Code.Should().Be("99");
    }

    [Theory]
    [InlineData("00")]
    [InlineData("invalid")]
    [InlineData("1")]
    [InlineData("100")]
    [InlineData("A1")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_InvalidFormat_ReturnsError(string? input)
    {
        var result = PaymentFormCode.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().StartWith("PaymentFormCode.Invalid");
    }

    [Fact]
    public void Create_OversizedOrControlDescription_ReturnsError()
    {
        PaymentFormCode.Create("05 - " + new string('X', 200)).Error.Code.Should().Be("PaymentFormCode.InvalidLength");
        PaymentFormCode.Create("05 - ").Error.Code.Should().Be("PaymentFormCode.InvalidDescription");
        PaymentFormCode.Create("05 - Bad\0Desc").Error.Code.Should().Be("PaymentFormCode.InvalidDescription");
        PaymentFormCode.Create("05 - Bad\uD800Desc").Error.Code.Should().Be("PaymentFormCode.InvalidDescription");
    }

    [Theory]
    [InlineData("٠١")]
    [InlineData("９９")]
    public void Create_NonAsciiDigits_ReturnsInvalidCharactersError(string input)
    {
        var result = PaymentFormCode.Create(input);
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("PaymentFormCode.InvalidCharacters");
    }

    [Theory]
    [InlineData("05")]
    [InlineData("98")]
    public void Create_UnknownButValidFormatCode_ReturnsDynamicCatalog_WithCodeBasedEquality(string input)
    {
        var bare = PaymentFormCode.Create(input).Value;
        var withDesc = PaymentFormCode.Create($"{input} - Monedero electrónico").Value;

        bare.Code.Should().Be(input);
        bare.Description.Should().Be("Payment Form (Dynamic Catalog)");
        bare.IsDeferred.Should().BeFalse();

        (bare == withDesc).Should().BeTrue();
        bare.Equals(withDesc).Should().BeTrue();
        bare.GetHashCode().Should().Be(withDesc.GetHashCode());
        bare.CompareTo(withDesc).Should().Be(0);
    }

    [Fact]
    public void PaymentFormCode_DefaultState_ComparisonOperatorsAndNonGenericComparable()
    {
        var p1 = PaymentFormCode.Cash;
        var p2 = PaymentFormCode.ToBeDefined;
        var p1Clone = PaymentFormCode.Create("01").Value;
        PaymentFormCode def = default;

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
        def.Equals(default).Should().BeTrue();
        def.GetHashCode().Should().Be(0);
        def.CompareTo(p1).Should().BeNegative();
        p1.CompareTo(def).Should().BePositive();

        ((IComparable)p1).CompareTo(null).Should().Be(1);
        ((IComparable)p1).CompareTo(p2).Should().BeNegative();
        Action wrongType = () => ((IComparable)p1).CompareTo("wrong");
        wrongType.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void PaymentFormCode_DefaultState_ParseAndTryParse()
    {
        var parsed1 = PaymentFormCode.Parse("01", CultureInfo.InvariantCulture);
        parsed1.Code.Should().Be("01");

        var parsed2 = PaymentFormCode.Parse("01".AsSpan(), CultureInfo.InvariantCulture);
        parsed2.Code.Should().Be("01");

        PaymentFormCode.TryParse("01", null, out var tryRes1).Should().BeTrue();
        tryRes1.Code.Should().Be("01");

        PaymentFormCode.TryParse("01".AsSpan(), null, out var tryRes2).Should().BeTrue();
        tryRes2.Code.Should().Be("01");

        Action nullParse = () => PaymentFormCode.Parse(null!, CultureInfo.InvariantCulture);
        nullParse.Should().Throw<ArgumentNullException>();

        Action invalidParseStr = () => PaymentFormCode.Parse("secret-form", CultureInfo.InvariantCulture);
        invalidParseStr.Should().Throw<FormatException>()
            .Which.Message.Should().NotContain("secret-form");

        Action invalidParseSpan = () => PaymentFormCode.Parse("secret-form".AsSpan(), CultureInfo.InvariantCulture);
        invalidParseSpan.Should().Throw<FormatException>()
            .Which.Message.Should().NotContain("secret-form");

        PaymentFormCode.TryParse("invalid", null, out var tryFail1).Should().BeFalse();
        tryFail1.Should().Be(default(PaymentFormCode));

        PaymentFormCode.TryParse((string?)null, null, out var tryFailNull).Should().BeFalse();
        tryFailNull.Should().Be(default(PaymentFormCode));

        PaymentFormCode.TryParse("invalid".AsSpan(), null, out var tryFail2).Should().BeFalse();
        tryFail2.Should().Be(default(PaymentFormCode));
    }

    [Fact]
    public void Create_MismatchedDescription_ReturnsFailure()
    {
        var res = PaymentFormCode.Create("01 - Fake Description");
        res.IsFailure.Should().BeTrue();
        res.Error.Code.Should().Be("PaymentFormCode.InvalidDescription");
        res.Error.Description.Should().NotContain("Fake Description");

        var emptySep = PaymentFormCode.Create(" - ");
        emptySep.IsFailure.Should().BeTrue();
    }

    [Fact]
    public void DefaultState_ToStringAndIsInitialized()
    {
        default(PaymentFormCode).Code.Should().Be(string.Empty);
        default(PaymentFormCode).Description.Should().Be(string.Empty);
        default(PaymentFormCode).ToString().Should().Be(string.Empty);
        default(PaymentFormCode).IsInitialized.Should().BeFalse();
        PaymentFormCode.Cash.IsInitialized.Should().BeTrue();
    }
}
