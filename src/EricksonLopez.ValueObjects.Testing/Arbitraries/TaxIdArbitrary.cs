// Copyright © Erickson Lopez. MIT License.
using FsCheck;

namespace EricksonLopez.ValueObjects.Testing.Arbitraries;

/// <summary>
/// Provides weighted FsCheck generators combining Dominican Republic 9-digit corporate RNCs (60%)
/// and 11-digit individual Cedulas (40%).
/// </summary>
/// <remarks>
/// Prefer <see cref="DominicanTaxIdArbitrary"/> when explicit jurisdictional naming is desired.
/// </remarks>
public static class TaxIdArbitrary
{
    /// <summary>
    /// Generates valid Dominican taxpayer identifier strings (RNC or Cedula).
    /// </summary>
    /// <returns>An FsCheck <see cref="Arbitrary{String}"/> of valid Dominican tax IDs.</returns>
    public static Arbitrary<string> GenerateValid() => DominicanTaxIdArbitrary.GenerateValid();

    /// <summary>
    /// Generates checksum-corrupted Dominican taxpayer identifier strings (RNC or Cedula).
    /// </summary>
    /// <returns>An FsCheck <see cref="Arbitrary{String}"/> of invalid Dominican tax IDs.</returns>
    public static Arbitrary<string> GenerateInvalid() => DominicanTaxIdArbitrary.GenerateInvalid();
}
