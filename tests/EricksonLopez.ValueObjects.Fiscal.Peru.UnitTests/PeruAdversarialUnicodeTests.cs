// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using EricksonLopez.ValueObjects.Fiscal.Peru;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Peru.UnitTests;

public sealed class PeruAdversarialUnicodeTests
{
    // SECTION 1: DetractionAccount Adversarial Numerals & Characters

    [Theory]
    [InlineData("０００５１１２３４５６")] // Fullwidth 11 digits
    [InlineData("٠٠٠٥١١٢٣٤٥٦")]         // Arabic-Indic 11 digits
    [InlineData("۰۰۰۵۱۱۲۳۴۵۶")]         // Eastern Arabic-Indic 11 digits
    [InlineData("00\u00A0051123456")]     // NBSP inside
    [InlineData("00\u200B051123456")]     // ZWSP inside
    [InlineData("00\u202E051123456")]     // RTLO inside
    [InlineData("0005112345\uFF16")]     // Mixed Fullwidth digit
    public void DetractionAccount_AdversarialNumerals_MustBeRejected(string maliciousInput)
    {
        var result = DetractionAccount.Create(maliciousInput);
        result.IsSuccess.Should().BeFalse(
            $"DetractionAccount must reject non-ASCII digits in '{maliciousInput}'");
    }

    // SECTION 2: Ruc Adversarial Numerals & Check Digit Spoofing

    [Theory]
    [InlineData("２０４５６７８９０１４")] // Fullwidth 11 digits
    [InlineData("٢٠٤٥٦٧٨٩٠١٤")]         // Arabic-Indic 11 digits
    [InlineData("۲۰۴۵۶۷۸۹۰۱۴")]         // Eastern Arabic-Indic 11 digits
    [InlineData("2045678901\uFF14")]     // Fullwidth check digit
    [InlineData("2045678901\u0664")]     // Arabic-Indic check digit
    [InlineData("20\u00A0456789014")]     // NBSP inside
    [InlineData("20\u200B456789014")]     // ZWSP inside
    [InlineData("20\u202E456789014")]     // RTLO inside
    public void Ruc_AdversarialNumerals_MustBeRejected(string maliciousInput)
    {
        var result = Ruc.Create(maliciousInput);
        result.IsSuccess.Should().BeFalse(
            $"Ruc must reject non-ASCII digits in '{maliciousInput}'");
    }

    // SECTION 3: SunatProductCode Strict (8 digits) & Pre-2027 Fallback Attacks

    [Theory]
    [InlineData("１０１０１５０１")]         // Fullwidth 8 digits
    [InlineData("١٠١٠١٥٠١")]                 // Arabic-Indic 8 digits
    [InlineData("۱۰۱۰۱۵۰۱")]                 // Eastern Arabic-Indic 8 digits
    [InlineData("1010150\uFF11")]             // Mixed Fullwidth digit
    [InlineData("101\u00A01501")]             // NBSP inside
    [InlineData("101\u200B1501")]             // ZWSP inside
    [InlineData("101\u202E1501")]             // RTLO inside
    public void SunatProductCode_Strict_AdversarialNumerals_MustBeRejected(string maliciousInput)
    {
        var result = SunatProductCode.Create(maliciousInput);
        result.IsSuccess.Should().BeFalse(
            $"SunatProductCode strict mode must reject non-ASCII digits in '{maliciousInput}'");
    }

    [Theory]
    [InlineData("PROD\u202ECODE")]            // RTLO (Cf)
    [InlineData("PROD\u200BCODE")]            // ZWSP (Cf)
    [InlineData("PROD\u200CCODE")]            // ZWNJ (Cf)
    [InlineData("PROD\u200DCODE")]            // ZWJ (Cf)
    [InlineData("PROD\uFEFFCODE")]            // BOM (Cf)
    [InlineData("PROD\u0378CODE")]            // Unassigned (Cn)
    [InlineData("PROD\u088FCODE")]            // Unassigned (Cn)
    public void SunatProductCode_Pre2027_FormatAndUnassignedUnicode_MustBeRejected(string maliciousInput)
    {
        var pre2027Date = new DateOnly(2026, 11, 1);
        var result = SunatProductCode.Create(maliciousInput, pre2027Date);
        result.IsSuccess.Should().BeFalse(
            $"SunatProductCode pre-2027 fallback must reject Format/Unassigned Unicode in '{maliciousInput}'");
        result.Error.Code.Should().Be("SunatProductCode.InvalidCharacters");
    }

    // SECTION 4: UbigeoCode Adversarial Numerals & Characters

    [Theory]
    [InlineData("１５０１０１")]             // Fullwidth 6 digits
    [InlineData("١٥٠١٠١")]                 // Arabic-Indic 6 digits
    [InlineData("۱۵۰۱۰۱")]                 // Eastern Arabic-Indic 6 digits
    [InlineData("15010\uFF11")]             // Mixed Fullwidth digit
    [InlineData("15\u00A00101")]             // NBSP inside
    [InlineData("15\u200B0101")]             // ZWSP inside
    [InlineData("15\u202E0101")]             // RTLO inside
    public void UbigeoCode_AdversarialNumerals_MustBeRejected(string maliciousInput)
    {
        var result = UbigeoCode.Create(maliciousInput);
        result.IsSuccess.Should().BeFalse(
            $"UbigeoCode must reject non-ASCII digits in '{maliciousInput}'");
    }
}
