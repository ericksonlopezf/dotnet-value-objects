// Copyright © Erickson Lopez. MIT License.
using AwesomeAssertions;
using EricksonLopez.ValueObjects.Fiscal.Colombia;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Colombia.UnitTests;

public sealed class ColombiaAdversarialUnicodeTests
{
    private static readonly string[] CiiuAttacks =
    [
        "６２０１",             // Fullwidth digits
        "٦٢٠١",                 // Arabic-Indic digits
        "۶۲۰۱",                 // Eastern Arabic-Indic digits
        "६२०१",                 // Devanagari digits
        "৬২০১",                 // Bengali digits
        "62\u00A001",           // Non-breaking space inside
        "62\u200B01",           // Zero-width space inside
        "62\u202E01",           // RTLO inside
        "62\u300001",           // Ideographic space inside
        "620\uFF11",           // Last char Fullwidth
    ];

    private static readonly string[] DaneAttacks =
    [
        "１１００１",           // Fullwidth digits
        "١١٠٠١",               // Arabic-Indic digits
        "۱۱۰۰۱",               // Eastern Arabic-Indic digits
        "११००१",               // Devanagari digits
        "১১০০১",               // Bengali digits
        "11\u00A0001",         // Non-breaking space inside
        "110\u200B01",         // Zero-width space inside
        "110\u202E01",         // RTLO inside
        "110\u300001",         // Ideographic space inside
        "1100\uFF11",         // Last char Fullwidth
    ];

    [Theory]
    [MemberData(nameof(GetCiiuAttacks))]
    public void CiiuCode_NonAsciiNumeralsAndSpaces_MustBeRejected(string attackInput)
    {
        var result = CiiuCode.Create(attackInput);
        result.IsSuccess.Should().BeFalse(
            $"CiiuCode must reject non-ASCII numeral or control char in '{attackInput}'");
    }

    [Theory]
    [MemberData(nameof(GetDaneAttacks))]
    public void DaneMunicipalityCode_NonAsciiNumeralsAndSpaces_MustBeRejected(string attackInput)
    {
        var result = DaneMunicipalityCode.Create(attackInput);
        result.IsSuccess.Should().BeFalse(
            $"DaneMunicipalityCode must reject non-ASCII numeral or control char in '{attackInput}'");
    }

    public static TheoryData<string> GetCiiuAttacks()
    {
        var data = new TheoryData<string>();
        foreach (var s in CiiuAttacks) data.Add(s);
        return data;
    }

    public static TheoryData<string> GetDaneAttacks()
    {
        var data = new TheoryData<string>();
        foreach (var s in DaneAttacks) data.Add(s);
        return data;
    }
}
