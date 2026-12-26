// Copyright © Erickson Lopez. MIT License.
using AwesomeAssertions;
using EricksonLopez.ValueObjects.Fiscal.Chile;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Chile.UnitTests;

public sealed class ChileAdversarialUnicodeTests
{
    private static readonly string[] RutAttacks =
    [
        "１２３４５６７８-５",         // Fullwidth body and DV
        "١٢٣٤٥٦٧٨-٥",                 // Arabic-Indic body and DV
        "۱۲۳۴۵۶۷۸-۵",                 // Eastern Arabic-Indic body and DV
        "12345678-５",                 // ASCII body, Fullwidth DV
        "12345678-٥",                 // ASCII body, Arabic-Indic DV
        "7654321-Ｋ",                 // Fullwidth 'K' check digit
        "7654321-\u039A",             // Greek Capital Kappa check digit
        "7654321-\u041A",             // Cyrillic Capital Ka check digit
        "12\u00A0345\u00A0678-5",     // Non-breaking space inside body
        "12345678\u00A0-5",           // Non-breaking space before hyphen
        "12345678-\u200B5",           // Zero-width space before DV
        "12345678-\u202E5",           // RTLO before DV
    ];

    [Theory]
    [MemberData(nameof(GetRutAttacks))]
    public void Rut_NonAsciiNumeralsAndSpaces_MustBeRejected(string attackInput)
    {
        var result = Rut.Create(attackInput);
        result.IsSuccess.Should().BeFalse(
            $"Rut must reject non-ASCII numeral or spoofed character in '{attackInput}'");
    }

    public static TheoryData<string> GetRutAttacks()
    {
        var data = new TheoryData<string>();
        foreach (var s in RutAttacks)
        {
            data.Add(s);
        }
        return data;
    }
}
