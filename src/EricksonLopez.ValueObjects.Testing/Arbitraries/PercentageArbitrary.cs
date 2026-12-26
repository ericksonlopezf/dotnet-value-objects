// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using FsCheck;
using FsCheck.Fluent;

namespace EricksonLopez.ValueObjects.Testing.Arbitraries;

/// <summary>
/// Provides FsCheck <see cref="Arbitrary{Percentage}"/> generators and shrinkers across <c>0%</c> to <c>100%</c>
/// covering boundaries and up to 6 decimal places.
/// </summary>
public static class PercentageArbitrary
{
    private static readonly long[] PowersOfTen =
    [
        1L,
        10L,
        100L,
        1_000L,
        10_000L,
        100_000L,
        1_000_000L
    ];

    /// <summary>
    /// Generates valid <see cref="Percentage"/> instances between 0% and 100% across 0–6 decimal scales.
    /// </summary>
    /// <param name="decimals">Explicit decimal scale (0–6), or <c>-1</c> to generate mixed 0–6 decimal precision.</param>
    /// <returns>An FsCheck <see cref="Arbitrary{Percentage}"/> generator with shrinking support.</returns>
    public static Arbitrary<Percentage> Generate(int decimals = -1)
    {
        Gen<Percentage> zeroGen = Gen.Constant(Percentage.Zero);
        Gen<Percentage> halfGen = Gen.Constant(Percentage.Create(50m).Value);
        Gen<Percentage> hundredGen = Gen.Constant(Percentage.Hundred);

        if (decimals >= 0)
        {
            int clamped = Math.Clamp(decimals, 0, 6);
            long factor = PowersOfTen[clamped];
            int maxUnits = (int)(100L * factor);

            Gen<Percentage> fixedScaleGen = Gen.Choose(0, maxUnits)
                .Select(units => Percentage.Create(units / (decimal)factor).Value);

            Gen<Percentage> combinedFixed = Gen.Frequency(
                (10, zeroGen),
                (10, halfGen),
                (10, hundredGen),
                (70, fixedScaleGen));

            return Arb.From(combinedFixed, value => ShrinkPercentage(value, clamped));
        }

        Gen<Percentage> standardFourDecGen = Gen.Choose(0, 1_000_000)
            .Select(static i => Percentage.Create(i / 10_000m).Value);
        Gen<Percentage> fineSixDecGen = Gen.Choose(0, 99)
            .Zip(Gen.Choose(0, 999_999))
            .Select(static tuple => Percentage.Create(tuple.Item1 + (tuple.Item2 / 1_000_000m)).Value);

        Gen<Percentage> gen = Gen.Frequency(
            (10, zeroGen),
            (5, halfGen),
            (10, hundredGen),
            (45, standardFourDecGen),
            (30, fineSixDecGen));

        return Arb.From(gen, static value => ShrinkPercentage(value, 4));
    }

    private static IEnumerable<Percentage> ShrinkPercentage(Percentage current, int decimals)
    {
        if (!current.IsInitialized || current.Value == 0m)
        {
            yield break;
        }

        yield return Percentage.Zero;

        decimal truncated = Math.Truncate(current.Value);
        if (truncated != current.Value && truncated > 0m)
        {
            yield return Percentage.Create(truncated).Value;
        }

        decimal halved = Math.Round(current.Value / 2m, decimals, MidpointRounding.AwayFromZero);
        if (halved != current.Value && halved > 0m)
        {
            yield return Percentage.Create(halved).Value;
        }
    }
}
