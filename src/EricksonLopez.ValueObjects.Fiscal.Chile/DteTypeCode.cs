// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.Chile;

/// <summary>
/// Represents an official Chilean DTE Type Code (Tipo de Documento Tributario Electrónico)
/// recognized by the SII (Resolución Exenta N° 45/2003 y modificatorias).
/// </summary>
/// <remarks>
/// <para>Official codes:
/// <list type="bullet">
///   <item><term>33</term><description>Factura Electrónica</description></item>
///   <item><term>34</term><description>Factura No Afecta o Exenta Electrónica</description></item>
///   <item><term>39</term><description>Boleta Electrónica</description></item>
///   <item><term>41</term><description>Boleta Exenta Electrónica</description></item>
///   <item><term>43</term><description>Liquidación-Factura Electrónica</description></item>
///   <item><term>46</term><description>Factura de Compra Electrónica</description></item>
///   <item><term>52</term><description>Guía de Despacho Electrónica</description></item>
///   <item><term>56</term><description>Nota de Débito Electrónica</description></item>
///   <item><term>61</term><description>Nota de Crédito Electrónica</description></item>
///   <item><term>110</term><description>Factura de Exportación Electrónica</description></item>
///   <item><term>111</term><description>Nota de Débito de Exportación Electrónica</description></item>
///   <item><term>112</term><description>Nota de Crédito de Exportación Electrónica</description></item>
/// </list>
/// </para>
/// </remarks>
[ValueObject]
public readonly record struct DteTypeCode : IValueObject<DteTypeCode>, ISpanParsable<DteTypeCode>, IComparable<DteTypeCode>, IComparable
{
    private const int MaxInputLength = 128;

    /// <summary>Gets DTE code 33 (Factura Electrónica).</summary>
    public static DteTypeCode ElectronicInvoice => new(33, "Factura Electrónica");

    /// <summary>Gets DTE code 34 (Factura No Afecta o Exenta Electrónica).</summary>
    public static DteTypeCode ExemptInvoice => new(34, "Factura No Afecta o Exenta Electrónica");

    /// <summary>Gets DTE code 39 (Boleta Electrónica).</summary>
    public static DteTypeCode ElectronicReceipt => new(39, "Boleta Electrónica");

    /// <summary>Gets DTE code 41 (Boleta Exenta Electrónica).</summary>
    public static DteTypeCode ExemptReceipt => new(41, "Boleta Exenta Electrónica");

    /// <summary>Gets DTE code 43 (Liquidación-Factura Electrónica).</summary>
    public static DteTypeCode SettlementInvoice => new(43, "Liquidación-Factura Electrónica");

    /// <summary>Gets DTE code 46 (Factura de Compra Electrónica).</summary>
    public static DteTypeCode PurchaseInvoice => new(46, "Factura de Compra Electrónica");

    /// <summary>Gets DTE code 52 (Guía de Despacho Electrónica).</summary>
    public static DteTypeCode DispatchGuide => new(52, "Guía de Despacho Electrónica");

    /// <summary>Gets DTE code 56 (Nota de Débito Electrónica).</summary>
    public static DteTypeCode DebitNote => new(56, "Nota de Débito Electrónica");

    /// <summary>Gets DTE code 61 (Nota de Crédito Electrónica).</summary>
    public static DteTypeCode CreditNote => new(61, "Nota de Crédito Electrónica");

    /// <summary>Gets DTE code 110 (Factura de Exportación Electrónica).</summary>
    public static DteTypeCode ExportInvoice => new(110, "Factura de Exportación Electrónica");

    /// <summary>Gets DTE code 111 (Nota de Débito de Exportación Electrónica).</summary>
    public static DteTypeCode ExportDebitNote => new(111, "Nota de Débito de Exportación Electrónica");

    /// <summary>Gets DTE code 112 (Nota de Crédito de Exportación Electrónica).</summary>
    public static DteTypeCode ExportCreditNote => new(112, "Nota de Crédito de Exportación Electrónica");

    private readonly int _code;
    private readonly string _name;

    private DteTypeCode(int code, string name)
    {
        _code = code;
        _name = name;
    }

    /// <summary>
    /// Gets the integer DTE code (e.g. 33).
    /// </summary>
    public int Code => _code;

    /// <summary>
    /// Gets the official name of the DTE.
    /// </summary>
    public string Name => _name ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this <see cref="DteTypeCode"/> instance was initialized through a factory rather than <c>default(DteTypeCode)</c>.
    /// </summary>
    public bool IsInitialized => _name is not null;

    /// <summary>
    /// Creates a validated <see cref="DteTypeCode"/> from an integer code.
    /// </summary>
    /// <param name="code">The integer SII DTE type code (e.g. 33, 34, 39, 43).</param>
    /// <returns>A <see cref="Result{DteTypeCode}"/> containing the matched type or a domain validation error.</returns>
    public static Result<DteTypeCode> Create(int code)
    {
        return code switch
        {
            33 => Result<DteTypeCode>.Success(ElectronicInvoice),
            34 => Result<DteTypeCode>.Success(ExemptInvoice),
            39 => Result<DteTypeCode>.Success(ElectronicReceipt),
            41 => Result<DteTypeCode>.Success(ExemptReceipt),
            43 => Result<DteTypeCode>.Success(SettlementInvoice),
            46 => Result<DteTypeCode>.Success(PurchaseInvoice),
            52 => Result<DteTypeCode>.Success(DispatchGuide),
            56 => Result<DteTypeCode>.Success(DebitNote),
            61 => Result<DteTypeCode>.Success(CreditNote),
            110 => Result<DteTypeCode>.Success(ExportInvoice),
            111 => Result<DteTypeCode>.Success(ExportDebitNote),
            112 => Result<DteTypeCode>.Success(ExportCreditNote),
            _ => Result<DteTypeCode>.Failure(Error.Validation(
                "DteTypeCode.InvalidCode", $"The DTE code '{code.ToString(CultureInfo.InvariantCulture)}' is not recognized by the SII."))
        };
    }

    /// <summary>
    /// Creates a validated <see cref="DteTypeCode"/> from a character span.
    /// Accepts bare code (<c>"33"</c>) or canonical formatted string (<c>"33 - Factura Electrónica"</c>).
    /// </summary>
    /// <param name="input">A character span containing the numeric DTE type code or canonical string.</param>
    /// <returns>A <see cref="Result{DteTypeCode}"/> containing the matched type or a domain validation error.</returns>
    public static Result<DteTypeCode> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxInputLength)
        {
            return Result<DteTypeCode>.Failure(Error.Validation(
                "DteTypeCode.InvalidFormat", "The DTE code exceeds the maximum allowed length."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<DteTypeCode>.Failure(Error.Validation(
                "DteTypeCode.InvalidFormat", "The DTE code is required."));
        }

        ReadOnlySpan<char> codeSpan = trimmed;
        ReadOnlySpan<char> descSpan = default;
        int sepIndex = trimmed.IndexOf(" - ", StringComparison.Ordinal);
        if (sepIndex >= 0)
        {
            codeSpan = trimmed[..sepIndex].Trim();
            descSpan = trimmed[(sepIndex + 3)..].Trim();
        }

        if (codeSpan.IsEmpty || !int.TryParse(codeSpan, NumberStyles.None, CultureInfo.InvariantCulture, out int code))
        {
            return Result<DteTypeCode>.Failure(Error.Validation(
                "DteTypeCode.InvalidFormat", "The DTE code must be numeric."));
        }

        var result = Create(code);
        if (result.IsFailure)
        {
            return result;
        }

        if (sepIndex >= 0 && !descSpan.Equals(result.Value.Name.AsSpan(), StringComparison.OrdinalIgnoreCase))
        {
            return Result<DteTypeCode>.Failure(Error.Validation(
                "DteTypeCode.InvalidDescription",
                $"The provided description does not match the official DTE document name '{result.Value.Name}'."));
        }

        return result;
    }

    /// <summary>
    /// Creates a validated <see cref="DteTypeCode"/> from a nullable string.
    /// </summary>
    /// <param name="input">A string containing the numeric DTE type code.</param>
    /// <returns>A <see cref="Result{DteTypeCode}"/> containing the matched type or a domain validation error.</returns>
    public static Result<DteTypeCode> Create(string? input) =>
        input is null
            ? Result<DteTypeCode>.Failure(Error.Validation("DteTypeCode.InvalidFormat", "The DTE code is required."))
            : Create(input.AsSpan());

    /// <inheritdoc/>
    public bool Equals(DteTypeCode other) => IsInitialized == other.IsInitialized && _code == other._code;

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(IsInitialized, _code);

    /// <inheritdoc/>
    public override string ToString() => IsInitialized ? $"{_code.ToString(CultureInfo.InvariantCulture)} - {_name}" : string.Empty;

    /// <inheritdoc/>
    public int CompareTo(DteTypeCode other)
    {
        if (!IsInitialized)
        {
            return other.IsInitialized ? -1 : 0;
        }

        if (!other.IsInitialized)
        {
            return 1;
        }

        return _code.CompareTo(other._code);
    }

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="DteTypeCode"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is DteTypeCode other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(DteTypeCode)}.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="DteTypeCode"/> is less than the right <see cref="DteTypeCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="DteTypeCode"/> to compare.</param>
    /// <param name="right">The second <see cref="DteTypeCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(DteTypeCode left, DteTypeCode right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="DteTypeCode"/> is less than or equal to the right <see cref="DteTypeCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="DteTypeCode"/> to compare.</param>
    /// <param name="right">The second <see cref="DteTypeCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(DteTypeCode left, DteTypeCode right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="DteTypeCode"/> is greater than the right <see cref="DteTypeCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="DteTypeCode"/> to compare.</param>
    /// <param name="right">The second <see cref="DteTypeCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(DteTypeCode left, DteTypeCode right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="DteTypeCode"/> is greater than or equal to the right <see cref="DteTypeCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="DteTypeCode"/> to compare.</param>
    /// <param name="right">The second <see cref="DteTypeCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(DteTypeCode left, DteTypeCode right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="DteTypeCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="DteTypeCode"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a recognized SII DTE type code.</exception>
    public static DteTypeCode Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return TryParse(s.AsSpan(), provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid DteTypeCode: '{s}'." : "Invalid DteTypeCode.");
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="DteTypeCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="DteTypeCode"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a recognized SII DTE type code.</exception>
    public static DteTypeCode Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid DteTypeCode: '{s.ToString()}'." : "Invalid DteTypeCode.");

    /// <summary>
    /// Attempts to parse a character span into a <see cref="DteTypeCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="DteTypeCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out DteTypeCode result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="DteTypeCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="DteTypeCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out DteTypeCode result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }
}
