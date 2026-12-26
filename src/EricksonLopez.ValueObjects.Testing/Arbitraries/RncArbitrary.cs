// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Globalization;
using FsCheck;
using FsCheck.Fluent;

namespace EricksonLopez.ValueObjects.Testing.Arbitraries;

/// <summary>
/// Provides non-exhausting FsCheck generators and deterministic shrinkers for valid and checksum-corrupted
/// 9-digit Dominican DGII Modulo-11 RNC strings.
/// </summary>
public static class RncArbitrary
{
    private static readonly int[] Weights = [7, 9, 8, 6, 5, 4, 3, 2];
    private static readonly char[] ValidFirstDigits = ['1', '4', '5'];

    /// <summary>
    /// Generates valid 9-digit corporate Dominican RNC strings satisfying DGII Modulo-11 weights <c>[7,9,8,6,5,4,3,2]</c>.
    /// </summary>
    /// <returns>An FsCheck <see cref="Arbitrary{String}"/> of valid RNCs with shrinking support.</returns>
    public static Arbitrary<string> GenerateValid()
    {
        Gen<char> firstDigitGen = Gen.Elements(ValidFirstDigits);
        Gen<int> middle7Gen = Gen.Choose(1, 9_999_999);

        Gen<string> gen = firstDigitGen.Zip(middle7Gen)
            .Select(static tuple => BuildValidRnc(tuple.Item1, tuple.Item2));

        return Arb.From(gen, ShrinkValid);
    }

    /// <summary>
    /// Generates 9-digit RNC strings with a deterministically mutated (invalid) Modulo-11 check digit.
    /// </summary>
    /// <returns>An FsCheck <see cref="Arbitrary{String}"/> of invalid RNCs with shrinking support.</returns>
    public static Arbitrary<string> GenerateInvalid()
    {
        Gen<string> gen = GenerateValid().Generator
            .Select(static valid => CorruptCheckDigit(valid));

        return Arb.From(gen, ShrinkInvalid);
    }

    private static string BuildValidRnc(char firstDigit, int middleSequence)
    {
        string first8 = string.Concat(firstDigit.ToString(), middleSequence.ToString("D7", CultureInfo.InvariantCulture));
        int checkDigit = ComputeCheckDigit(first8);
        return string.Concat(first8, checkDigit.ToString(CultureInfo.InvariantCulture));
    }

    private static string CorruptCheckDigit(string valid)
    {
        int actual = valid[8] - '0';
        int corrupted = (actual + 1) % 10;
        return string.Concat(valid.AsSpan(0, 8), corrupted.ToString(CultureInfo.InvariantCulture));
    }

    private static IEnumerable<string> ShrinkValid(string current)
    {
        if (string.IsNullOrEmpty(current) || current.Length != 9)
        {
            yield break;
        }

        string canonicalMinimal = BuildValidRnc('1', 1);
        if (!string.Equals(current, canonicalMinimal, StringComparison.Ordinal))
        {
            yield return canonicalMinimal;
        }

        if (int.TryParse(current.AsSpan(1, 7), NumberStyles.None, CultureInfo.InvariantCulture, out int seq) && seq > 1)
        {
            string candidate = BuildValidRnc(current[0], Math.Max(1, seq / 10));
            if (!string.Equals(candidate, canonicalMinimal, StringComparison.Ordinal))
            {
                yield return candidate;
            }
        }
    }

    private static IEnumerable<string> ShrinkInvalid(string current)
    {
        if (string.IsNullOrEmpty(current) || current.Length != 9)
        {
            yield break;
        }

        string minimalInvalid = CorruptCheckDigit(BuildValidRnc('1', 1));
        if (!string.Equals(current, minimalInvalid, StringComparison.Ordinal))
        {
            yield return minimalInvalid;
        }
    }

    private static int ComputeCheckDigit(string first8)
    {
        int sum = 0;
        for (int i = 0; i < 8; i++)
        {
            sum += (first8[i] - '0') * Weights[i];
        }

        int remainder = sum % 11;
        return remainder switch
        {
            0 => 2,
            1 => 1,
            _ => 11 - remainder
        };
    }
}
