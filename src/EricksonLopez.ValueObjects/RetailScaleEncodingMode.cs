// Copyright © Erickson Lopez. MIT License.
namespace EricksonLopez.ValueObjects;

/// <summary>
/// Specifies how the 5-digit measure payload (positions 8–12) in a prefix 20–29 retail scale EAN-13 barcode is interpreted.
/// </summary>
public enum RetailScaleEncodingMode
{
    /// <summary>
    /// Interprets prefixes 20–28 as weight in grams (<c>value / 1000</c> kg) and prefix 29 as price in cents (<c>value / 100</c>).
    /// </summary>
    AutoByPrefix29 = 0,

    /// <summary>
    /// Interprets the 5-digit payload as weight in grams (<c>0.001</c> kg precision).
    /// </summary>
    WeightGrams = 1,

    /// <summary>
    /// Interprets the 5-digit payload as weight in hundredths of a pound (<c>0.01</c> lb precision).
    /// </summary>
    WeightHundredthsPound = 2,

    /// <summary>
    /// Interprets the 5-digit payload as monetary price in minor currency units / cents (<c>0.01</c> precision).
    /// </summary>
    PriceCents = 3
}
