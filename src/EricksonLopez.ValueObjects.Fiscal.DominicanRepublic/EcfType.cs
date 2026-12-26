// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.CodeAnalysis;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Represents the Dominican Republic Electronic NCF (e-CF) Type (Series E) established under Law 32-23.
/// </summary>
[ValueObject]
public readonly record struct EcfType : IValueObject<EcfType>, IComparable<EcfType>, IComparable, IParsable<EcfType>, ISpanParsable<EcfType>
{
    private readonly string? _code;
    private readonly string? _name;
    private readonly string? _description;

    /// <summary>Gets the 2-digit e-CF type code (e.g. "31").</summary>
    public string Code => _code ?? string.Empty;

    /// <summary>Gets the official name of the e-CF type.</summary>
    public string Name => _name ?? string.Empty;

    /// <summary>Gets the description and statutory purpose of the e-CF type.</summary>
    public string Description => _description ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this <see cref="EcfType"/> instance was initialized through a factory rather than <c>default(EcfType)</c>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_code);

    /// <summary>Gets a value indicating whether this electronic invoice type confers tax credit (deductible for ITBIS and ISR).</summary>
    public bool TaxCreditEligible { get; }

    /// <summary>Gets a value indicating whether the buyer's RNC or Cédula is legally mandatory on this invoice type.</summary>
    public bool RequiresBuyerTaxpayerId { get; }

    private EcfType(string code, string name, string description, bool taxCreditEligible, bool requiresBuyerTaxpayerId)
    {
        _code = code;
        _name = name;
        _description = description;
        TaxCreditEligible = taxCreditEligible;
        RequiresBuyerTaxpayerId = requiresBuyerTaxpayerId;
    }

    /// <summary>Gets e-CF type 31 (Factura de Crédito Fiscal Electrónica).</summary>
    public static EcfType ElectronicCreditFiscal => new("31", "Factura de Crédito Fiscal Electrónica", "Electronic invoice (e-CF) used to support costs, expenses and ITBIS tax credit.", true, true);

    /// <summary>Gets e-CF type 32 (Factura de Consumo Electrónica).</summary>
    public static EcfType ElectronicConsumer => new("32", "Factura de Consumo Electrónica", "Electronic invoice (e-CF) issued for final consumers.", false, false);

    /// <summary>Gets e-CF type 33 (Nota de Débito Electrónica).</summary>
    public static EcfType ElectronicDebitNote => new("33", "Nota de Débito Electrónica", "Electronic debit note used to increase the value of previously issued documents.", true, true);

    /// <summary>Gets e-CF type 34 (Nota de Crédito Electrónica).</summary>
    public static EcfType ElectronicCreditNote => new("34", "Nota de Crédito Electrónica", "Electronic credit note used to cancel or decrease the value of previously issued documents.", true, true);

    /// <summary>Gets e-CF type 41 (Compras Electrónico).</summary>
    public static EcfType ElectronicPurchases => new("41", "Compras Electrónico", "Electronic invoice issued by the buyer for informal suppliers.", true, false);

    /// <summary>Gets e-CF type 43 (Gastos Menores Electrónico).</summary>
    public static EcfType ElectronicMinorExpenses => new("43", "Gastos Menores Electrónico", "Electronic invoice issued for minor and petty cash expenses.", true, false);

    /// <summary>Gets e-CF type 44 (Regímenes Especiales Electrónico).</summary>
    public static EcfType ElectronicSpecialRegimes => new("44", "Regímenes Especiales Electrónico", "Electronic invoice issued to entities under tax exemption special regimes.", true, true);

    /// <summary>Gets e-CF type 45 (Gubernamental Electrónico).</summary>
    public static EcfType ElectronicGovernmental => new("45", "Gubernamental Electrónico", "Electronic invoice issued to government institutions of the Dominican state.", true, true);

    /// <summary>Gets e-CF type 46 (Exportaciones Electrónico).</summary>
    public static EcfType ElectronicExports => new("46", "Exportaciones Electrónico", "Electronic invoice issued for export sales exempt from ITBIS.", false, false);

    /// <summary>Gets e-CF type 47 (Pagos al Exterior Electrónico).</summary>
    public static EcfType ElectronicForeignPayments => new("47", "Pagos al Exterior Electrónico", "Electronic invoice issued for payments to foreign service providers subject to ISR withholding.", true, false);

    /// <summary>
    /// Creates a validated <see cref="EcfType"/> from a 2-digit code string.
    /// </summary>
    /// <param name="code">The 2-digit e-CF type code.</param>
    /// <returns>A <see cref="Result{EcfType}"/> containing the created instance or a validation error.</returns>
    public static Result<EcfType> Create(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return Result<EcfType>.Failure(Error.Validation(
                "EcfType.Required", "e-CF Type code is required."));
        }

        return CreateFromSpan(code.AsSpan());
    }

    private static Result<EcfType> CreateFromSpan(ReadOnlySpan<char> code)
    {
        ReadOnlySpan<char> trimmed = code.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<EcfType>.Failure(Error.Validation(
                "EcfType.Required", "e-CF Type code is required."));
        }

        return trimmed switch
        {
            "31" => Result<EcfType>.Success(ElectronicCreditFiscal),
            "32" => Result<EcfType>.Success(ElectronicConsumer),
            "33" => Result<EcfType>.Success(ElectronicDebitNote),
            "34" => Result<EcfType>.Success(ElectronicCreditNote),
            "41" => Result<EcfType>.Success(ElectronicPurchases),
            "43" => Result<EcfType>.Success(ElectronicMinorExpenses),
            "44" => Result<EcfType>.Success(ElectronicSpecialRegimes),
            "45" => Result<EcfType>.Success(ElectronicGovernmental),
            "46" => Result<EcfType>.Success(ElectronicExports),
            "47" => Result<EcfType>.Success(ElectronicForeignPayments),
            _ => Result<EcfType>.Failure(Error.Validation(
                "EcfType.Invalid",
                trimmed.Length <= 16
                    ? $"Unknown e-CF Type code '{trimmed.ToString()}'. Valid e-CF types are: 31, 32, 33, 34, 41, 43, 44, 45, 46, 47."
                    : "Unknown e-CF Type code. Valid e-CF types are: 31, 32, 33, 34, 41, 43, 44, 45, 46, 47."))
        };
    }

    /// <inheritdoc/>
    public int CompareTo(EcfType other) => string.Compare(Code, other.Code, StringComparison.Ordinal);

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not an <see cref="EcfType"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is EcfType other
            ? CompareTo(other)
            : throw new ArgumentException("Object is not an EcfType", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="EcfType"/> is less than the right <see cref="EcfType"/>.
    /// </summary>
    /// <param name="left">The first <see cref="EcfType"/> to compare.</param>
    /// <param name="right">The second <see cref="EcfType"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(EcfType left, EcfType right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="EcfType"/> is less than or equal to the right <see cref="EcfType"/>.
    /// </summary>
    /// <param name="left">The first <see cref="EcfType"/> to compare.</param>
    /// <param name="right">The second <see cref="EcfType"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(EcfType left, EcfType right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="EcfType"/> is greater than the right <see cref="EcfType"/>.
    /// </summary>
    /// <param name="left">The first <see cref="EcfType"/> to compare.</param>
    /// <param name="right">The second <see cref="EcfType"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(EcfType left, EcfType right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="EcfType"/> is greater than or equal to the right <see cref="EcfType"/>.
    /// </summary>
    /// <param name="left">The first <see cref="EcfType"/> to compare.</param>
    /// <param name="right">The second <see cref="EcfType"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(EcfType left, EcfType right) => left.CompareTo(right) >= 0;

    /// <inheritdoc/>
    public override string ToString() => Code;

    /// <summary>
    /// Parses a string into a validated <see cref="EcfType"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="EcfType"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a recognized DGII e-CF type code.</exception>
    public static EcfType Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="EcfType"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="EcfType"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a recognized DGII e-CF type code.</exception>
    public static EcfType Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res) ? res : throw new FormatException("Invalid EcfType.");

    /// <summary>
    /// Attempts to parse a character span into an <see cref="EcfType"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="EcfType"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out EcfType result)
    {
        Result<EcfType> res = CreateFromSpan(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into an <see cref="EcfType"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="EcfType"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out EcfType result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }
}
