// Copyright © Erickson Lopez. MIT License.
using AwesomeAssertions;
using EricksonLopez.ValueObjects.Fiscal.Mexico;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Mexico.UnitTests;

public sealed class MexicoAdversarialUnicodeTests
{
    // SECTION 1: Mexican RFC Statutory '&' and 'Ñ' / 'ñ' Positive Verification

    [Theory]
    [InlineData("Ñ&A680524P76", "Ñ&A680524P76", true, false)]   // 12 chars, both Ñ and &
    [InlineData("A&B9201011A0", "A&B9201011A0", true, false)]   // 12 chars with &
    [InlineData("ÑOO9201011A0", "ÑOO9201011A0", true, false)]   // 12 chars with Ñ
    [InlineData("A&BC9201011A0", "A&BC9201011A0", false, true)] // 13 chars with &
    [InlineData("ÑOOA9201011A0", "ÑOOA9201011A0", false, true)] // 13 chars with Ñ
    [InlineData("ñ&a680524p76", "Ñ&A680524P76", true, false)]   // Lowercase ñ and &
    [InlineData("ñooa9201011a0", "ÑOOA9201011A0", false, true)] // Lowercase ñ
    [InlineData("a&bc9201011a0", "A&BC9201011A0", false, true)] // Lowercase with &
    public void Rfc_StatutoryAmpersandAndEne_MustSucceed(
        string input,
        string expectedNormalized,
        bool expectedIsCompany,
        bool expectedIsIndividual)
    {
        var result = Rfc.Create(input);

        result.IsSuccess.Should().BeTrue($"Valid Mexican RFC '{input}' must succeed");
        result.Value.Value.Should().Be(expectedNormalized);
        result.Value.IsCompany.Should().Be(expectedIsCompany);
        result.Value.IsIndividual.Should().Be(expectedIsIndividual);
    }

    // SECTION 2: Adversarial Attacks on RFC

    [Theory]
    [InlineData("\u0410BC9201011A0")]      // Cyrillic Capital A
    [InlineData("A\u0412C9201011A0")]      // Cyrillic Capital Ve (looks like B)
    [InlineData("AB\u04219201011A0")]      // Cyrillic Capital Es (looks like C)
    [InlineData("\u041E\u041E\u041E9201011A0")] // Cyrillic Capital OOO
    [InlineData("\u0391BC9201011A0")]      // Greek Capital Alpha
    [InlineData("ABC９２０１０１1A0")]      // Fullwidth date digits
    [InlineData("ABC٩٢٠١٠١1A0")]          // Arabic-Indic date digits
    [InlineData("ABC۹۲۰۱۰۱1A0")]          // Eastern Arabic date digits
    [InlineData("ABC680524P\uFF176")]      // Fullwidth homoclave digit
    [InlineData("ABC680524P\u06606")]      // Arabic-Indic homoclave digit
    [InlineData("ABC\u00A0680524P76")]     // NBSP inside
    [InlineData("ABC\u200B680524P76")]     // ZWSP inside
    [InlineData("ABC\u202E680524P76")]     // RTLO inside
    public void Rfc_AdversarialHomoglyphsAndUnicode_MustBeRejected(string maliciousRfc)
    {
        var result = Rfc.Create(maliciousRfc);
        result.IsSuccess.Should().BeFalse(
            $"Rfc must reject malicious payload '{maliciousRfc}'");
    }

    // SECTION 3: Adversarial Attacks on Curp

    [Theory]
    [InlineData("GODE５６１２３１HDFRRN00")] // Fullwidth birthdate digits
    [InlineData("GODE٥٦١٢٣١HDFRRN00")]     // Arabic-Indic birthdate digits
    [InlineData("\u0413ODE561231HDFRRN00")] // Cyrillic G
    [InlineData("\u0393ODE561231HDFRRN00")] // Greek Gamma
    [InlineData("GODE561231H\uFF24FRRN00")] // Fullwidth state letter
    [InlineData("GODE561231HDFRRN\uFF100")] // Fullwidth differentiator
    [InlineData("GODE561231HDFRRN0\uFF10")] // Fullwidth check digit
    [InlineData("GODE\u00A0561231HDFRRN00")] // NBSP inside
    [InlineData("GODE\u200B561231HDFRRN00")] // ZWSP inside
    public void Curp_AdversarialHomoglyphsAndUnicode_MustBeRejected(string maliciousCurp)
    {
        var result = Curp.Create(maliciousCurp);
        result.IsSuccess.Should().BeFalse(
            $"Curp must reject malicious payload '{maliciousCurp}'");
    }

    // SECTION 4: Adversarial Attacks on PaymentFormCode

    [Theory]
    [InlineData("０１")]                     // Fullwidth 01
    [InlineData("٠١")]                     // Arabic-Indic 01
    [InlineData("۰۱")]                     // Eastern Arabic 01
    [InlineData("0\u00A01")]               // NBSP inside
    [InlineData("0\u200B1")]               // ZWSP inside
    [InlineData("0\uFF11")]                // Mixed Fullwidth
    public void PaymentFormCode_AdversarialNumerals_MustBeRejected(string maliciousInput)
    {
        var result = PaymentFormCode.Create(maliciousInput);
        result.IsSuccess.Should().BeFalse(
            $"PaymentFormCode must reject non-ASCII digits in '{maliciousInput}'");
    }

    // SECTION 5: Adversarial Attacks on PedimentoNumber

    [Theory]
    [InlineData("２４４７３９９９０００１２３４")] // Fullwidth 15 digits
    [InlineData("٢٤٤٧٣٩٩٩٠٠٠١٢٣٤")]         // Arabic-Indic 15 digits
    [InlineData("24  47  3999  000123\uFF14")] // Mixed Fullwidth digit
    [InlineData("24  47  3999  000123\u0664")] // Mixed Arabic-Indic digit
    [InlineData("24\u200B4739990001234")]     // ZWSP inside
    [InlineData("24\u202E4739990001234")]     // RTLO inside
    public void PedimentoNumber_AdversarialNumerals_MustBeRejected(string maliciousInput)
    {
        var result = PedimentoNumber.Create(maliciousInput);
        result.IsSuccess.Should().BeFalse(
            $"PedimentoNumber must reject non-ASCII digits in '{maliciousInput}'");
    }

    // SECTION 6: Adversarial Attacks on TaxRegimeCode

    [Theory]
    [InlineData("６０１")]                     // Fullwidth 601
    [InlineData("٦٠١")]                     // Arabic-Indic 601
    [InlineData("۶۰۱")]                     // Eastern Arabic 601
    [InlineData("6\u00A001")]               // NBSP inside
    [InlineData("6\u200B01")]               // ZWSP inside
    [InlineData("60\uFF11")]                // Mixed Fullwidth
    public void TaxRegimeCode_AdversarialNumerals_MustBeRejected(string maliciousInput)
    {
        var result = TaxRegimeCode.Create(maliciousInput);
        result.IsSuccess.Should().BeFalse(
            $"TaxRegimeCode must reject non-ASCII digits in '{maliciousInput}'");
    }
}
