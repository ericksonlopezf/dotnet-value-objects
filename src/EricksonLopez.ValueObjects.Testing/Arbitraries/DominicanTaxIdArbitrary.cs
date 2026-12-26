// Copyright © Erickson Lopez. MIT License.
using System.Collections.Generic;
using FsCheck;
using FsCheck.Fluent;

namespace EricksonLopez.ValueObjects.Testing.Arbitraries;

/// <summary>
/// Provides weighted FsCheck generators and shrinkers combining Dominican Republic
/// 9-digit corporate RNCs (60%) and 11-digit individual Cedulas (40%).
/// </summary>
public static class DominicanTaxIdArbitrary
{
    /// <summary>
    /// Generates valid Dominican taxpayer identifier strings (9-digit RNC or 11-digit Cedula).
    /// </summary>
    /// <returns>An FsCheck <see cref="Arbitrary{String}"/> of valid Dominican tax IDs with shrinking support.</returns>
    public static Arbitrary<string> GenerateValid()
    {
        Arbitrary<string> rncArb = RncArbitrary.GenerateValid();
        Arbitrary<string> cedulaArb = CedulaArbitrary.GenerateValid();

        Gen<string> gen = Gen.Frequency(
            (60, rncArb.Generator),
            (40, cedulaArb.Generator));

        return Arb.From(gen, id => ShrinkTaxId(id, rncArb, cedulaArb));
    }

    /// <summary>
    /// Generates checksum-corrupted Dominican taxpayer identifier strings (9-digit RNC or 11-digit Cedula).
    /// </summary>
    /// <returns>An FsCheck <see cref="Arbitrary{String}"/> of invalid Dominican tax IDs with shrinking support.</returns>
    public static Arbitrary<string> GenerateInvalid()
    {
        Arbitrary<string> rncArb = RncArbitrary.GenerateInvalid();
        Arbitrary<string> cedulaArb = CedulaArbitrary.GenerateInvalid();

        Gen<string> gen = Gen.Frequency(
            (60, rncArb.Generator),
            (40, cedulaArb.Generator));

        return Arb.From(gen, id => ShrinkTaxId(id, rncArb, cedulaArb));
    }

    private static IEnumerable<string> ShrinkTaxId(string current, Arbitrary<string> rncArb, Arbitrary<string> cedulaArb)
    {
        if (string.IsNullOrEmpty(current))
        {
            yield break;
        }

        if (current.Length == 9)
        {
            foreach (string shrunk in rncArb.Shrinker(current))
            {
                yield return shrunk;
            }
        }
        else if (current.Length == 11)
        {
            foreach (string shrunk in cedulaArb.Shrinker(current))
            {
                yield return shrunk;
            }
        }
    }
}
