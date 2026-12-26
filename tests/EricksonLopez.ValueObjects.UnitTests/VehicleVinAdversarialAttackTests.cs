// Copyright © Erickson Lopez. MIT License.
using System.Collections.Generic;
using AwesomeAssertions;
using EricksonLopez.ValueObjects;
using Xunit;

namespace EricksonLopez.ValueObjects.UnitTests;

public sealed class VehicleVinAdversarialAttackTests
{
    private const string ValidVin = "1HGCM82633A004352";

    private static readonly char[] CyrillicHomoglyphs =
    [
        '\u0410', '\u0430', // A, a
        '\u0412', '\u0432', // B, v
        '\u0415', '\u0435', // E, e
        '\u041A', '\u043A', // K, k
        '\u041C', '\u043C', // M, m
        '\u041D', '\u043D', // H, n
        '\u041E', '\u043E', // O, o
        '\u0420', '\u0440', // P, p
        '\u0421', '\u0441', // C, c
        '\u0422', '\u0442', // T, t
        '\u0425', '\u0445', // X, x
        '\u0423', '\u0443', // Y, u
        '\u0406', '\u0456', // I, i
        '\u0408', '\u0458', // J, j
        '\u0405', '\u0455', // S, s
    ];

    private static readonly char[] GreekHomoglyphs =
    [
        '\u0391', '\u03B1', // Alpha
        '\u0392', '\u03B2', // Beta
        '\u0395', '\u03B5', // Epsilon
        '\u0396', '\u03B6', // Zeta
        '\u0397', '\u03B7', // Eta
        '\u0399', '\u03B9', // Iota
        '\u039A', '\u03BA', // Kappa
        '\u039C', '\u03BC', // Mu
        '\u039D', '\u03BD', // Nu
        '\u039F', '\u03BF', // Omicron
        '\u03A1', '\u03C1', // Rho
        '\u03A4', '\u03C4', // Tau
        '\u03A5', '\u03C5', // Upsilon
        '\u03A7', '\u03C7', // Chi
    ];

    private static readonly char[] FormattingCharacters =
    [
        '\u200B', // ZWSP
        '\u200C', // ZWNJ
        '\u200D', // ZWJ
        '\u2060', // Word Joiner
        '\u200E', // LRM
        '\u200F', // RLM
        '\u202A', // LRE
        '\u202B', // RLE
        '\u202C', // PDF
        '\u202D', // LRO
        '\u202E', // RLO
        '\u2066', // LRI
        '\u2067', // RLI
        '\u2068', // FSI
        '\u2069', // PDI
        '\uFEFF', // BOM
        '\u00A0', // NBSP
        '\u3000', // Ideographic space
    ];

    [Fact]
    public void ValidBaselineVin_Succeeds()
    {
        var res = VehicleVin.Create(ValidVin);
        res.IsSuccess.Should().BeTrue();
        res.Value.Value.Should().Be(ValidVin);
    }

    [Fact]
    public void VehicleVin_ExhaustiveHomoglyphAttack_AllPositions_NeverSucceeds()
    {
        var attackChars = new List<char>();

        // 1. Cyrillic homoglyphs
        attackChars.AddRange(CyrillicHomoglyphs);

        // 2. Greek homoglyphs
        attackChars.AddRange(GreekHomoglyphs);

        // 3. Fullwidth Latin letters (A-Z, a-z)
        for (char c = '\uFF21'; c <= '\uFF3A'; c++) attackChars.Add(c);
        for (char c = '\uFF41'; c <= '\uFF5A'; c++) attackChars.Add(c);

        // 4. Enclosed Alphanumerics
        for (char c = '\u24B6'; c <= '\u24E9'; c++) attackChars.Add(c); // Ⓐ-ⓩ
        for (char c = '\u2460'; c <= '\u2473'; c++) attackChars.Add(c); // ①-⑳
        for (char c = '\u2776'; c <= '\u277F'; c++) attackChars.Add(c); // ❶-❿

        // 5. Non-ASCII Digits across scripts
        for (char c = '\u0660'; c <= '\u0669'; c++) attackChars.Add(c); // Arabic-Indic
        for (char c = '\u06F0'; c <= '\u06F9'; c++) attackChars.Add(c); // Eastern Arabic-Indic
        for (char c = '\uFF10'; c <= '\uFF19'; c++) attackChars.Add(c); // Fullwidth digits
        for (char c = '\u0966'; c <= '\u096F'; c++) attackChars.Add(c); // Devanagari digits
        for (char c = '\u09E6'; c <= '\u09EF'; c++) attackChars.Add(c); // Bengali digits
        for (char c = '\u0E50'; c <= '\u0E59'; c++) attackChars.Add(c); // Thai digits

        // 6. Zero-width and formatting characters
        attackChars.AddRange(FormattingCharacters);

        int totalAttacksTested = 0;

        foreach (char attackChar in attackChars)
        {
            for (int pos = 0; pos < 17; pos++)
            {
                char[] candidate = ValidVin.ToCharArray();
                candidate[pos] = attackChar;
                string maliciousVin = new string(candidate);

                var result = VehicleVin.Create(maliciousVin);

                // EMPIRICAL VERIFICATION:
                // No attack character must EVER produce IsSuccess == true!
                result.IsSuccess.Should().BeFalse(
                    $"Malicious character U+{(int)attackChar:X4} ('{attackChar}') at position {pos} must be rejected, but succeeded with VIN: '{maliciousVin}'");

                result.Error.Code.Should().BeOneOf(
                    "VehicleVin.InvalidFormat",
                    "VehicleVin.ForbiddenCharacters",
                    "VehicleVin.InvalidLength",
                    "VehicleVin.Required");

                totalAttacksTested++;
            }
        }

        totalAttacksTested.Should().BeGreaterThan(3000);
    }
}
