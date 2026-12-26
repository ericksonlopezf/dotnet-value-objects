// Copyright © Erickson Lopez. MIT License.
namespace EricksonLopez.ValueObjects;

/// <summary>
/// Identifies the detected barcode symbology for a validated <see cref="Barcode"/>.
/// </summary>
public enum BarcodeSymbology
{
    /// <summary>Alphanumeric industrial symbology (Code 128, GS1-128, Code 39).</summary>
    Code128 = 0,

    /// <summary>8-digit GS1 GTIN-8 / EAN-8 with Modulo-10 check digit.</summary>
    Gtin8 = 1,

    /// <summary>12-digit GS1 GTIN-12 / UPC-A with Modulo-10 check digit.</summary>
    UpcA = 2,

    /// <summary>13-digit GS1 GTIN-13 / EAN-13 standard item barcode with Modulo-10 check digit.</summary>
    Ean13 = 3,

    /// <summary>13-digit GS1 EAN-13 in-store variable-weight / variable-price scale barcode (prefix 20–29) with Modulo-10 check digit.</summary>
    RetailScaleEan13 = 4,

    /// <summary>14-digit GS1 GTIN-14 logistics case/pallet barcode with Modulo-10 check digit.</summary>
    Gtin14 = 5
}
