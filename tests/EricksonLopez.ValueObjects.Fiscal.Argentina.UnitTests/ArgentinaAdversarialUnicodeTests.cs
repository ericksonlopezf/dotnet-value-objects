// Copyright © Erickson Lopez. MIT License.
using AwesomeAssertions;
using EricksonLopez.ValueObjects.Fiscal.Argentina;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Argentina.UnitTests;

public sealed class ArgentinaAdversarialUnicodeTests
{
    private static readonly string[] NonAsciiDigitNumerals14 =
    [
        "１２３４５６７８９０１２３４", // Fullwidth
        "١٢٣٤٥٦٧٨٩٠١٢٣٤",             // Arabic-Indic
        "۱۲۳۴۵۶۷۸۹۰۱۲۳۴",             // Eastern Arabic-Indic
        "१२३४५६७८९०१२३४",             // Devanagari
        "১২৩৪৫৬৭৮৯০১২৩৪",             // Bengali
        "๑๒๓๔๕๖๗๘๙๐๑๒๓๔",             // Thai
        "1234567\u00A0901234",         // Non-breaking space inside
        "1234567\u200B901234",         // Zero-width space inside
        "1234567\u3000901234",         // Ideographic space inside
        "1234567\u202E901234",         // RTLO inside
    ];

    [Theory]
    [MemberData(nameof(Get14DigitAttacks))]
    public void Cae_NonAsciiNumeralsAndSpaces_MustBeRejected(string attackInput)
    {
        var result = Cae.Create(attackInput);
        result.IsSuccess.Should().BeFalse(
            $"Cae must reject non-ASCII numeral or control char in '{attackInput}'");

        var resultWithVto = Cae.Create($"{attackInput} (Vto: 2026-12-31)");
        resultWithVto.IsSuccess.Should().BeFalse();
    }

    [Theory]
    [MemberData(nameof(Get14DigitAttacks))]
    public void Caea_NonAsciiNumeralsAndSpaces_MustBeRejected(string attackInput)
    {
        var result = Caea.Create(attackInput);
        result.IsSuccess.Should().BeFalse(
            $"Caea must reject non-ASCII numeral or control char in '{attackInput}'");

        var resultWithVto = Caea.Create($"{attackInput} (Vto: 2026-12-31)");
        resultWithVto.IsSuccess.Should().BeFalse();
    }

    [Theory]
    [MemberData(nameof(Get14DigitAttacks))]
    public void Cai_NonAsciiNumeralsAndSpaces_MustBeRejected(string attackInput)
    {
        var result = Cai.Create(attackInput);
        result.IsSuccess.Should().BeFalse(
            $"Cai must reject non-ASCII numeral or control char in '{attackInput}'");

        var resultWithVto = Cai.Create($"{attackInput} (Vto: 2026-12-31)");
        resultWithVto.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public void Cbu_NonAsciiNumeralsAndSpaces_MustBeRejected()
    {
        // Valid baseline: "0720000700000001234565"
        var attacks = new[]
        {
            "０７２００００７０００００００１２３４５６５", // Fullwidth
            "٠٧٢٠٠٠٠٧٠٠٠٠٠٠٠١٢٣٤٥٦٥",             // Arabic-Indic
            "۰۷۲۰۰۰۰۷۰۰۰۰۰۰۰۱۲۳۴۵۶۵",             // Eastern Arabic
            "07200007\u00A00000001234565",         // NBSP inside
            "07200007\u200B00000001234565",         // ZWSP inside
            "072000070000000123456\uFF15",         // Fullwidth check digit
            "072000070000000123456\u0665",         // Arabic check digit
        };

        foreach (var attack in attacks)
        {
            var result = Cbu.Create(attack);
            result.IsSuccess.Should().BeFalse($"Cbu should reject attack '{attack}'");
        }
    }

    [Fact]
    public void Cdi_NonAsciiNumeralsAndSpaces_MustBeRejected()
    {
        // Valid baseline: "20-12345678-9"
        var attacks = new[]
        {
            "２０-１２３４５６７８-９",
            "٢٠-١٢٣٤٥٦٧٨-٩",
            "۲۰-۱۲۳۴۵۶۷۸-۹",
            "20\u00A012345678\u00A09",
            "20-12345678-\u0669",
            "20-12345678-\uFF19",
        };

        foreach (var attack in attacks)
        {
            var result = Cdi.Create(attack);
            result.IsSuccess.Should().BeFalse($"Cdi should reject attack '{attack}'");
        }
    }

    [Fact]
    public void Cuit_NonAsciiNumeralsAndSpaces_MustBeRejected()
    {
        // Valid baseline: "20-12345678-6"
        var attacks = new[]
        {
            "２０-１２３４５６７８-６",
            "٢٠-١٢٣٤٥٦٧٨-٦",
            "۲۰-۱۲۳۴۵۶۷۸-۶",
            "20\u00A012345678\u00A06",
            "20-12345678-\u0666",
            "20-12345678-\uFF16",
        };

        foreach (var attack in attacks)
        {
            var result = Cuit.Create(attack);
            result.IsSuccess.Should().BeFalse($"Cuit should reject attack '{attack}'");
        }
    }

    public static TheoryData<string> Get14DigitAttacks()
    {
        var data = new TheoryData<string>();
        foreach (var s in NonAsciiDigitNumerals14)
        {
            data.Add(s);
        }
        return data;
    }
}
