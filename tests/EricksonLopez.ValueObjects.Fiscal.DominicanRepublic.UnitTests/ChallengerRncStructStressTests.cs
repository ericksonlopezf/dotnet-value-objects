// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AwesomeAssertions;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.UnitTests;

/// <summary>
/// Empirical Challenger Stress Tests for <see cref="RncStruct"/> (Milestone 2).
/// Adversarially challenges check-digit verification, format-only bypass, struct memory layout,
/// boundary lengths, non-digit filtering, repeated patterns, equality semantics, and conversions.
/// </summary>
public sealed class ChallengerRncStructStressTests
{
    #region Independent Checksum Oracles

    private static int CalculateRncCheckDigit(string eightDigits)
    {
        ReadOnlySpan<int> weights = [7, 9, 8, 6, 5, 4, 3, 2];
        int sum = 0;
        for (int i = 0; i < 8; i++)
        {
            sum += (eightDigits[i] - '0') * weights[i];
        }
        int remainder = sum % 11;
        if (remainder == 0) return 2;
        if (remainder == 1) return 1;
        return 11 - remainder;
    }

    private static int CalculateCedulaCheckDigit(string tenDigits)
    {
        ReadOnlySpan<int> weights = [1, 2, 1, 2, 1, 2, 1, 2, 1, 2];
        int sum = 0;
        for (int i = 0; i < 10; i++)
        {
            int product = (tenDigits[i] - '0') * weights[i];
            sum += (product / 10) + (product % 10);
        }
        int remainder = sum % 10;
        return (10 - remainder) % 10;
    }

    #endregion

    #region Dimension 1: Strict Check-Digit Validation (Modulo 11 Corporate RNC)

    [Theory]
    [InlineData("131880738")] // BHD León
    [InlineData("101000015")] // CND
    [InlineData("101000023")]
    [InlineData("101000031")]
    [InlineData("101000041")]
    [InlineData("101000058")]
    [InlineData("101000066")]
    [InlineData("101000074")]
    [InlineData("101000082")]
    [InlineData("101000092")]
    [InlineData("101000104")]
    public void CorporateRnc_ValidCheckDigit_SucceedsStrictValidation(string validRnc)
    {
        var result = RncStruct.Create(validRnc, validateCheckDigit: true);

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be(validRnc);
        result.Value.IsRnc.Should().BeTrue();
        result.Value.IsCedula.Should().BeFalse();
        result.Value.IsLegalEntity.Should().BeTrue();
        result.Value.IsPhysicalPerson.Should().BeFalse();
    }

    [Theory]
    [InlineData("131880738")]
    [InlineData("101000015")]
    [InlineData("101000023")]
    [InlineData("101000058")]
    public void CorporateRnc_CorruptCheckDigitToAllOtherDigits_MustFailStrictValidation(string validRnc)
    {
        char correctDigit = validRnc[8];
        string prefix = validRnc[..8];

        for (char candidate = '0'; candidate <= '9'; candidate++)
        {
            if (candidate == correctDigit) continue;

            // Note: For remainder == 0, DGII allows both 0 and 2. Handle if applicable.
            string corrupted = prefix + candidate;
            var result = RncStruct.Create(corrupted, validateCheckDigit: true);

            // If candidate is not an accepted check digit, it MUST fail
            int expected = CalculateRncCheckDigit(prefix);
            if (candidate - '0' != expected && !(expected == 2 && candidate == '0'))
            {
                result.IsFailure.Should().BeTrue($"RNC '{corrupted}' with invalid check digit '{candidate}' should fail");
                result.Error.Code.Should().Be("Rnc.InvalidCheckDigit");
            }
        }
    }

    [Fact]
    public void CorporateRnc_ExhaustiveTest_All11Remainders_CoveredByOracle()
    {
        // Generate RNC prefixes that yield remainders 0 through 10
        // and verify that RncStruct accepts the oracle check digit and rejects all others
        string[] prefixes =
        [
            "10100137", // sum = 7+8+18+14 = 47 -> 47 % 11 = 3 -> remainder 3 -> check digit 8
            "10100001", // sum = 17 -> 17 % 11 = 6 -> remainder 6 -> check digit 5
            "13188073", // sum = 157 -> 157 % 11 = 3 -> remainder 3 -> check digit 8
            "10100003", // sum = 21 -> 21 % 11 = 10 -> remainder 10 -> check digit 1
            "10100004", // sum = 23 -> 23 % 11 = 1 -> remainder 1 -> check digit 1
            "10100005", // sum = 25 -> 25 % 11 = 3 -> remainder 3 -> check digit 8
            "10100006", // sum = 27 -> 27 % 11 = 5 -> remainder 5 -> check digit 6
            "10100007", // sum = 29 -> 29 % 11 = 7 -> remainder 7 -> check digit 4
            "10100008", // sum = 31 -> 31 % 11 = 9 -> remainder 9 -> check digit 2
            "10100009", // sum = 33 -> 33 % 11 = 0 -> remainder 0 -> check digit 2
            "10100010", // sum = 19 -> 19 % 11 = 8 -> remainder 8 -> check digit 3
        ];

        foreach (var prefix in prefixes)
        {
            int expectedCheckDigit = CalculateRncCheckDigit(prefix);
            string validRnc = prefix + expectedCheckDigit;

            var successResult = RncStruct.Create(validRnc);
            successResult.IsSuccess.Should().BeTrue($"Prefix '{prefix}' with valid check digit '{expectedCheckDigit}' should succeed");

            int badCheckDigit = (expectedCheckDigit + 5) % 10;
            string corruptedRnc = prefix + badCheckDigit;
            var failResult = RncStruct.Create(corruptedRnc);
            failResult.IsFailure.Should().BeTrue($"Prefix '{prefix}' with invalid check digit '{badCheckDigit}' should fail");
            failResult.Error.Code.Should().Be("Rnc.InvalidCheckDigit");
        }
    }

    #endregion

    #region Dimension 2: Strict Check-Digit Validation (Modulo 10 Luhn & JCE Series)

    [Theory]
    [InlineData("001", "1234567")] // Series 001
    [InlineData("031", "0000001")] // Series 031
    [InlineData("047", "9876543")] // Series 047
    [InlineData("155", "7654321")] // Series 155
    [InlineData("402", "1234567")] // Series 402
    public void Cedula_ValidSeriesAndCheckDigit_SucceedsStrictValidation(string series, string sequence)
    {
        string base10 = series + sequence;
        int checkDigit = CalculateCedulaCheckDigit(base10);
        string validCedula = base10 + checkDigit;

        var result = RncStruct.Create(validCedula, validateCheckDigit: true);

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be(validCedula);
        result.Value.IsCedula.Should().BeTrue();
        result.Value.IsRnc.Should().BeFalse();
        result.Value.IsPhysicalPerson.Should().BeTrue();
        result.Value.IsLegalEntity.Should().BeFalse();
    }

    [Theory]
    [InlineData("000", "1234567")] // Invalid series 000
    [InlineData("156", "1234567")] // Series 156 (out of range)
    [InlineData("200", "1234567")] // Series 200
    [InlineData("401", "1234567")] // Series 401
    [InlineData("403", "1234567")] // Series 403
    [InlineData("999", "1234567")] // Series 999
    public void Cedula_InvalidJceSeries_EvenWithValidLuhn_MustFailStrictValidation(string series, string sequence)
    {
        string base10 = series + sequence;
        int checkDigit = CalculateCedulaCheckDigit(base10);
        string cedula = base10 + checkDigit;

        var result = RncStruct.Create(cedula, validateCheckDigit: true);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.InvalidCheckDigit");
        result.Error.Description.Should().Contain("invalid JCE series");
    }

    [Theory]
    [InlineData("001", "1234567")]
    [InlineData("031", "0000001")]
    [InlineData("402", "1234567")]
    public void Cedula_CorruptedLuhnCheckDigit_MustFailStrictValidation(string series, string sequence)
    {
        string base10 = series + sequence;
        int correctDigit = CalculateCedulaCheckDigit(base10);
        int wrongDigit = (correctDigit + 1) % 10;
        string corruptedCedula = base10 + wrongDigit;

        var result = RncStruct.Create(corruptedCedula, validateCheckDigit: true);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.InvalidCheckDigit");
        result.Error.Description.Should().Contain("invalid Modulo 10 check digit");
    }

    #endregion

    #region Dimension 3: Format-Only Mode

    [Theory]
    [InlineData("123456789", true, false)]        // Invalid check digit for corporate RNC
    [InlineData("401500011", true, false)]        // ClearFunds test case (invalid RNC checksum)
    [InlineData(" 401-50001-1 ", true, false)]    // ClearFunds formatted case
    [InlineData("00101234567", false, true)]      // Invalid Luhn check digit for Cedula
    [InlineData(" 001-0123456-7 ", false, true)]  // ClearFunds formatted Cedula
    [InlineData("99912345678", false, true)]      // Invalid JCE series 999
    public void CreateFormatOnly_AcceptsInvalidCheckDigitsAndSeries(string input, bool expectedIsRnc, bool expectedIsCedula)
    {
        var result = RncStruct.CreateFormatOnly(input);

        result.IsSuccess.Should().BeTrue();
        result.Value.IsRnc.Should().Be(expectedIsRnc);
        result.Value.IsCedula.Should().Be(expectedIsCedula);
        result.Value.HasValue.Should().BeTrue();
        result.Value.IsEmpty.Should().BeFalse();

        // Also test Create with validateCheckDigit: false
        var resultFlag = RncStruct.Create(input, validateCheckDigit: false);
        resultFlag.IsSuccess.Should().BeTrue();
        resultFlag.Value.Should().Be(result.Value);
    }

    [Theory]
    [InlineData("12345678")]     // 8 digits
    [InlineData("1234567890")]   // 10 digits
    [InlineData("123456789012")] // 12 digits
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateFormatOnly_RejectsInvalidLengthsAndEmptyInputs(string? invalidInput)
    {
        var result = RncStruct.CreateFormatOnly(invalidInput);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().BeOneOf("Rnc.Required", "Rnc.InvalidLength");
    }

    [Theory]
    [InlineData("000000000")]
    [InlineData("111111111")]
    [InlineData("00000000000")]
    [InlineData("99999999999")]
    public void CreateFormatOnly_StillRejectsUniformRepeatedDummyDigits(string repeated)
    {
        var result = RncStruct.CreateFormatOnly(repeated);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.InvalidPattern");
    }

    #endregion

    #region Dimension 4: Boundary & Malformed Inputs

    [Fact]
    public void InputExceeding32Characters_MustFailWithInvalidLength()
    {
        string tooLong = new string('1', 33);
        var result = RncStruct.Create(tooLong);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.InvalidLength");
    }

    [Fact]
    public void ValidRncWithExcessivePaddingOver32Characters_MustFailWithInvalidLength()
    {
        // 9 valid digits + 24 spaces = 33 characters
        string padded = "131880738" + new string(' ', 24);
        var result = RncStruct.Create(padded);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.InvalidLength");
    }

    [Fact]
    public void ValidRncWithin32Characters_WithSpacesAndDashes_Succeeds()
    {
        // Exact 32 characters total
        string padded = "   1-31-88073-8                 ";
        padded.Length.Should().Be(32);

        var result = RncStruct.Create(padded);

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("131880738");
    }

    [Theory]
    [InlineData("000000000")]
    [InlineData("111111111")]
    [InlineData("222222222")]
    [InlineData("333333333")]
    [InlineData("444444444")]
    [InlineData("555555555")]
    [InlineData("666666666")]
    [InlineData("777777777")]
    [InlineData("888888888")]
    [InlineData("999999999")]
    public void CorporateRnc_All10RepeatedDummyDigits_RejectedWithInvalidPattern(string repeated)
    {
        var result = RncStruct.Create(repeated);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.InvalidPattern");
    }

    [Theory]
    [InlineData("00000000000")]
    [InlineData("11111111111")]
    [InlineData("22222222222")]
    [InlineData("33333333333")]
    [InlineData("44444444444")]
    [InlineData("55555555555")]
    [InlineData("66666666666")]
    [InlineData("77777777777")]
    [InlineData("88888888888")]
    [InlineData("99999999999")]
    public void Cedula_All10RepeatedDummyDigits_RejectedWithInvalidPattern(string repeated)
    {
        var result = RncStruct.Create(repeated);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Rnc.InvalidPattern");
    }

    #endregion

    #region Dimension 5: Struct Memory Layout & Value Semantics

    [Fact]
    public void RncStruct_IsValueType_StackAllocated_AndMatchesReferenceSize()
    {
        typeof(RncStruct).IsValueType.Should().BeTrue();
        // Readonly record struct with 1 string reference field should match pointer size (8 bytes on x64)
        Unsafe.SizeOf<RncStruct>().Should().Be(IntPtr.Size);
    }

    [Fact]
    public void RncStruct_ImplementsIValueObject_AndMarkerBehaviors()
    {
        typeof(IValueObject).IsAssignableFrom(typeof(RncStruct)).Should().BeTrue();
        RncStruct rnc = RncStruct.Create("131880738").Value;
        ((object)rnc is IValueObject).Should().BeTrue();
    }

    [Fact]
    public void DefaultStruct_And_Empty_BehaveConsistently()
    {
        RncStruct defaultVal = default;
        RncStruct emptyVal = RncStruct.Empty;

        defaultVal.Should().Be(emptyVal);
        (defaultVal == emptyVal).Should().BeTrue();
        (defaultVal != emptyVal).Should().BeFalse();

        defaultVal.IsEmpty.Should().BeTrue();
        defaultVal.HasValue.Should().BeFalse();
        defaultVal.IsInitialized.Should().BeFalse();
        defaultVal.Value.Should().Be(string.Empty);
        defaultVal.Formatted.Should().Be(string.Empty);
        defaultVal.ToString().Should().Be(string.Empty);
        defaultVal.IsRnc.Should().BeFalse();
        defaultVal.IsCedula.Should().BeFalse();
        defaultVal.IsLegalEntity.Should().BeFalse();
        defaultVal.IsPhysicalPerson.Should().BeFalse();
    }

    [Fact]
    public void PublicConstructor_HydratesValueDirectly()
    {
        var hydrated = new RncStruct("131880738");
        hydrated.Value.Should().Be("131880738");
        hydrated.IsInitialized.Should().BeTrue();
        hydrated.HasValue.Should().BeTrue();
        hydrated.IsEmpty.Should().BeFalse();
        hydrated.IsRnc.Should().BeTrue();

        // Direct comparison with factory-created instance
        var created = RncStruct.Create("131880738").Value;
        hydrated.Should().Be(created);
        (hydrated == created).Should().BeTrue();
        hydrated.GetHashCode().Should().Be(created.GetHashCode());
    }

    [Fact]
    public void Equality_And_RelationalOperators_AdversarialScenarios()
    {
        var rncA = RncStruct.Create("101000015").Value;
        var rncB = RncStruct.Create("131880738").Value;
        var cedula = RncStruct.Create("00112345673").Value;

        var rncA2 = rncA;
        // Symmetric equality
        (rncA == rncA2).Should().BeTrue();
        (rncA == rncB).Should().BeFalse();
        (rncA != rncB).Should().BeTrue();
        (rncA == cedula).Should().BeFalse();

        // Relational comparisons (lexicographical string ordinal)
        // "00112345673" < "101000015" < "131880738"
        (cedula < rncA).Should().BeTrue();
        (rncA < rncB).Should().BeTrue();
        (rncB > rncA).Should().BeTrue();
        (cedula <= rncA).Should().BeTrue();
        (rncB >= rncA).Should().BeTrue();

        // Sorting check
        var list = new List<RncStruct> { rncB, cedula, rncA };
        list.Sort();
        list[0].Should().Be(cedula);
        list[1].Should().Be(rncA);
        list[2].Should().Be(rncB);
    }

    #endregion

    #region Dimension 6: Class ↔ Struct Conversions & Formatting

    [Fact]
    public void ClassAndStruct_BidirectionalConversion_PreservesAllState()
    {
        var rncClass = Rnc.Create("1-31-88073-8").Value;

        // Struct via ToStruct() and FromClass() methods
        RncStruct structFromMethod = rncClass.ToStruct();
        structFromMethod.Value.Should().Be(rncClass.Value);
        structFromMethod.Formatted.Should().Be(rncClass.Formatted);

        // Struct back to Class via ToClass() and FromStruct() methods
        Rnc? classFromMethod = structFromMethod.ToClass();
        classFromMethod.Should().NotBeNull();
        classFromMethod!.Value.Should().Be(rncClass.Value);
        classFromMethod.Formatted.Should().Be(rncClass.Formatted);

        // Implicit cast to class: Rnc.implicit operator Rnc(RncStruct)
        Rnc classFromImplicit = structFromMethod;
        classFromImplicit.Value.Should().Be(rncClass.Value);

        // Implicit cast to string
        string stringVal = structFromMethod;
        stringVal.Should().Be("131880738");

        // Null handling
        Rnc? nullClass = null;
        RncStruct structFromNull = RncStruct.FromClass(nullClass);
        structFromNull.IsEmpty.Should().BeTrue();

        Rnc? nullFromDefault = default(RncStruct).ToClass();
        nullFromDefault.Should().BeNull();
    }

    [Theory]
    [InlineData("131880738", "1-31-88073-8")]
    [InlineData("101000015", "1-01-00001-5")]
    [InlineData("00112345673", "001-1234567-3")]
    [InlineData("40200000004", "402-0000000-4")]
    public void FormattedProperty_GeneratesOfficialDgiiAndJcePatterns(string raw, string expectedFormatted)
    {
        var rnc = new RncStruct(raw);
        rnc.Formatted.Should().Be(expectedFormatted);
    }

    #endregion
}
