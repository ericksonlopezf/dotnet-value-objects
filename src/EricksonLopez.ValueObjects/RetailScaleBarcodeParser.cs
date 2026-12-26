// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Zero-allocation parser and GS1 Modulo-10 checksum calculator for GTIN-8/12/13/14 and
/// retail variable-weight/variable-price scale barcodes (EAN-13 prefixes <c>20</c>–<c>29</c>).
/// </summary>
public static class RetailScaleBarcodeParser
{
    /// <summary>
    /// Verifies the standard GS1 Modulo-10 check digit for 8, 12, 13, or 14-digit GTIN spans.
    /// </summary>
    /// <param name="digits">The candidate numeric GTIN span.</param>
    /// <returns><see langword="true"/> if <paramref name="digits"/> has a valid length, contains only ASCII digits, and matches its GS1 Modulo-10 check digit.</returns>
    public static bool IsValidGs1CheckDigit(ReadOnlySpan<char> digits)
    {
        if (digits.Length is not (8 or 12 or 13 or 14) || !IsAllAsciiDigits(digits))
        {
            return false;
        }

        int expected = ComputeGs1CheckDigit(digits.Slice(0, digits.Length - 1));
        return (digits[digits.Length - 1] - '0') == expected;
    }

    /// <summary>
    /// Computes the GS1 Modulo-10 check digit (0–9) for a data payload span (7, 11, 12, or 13 digits).
    /// </summary>
    /// <param name="payloadWithoutCheckDigit">The numeric GTIN payload excluding the trailing check digit.</param>
    /// <returns>The GS1 Modulo-10 check digit between 0 and 9, or <c>-1</c> if the input is empty or non-numeric.</returns>
    public static int ComputeGs1CheckDigit(ReadOnlySpan<char> payloadWithoutCheckDigit)
    {
        if (payloadWithoutCheckDigit.IsEmpty || !IsAllAsciiDigits(payloadWithoutCheckDigit))
        {
            return -1;
        }

        int sum = 0;
        int len = payloadWithoutCheckDigit.Length;
        for (int i = 0; i < len; i++)
        {
            int digit = payloadWithoutCheckDigit[i] - '0';
            int posFromRight = len - i;
            int weight = (posFromRight & 1) == 1 ? 3 : 1;
            sum += digit * weight;
        }

        return (10 - (sum % 10)) % 10;
    }

    /// <summary>
    /// Parses a 13-digit EAN-13 retail scale barcode (prefixes <c>20</c>–<c>29</c>) after verifying its GS1 Modulo-10 check digit.
    /// </summary>
    /// <param name="rawBarcode">The raw 13-digit scale barcode span.</param>
    /// <param name="mode">The weight/price encoding mode (defaults to <see cref="RetailScaleEncodingMode.AutoByPrefix29"/>).</param>
    /// <returns>A <see cref="Result{RetailScaleBarcodeData}"/> containing the extracted PLU and embedded weight/price or a validation error.</returns>
    public static Result<RetailScaleBarcodeData> Parse(
        ReadOnlySpan<char> rawBarcode,
        RetailScaleEncodingMode mode = RetailScaleEncodingMode.AutoByPrefix29)
    {
        if ((uint)mode > (uint)RetailScaleEncodingMode.PriceCents)
        {
            return Result<RetailScaleBarcodeData>.Failure(Error.Validation(
                "Barcode.InvalidEncodingMode",
                $"Unsupported retail scale encoding mode '{mode}'."));
        }

        ReadOnlySpan<char> trimmed = rawBarcode.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<RetailScaleBarcodeData>.Failure(Error.Validation(
                "Barcode.Required", "Scale barcode cannot be empty."));
        }

        if (trimmed.Length != 13 || !IsAllAsciiDigits(trimmed))
        {
            return Result<RetailScaleBarcodeData>.Failure(Error.Validation(
                "Barcode.ScaleInvalidLengthOrFormat", "Retail scale barcode must contain exactly 13 ASCII digits."));
        }

        bool isVariableMeasurePrefix = trimmed[0] == '2' || (trimmed[0] == '0' && trimmed[1] == '2');
        if (!isVariableMeasurePrefix)
        {
            return Result<RetailScaleBarcodeData>.Failure(Error.Validation(
                "Barcode.ScaleInvalidPrefix", "Retail scale barcode must start with GS1 restricted circulation prefix 02 or 20–29."));
        }

        if (!IsValidGs1CheckDigit(trimmed))
        {
            return Result<RetailScaleBarcodeData>.Failure(Error.Validation(
                "Barcode.InvalidCheckDigit", "Retail scale EAN-13 check digit failed GS1 Modulo-10 verification."));
        }

        int prefix = ((trimmed[0] - '0') * 10) + (trimmed[1] - '0');
        string itemPlu = trimmed.Slice(2, 5).ToString();

        int rawMeasure = 0;
        for (int i = 7; i < 12; i++)
        {
            rawMeasure = (rawMeasure * 10) + (trimmed[i] - '0');
        }

        int checkDigit = trimmed[12] - '0';
        bool isPrice = mode == RetailScaleEncodingMode.PriceCents ||
                       (mode == RetailScaleEncodingMode.AutoByPrefix29 && prefix == 29);

        if (isPrice)
        {
            decimal price = rawMeasure / 100m;
            return Result<RetailScaleBarcodeData>.Success(
                new RetailScaleBarcodeData(prefix, itemPlu, rawMeasure, true, null, price, checkDigit));
        }

        decimal divisor = mode == RetailScaleEncodingMode.WeightHundredthsPound ? 100m : 1000m;
        decimal weight = rawMeasure / divisor;
        return Result<RetailScaleBarcodeData>.Success(
            new RetailScaleBarcodeData(prefix, itemPlu, rawMeasure, false, weight, null, checkDigit));
    }

    internal static bool IsAllAsciiDigits(ReadOnlySpan<char> span)
    {
        if (span.IsEmpty)
        {
            return false;
        }

        for (int i = 0; i < span.Length; i++)
        {
            char c = span[i];
            if (c < '0' || c > '9')
            {
                return false;
            }
        }

        return true;
    }
}
