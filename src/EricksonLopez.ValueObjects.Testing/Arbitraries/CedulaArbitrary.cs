// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Globalization;
using FsCheck;
using FsCheck.Fluent;

namespace EricksonLopez.ValueObjects.Testing.Arbitraries;

/// <summary>
/// Provides non-exhausting FsCheck generators and deterministic shrinkers for valid and Luhn-corrupted
/// 11-digit Dominican JCE Cedula strings across official municipal (<c>001</c>–<c>155</c>, <c>223</c>–<c>229</c>) and special (<c>402</c>) series.
/// </summary>
public static class CedulaArbitrary
{
    private static readonly int[] Weights = [1, 2, 1, 2, 1, 2, 1, 2, 1, 2];

    /// <summary>
    /// Generates valid 11-digit Dominican Cedula strings satisfying JCE series and Modulo-10 Luhn checksum rules.
    /// </summary>
    /// <returns>An FsCheck <see cref="Arbitrary{String}"/> of valid 11-digit Cedulas with shrinking support.</returns>
    public static Arbitrary<string> GenerateValid()
    {
        Gen<int> seriesGen = Gen.Frequency(
            (80, Gen.Choose(1, 155)),
            (12, Gen.Choose(223, 229)),
            (8, Gen.Constant(402)));
        Gen<int> sequenceGen = Gen.Choose(1, 9_999_999);

        Gen<string> gen = seriesGen.Zip(sequenceGen)
            .Select(static tuple => BuildValidCedula(tuple.Item1, tuple.Item2));

        return Arb.From(gen, ShrinkValid);
    }

    /// <summary>
    /// Generates 11-digit Cedula strings with an intentionally corrupted Luhn check digit.
    /// </summary>
    /// <returns>An FsCheck <see cref="Arbitrary{String}"/> of invalid Cedulas with shrinking support.</returns>
    public static Arbitrary<string> GenerateInvalid()
    {
        Gen<string> gen = GenerateValid().Generator
            .Select(static valid => CorruptCheckDigit(valid));

        return Arb.From(gen, ShrinkInvalid);
    }

    internal static string AppendCheckDigit(string base10)
    {
        int checkDigit = ComputeCheckDigit(base10);
        return string.Concat(base10, checkDigit.ToString(CultureInfo.InvariantCulture));
    }

    private static string BuildValidCedula(int series, int sequence)
    {
        string prefix = series.ToString("D3", CultureInfo.InvariantCulture);
        string middle = sequence.ToString("D7", CultureInfo.InvariantCulture);
        return AppendCheckDigit(string.Concat(prefix, middle));
    }

    private static string CorruptCheckDigit(string valid)
    {
        int actual = valid[10] - '0';
        int corrupted = (actual + 1) % 10;
        return string.Concat(valid.AsSpan(0, 10), corrupted.ToString(CultureInfo.InvariantCulture));
    }

    private static IEnumerable<string> ShrinkValid(string current)
    {
        if (string.IsNullOrEmpty(current) || current.Length != 11)
        {
            yield break;
        }

        const string canonicalMinimal = "00100000017";
        if (!string.Equals(current, canonicalMinimal, StringComparison.Ordinal))
        {
            yield return canonicalMinimal;
        }

        if (int.TryParse(current.AsSpan(0, 3), NumberStyles.None, CultureInfo.InvariantCulture, out int series) &&
            int.TryParse(current.AsSpan(3, 7), NumberStyles.None, CultureInfo.InvariantCulture, out int seq))
        {
            if (series > 1 && seq > 0)
            {
                yield return BuildValidCedula(1, seq);
            }

            if (seq > 1)
            {
                yield return BuildValidCedula(series, Math.Max(1, seq / 10));
            }
        }
    }

    private static IEnumerable<string> ShrinkInvalid(string current)
    {
        if (string.IsNullOrEmpty(current) || current.Length != 11)
        {
            yield break;
        }

        string minimalInvalid = CorruptCheckDigit("00100000017");
        if (!string.Equals(current, minimalInvalid, StringComparison.Ordinal))
        {
            yield return minimalInvalid;
        }
    }

    private static int ComputeCheckDigit(string base10)
    {
        int sum = 0;
        for (int i = 0; i < 10; i++)
        {
            int prod = (base10[i] - '0') * Weights[i];
            sum += (prod / 10) + (prod % 10);
        }

        return (10 - (sum % 10)) % 10;
    }
}
