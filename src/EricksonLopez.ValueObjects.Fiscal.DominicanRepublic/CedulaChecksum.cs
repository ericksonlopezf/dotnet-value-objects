// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Provides a zero-allocation implementation of the Modulo 10 (Luhn variant)
/// check-digit verification algorithm for 11-digit Dominican Cédulas.
/// </summary>
public static class CedulaChecksum
{
    private const int MaxNormalizeLength = 128;

    /// <summary>
    /// Normalizes a raw Cédula string by trimming whitespace and removing hyphens and spaces.
    /// </summary>
    /// <param name="cedula">The raw Cédula string to normalize.</param>
    /// <returns>A normalized string without hyphens or spaces, or <see cref="string.Empty"/> if <paramref name="cedula"/> is null or whitespace.</returns>
    public static string Normalize(string? cedula)
    {
        if (string.IsNullOrWhiteSpace(cedula))
        {
            return string.Empty;
        }

        ReadOnlySpan<char> trimmed = cedula.AsSpan().Trim();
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
    /// Computes the JCE/DGII Modulo 10 (Luhn) check digit for the first 10 numeric digits of a Dominican Cédula.
    /// </summary>
    /// <param name="first10Digits">Exact 10 ASCII numeric characters representing the Cédula base.</param>
    /// <returns>The calculated check digit (0 through 9).</returns>
    /// <exception cref="ArgumentException"><paramref name="first10Digits"/> is not a 10-digit ASCII numeric sequence.</exception>
    public static int CalculateCheckDigit(ReadOnlySpan<char> first10Digits)
    {
        if (first10Digits.Length != 10)
        {
            throw new ArgumentException("Cédula base for check digit calculation must be exactly 10 numeric digits.", nameof(first10Digits));
        }

        ReadOnlySpan<int> cedulaWeights = [1, 2, 1, 2, 1, 2, 1, 2, 1, 2];

        int sum = 0;
        for (int i = 0; i < 10; i++)
        {
            char c = first10Digits[i];
            if (!char.IsAsciiDigit(c))
            {
                throw new ArgumentException("Cédula base for check digit calculation must be exactly 10 numeric digits.", nameof(first10Digits));
            }

            int product = (c - '0') * cedulaWeights[i];
            sum += (product / 10) + (product % 10);
        }

        int remainder = sum % 10;
        return (10 - remainder) % 10;
    }

    /// <summary>
    /// Validates whether the 11-digit Cédula has an official JCE municipal series (<c>001</c>–<c>155</c> or <c>223</c>–<c>229</c>)
    /// or special/overseas JCE series (<c>402</c>).
    /// </summary>
    /// <param name="digits">Exact 11 ASCII numeric characters.</param>
    /// <returns><see langword="true"/> if the first three characters represent a valid JCE series; otherwise, <see langword="false"/>.</returns>
    public static bool ValidateSeries(ReadOnlySpan<char> digits)
    {
        if (digits.Length != 11)
        {
            return false;
        }

        if (!char.IsAsciiDigit(digits[0]) || !char.IsAsciiDigit(digits[1]) || !char.IsAsciiDigit(digits[2]))
        {
            return false;
        }

        int series = (digits[0] - '0') * 100 + (digits[1] - '0') * 10 + (digits[2] - '0');
        return (series >= 1 && series <= 155) || (series >= 223 && series <= 229) || series == 402;
    }

    /// <summary>
    /// Validates whether the 11-digit sequence consists exclusively of ASCII digits and has a valid Modulo 10 check digit.
    /// </summary>
    /// <param name="digits">Exact 11 ASCII numeric characters.</param>
    /// <returns><see langword="true"/> if the check digit matches official JCE/DGII specification; otherwise, <see langword="false"/>.</returns>
    public static bool ValidateCedula(ReadOnlySpan<char> digits)
    {
        if (digits.Length != 11)
        {
            return false;
        }

        char checkChar = digits[10];
        if (!char.IsAsciiDigit(checkChar))
        {
            return false;
        }

        ReadOnlySpan<int> cedulaWeights = [1, 2, 1, 2, 1, 2, 1, 2, 1, 2];

        int sum = 0;
        for (int i = 0; i < 10; i++)
        {
            char c = digits[i];
            if (!char.IsAsciiDigit(c))
            {
                return false;
            }

            int product = (c - '0') * cedulaWeights[i];
            sum += (product / 10) + (product % 10);
        }

        int remainder = sum % 10;
        int expectedCheckDigit = (10 - remainder) % 10;

        return (checkChar - '0') == expectedCheckDigit;
    }
}
