// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using AwesomeAssertions;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.UnitTests;
using Xunit;

namespace EricksonLopez.ValueObjects.UnitTests;

/// <summary>
/// Unit tests for the <see cref="Email"/> Value Object.
/// </summary>
public sealed class EmailTests
{
    [Fact]
    public void Email_ValidEmail_NormalizesToLowercaseAndExtractsParts()
    {
        var result = Email.Create("  USER.Name+tag@Example.COM  ");

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("user.name+tag@example.com");
        result.Value.Domain.Should().Be("example.com");
        result.Value.ToString().Should().Be("user.name+tag@example.com");
        result.Value.ToString("M").Should().Be("u***@example.com");
        result.Value.Masked().Should().Be("u***@example.com");
        result.Value.ToMaskedString().Should().Be("u***@example.com");
        Email.Parse(result.Value.ToString()).Should().Be(result.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("nodomain")]
    [InlineData("@domain.com")]
    [InlineData("user@")]
    public void Email_InvalidEmail_ShouldFail(string? invalid)
    {
        var result = Email.Create(invalid);
        result.IsFailure.Should().BeTrue();
        if (string.IsNullOrWhiteSpace(invalid)) result.Error.Code.Should().Be("Email.Required");
        else result.Error.Code.Should().Be("Email.InvalidFormat");
    }

    [Fact]
    public void Email_TooLong_ShouldFail()
    {
        var domain189 = new string('b', 61) + "." + new string('c', 61) + "." + new string('d', 61) + ".com"; // 189 chars (all DNS labels <= 63)
        var valid254 = new string('a', 64) + "@" + domain189; // 64 + 1 + 189 = 254 (RFC 5321 limit)
        valid254.Length.Should().Be(254);
        Email.Create(valid254).IsSuccess.Should().BeTrue();

        var longEmail = new string('a', 64) + "@" + new string('b', 62) + "." + new string('c', 61) + "." + new string('d', 61) + ".com"; // 255 chars
        var res = Email.Create(longEmail);
        res.IsFailure.Should().BeTrue();
        res.Error.Code.Should().Be("Email.TooLong");

        // Local part > 64
        var longLocal = new string('a', 65) + "@example.com";
        Email.Create(longLocal).Error.Code.Should().Be("Email.InvalidFormat");

        // Domain > 253 / total > 254
        var longDomain = "a@" + new string('b', 249) + ".com"; // 255 chars total
        Email.Create(longDomain).Error.Code.Should().Be("Email.TooLong");

        // Domain missing dot
        Email.Create("user@localhost").Error.Code.Should().Be("Email.InvalidFormat");
    }

    [Fact]
    public void Email_DefaultStruct_AndOperators_Exhaustive()
    {
        default(Email).IsInitialized.Should().BeFalse();
        default(Email).LocalPart.Should().Be(string.Empty);
        default(Email).Domain.Should().Be(string.Empty);
        default(Email).ToString().Should().Be(string.Empty);

        var a = Email.Create("alpha@example.com").Value;
        a.IsInitialized.Should().BeTrue();
        var aCopy = Email.Create("ALPHA@EXAMPLE.COM").Value;
        var b = Email.Create("beta@example.com").Value;

        a.ShouldSatisfyEqualityContract(aCopy, b, (x, y) => x == y, (x, y) => x != y);
        a.ShouldSatisfyComparisonContract(aCopy, b,
            (x, y) => x < y,
            (x, y) => x <= y,
            (x, y) => x > y,
            (x, y) => x >= y);

        ((IComparable)a).CompareTo((object)a).Should().Be(0);
        ((IComparable)a).CompareTo((object)b).Should().BeNegative();

        Action invalidObj = () => a.CompareTo("not-an-email");
        invalidObj.Should().Throw<ArgumentException>()
            .WithMessage("*Object is not an Email*");

        Action nullObj = () => ((IComparable)a).CompareTo(null);
        nullObj.Should().Throw<ArgumentException>()
            .WithMessage("*Object is not an Email*");
    }

    [Fact]
    public void Email_WithMultipleAtSymbols_UsesLastIndexOfAsDomainSeparator()
    {
        var email = Email.Create("\"john@doe\"@example.com").Value;
        email.LocalPart.Should().Be("\"john@doe\"");
        email.Domain.Should().Be("example.com");
        email.Masked().Should().Be("\"***@example.com");
    }

    [Fact]
    public void Email_Masked_RedactsLocalPart()
    {
        var e1 = Email.Create("johndoe@example.com").Value;
        e1.Masked().Should().Be("j***@example.com");

        var eShort = Email.Create("a@example.com").Value;
        eShort.Masked().Should().Be("***@example.com");

        default(Email).Masked().Should().BeEmpty();
    }

    [Fact]
    public void Parsing_StringAndSpan_ParsesOrThrows()
    {
        var e = Email.Parse("user@example.com", CultureInfo.InvariantCulture);
        e.Value.Should().Be("user@example.com");

        Email.Parse("  USER@DOMAIN.ORG  ", CultureInfo.InvariantCulture).Value.Should().Be("user@domain.org");
        Email.Parse("admin@test.com".AsSpan(), CultureInfo.InvariantCulture).Value.Should().Be("admin@test.com");

        Action nullAct = () => Email.Parse((string)null!, CultureInfo.InvariantCulture);
        nullAct.Should().Throw<FormatException>();

        Action invalidFormat = () => Email.Parse("invalid-email", CultureInfo.InvariantCulture);
        invalidFormat.Should().Throw<FormatException>()
            .WithMessage("Invalid email format.");

        Action invalidSpan = () => Email.Parse("invalid".AsSpan(), CultureInfo.InvariantCulture);
        invalidSpan.Should().Throw<FormatException>();
    }

    [Fact]
    public void TryParse_StringAndSpan_ReturnsSuccessOrFailure()
    {
        Email.TryParse("user@example.com", null, out var r1).Should().BeTrue();
        r1.Value.Should().Be("user@example.com");

        Email.TryParse(null, null, out var rNull).Should().BeFalse();
        rNull.Should().Be(default);

        Email.TryParse("invalid-email", null, out var rInvalid).Should().BeFalse();

        Email.TryParse("user@test.org".AsSpan(), null, out var rSpan).Should().BeTrue();
        rSpan.Value.Should().Be("user@test.org");

        Email.TryParse("invalid".AsSpan(), null, out var rSpanInvalid).Should().BeFalse();
    }

    [Fact]
    public void ToString_FormatOverload_MaskedAndGeneral()
    {
        var email = Email.Create("user@example.com").Value;
        email.ToString("M", CultureInfo.InvariantCulture).Should().Be(email.ToMaskedString());
        email.ToString("m", null).Should().Be(email.ToMaskedString());
        email.ToString("G", CultureInfo.InvariantCulture).Should().Be("user@example.com");
        email.ToString(null, null).Should().Be("user@example.com");
    }

    [Fact]
    public void CreateWithBlindIndex_ValidEmailAndFactory_ComputesNormalizedBlindIndexAndPreservesEquality()
    {
        var result = Email.CreateWithBlindIndex("  Alice@Example.COM ", normalized => $"hmac:{normalized}");

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("alice@example.com");
        result.Value.BlindIndex.Should().Be("hmac:alice@example.com");

        var plain = Email.Create("alice@example.com").Value;
        plain.BlindIndex.Should().BeEmpty();
        result.Value.Should().Be(plain);
        result.Value.GetHashCode().Should().Be(plain.GetHashCode());

        var nullReturnResult = Email.CreateWithBlindIndex("alice@example.com", _ => null!);
        nullReturnResult.IsSuccess.Should().BeTrue();
        nullReturnResult.Value.BlindIndex.Should().BeEmpty();
    }

    [Fact]
    public void CreateWithBlindIndex_NullFactoryOrInvalidEmail_ReturnsExpectedValidationFailure()
    {
        var nullFactoryResult = Email.CreateWithBlindIndex("alice@example.com", null);
        nullFactoryResult.IsFailure.Should().BeTrue();
        nullFactoryResult.Error.Code.Should().Be("Email.HasherRequired");

        var invalidEmailResult = Email.CreateWithBlindIndex("not-an-email", normalized => $"hmac:{normalized}");
        invalidEmailResult.IsFailure.Should().BeTrue();
        invalidEmailResult.Error.Code.Should().Be("Email.InvalidFormat");

        default(Email).BlindIndex.Should().BeEmpty();
    }
}




