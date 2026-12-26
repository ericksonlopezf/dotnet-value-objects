// Copyright © Erickson Lopez. MIT License.
namespace EricksonLopez.ValueObjects;

/// <summary>
/// Specifies supported mass and weight units for industrial, retail scale, and logistics operations.
/// </summary>
public enum WeightUnit
{
    /// <summary>Represents the milligram unit (<c>mg</c>, 0.000001 kg).</summary>
    Milligram = 0,

    /// <summary>Represents the gram unit (<c>g</c>, 0.001 kg).</summary>
    Gram = 1,

    /// <summary>Represents the kilogram unit (<c>kg</c>, SI base unit).</summary>
    Kilogram = 2,

    /// <summary>Represents the metric ton unit (<c>t</c>, 1000 kg).</summary>
    MetricTon = 3,

    /// <summary>Represents the avoirdupois ounce unit (<c>oz</c>, 0.028349523125 kg).</summary>
    Ounce = 4,

    /// <summary>Represents the avoirdupois pound unit (<c>lb</c>, 0.45359237 kg).</summary>
    Pound = 5
}
