// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Provides a zero-allocation implementation of the official Dominican TSS
/// Modulo 9 (SUIR Plus / Validador 821, weights 45237926) and Modulo 10 check-digit
/// verification algorithms for 9-digit Dominican Social Security Numbers (NSS).
/// </summary>
public static class NssChecksum
{
    private static readonly int[] TssMod9Weights = [4, 5, 2, 3, 7, 9, 2, 6];
    private static readonly int[] Mod10Weights = [1, 2, 1, 2, 1, 2, 1, 2];

    /// <summary>
    /// Validates whether the 9-digit sequence consists exclusively of ASCII digits and has a valid TSS Modulo 9 (SUIR Plus) or Modulo 10 check digit.
    /// Rejects all-zero sequences (<c>"000000000"</c>).
    /// </summary>
    /// <param name="digits">Exact 9 ASCII numeric characters.</param>
    /// <returns><see langword="true"/> if the check digit matches official TSS specification; otherwise <see langword="false"/>.</returns>
    public static bool ValidateNss(ReadOnlySpan<char> digits)
    {
        return ValidateTssMod9(digits) || ValidateMod10(digits);
    }

    /// <summary>
    /// Validates whether the 9-digit sequence satisfies the official Dominican TSS SUIR Plus Modulo 9
    /// check-digit algorithm using weights <c>[4, 5, 2, 3, 7, 9, 2, 6]</c> (<c>sum % 9 == checkDigit</c>).
    /// </summary>
    /// <param name="digits">Exact 9 ASCII numeric characters.</param>
    /// <returns><see langword="true"/> if valid under TSS Modulo 9; otherwise <see langword="false"/>.</returns>
    public static bool ValidateTssMod9(ReadOnlySpan<char> digits)
    {
        if (digits.Length != 9)
        {
            return false;
        }

        char checkChar = digits[8];
        if (!char.IsAsciiDigit(checkChar))
        {
            return false;
        }

        bool allZero = true;
        int sum = 0;
        for (int i = 0; i < 8; i++)
        {
            char c = digits[i];
            if (!char.IsAsciiDigit(c))
            {
                return false;
            }

            if (c != '0')
            {
                allZero = false;
            }

            sum += (c - '0') * TssMod9Weights[i];
        }

        if (allZero && checkChar == '0')
        {
            return false;
        }

        int expectedDigit = sum % 9;
        return (checkChar - '0') == expectedDigit;
    }

    /// <summary>
    /// Validates whether the 9-digit sequence satisfies the Modulo 10 (Luhn) check-digit algorithm
    /// using weights <c>[1, 2, 1, 2, 1, 2, 1, 2]</c>.
    /// </summary>
    /// <param name="digits">Exact 9 ASCII numeric characters.</param>
    /// <returns><see langword="true"/> if valid under Modulo 10; otherwise <see langword="false"/>.</returns>
    public static bool ValidateMod10(ReadOnlySpan<char> digits)
    {
        if (digits.Length != 9)
        {
            return false;
        }

        char checkChar = digits[8];
        if (!char.IsAsciiDigit(checkChar))
        {
            return false;
        }

        bool allZero = true;
        int sum = 0;
        for (int i = 0; i < 8; i++)
        {
            char c = digits[i];
            if (!char.IsAsciiDigit(c))
            {
                return false;
            }

            if (c != '0')
            {
                allZero = false;
            }

            int product = (c - '0') * Mod10Weights[i];
            sum += product > 9 ? (product / 10) + (product % 10) : product;
        }

        if (allZero && checkChar == '0')
        {
            return false;
        }

        int remainder = sum % 10;
        int expectedDigit = (10 - remainder) % 10;

        return (checkChar - '0') == expectedDigit;
    }
}
