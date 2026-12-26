// Copyright © Erickson Lopez. MIT License.
using System.Globalization;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents the zero-allocation parsed fields of a 13-digit GS1 prefix <c>02</c> or <c>20</c>–<c>29</c> variable-weight or variable-price retail scale barcode.
/// </summary>
public readonly record struct RetailScaleBarcodeData : IValueObject<RetailScaleBarcodeData>
{
    private readonly string? _itemPlu;

    /// <summary>Gets the 2-digit in-store restricted circulation prefix (<c>02</c> or <c>20</c>–<c>29</c>).</summary>
    public int Prefix { get; }

    /// <summary>Gets the 5-digit item PLU / internal article code (positions 3–7).</summary>
    public string ItemPlu => _itemPlu ?? string.Empty;

    /// <summary>Gets the raw integer value encoded in positions 8–12 (0–99999).</summary>
    public int RawMeasureValue { get; }

    /// <summary>Gets a value indicating whether the embedded payload represents a monetary price rather than a physical weight.</summary>
    public bool IsPriceEncoded { get; }

    /// <summary>Gets the decoded weight (in kg or lb depending on mode) when <see cref="IsPriceEncoded"/> is <see langword="false"/>; otherwise <see langword="null"/>.</summary>
    public decimal? EmbeddedWeight { get; }

    /// <summary>Gets the decoded monetary price when <see cref="IsPriceEncoded"/> is <see langword="true"/>; otherwise <see langword="null"/>.</summary>
    public decimal? EmbeddedPrice { get; }

    /// <summary>Gets the verified Modulo-10 check digit (position 13).</summary>
    public int CheckDigit { get; }

    /// <summary>Gets a value indicating whether this struct was initialized by <see cref="RetailScaleBarcodeParser"/>.</summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_itemPlu);

    internal RetailScaleBarcodeData(
        int prefix,
        string itemPlu,
        int rawMeasureValue,
        bool isPriceEncoded,
        decimal? embeddedWeight,
        decimal? embeddedPrice,
        int checkDigit)
    {
        Prefix = prefix;
        _itemPlu = itemPlu;
        RawMeasureValue = rawMeasureValue;
        IsPriceEncoded = isPriceEncoded;
        EmbeddedWeight = embeddedWeight;
        EmbeddedPrice = embeddedPrice;
        CheckDigit = checkDigit;
    }

    /// <summary>
    /// Formats the reconstructed 13-digit barcode string, or returns <see cref="string.Empty"/> when uninitialized.
    /// </summary>
    /// <returns>The 13-digit barcode string when initialized; otherwise <see cref="string.Empty"/>.</returns>
    public override string ToString() =>
        !IsInitialized
            ? string.Empty
            : string.Concat(
                Prefix.ToString("D2", CultureInfo.InvariantCulture),
                ItemPlu,
                RawMeasureValue.ToString("D5", CultureInfo.InvariantCulture),
                CheckDigit.ToString(CultureInfo.InvariantCulture));
}
