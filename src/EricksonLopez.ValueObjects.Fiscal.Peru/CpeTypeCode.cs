// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.Peru;

/// <summary>
/// Represents an official SUNAT CPE Document Type Code (Tipo de Comprobante de Pago Electrónico, Catálogo N° 01).
/// </summary>
/// <remarks>
/// <para>Common official codes (Anexo N° 8 / UBL 2.1):
/// <list type="bullet">
///   <item><term>01</term><description>Factura</description></item>
///   <item><term>03</term><description>Boleta de Venta</description></item>
///   <item><term>04</term><description>Liquidación de Compra</description></item>
///   <item><term>07</term><description>Nota de Crédito</description></item>
///   <item><term>08</term><description>Nota de Débito</description></item>
///   <item><term>09</term><description>Guía de Remisión Remitente</description></item>
///   <item><term>12</term><description>Ticket de Máquina Registradora</description></item>
///   <item><term>13</term><description>Documento de Empresas del Sistema Financiero y de Seguros</description></item>
///   <item><term>14</term><description>Recibo por Servicios Públicos</description></item>
///   <item><term>20</term><description>Comprobante de Retención</description></item>
///   <item><term>31</term><description>Guía de Remisión Transportista</description></item>
///   <item><term>40</term><description>Comprobante de Percepción</description></item>
///   <item><term>41</term><description>Comprobante de Percepción - Venta Interna</description></item>
/// </list>
/// </para>
/// </remarks>
[ValueObject]
public readonly record struct CpeTypeCode : IValueObject<CpeTypeCode>, ISpanParsable<CpeTypeCode>, IComparable<CpeTypeCode>, IComparable
{
    private const int MaxInputLength = 128;

    /// <summary>Gets CPE code 01 (Factura).</summary>
    public static CpeTypeCode Invoice => new("01", "Factura");

    /// <summary>Gets CPE code 03 (Boleta de Venta).</summary>
    public static CpeTypeCode Receipt => new("03", "Boleta de Venta");

    /// <summary>Gets CPE code 04 (Liquidación de Compra).</summary>
    public static CpeTypeCode PurchaseSettlement => new("04", "Liquidación de Compra");

    /// <summary>Gets CPE code 07 (Nota de Crédito).</summary>
    public static CpeTypeCode CreditNote => new("07", "Nota de Crédito");

    /// <summary>Gets CPE code 08 (Nota de Débito).</summary>
    public static CpeTypeCode DebitNote => new("08", "Nota de Débito");

    /// <summary>Gets CPE code 09 (Guía de Remisión Remitente).</summary>
    public static CpeTypeCode SenderDispatchGuide => new("09", "Guía de Remisión Remitente");

    /// <summary>Gets CPE code 12 (Ticket de Máquina Registradora).</summary>
    public static CpeTypeCode CashRegisterTicket => new("12", "Ticket de Máquina Registradora");

    /// <summary>Gets CPE code 13 (Documento de Empresas del Sistema Financiero y de Seguros).</summary>
    public static CpeTypeCode FinancialSystemDocument => new("13", "Documento de Empresas del Sistema Financiero y de Seguros");

    /// <summary>Gets CPE code 14 (Recibo por Servicios Públicos).</summary>
    public static CpeTypeCode PublicUtilityReceipt => new("14", "Recibo por Servicios Públicos");

    /// <summary>Gets CPE code 15 (Boleto de Transporte Terrestre Regular Urbano).</summary>
    public static CpeTypeCode UrbanTransportTicket => new("15", "Boleto de Transporte Terrestre Regular Urbano");

    /// <summary>Gets CPE code 16 (Boleto de Viaje de Transporte Público Interprovincial).</summary>
    public static CpeTypeCode InterprovincialTransportTicket => new("16", "Boleto de Viaje de Transporte Público Interprovincial");

    /// <summary>Gets CPE code 18 (Documento Emitido por las AFP).</summary>
    public static CpeTypeCode AfpDocument => new("18", "Documento Emitido por las AFP");

    /// <summary>Gets CPE code 20 (Comprobante de Retención).</summary>
    public static CpeTypeCode WithholdingReceipt => new("20", "Comprobante de Retención");

    /// <summary>Gets CPE code 31 (Guía de Remisión Transportista).</summary>
    public static CpeTypeCode CarrierDispatchGuide => new("31", "Guía de Remisión Transportista");

    /// <summary>Gets CPE code 40 (Comprobante de Percepción).</summary>
    public static CpeTypeCode PerceptionReceipt => new("40", "Comprobante de Percepción");

    /// <summary>Gets CPE code 41 (Comprobante de Percepción - Venta Interna).</summary>
    public static CpeTypeCode InternalSalePerceptionReceipt => new("41", "Comprobante de Percepción - Venta Interna");

    /// <summary>Gets CPE code 43 (Boleto de Compañías de Aviación Transporte Aéreo No Regular).</summary>
    public static CpeTypeCode NonScheduledAviationTicket => new("43", "Boleto de Compañías de Aviación Transporte Aéreo No Regular");

    /// <summary>Gets CPE code 45 (Documento de Centros Educativos y Culturales).</summary>
    public static CpeTypeCode EducationalInstitutionDocument => new("45", "Documento de Centros Educativos y Culturales");

    /// <summary>Gets CPE code 56 (Comprobante de Pago SEAE).</summary>
    public static CpeTypeCode SeaePaymentReceipt => new("56", "Comprobante de Pago SEAE");

    /// <summary>Gets CPE code 71 (Guía de Remisión Remitente Complementaria).</summary>
    public static CpeTypeCode ComplementarySenderDispatchGuide => new("71", "Guía de Remisión Remitente Complementaria");

    /// <summary>Gets CPE code 72 (Guía de Remisión Transportista Complementaria).</summary>
    public static CpeTypeCode ComplementaryCarrierDispatchGuide => new("72", "Guía de Remisión Transportista Complementaria");

    /// <summary>Gets CPE code 87 (Nota de Crédito Especial).</summary>
    public static CpeTypeCode SpecialCreditNote => new("87", "Nota de Crédito Especial");

    /// <summary>Gets CPE code 88 (Nota de Débito Especial).</summary>
    public static CpeTypeCode SpecialDebitNote => new("88", "Nota de Débito Especial");

    private readonly string _code;
    private readonly string _name;

    private CpeTypeCode(string code, string name)
    {
        _code = code;
        _name = name;
    }

    /// <summary>
    /// Gets the 2-digit SUNAT code.
    /// </summary>
    public string Code => _code ?? string.Empty;

    /// <summary>
    /// Gets the official document name.
    /// </summary>
    public string Name => _name ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this <see cref="CpeTypeCode"/> instance was initialized through a factory rather than <c>default(CpeTypeCode)</c>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_code);

    /// <summary>
    /// Creates a validated <see cref="CpeTypeCode"/> from a 2-digit string.
    /// </summary>
    /// <param name="code">The 2-digit CPE document type code string.</param>
    /// <returns>A <see cref="Result{CpeTypeCode}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<CpeTypeCode> Create(string? code) =>
        code is null
            ? Result<CpeTypeCode>.Failure(Error.Validation("CpeTypeCode.InvalidCode", "The CPE document type code is required."))
            : Create(code.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="CpeTypeCode"/> from a character span.
    /// Accepts bare code (<c>"01"</c>) or canonical formatted string (<c>"01 - Factura"</c>).
    /// </summary>
    /// <param name="input">The character span representation.</param>
    /// <returns>A <see cref="Result{CpeTypeCode}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<CpeTypeCode> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxInputLength)
        {
            return Result<CpeTypeCode>.Failure(Error.Validation(
                "CpeTypeCode.InvalidCode", "The CPE document type code exceeds the maximum allowed length."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<CpeTypeCode>.Failure(Error.Validation(
                "CpeTypeCode.InvalidCode", "The CPE document type code is required."));
        }

        ReadOnlySpan<char> codeSpan = trimmed;
        ReadOnlySpan<char> descSpan = default;
        int sepIndex = trimmed.IndexOf(" - ", StringComparison.Ordinal);
        if (sepIndex >= 0)
        {
            codeSpan = trimmed[..sepIndex].Trim();
            descSpan = trimmed[(sepIndex + 3)..].Trim();
        }

        CpeTypeCode matched;
        switch (codeSpan)
        {
            case "01":
                matched = Invoice;
                break;
            case "03":
                matched = Receipt;
                break;
            case "04":
                matched = PurchaseSettlement;
                break;
            case "07":
                matched = CreditNote;
                break;
            case "08":
                matched = DebitNote;
                break;
            case "09":
                matched = SenderDispatchGuide;
                break;
            case "12":
                matched = CashRegisterTicket;
                break;
            case "13":
                matched = FinancialSystemDocument;
                break;
            case "14":
                matched = PublicUtilityReceipt;
                break;
            case "15":
                matched = UrbanTransportTicket;
                break;
            case "16":
                matched = InterprovincialTransportTicket;
                break;
            case "18":
                matched = AfpDocument;
                break;
            case "20":
                matched = WithholdingReceipt;
                break;
            case "31":
                matched = CarrierDispatchGuide;
                break;
            case "40":
                matched = PerceptionReceipt;
                break;
            case "41":
                matched = InternalSalePerceptionReceipt;
                break;
            case "43":
                matched = NonScheduledAviationTicket;
                break;
            case "45":
                matched = EducationalInstitutionDocument;
                break;
            case "56":
                matched = SeaePaymentReceipt;
                break;
            case "71":
                matched = ComplementarySenderDispatchGuide;
                break;
            case "72":
                matched = ComplementaryCarrierDispatchGuide;
                break;
            case "87":
                matched = SpecialCreditNote;
                break;
            case "88":
                matched = SpecialDebitNote;
                break;
            default:
                return Result<CpeTypeCode>.Failure(Error.Validation(
                    "CpeTypeCode.InvalidCode", "The CPE document type code is not recognized by SUNAT Catálogo 01."));
        }

        if (sepIndex >= 0 && !descSpan.Equals(matched.Name.AsSpan(), StringComparison.OrdinalIgnoreCase))
        {
            return Result<CpeTypeCode>.Failure(Error.Validation(
                "CpeTypeCode.InvalidDescription",
                $"The provided description does not match the official CPE type name '{matched.Name}'."));
        }

        return Result<CpeTypeCode>.Success(matched);
    }

    /// <inheritdoc/>
    public bool Equals(CpeTypeCode other) => string.Equals(Code, other.Code, StringComparison.Ordinal);

    /// <inheritdoc/>
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Code);

    /// <inheritdoc/>
    public override string ToString() => IsInitialized ? $"{_code} - {_name}" : string.Empty;

    /// <inheritdoc/>
    public int CompareTo(CpeTypeCode other)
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
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="CpeTypeCode"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is CpeTypeCode other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(CpeTypeCode)}.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="CpeTypeCode"/> is less than the right <see cref="CpeTypeCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="CpeTypeCode"/> to compare.</param>
    /// <param name="right">The second <see cref="CpeTypeCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(CpeTypeCode left, CpeTypeCode right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="CpeTypeCode"/> is less than or equal to the right <see cref="CpeTypeCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="CpeTypeCode"/> to compare.</param>
    /// <param name="right">The second <see cref="CpeTypeCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(CpeTypeCode left, CpeTypeCode right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="CpeTypeCode"/> is greater than the right <see cref="CpeTypeCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="CpeTypeCode"/> to compare.</param>
    /// <param name="right">The second <see cref="CpeTypeCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(CpeTypeCode left, CpeTypeCode right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="CpeTypeCode"/> is greater than or equal to the right <see cref="CpeTypeCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="CpeTypeCode"/> to compare.</param>
    /// <param name="right">The second <see cref="CpeTypeCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(CpeTypeCode left, CpeTypeCode right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="CpeTypeCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="CpeTypeCode"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid SUNAT CPE document type code.</exception>
    public static CpeTypeCode Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return TryParse(s.AsSpan(), provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid CpeTypeCode: '{s}'." : "Invalid CpeTypeCode.");
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="CpeTypeCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="CpeTypeCode"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid SUNAT CPE document type code.</exception>
    public static CpeTypeCode Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid CpeTypeCode: '{s.ToString()}'." : "Invalid CpeTypeCode.");

    /// <summary>
    /// Attempts to parse a character span into a <see cref="CpeTypeCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="CpeTypeCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out CpeTypeCode result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="CpeTypeCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="CpeTypeCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out CpeTypeCode result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }
}
