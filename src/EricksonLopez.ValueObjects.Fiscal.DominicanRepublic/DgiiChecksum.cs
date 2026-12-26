// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Provides a zero-allocation implementation of the DGII Modulo 11
/// check-digit verification algorithm for 9-digit Dominican RNCs.
/// </summary>
public static class DgiiChecksum
{
    private const int MaxNormalizeLength = 128;

    /// <summary>
    /// Normalizes a raw RNC string by trimming whitespace and removing hyphens and spaces.
    /// </summary>
    /// <param name="rnc">The raw RNC string to normalize.</param>
    /// <returns>A normalized string without hyphens or spaces, or <see cref="string.Empty"/> if <paramref name="rnc"/> is null or whitespace.</returns>
    public static string Normalize(string? rnc)
    {
        if (string.IsNullOrWhiteSpace(rnc))
        {
            return string.Empty;
        }

        ReadOnlySpan<char> trimmed = rnc.AsSpan().Trim();
        if (trimmed.Length <= MaxNormalizeLength)
        {
            Span<char> buffer = stackalloc char[MaxNormalizeLength];
            int count = 0;
            foreach (char c in trimmed)
            {
                if (c is not ('-' or ' '))
                {
                    buffer[count++] = c;
                }
            }

            return buffer[..count].ToString();
        }

        return trimmed.ToString()
            .Replace("-", string.Empty, StringComparison.Ordinal)
            .Replace(" ", string.Empty, StringComparison.Ordinal);
    }

    /// <summary>
    /// Computes the DGII Modulo 11 check digit for the first 8 numeric digits of a Dominican RNC.
    /// </summary>
    /// <param name="first8Digits">Exact 8 ASCII numeric characters representing the RNC base.</param>
    /// <returns>The calculated check digit (1 through 9).</returns>
    /// <exception cref="ArgumentException"><paramref name="first8Digits"/> is not an 8-digit ASCII numeric sequence.</exception>
    public static int CalculateCheckDigit(ReadOnlySpan<char> first8Digits)
    {
        if (first8Digits.Length != 8)
        {
            throw new ArgumentException("RNC base for check digit calculation must be exactly 8 numeric digits.", nameof(first8Digits));
        }

        ReadOnlySpan<int> rncWeights = [7, 9, 8, 6, 5, 4, 3, 2];

        int sum = 0;
        for (int i = 0; i < 8; i++)
        {
            char c = first8Digits[i];
            if (!char.IsAsciiDigit(c))
            {
                throw new ArgumentException("RNC base for check digit calculation must be exactly 8 numeric digits.", nameof(first8Digits));
            }

            sum += (c - '0') * rncWeights[i];
        }

        int remainder = sum % 11;
        if (remainder == 0)
        {
            return 2;
        }

        if (remainder == 1)
        {
            return 1;
        }

        return 11 - remainder;
    }

    /// <summary>
    /// Validates whether the 9-digit sequence consists exclusively of ASCII digits, is not all zeros, and has a valid DGII Modulo 11 check digit.
    /// </summary>
    /// <param name="digits">Exact 9 ASCII numeric characters.</param>
    /// <returns><see langword="true"/> if the check digit matches DGII specification; otherwise, <see langword="false"/>.</returns>
    public static bool ValidateRnc(ReadOnlySpan<char> digits)
    {
        if (digits.Length != 9 || digits is "000000000")
        {
            return false;
        }

        char checkChar = digits[8];
        if (!char.IsAsciiDigit(checkChar))
        {
            return false;
        }

        int checkDigit = checkChar - '0';
        ReadOnlySpan<int> rncWeights = [7, 9, 8, 6, 5, 4, 3, 2];

        int sum = 0;
        for (int i = 0; i < 8; i++)
        {
            char c = digits[i];
            if (!char.IsAsciiDigit(c))
            {
                return false;
            }

            sum += (c - '0') * rncWeights[i];
        }

        int remainder = sum % 11;
        if (remainder == 0)
        {
            return checkDigit == 2;
        }

        if (remainder == 1)
        {
            return checkDigit == 1;
        }

        return checkDigit == (11 - remainder);
    }
}
