// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Validates Dominican Republic DGII Comprobante Fiscal (NCF Series B, e-CF Series E, and historical Series A/P/Q)
/// structural rules, modified NCF reference invariants (Credit/Debit Notes), ITBIS ceiling limits,
/// and Norma General 07-2018 Final Consumer Anonymity Threshold (RD$250,000.00) enforcement.
/// </summary>
public static class DgiiNcfValidator
{
    private static bool IsValidStandardType(string documentType) =>
        documentType is "01" or "02" or "03" or "04" or "11" or "12" or "13" or "14" or "15" or "16" or "17";

    private static bool IsValidElectronicType(string documentType) =>
        documentType is "31" or "32" or "33" or "34" or "41" or "43" or "44" or "45" or "46" or "47";

    /// <summary>
    /// Represents the statutory threshold in Dominican Pesos (RD$250,000.00) under DGII Norma General 07-2018 above which
    /// final consumer invoices (Types 02 and 32) require buyer RNC or Cédula identification.
    /// </summary>
    public const decimal ConsumerAnonymityThresholdDop = 250_000.00m;

    /// <summary>
    /// Checks whether an NCF string is valid according to DGII structural, series, type, and length rules.
    /// </summary>
    /// <param name="ncf">The NCF string to validate.</param>
    /// <returns><see langword="true"/> if valid; otherwise, <see langword="false"/>.</returns>
    public static bool IsValid(string? ncf) => Validate(ncf) is null;

    /// <summary>
    /// Validates an NCF string against DGII series, length, document type, and ASCII numeric sequence constraints.
    /// </summary>
    /// <param name="ncf">The NCF string to validate.</param>
    /// <returns><see langword="null"/> if valid; otherwise, a descriptive validation error message.</returns>
    public static string? Validate(string? ncf)
    {
        if (string.IsNullOrWhiteSpace(ncf))
        {
            return "Invalid NCF length.";
        }

        ReadOnlySpan<char> trimmed = ncf.AsSpan().Trim();
        if (trimmed.IsEmpty || trimmed.Length > 32)
        {
            return "Invalid NCF length.";
        }

        char series = char.ToUpperInvariant(trimmed[0]);
        if (series is not ('B' or 'E' or 'A' or 'P' or 'Q'))
        {
            return "Invalid NCF series.";
        }

        if (series == 'B' && trimmed.Length != 11)
        {
            return "Invalid NCF length (Series B must have 11 characters).";
        }

        if (series == 'E' && trimmed.Length != 13)
        {
            return "Invalid NCF length (Series E must have 13 characters).";
        }

        bool isHistorical = series is 'A' or 'P' or 'Q';
        if (isHistorical && trimmed.Length != 19)
        {
            return "Invalid NCF length (Historical series must have 19 characters).";
        }

        for (int i = 1; i < trimmed.Length; i++)
        {
            if (!char.IsAsciiDigit(trimmed[i]))
            {
                return "Invalid NCF numeric sequence.";
            }
        }

        // Legacy 19-char NCF (Norma 01-2007): Series[0] + Division[1..3] + IssuingPoint[3..6] + PrintArea[6..9] + Type[9..11] + Sequence[11..19]
        string documentType = isHistorical
            ? trimmed.Slice(9, 2).ToString()
            : trimmed.Slice(1, 2).ToString();

        if (series == 'E')
        {
            if (!IsValidElectronicType(documentType))
            {
                return "Invalid NCF document type for Series E (must be e-CF 31-47).";
            }
        }
        else if (!IsValidStandardType(documentType))
        {
            return series == 'B'
                ? "Invalid NCF document type for Series B (must be standard 01-17)."
                : "Invalid NCF document type for historical series (must be standard 01-17).";
        }

        ReadOnlySpan<char> sequenceSpan = isHistorical ? trimmed.Slice(11, 8) : trimmed[3..];
        bool hasNonZeroDigit = false;
        foreach (char c in sequenceSpan)
        {
            if (c != '0')
            {
                hasNonZeroDigit = true;
                break;
            }
        }

        if (!hasNonZeroDigit)
        {
            return "NCF sequence cannot be zero.";
        }

        return null;
    }

    /// <summary>
    /// Validates modified NCF reference rules:
    /// <list type="bullet">
    /// <item><description>Credit Notes (04, 34) and Debit Notes (03, 33) MUST modify another valid NCF.</description></item>
    /// <item><description>Other invoice types CANNOT modify another NCF.</description></item>
    /// </list>
    /// </summary>
    /// <param name="documentNcf">The primary document NCF.</param>
    /// <param name="modifiedNcf">The referenced modified NCF, if any.</param>
    /// <returns><see langword="null"/> if valid; otherwise, a descriptive validation error message.</returns>
    public static string? ValidateModifiedNcf(string? documentNcf, string? modifiedNcf)
    {
        if (string.IsNullOrWhiteSpace(documentNcf))
        {
            return null;
        }

        if (!TryExtractDocumentType(documentNcf, out string documentType))
        {
            return "Invalid document NCF.";
        }

        bool isNote = documentType is "03" or "04" or "33" or "34";

        if (isNote)
        {
            if (string.IsNullOrWhiteSpace(modifiedNcf))
            {
                return "Document types 03, 04, 33, and 34 must modify another NCF.";
            }

            string? err = Validate(modifiedNcf);
            if (err is not null)
            {
                return $"Modified NCF is invalid: {err}";
            }

            return null;
        }

        if (!string.IsNullOrWhiteSpace(modifiedNcf))
        {
            return "This document type cannot modify another NCF.";
        }

        return null;
    }

    /// <summary>
    /// Validates ITBIS billed ceiling: billed ITBIS cannot exceed <c>(taxableAmount * itbisRate) + tolerance</c> (default 5 cents).
    /// </summary>
    /// <param name="itbis">The billed ITBIS tax amount.</param>
    /// <param name="taxableAmount">The base taxable invoice amount.</param>
    /// <param name="itbisRate">The applicable ITBIS rate (default 0.18m / 18%).</param>
    /// <param name="tolerance">Rounding tolerance in currency units (default 0.05m).</param>
    /// <returns><see langword="null"/> if valid; otherwise, a descriptive validation error message.</returns>
    public static string? ValidateItbisCeiling(decimal itbis, decimal taxableAmount, decimal itbisRate = 0.18m, decimal tolerance = 0.05m)
    {
        if (itbis < 0m)
        {
            return "Billed ITBIS cannot be negative.";
        }

        if (taxableAmount < 0m)
        {
            return "Taxable amount cannot be negative.";
        }

        if (itbisRate <= 0m)
        {
            itbisRate = 0.18m;
        }
        else if (itbisRate > 1.0m)
        {
            itbisRate /= 100m;
        }

        decimal maxItbis = Math.Round(taxableAmount * itbisRate, 2, MidpointRounding.AwayFromZero);
        if (itbis > maxItbis + tolerance)
        {
            string pct = (itbisRate * 100m).ToString("0.##", CultureInfo.InvariantCulture);
            return $"Billed ITBIS cannot exceed {pct}% of the billed amount.";
        }

        return null;
    }

    /// <summary>
    /// Enforces DGII Norma General 07-2018 Final Consumer Anonymity Threshold (RD$250,000.00):
    /// Invoices for final consumers (type 02 or 32) with total &gt;= RD$250,000.00 must include a valid customer RNC or Cédula.
    /// </summary>
    /// <param name="ncf">The invoice NCF.</param>
    /// <param name="totalAmount">The invoice total amount in DOP.</param>
    /// <param name="customerTaxId">The buyer's RNC or Cédula.</param>
    /// <returns><see langword="null"/> if valid; otherwise, a descriptive validation error message.</returns>
    public static string? ValidateConsumerAnonymity(string? ncf, decimal totalAmount, string? customerTaxId)
    {
        if (string.IsNullOrWhiteSpace(ncf))
        {
            return null;
        }

        if (!TryExtractDocumentType(ncf, out string documentType))
        {
            return null;
        }

        bool isConsumer = documentType is "02" or "32";

        if (isConsumer && totalAmount >= ConsumerAnonymityThresholdDop)
        {
            if (string.IsNullOrWhiteSpace(customerTaxId))
            {
                return "Final consumer invoices of RD$250,000 or more require the buyer's RNC or Cedula.";
            }

            var taxIdResult = TaxpayerId.Create(customerTaxId);
            if (taxIdResult.IsFailure)
            {
                return "Buyer's RNC or Cedula is invalid for final consumer invoices >= RD$250,000.";
            }
        }

        return null;
    }

    /// <summary>
    /// Returns the official Spanish descriptive name of a DGII NCF or e-CF document type code.
    /// </summary>
    /// <param name="documentType">The 2-digit document type code (e.g., "01", "31").</param>
    /// <returns>The official DGII document type name, or "Unknown" if unrecognized.</returns>
    public static string GetDocumentTypeName(string? documentType)
    {
        return documentType switch
        {
            "01" => "Factura de Crédito Fiscal",
            "02" => "Factura de Consumo",
            "03" => "Nota de Débito",
            "04" => "Nota de Crédito",
            "11" => "Comprobante de Compras (Proveedores Informales)",
            "12" => "Registro Único de Ingresos",
            "13" => "Gastos Menores",
            "14" => "Regímenes Especiales de Tributación",
            "15" => "Comprobante Gubernamental",
            "16" => "Comprobante para Exportaciones",
            "17" => "Pagos al Exterior",
            "31" => "Factura de Crédito Fiscal Electrónica (e-CF)",
            "32" => "Factura de Consumo Electrónica (e-CF)",
            "33" => "Nota de Débito Electrónica (e-CF)",
            "34" => "Nota de Crédito Electrónica (e-CF)",
            "41" => "Comprobante Electrónico de Compras (e-CF)",
            "43" => "Gastos Menores Electrónico (e-CF)",
            "44" => "Regímenes Especiales Electrónico (e-CF)",
            "45" => "Comprobante Gubernamental Electrónico (e-CF)",
            "46" => "Comprobante para Exportaciones Electrónico (e-CF)",
            "47" => "Comprobante para Pagos al Exterior Electrónico (e-CF)",
            _ => "Unknown"
        };
    }

    private static bool TryExtractDocumentType(string rawNcf, out string documentType)
    {
        ReadOnlySpan<char> trimmed = rawNcf.AsSpan().Trim();
        if (trimmed.Length < 3)
        {
            documentType = string.Empty;
            return false;
        }

        char series = char.ToUpperInvariant(trimmed[0]);
        if (series is 'A' or 'P' or 'Q')
        {
            if (trimmed.Length != 19)
            {
                documentType = string.Empty;
                return false;
            }

            documentType = trimmed.Slice(9, 2).ToString();
            return true;
        }

        documentType = trimmed.Slice(1, 2).ToString();
        return true;
    }
}
