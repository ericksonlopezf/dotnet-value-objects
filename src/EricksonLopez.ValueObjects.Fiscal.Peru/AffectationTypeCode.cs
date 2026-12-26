// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.Peru;

/// <summary>
/// Represents an official SUNAT IGV Tax Affectation Type Code (Tipo de Afectación al IGV, Catálogo N° 07).
/// </summary>
/// <remarks>
/// <para>Official groups (Anexo N° 8 / UBL 2.1):
/// <list type="bullet">
///   <item><term>10–17</term><description>Taxed Operations (Gravado - Operación Onerosa, Retiros, Bonificaciones, IVAP)</description></item>
///   <item><term>20–21</term><description>Exempt Operations (Exonerado - Operación Onerosa, Transferencia gratuita)</description></item>
///   <item><term>30–37</term><description>Unaffected Operations (Inafecto - Operación Onerosa, Retiros, Transferencia gratuita)</description></item>
///   <item><term>40</term><description>Export of Goods or Services (Exportación de Bienes o Servicios)</description></item>
/// </list>
/// </para>
/// </remarks>
[RegulatoryRule("TAX.CAT.001")]
[ValueObject]
public readonly record struct AffectationTypeCode : IValueObject<AffectationTypeCode>, ISpanParsable<AffectationTypeCode>, IComparable<AffectationTypeCode>, IComparable
{
    private const int MaxInputLength = 128;

    /// <summary>Gets affectation code 10 (Gravado - Operación Onerosa).</summary>
    public static AffectationTypeCode TaxedOnerous => new("10", "Gravado - Operación Onerosa", true, false, false, false);

    /// <summary>Gets affectation code 11 (Gravado - Retiro por premio).</summary>
    public static AffectationTypeCode TaxedWithdrawalPrize => new("11", "Gravado - Retiro por premio", true, false, false, false);

    /// <summary>Gets affectation code 12 (Gravado - Retiro por donación).</summary>
    public static AffectationTypeCode TaxedWithdrawalDonation => new("12", "Gravado - Retiro por donación", true, false, false, false);

    /// <summary>Gets affectation code 13 (Gravado - Retiro).</summary>
    public static AffectationTypeCode TaxedWithdrawal => new("13", "Gravado - Retiro", true, false, false, false);

    /// <summary>Gets affectation code 14 (Gravado - Retiro por publicidad).</summary>
    public static AffectationTypeCode TaxedWithdrawalAdvertising => new("14", "Gravado - Retiro por publicidad", true, false, false, false);

    /// <summary>Gets affectation code 15 (Gravado - Bonificaciones).</summary>
    public static AffectationTypeCode TaxedBonus => new("15", "Gravado - Bonificaciones", true, false, false, false);

    /// <summary>Gets affectation code 16 (Gravado - Retiro por entrega a trabajadores).</summary>
    public static AffectationTypeCode TaxedWithdrawalEmployees => new("16", "Gravado - Retiro por entrega a trabajadores", true, false, false, false);

    /// <summary>Gets affectation code 17 (Gravado - IVAP).</summary>
    public static AffectationTypeCode TaxedIvap => new("17", "Gravado - IVAP", true, false, false, false);

    /// <summary>Gets affectation code 20 (Exonerado - Operación Onerosa).</summary>
    public static AffectationTypeCode ExemptOnerous => new("20", "Exonerado - Operación Onerosa", false, true, false, false);

    /// <summary>Gets affectation code 21 (Exonerado - Transferencia gratuita).</summary>
    public static AffectationTypeCode ExemptFreeTransfer => new("21", "Exonerado - Transferencia gratuita", false, true, false, false);

    /// <summary>Gets affectation code 30 (Inafecto - Operación Onerosa).</summary>
    public static AffectationTypeCode UnaffectedOnerous => new("30", "Inafecto - Operación Onerosa", false, false, true, false);

    /// <summary>Gets affectation code 31 (Inafecto - Retiro por Bonificación).</summary>
    public static AffectationTypeCode UnaffectedWithdrawalBonus => new("31", "Inafecto - Retiro por Bonificación", false, false, true, false);

    /// <summary>Gets affectation code 32 (Inafecto - Retiro).</summary>
    public static AffectationTypeCode UnaffectedWithdrawal => new("32", "Inafecto - Retiro", false, false, true, false);

    /// <summary>Gets affectation code 33 (Inafecto - Retiro por Muestras Médicas).</summary>
    public static AffectationTypeCode UnaffectedMedicalSamples => new("33", "Inafecto - Retiro por Muestras Médicas", false, false, true, false);

    /// <summary>Gets affectation code 34 (Inafecto - Retiro por Convenio Colectivo).</summary>
    public static AffectationTypeCode UnaffectedCollectiveAgreement => new("34", "Inafecto - Retiro por Convenio Colectivo", false, false, true, false);

    /// <summary>Gets affectation code 35 (Inafecto - Retiro por premio).</summary>
    public static AffectationTypeCode UnaffectedWithdrawalPrize => new("35", "Inafecto - Retiro por premio", false, false, true, false);

    /// <summary>Gets affectation code 36 (Inafecto - Retiro por publicidad).</summary>
    public static AffectationTypeCode UnaffectedWithdrawalAdvertising => new("36", "Inafecto - Retiro por publicidad", false, false, true, false);

    /// <summary>Gets affectation code 37 (Inafecto - Transferencia gratuita).</summary>
    public static AffectationTypeCode UnaffectedFreeTransfer => new("37", "Inafecto - Transferencia gratuita", false, false, true, false);

    /// <summary>Gets affectation code 40 (Exportación de Bienes o Servicios).</summary>
    public static AffectationTypeCode Export => new("40", "Exportación de Bienes o Servicios", false, false, false, true);

    private readonly string _code;
    private readonly string _description;
    private readonly bool _isTaxable;
    private readonly bool _isExempt;
    private readonly bool _isUnaffected;
    private readonly bool _isExportation;

    private AffectationTypeCode(string code, string description, bool isTaxable, bool isExempt, bool isUnaffected, bool isExportation)
    {
        _code = code;
        _description = description;
        _isTaxable = isTaxable;
        _isExempt = isExempt;
        _isUnaffected = isUnaffected;
        _isExportation = isExportation;
    }

    /// <summary>
    /// Gets the 2-digit SUNAT code.
    /// </summary>
    public string Code => _code ?? string.Empty;

    /// <summary>
    /// Gets the official description.
    /// </summary>
    public string Description => _description ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this <see cref="AffectationTypeCode"/> instance was initialized through a factory rather than <c>default(AffectationTypeCode)</c>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_code);

    /// <summary>Gets a value indicating whether this operation is taxable by IGV/IVAP (Gravado).</summary>
    public bool IsTaxable => _isTaxable;

    /// <summary>Gets a value indicating whether this operation is exempt from IGV (Exonerado).</summary>
    public bool IsExempt => _isExempt;

    /// <summary>Gets a value indicating whether this operation is unaffected by IGV (Inafecto).</summary>
    public bool IsUnaffected => _isUnaffected;

    /// <summary>Gets a value indicating whether this operation is an export (Exportación).</summary>
    public bool IsExportation => _isExportation;

    /// <summary>Gets a value indicating whether this operation represents a non-onerous withdrawal or gratuitous transfer.</summary>
    public bool IsFreeOperation => _code is "11" or "12" or "13" or "14" or "15" or "16" or "21" or "31" or "32" or "33" or "34" or "35" or "36" or "37";

    /// <summary>
    /// Creates a validated <see cref="AffectationTypeCode"/> from a 2-digit code.
    /// </summary>
    /// <param name="code">The 2-digit IGV affectation code string.</param>
    /// <returns>A <see cref="Result{AffectationTypeCode}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<AffectationTypeCode> Create(string? code) =>
        code is null
            ? Result<AffectationTypeCode>.Failure(Error.Validation("AffectationTypeCode.InvalidCode", "The IGV affectation code is required."))
            : Create(code.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="AffectationTypeCode"/> from a character span.
    /// Accepts bare code (<c>"10"</c>) or canonical formatted string (<c>"10 - Gravado - Operación Onerosa"</c>).
    /// </summary>
    /// <param name="input">The character span representation.</param>
    /// <returns>A <see cref="Result{AffectationTypeCode}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<AffectationTypeCode> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxInputLength)
        {
            return Result<AffectationTypeCode>.Failure(Error.Validation(
                "AffectationTypeCode.InvalidCode", "The IGV affectation code exceeds the maximum allowed length."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<AffectationTypeCode>.Failure(Error.Validation(
                "AffectationTypeCode.InvalidCode", "The IGV affectation code is required."));
        }

        ReadOnlySpan<char> codeSpan = trimmed;
        ReadOnlySpan<char> descSpan = default;
        int sepIndex = trimmed.IndexOf(" - ", StringComparison.Ordinal);
        if (sepIndex >= 0)
        {
            codeSpan = trimmed[..sepIndex].Trim();
            descSpan = trimmed[(sepIndex + 3)..].Trim();
        }

        AffectationTypeCode matched;
        switch (codeSpan)
        {
            case "10":
                matched = TaxedOnerous;
                break;
            case "11":
                matched = TaxedWithdrawalPrize;
                break;
            case "12":
                matched = TaxedWithdrawalDonation;
                break;
            case "13":
                matched = TaxedWithdrawal;
                break;
            case "14":
                matched = TaxedWithdrawalAdvertising;
                break;
            case "15":
                matched = TaxedBonus;
                break;
            case "16":
                matched = TaxedWithdrawalEmployees;
                break;
            case "17":
                matched = TaxedIvap;
                break;
            case "20":
                matched = ExemptOnerous;
                break;
            case "21":
                matched = ExemptFreeTransfer;
                break;
            case "30":
                matched = UnaffectedOnerous;
                break;
            case "31":
                matched = UnaffectedWithdrawalBonus;
                break;
            case "32":
                matched = UnaffectedWithdrawal;
                break;
            case "33":
                matched = UnaffectedMedicalSamples;
                break;
            case "34":
                matched = UnaffectedCollectiveAgreement;
                break;
            case "35":
                matched = UnaffectedWithdrawalPrize;
                break;
            case "36":
                matched = UnaffectedWithdrawalAdvertising;
                break;
            case "37":
                matched = UnaffectedFreeTransfer;
                break;
            case "40":
                matched = Export;
                break;
            default:
                return Result<AffectationTypeCode>.Failure(Error.Validation(
                    "AffectationTypeCode.InvalidCode", "The IGV affectation code is not recognized by SUNAT Catálogo 07."));
        }

        if (sepIndex >= 0 && !descSpan.Equals(matched.Description.AsSpan(), StringComparison.OrdinalIgnoreCase))
        {
            return Result<AffectationTypeCode>.Failure(Error.Validation(
                "AffectationTypeCode.InvalidDescription",
                $"The provided description does not match the official affectation description '{matched.Description}'."));
        }

        return Result<AffectationTypeCode>.Success(matched);
    }

    /// <inheritdoc/>
    public bool Equals(AffectationTypeCode other) => string.Equals(Code, other.Code, StringComparison.Ordinal);

    /// <inheritdoc/>
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Code);

    /// <inheritdoc/>
    public override string ToString() => IsInitialized ? $"{_code} - {_description}" : string.Empty;

    /// <inheritdoc/>
    public int CompareTo(AffectationTypeCode other)
    {
        if (!IsInitialized)
        {
            return other.IsInitialized ? -1 : 0;
        }

        if (!other.IsInitialized)
        {
            return 1;
        }

        return string.Compare(_code, other._code, StringComparison.Ordinal);
    }

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="AffectationTypeCode"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is AffectationTypeCode other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(AffectationTypeCode)}.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="AffectationTypeCode"/> is less than the right <see cref="AffectationTypeCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="AffectationTypeCode"/> to compare.</param>
    /// <param name="right">The second <see cref="AffectationTypeCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(AffectationTypeCode left, AffectationTypeCode right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="AffectationTypeCode"/> is less than or equal to the right <see cref="AffectationTypeCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="AffectationTypeCode"/> to compare.</param>
    /// <param name="right">The second <see cref="AffectationTypeCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(AffectationTypeCode left, AffectationTypeCode right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="AffectationTypeCode"/> is greater than the right <see cref="AffectationTypeCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="AffectationTypeCode"/> to compare.</param>
    /// <param name="right">The second <see cref="AffectationTypeCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(AffectationTypeCode left, AffectationTypeCode right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="AffectationTypeCode"/> is greater than or equal to the right <see cref="AffectationTypeCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="AffectationTypeCode"/> to compare.</param>
    /// <param name="right">The second <see cref="AffectationTypeCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(AffectationTypeCode left, AffectationTypeCode right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="AffectationTypeCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="AffectationTypeCode"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid SUNAT IGV affectation type code.</exception>
    public static AffectationTypeCode Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return TryParse(s.AsSpan(), provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid AffectationTypeCode: '{s}'." : "Invalid AffectationTypeCode.");
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="AffectationTypeCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="AffectationTypeCode"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid SUNAT IGV affectation type code.</exception>
    public static AffectationTypeCode Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid AffectationTypeCode: '{s.ToString()}'." : "Invalid AffectationTypeCode.");

    /// <summary>
    /// Attempts to parse a character span into an <see cref="AffectationTypeCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="AffectationTypeCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out AffectationTypeCode result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into an <see cref="AffectationTypeCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="AffectationTypeCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out AffectationTypeCode result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }
}
