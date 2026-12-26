// Copyright © Erickson Lopez. MIT License.
using System;
using System.Text.RegularExpressions;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents a commercial or industrial barcode supporting GS1 Modulo-10 validated symbologies
/// (GTIN-8, UPC-A / GTIN-12, EAN-13 / GTIN-13, retail variable-weight prefix 20–29, GTIN-14) and alphanumeric Code 128.
/// </summary>
public sealed partial record Barcode : StringValueObject<Barcode>
{
    [GeneratedRegex(@"^[A-Z0-9][A-Z0-9 .-]{2,79}$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 250)]
    private static partial Regex BarcodePattern();

    /// <summary>
    /// Gets the detected barcode symbology.
    /// </summary>
    public BarcodeSymbology Symbology { get; }

    /// <summary>
    /// Gets a value indicating whether this barcode is a 13-digit GS1 prefix 20–29 retail variable-weight or variable-price label.
    /// </summary>
    public bool IsRetailScaleBarcode => Symbology == BarcodeSymbology.RetailScaleEan13;

    private Barcode(string value) : base(value)
    {
        Symbology = DetectSymbology(value.AsSpan());
    }

    /// <summary>
    /// Creates a new <see cref="Barcode"/> instance after normalizing to uppercase and validating format rules.
    /// Numeric 8/12/13/14-digit strings validate their GS1 Modulo-10 check digit when <see cref="CreateGtin"/> or
    /// <see cref="Create(string?, bool)"/> with <c>enforceGs1CheckDigitForNumeric = true</c> is invoked.
    /// </summary>
    /// <param name="value">The raw barcode string representation.</param>
    /// <returns>A <see cref="Result{Barcode}"/> containing the created instance or a validation error.</returns>
    public static Result<Barcode> Create(string? value)
    {
        return StringPipeline.Required(value, nameof(Barcode), 3, 80,
            static n => new Barcode(n), StringPipeline.NormalizeTrimUpper,
            BarcodePattern(),
            "Barcode can contain uppercase letters, digits, spaces, periods, or hyphens.");
    }

    /// <summary>
    /// Creates a <see cref="Barcode"/> optionally enforcing strict GS1 Modulo-10 check-digit verification on 8, 12, 13, and 14-digit numeric barcodes.
    /// </summary>
    /// <param name="value">The raw barcode string representation.</param>
    /// <param name="enforceGs1CheckDigitForNumeric">When <see langword="true"/>, rejects 8/12/13/14-digit numeric barcodes with invalid Modulo-10 check digits.</param>
    /// <returns>A <see cref="Result{Barcode}"/> containing the validated instance or an error.</returns>
    public static Result<Barcode> Create(string? value, bool enforceGs1CheckDigitForNumeric)
    {
        Result<Barcode> baseResult = Create(value);
        if (baseResult.IsFailure || !enforceGs1CheckDigitForNumeric)
        {
            return baseResult;
        }

        ReadOnlySpan<char> span = baseResult.Value.Value.AsSpan();
        if (span.Length is 8 or 12 or 13 or 14 &&
            RetailScaleBarcodeParser.IsAllAsciiDigits(span) &&
            !RetailScaleBarcodeParser.IsValidGs1CheckDigit(span))
        {
            return Result<Barcode>.Failure(Error.Validation(
                "Barcode.InvalidCheckDigit",
                $"Numeric {span.Length}-digit GS1 barcode failed Modulo-10 check-digit verification."));
        }

        return baseResult;
    }

    /// <summary>
    /// Creates a strictly validated numeric GS1 GTIN barcode (GTIN-8, UPC-A/12, EAN-13, or GTIN-14) verifying the Modulo-10 check digit.
    /// </summary>
    /// <param name="digits">The 8, 12, 13, or 14-digit GTIN span.</param>
    /// <returns>A <see cref="Result{Barcode}"/> containing the validated GTIN barcode or an error.</returns>
    public static Result<Barcode> CreateGtin(ReadOnlySpan<char> digits)
    {
        ReadOnlySpan<char> trimmed = digits.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<Barcode>.Failure(Error.Validation(
                "Barcode.Required", "Barcode is required."));
        }

        if (trimmed.Length is not (8 or 12 or 13 or 14) || !RetailScaleBarcodeParser.IsAllAsciiDigits(trimmed))
        {
            return Result<Barcode>.Failure(Error.Validation(
                "Barcode.InvalidGtinFormat", "GTIN barcode must consist of exactly 8, 12, 13, or 14 ASCII digits."));
        }

        if (!RetailScaleBarcodeParser.IsValidGs1CheckDigit(trimmed))
        {
            return Result<Barcode>.Failure(Error.Validation(
                "Barcode.InvalidCheckDigit", "GTIN barcode failed GS1 Modulo-10 check-digit verification."));
        }

        return Result<Barcode>.Success(new Barcode(trimmed.ToString()));
    }

    /// <summary>
    /// Creates a validated 13-digit GS1 prefix 20–29 retail scale barcode after verifying its Modulo-10 check digit.
    /// </summary>
    /// <param name="digits">The 13-digit retail scale barcode span.</param>
    /// <returns>A <see cref="Result{Barcode}"/> containing the validated scale barcode or an error.</returns>
    public static Result<Barcode> CreateWeighted(ReadOnlySpan<char> digits)
    {
        Result<RetailScaleBarcodeData> parsed = RetailScaleBarcodeParser.Parse(digits);
        if (parsed.IsFailure)
        {
            return Result<Barcode>.Failure(parsed.Error);
        }

        return Result<Barcode>.Success(new Barcode(digits.Trim().ToString()));
    }

    /// <summary>
    /// Verifies the GS1 Modulo-10 check digit for an 8, 12, 13, or 14-digit numeric barcode span.
    /// </summary>
    /// <param name="digits">The candidate numeric barcode span.</param>
    /// <returns><see langword="true"/> if valid; otherwise, <see langword="false"/>.</returns>
    public static bool IsValidGs1CheckDigit(ReadOnlySpan<char> digits)
        => RetailScaleBarcodeParser.IsValidGs1CheckDigit(digits);

    /// <summary>
    /// Attempts to extract retail scale PLU and embedded weight/price data when this barcode is a 13-digit prefix 20–29 EAN-13.
    /// </summary>
    /// <param name="scaleData">When successful, receives the parsed <see cref="RetailScaleBarcodeData"/>.</param>
    /// <param name="mode">The scale measure encoding mode.</param>
    /// <returns><see langword="true"/> if this barcode is a valid prefix 20–29 scale EAN-13; otherwise <see langword="false"/>.</returns>
    public bool TryParseRetailScale(
        out RetailScaleBarcodeData scaleData,
        RetailScaleEncodingMode mode = RetailScaleEncodingMode.AutoByPrefix29)
    {
        Result<RetailScaleBarcodeData> res = RetailScaleBarcodeParser.Parse(Value.AsSpan(), mode);
        if (res.IsSuccess)
        {
            scaleData = res.Value;
            return true;
        }

        scaleData = default;
        return false;
    }

    private static BarcodeSymbology DetectSymbology(ReadOnlySpan<char> value)
    {
        if (!RetailScaleBarcodeParser.IsAllAsciiDigits(value) || !RetailScaleBarcodeParser.IsValidGs1CheckDigit(value))
        {
            return BarcodeSymbology.Code128;
        }

        return value.Length switch
        {
            8 => BarcodeSymbology.Gtin8,
            12 => BarcodeSymbology.UpcA,
            13 when value[0] == '2' => BarcodeSymbology.RetailScaleEan13,
            13 => BarcodeSymbology.Ean13,
            14 => BarcodeSymbology.Gtin14,
            _ => BarcodeSymbology.Code128
        };
    }
}
