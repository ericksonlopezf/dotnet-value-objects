// Copyright © Erickson Lopez. MIT License.
namespace EricksonLopez.ValueObjects;

/// <summary>
/// Defines the supported linear dimension units for packaging, warehousing, and freight volumetrics.
/// </summary>
public enum DimensionUnit
{
    /// <summary>Millimeter (<c>mm</c>, 0.1 cm).</summary>
    Millimeter = 0,

    /// <summary>Centimeter (<c>cm</c>).</summary>
    Centimeter = 1,

    /// <summary>Meter (<c>m</c>, 100 cm).</summary>
    Meter = 2,

    /// <summary>Inch (<c>in</c>, 2.54 cm).</summary>
    Inch = 3,

    /// <summary>Foot (<c>ft</c>, 30.48 cm).</summary>
    Foot = 4
}
