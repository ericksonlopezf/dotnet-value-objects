// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using AwesomeAssertions;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects.Fiscal.Argentina;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Argentina.UnitTests;

public sealed class CaiRegressionTests
{
    [Fact]
    public void Parse_FormattedString_RestoresExactCodeAndExpirationDate()
    {
        var input = "12345678901234 (Vto: 2026-12-31)";
        var parsed1 = Cai.Parse(input, CultureInfo.InvariantCulture);
        parsed1.Code.Should().Be("12345678901234");
        parsed1.ExpirationDate.Should().Be(new DateOnly(2026, 12, 31));

        var parsed2 = Cai.Parse(input.AsSpan(), CultureInfo.InvariantCulture);
        parsed2.Code.Should().Be("12345678901234");
        parsed2.ExpirationDate.Should().Be(new DateOnly(2026, 12, 31));

        Cai.TryParse(input, CultureInfo.InvariantCulture, out var try1).Should().BeTrue();
        try1.Code.Should().Be("12345678901234");
        try1.ExpirationDate.Should().Be(new DateOnly(2026, 12, 31));

        Cai.TryParse(input.AsSpan(), CultureInfo.InvariantCulture, out var try2).Should().BeTrue();
        try2.Code.Should().Be("12345678901234");
        try2.ExpirationDate.Should().Be(new DateOnly(2026, 12, 31));
    }

    [Fact]
    public void RoundTrip_ParseOfToString_EqualsOriginal()
    {
        var exp = new DateOnly(2026, 12, 31);
        var original = Cai.Create("12345678901234", exp).Value;
        var formatted = original.ToString();
        formatted.Should().Be("12345678901234 (Vto: 2026-12-31)");

        var roundTripped = Cai.Parse(formatted, CultureInfo.InvariantCulture);
        roundTripped.Should().Be(original);
        (roundTripped == original).Should().BeTrue();
        (roundTripped != original).Should().BeFalse();
        roundTripped.GetHashCode().Should().Be(original.GetHashCode());
    }

    [Fact]
    public void Create_SingleArgument_FormattedString_Succeeds()
    {
        var result = Cai.Create("12345678901234 (Vto: 2026-12-31)");
        result.IsSuccess.Should().BeTrue();
        result.Value.Code.Should().Be("12345678901234");
        result.Value.ExpirationDate.Should().Be(new DateOnly(2026, 12, 31));
    }

    [Fact]
    public void Create_SingleArgument_BareDigits_SucceedsWithMaxValueExpiration()
    {
        var result = Cai.Create("12345678901234");
        result.IsSuccess.Should().BeTrue();
        result.Value.Code.Should().Be("12345678901234");
        result.Value.ExpirationDate.Should().Be(DateOnly.MaxValue);
    }

    [Fact]
    public void Create_TwoArguments_MatchingFormattedStringAndExpirationDate_Succeeds()
    {
        var exp = new DateOnly(2026, 12, 31);
        var result = Cai.Create("12345678901234 (Vto: 2026-12-31)", exp);
        result.IsSuccess.Should().BeTrue();
        result.Value.Code.Should().Be("12345678901234");
        result.Value.ExpirationDate.Should().Be(exp);
    }

    [Fact]
    public void Create_TwoArguments_ConflictingExpirationDates_ReturnsError()
    {
        var result = Cai.Create("12345678901234 (Vto: 2026-12-31)", new DateOnly(2027, 1, 1));
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Cai.ConflictingExpirationDates");
    }

    [Theory]
    [InlineData("12345678901234 (vto: 2026-12-31)")]     // lowercase vto
    [InlineData("12345678901234 (VTO: 2026-12-31)")]     // uppercase VTO
    [InlineData("  12345678901234 (Vto: 2026-12-31)  ")] // outer whitespace
    [InlineData("12345678901234   (Vto: 2026-12-31)")]   // multiple spaces before paren
    [InlineData("12345678901234 (Vto:  2026-12-31 )")]   // internal whitespace
    [InlineData("12345678901234 (Vto: 20261231)")]       // compact yyyyMMdd
    public void Parse_FormattingVariations_Succeeds(string input)
    {
        var cai = Cai.Parse(input, CultureInfo.InvariantCulture);
        cai.Code.Should().Be("12345678901234");
        cai.ExpirationDate.Should().Be(new DateOnly(2026, 12, 31));
    }

    [Theory]
    [InlineData("12345678901234 (Vto: 2026-12-31")]       // missing closing paren
    [InlineData("12345678901234 Vto: 2026-12-31)")]       // missing opening paren
    [InlineData("12345678901234 (Exp: 2026-12-31)")]       // wrong prefix
    [InlineData("12345678901234 (Vto: 2026-13-40)")]       // invalid calendar date
    [InlineData("12345678901234 (Vto: not-a-date)")]       // non-numeric date
    [InlineData("1234567890123 (Vto: 2026-12-31)")]        // 13-digit code
    [InlineData("123456789012345 (Vto: 2026-12-31)")]      // 15-digit code
    [InlineData("1234567890123A (Vto: 2026-12-31)")]      // alpha character in code
    public void Parse_MalformedFormattedString_ThrowsFormatException(string malformed)
    {
        Action act = () => Cai.Parse(malformed, CultureInfo.InvariantCulture);
        act.Should().Throw<FormatException>();

        Cai.TryParse(malformed, CultureInfo.InvariantCulture, out var failed).Should().BeFalse();
        failed.Should().Be(default(Cai));
    }
}
