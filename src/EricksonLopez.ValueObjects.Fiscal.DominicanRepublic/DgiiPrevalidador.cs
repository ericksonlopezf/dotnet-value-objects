// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Provides offline deterministic validation and <c>.DES</c> packaging matching DGII Prevalidador v4.0.0.9 rules
/// for Dominican statutory tax formats <c>606</c> (23 columns), <c>607</c> (23 columns), <c>608</c> (3 columns),
/// <c>609</c> (13 columns), and <c>623</c> (7 columns), backed by canonical <see cref="RncStruct"/> and <see cref="Cedula"/> checksums.
/// </summary>
public static class DgiiPrevalidador
{
    private const byte DesXorKey = 0x05;

    /// <summary>
    /// Validates a pipe-delimited DGII Format 606 (Purchases of Goods and Services, 23 detail columns) submission text.
    /// </summary>
    /// <param name="fileContent">The full pipe-delimited 606 text content.</param>
    /// <param name="expectedIssuerTaxId">Optional expected issuer RNC/Cédula.</param>
    /// <returns>A <see cref="Result{DgiiPrevalidationReport}"/> containing the validation report.</returns>
    public static Result<DgiiPrevalidationReport> Validate606(string? fileContent, string? expectedIssuerTaxId = null)
        => ValidatePipeFormat(fileContent, "606", expectedColumns: 23, expectedIssuerTaxId, Validate606Row);

    /// <summary>
    /// Validates a pipe-delimited DGII Format 607 (Sales of Goods and Services, 23 detail columns) submission text.
    /// </summary>
    /// <param name="fileContent">The full pipe-delimited 607 text content.</param>
    /// <param name="expectedIssuerTaxId">Optional expected issuer RNC/Cédula.</param>
    /// <returns>A <see cref="Result{DgiiPrevalidationReport}"/> containing the validation report.</returns>
    public static Result<DgiiPrevalidationReport> Validate607(string? fileContent, string? expectedIssuerTaxId = null)
        => ValidatePipeFormat(fileContent, "607", expectedColumns: 23, expectedIssuerTaxId, Validate607Row);

    /// <summary>
    /// Validates a pipe-delimited DGII Format 608 (Cancelled NCFs, 3 detail columns, annulment types <c>01</c>–<c>10</c>) submission text.
    /// </summary>
    /// <param name="fileContent">The full pipe-delimited 608 text content.</param>
    /// <param name="expectedIssuerTaxId">Optional expected issuer RNC/Cédula.</param>
    /// <returns>A <see cref="Result{DgiiPrevalidationReport}"/> containing the validation report.</returns>
    public static Result<DgiiPrevalidationReport> Validate608(string? fileContent, string? expectedIssuerTaxId = null)
        => ValidatePipeFormat(fileContent, "608", expectedColumns: 3, expectedIssuerTaxId, Validate608Row);

    /// <summary>
    /// Validates a pipe-delimited DGII Format 609 (Foreign Payments, 13 detail columns) submission text.
    /// </summary>
    /// <param name="fileContent">The full pipe-delimited 609 text content.</param>
    /// <param name="expectedIssuerTaxId">Optional expected issuer RNC/Cédula.</param>
    /// <returns>A <see cref="Result{DgiiPrevalidationReport}"/> containing the validation report.</returns>
    public static Result<DgiiPrevalidationReport> Validate609(string? fileContent, string? expectedIssuerTaxId = null)
        => ValidatePipeFormat(fileContent, "609", expectedColumns: 13, expectedIssuerTaxId, Validate609Row);

    /// <summary>
    /// Validates a pipe-delimited DGII Format 623 (State Withholdings, 7 detail columns) submission text.
    /// </summary>
    /// <param name="fileContent">The full pipe-delimited 623 text content.</param>
    /// <param name="expectedIssuerTaxId">Optional expected issuer RNC/Cédula.</param>
    /// <returns>A <see cref="Result{DgiiPrevalidationReport}"/> containing the validation report.</returns>
    public static Result<DgiiPrevalidationReport> Validate623(string? fileContent, string? expectedIssuerTaxId = null)
        => ValidatePipeFormat(fileContent, "623", expectedColumns: 7, expectedIssuerTaxId, Validate623Row);

    /// <summary>
    /// Builds a DGII Prevalidador <c>.DES</c> submission package (ZIP archive obfuscated with byte-wise XOR <c>0x05</c>).
    /// </summary>
    /// <param name="entryFileName">The inner text file name (e.g., <c>DGII_F_606_101010101_202610.TXT</c>).</param>
    /// <param name="validatedTextContent">The validated pipe-delimited text content.</param>
    /// <returns>A <see cref="Result{T}"/> containing the <c>.DES</c> binary payload.</returns>
    public static Result<byte[]> BuildDesPackage(string? entryFileName, string? validatedTextContent)
    {
        if (string.IsNullOrWhiteSpace(entryFileName))
        {
            return Result<byte[]>.Failure(Error.Validation(
                "DgiiPrevalidador.EmptyEntryName", "Entry file name is required to build a .DES package."));
        }

        if (string.IsNullOrWhiteSpace(validatedTextContent))
        {
            return Result<byte[]>.Failure(Error.Validation(
                "DgiiPrevalidador.EmptyContent", "Validated text content cannot be empty."));
        }

        string normalizedEntryName = entryFileName.Trim().Replace('\\', '/');
        string safeName = Path.GetFileName(normalizedEntryName);
        if (string.IsNullOrWhiteSpace(safeName) || safeName.Contains(':', StringComparison.Ordinal))
        {
            return Result<byte[]>.Failure(Error.Validation(
                "DgiiPrevalidador.InvalidEntryName", "Entry file name is invalid."));
        }

        using var ms = new MemoryStream();
        using (var archive = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            ZipArchiveEntry entry = archive.CreateEntry(safeName, CompressionLevel.Optimal);
            using Stream entryStream = entry.Open();
            byte[] utf8 = Encoding.UTF8.GetBytes(validatedTextContent);
            entryStream.Write(utf8, 0, utf8.Length);
        }

        byte[] zipBytes = ms.ToArray();
        for (int i = 0; i < zipBytes.Length; i++)
        {
            zipBytes[i] ^= DesXorKey;
        }

        return Result<byte[]>.Success(zipBytes);
    }

    private static Result<DgiiPrevalidationReport> ValidatePipeFormat(
        string? fileContent,
        string formatCode,
        int expectedColumns,
        string? expectedIssuerTaxId,
        Action<string[], int, string, List<string>> rowValidator)
    {
        if (string.IsNullOrWhiteSpace(fileContent))
        {
            return Result<DgiiPrevalidationReport>.Failure(Error.Validation(
                "DgiiPrevalidador.EmptyFile", $"Format {formatCode} content cannot be null or empty."));
        }

        string[] lines = fileContent.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length == 0)
        {
            return Result<DgiiPrevalidationReport>.Failure(Error.Validation(
                "DgiiPrevalidador.EmptyFile", $"Format {formatCode} contains no lines."));
        }

        var errors = new List<string>();
        string[] header = lines[0].Split('|');
        string headerTaxId = header.Length > 1 ? header[1].Trim() : string.Empty;
        string headerPeriod = header.Length > 2 ? header[2].Trim() : string.Empty;

        if (header.Length != 4)
        {
            errors.Add($"Header must contain exactly 4 pipe-delimited fields ({formatCode}|TaxId|Period|Count); found {header.Length}.");
        }
        else
        {
            if (!string.Equals(header[0].Trim(), formatCode, StringComparison.Ordinal))
            {
                errors.Add($"Header format code '{header[0]}' does not match expected '{formatCode}'.");
            }

            if (!IsValidDominicanTaxId(headerTaxId))
            {
                errors.Add($"Header Tax ID '{headerTaxId}' is neither a valid DGII Modulo-11 RNC nor a valid JCE Luhn Cedula.");
            }

            if (!string.IsNullOrWhiteSpace(expectedIssuerTaxId) &&
                !string.Equals(headerTaxId, expectedIssuerTaxId.Trim(), StringComparison.Ordinal))
            {
                errors.Add($"Header Tax ID '{headerTaxId}' does not match expected issuer '{expectedIssuerTaxId.Trim()}'.");
            }

            if (FiscalPeriod.Create(headerPeriod).IsFailure)
            {
                errors.Add($"Header fiscal period '{headerPeriod}' is not a valid YYYYMM period.");
            }

            if (!int.TryParse(header[3].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int declaredCount) ||
                declaredCount != lines.Length - 1)
            {
                errors.Add($"Header declared record count '{header[3]}' does not match actual detail row count ({lines.Length - 1}).");
            }
        }

        int detailCount = Math.Max(0, lines.Length - 1);
        for (int i = 1; i < lines.Length; i++)
        {
            string[] cols = lines[i].Split('|');
            if (cols.Length != expectedColumns)
            {
                errors.Add($"Line {i + 1}: expected {expectedColumns} columns for format {formatCode}, found {cols.Length}.");
                continue;
            }

            rowValidator(cols, i + 1, headerPeriod, errors);
        }

        return Result<DgiiPrevalidationReport>.Success(
            new DgiiPrevalidationReport(formatCode, headerTaxId, headerPeriod, detailCount, errors));
    }

    private static void Validate606Row(string[] cols, int lineNo, string period, List<string> errors)
    {
        string supplierTaxId = cols[0].Trim();
        string idType = cols[1].Trim();
        string expenseType = cols[2].Trim();
        string ncf = cols[3].Trim();

        ValidateCounterpartyTaxId(supplierTaxId, idType, lineNo, allowPassport: false, errors);
        if (expenseType.Length != 2 ||
            !int.TryParse(expenseType, NumberStyles.None, CultureInfo.InvariantCulture, out int expCode) ||
            expCode is < 1 or > 11)
        {
            errors.Add($"Line {lineNo}: invalid 606 expense classification '{expenseType}'.");
        }

        ValidateFiscalDocumentNumber(ncf, lineNo, errors);
        ValidatePeriodDateColumn(cols[5].Trim(), period, lineNo, "InvoiceDate", errors);
    }

    private static void Validate607Row(string[] cols, int lineNo, string period, List<string> errors)
    {
        string buyerTaxId = cols[0].Trim();
        string idType = cols[1].Trim();
        string ncf = cols[2].Trim();
        string incomeType = cols[4].Trim();

        if (!string.IsNullOrEmpty(buyerTaxId))
        {
            ValidateCounterpartyTaxId(buyerTaxId, idType, lineNo, allowPassport: true, errors);
        }

        ValidateFiscalDocumentNumber(ncf, lineNo, errors);
        if (incomeType.Length != 2 ||
            !int.TryParse(incomeType, NumberStyles.None, CultureInfo.InvariantCulture, out int incCode) ||
            incCode is < 1 or > 6)
        {
            errors.Add($"Line {lineNo}: invalid 607 income type '{incomeType}'.");
        }

        ValidatePeriodDateColumn(cols[5].Trim(), period, lineNo, "InvoiceDate", errors);
    }

    private static void Validate608Row(string[] cols, int lineNo, string period, List<string> errors)
    {
        ValidateFiscalDocumentNumber(cols[0].Trim(), lineNo, errors);
        ValidatePeriodDateColumn(cols[1].Trim(), period, lineNo, "CancellationDate", errors);

        string annulmentType = cols[2].Trim();
        if (!int.TryParse(annulmentType, NumberStyles.None, CultureInfo.InvariantCulture, out int code) ||
            annulmentType.Length != 2 ||
            code is < 1 or > 10)
        {
            errors.Add($"Line {lineNo}: invalid 608 annulment type '{annulmentType}' (expected 01..10).");
        }
    }

    private static void Validate609Row(string[] cols, int lineNo, string period, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(cols[0]))
        {
            errors.Add($"Line {lineNo}: foreign beneficiary name (col 1) is required in format 609.");
        }

        ValidatePeriodDateColumn(cols[6].Trim(), period, lineNo, "WithholdingDate", errors);
        if (!decimal.TryParse(cols[9].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal isrAmount) || isrAmount < 0m)
        {
            errors.Add($"Line {lineNo}: invalid 609 ISR withheld amount '{cols[9]}'.");
        }
    }

    private static void Validate623Row(string[] cols, int lineNo, string period, List<string> errors)
    {
        string stateEntityRnc = cols[0].Trim();
        var rncResult = RncStruct.Create(stateEntityRnc);
        if (rncResult.IsFailure || !rncResult.Value.IsRnc)
        {
            errors.Add($"Line {lineNo}: invalid 9-digit state entity RNC in format 623.");
        }

        if (!string.Equals(cols[1].Trim(), period, StringComparison.Ordinal))
        {
            errors.Add($"Line {lineNo}: row retention period '{cols[1]}' must match header period '{period}'.");
        }

        if (!decimal.TryParse(cols[4].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal retained) || retained <= 0m)
        {
            errors.Add($"Line {lineNo}: retained state amount '{cols[4]}' must be strictly positive.");
        }
    }

    private static void ValidateCounterpartyTaxId(
        string taxId,
        string idType,
        int lineNo,
        bool allowPassport,
        List<string> errors)
    {
        switch (idType)
        {
            case "1":
                var rncRes = RncStruct.Create(taxId);
                if (rncRes.IsFailure || !rncRes.Value.IsRnc)
                {
                    errors.Add($"Line {lineNo}: counterparty tax ID failed 9-digit DGII Modulo-11 RNC validation for type '1'.");
                }
                break;
            case "2":
                if (Cedula.Create(taxId).IsFailure)
                {
                    errors.Add($"Line {lineNo}: counterparty tax ID failed 11-digit JCE Luhn Cedula validation for type '2'.");
                }
                break;
            case "3" when allowPassport:
                if (string.IsNullOrWhiteSpace(taxId) || taxId.Length is < 4 or > 30)
                {
                    errors.Add($"Line {lineNo}: Passport/foreign ID is invalid for type '3'.");
                }
                break;
            default:
                errors.Add($"Line {lineNo}: unsupported tax identification type '{idType}'.");
                break;
        }
    }

    private static void ValidateFiscalDocumentNumber(string ncf, int lineNo, List<string> errors)
    {
        if (EncfStruct.Create(ncf).IsFailure && Ncf.Create(ncf).IsFailure)
        {
            errors.Add($"Line {lineNo}: '{ncf}' is neither a valid Series B NCF nor a valid Series E e-NCF.");
        }
    }

    private static void ValidatePeriodDateColumn(string yyyymmdd, string headerPeriod, int lineNo, string fieldName, List<string> errors)
    {
        if (yyyymmdd.Length != 8 || !DateOnly.TryParseExact(yyyymmdd, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        {
            errors.Add($"Line {lineNo}: {fieldName} '{yyyymmdd}' is not a valid YYYYMMDD calendar date.");
            return;
        }

        if (headerPeriod.Length == 6 && !yyyymmdd.StartsWith(headerPeriod, StringComparison.Ordinal))
        {
            errors.Add($"Line {lineNo}: {fieldName} '{yyyymmdd}' does not belong to header period '{headerPeriod}'.");
        }
    }

    private static bool IsValidDominicanTaxId(string taxId)
        => RncStruct.Create(taxId).IsSuccess || Cedula.Create(taxId).IsSuccess;
}
