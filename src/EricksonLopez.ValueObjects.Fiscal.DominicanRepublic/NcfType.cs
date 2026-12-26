// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.CodeAnalysis;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Represents the standard Dominican Republic NCF (Número de Comprobante Fiscal) Type (Series B).
/// </summary>
[ValueObject]
public readonly record struct NcfType : IValueObject<NcfType>, IComparable<NcfType>, IComparable, IParsable<NcfType>, ISpanParsable<NcfType>
{
    private readonly string? _code;
    private readonly string? _name;
    private readonly string? _description;

    /// <summary>Gets the 2-digit NCF type code (e.g. "01").</summary>
    public string Code => _code ?? string.Empty;

    /// <summary>Gets the official name of the NCF type.</summary>
    public string Name => _name ?? string.Empty;

    /// <summary>Gets the description and statutory purpose of the NCF type.</summary>
    public string Description => _description ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this <see cref="NcfType"/> instance was initialized through a factory rather than <c>default(NcfType)</c>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_code);

    /// <summary>Gets a value indicating whether this invoice type confers tax credit (deductible for ITBIS and ISR).</summary>
    public bool TaxCreditEligible { get; }

    /// <summary>Gets a value indicating whether the buyer's RNC or Cédula is legally mandatory on this invoice type.</summary>
    public bool RequiresBuyerTaxpayerId { get; }

    private NcfType(string code, string name, string description, bool taxCreditEligible, bool requiresBuyerTaxpayerId)
    {
        _code = code;
        _name = name;
        _description = description;
        TaxCreditEligible = taxCreditEligible;
        RequiresBuyerTaxpayerId = requiresBuyerTaxpayerId;
    }

    /// <summary>Gets NCF type 01 (Factura de Crédito Fiscal).</summary>
    public static NcfType CreditFiscal => new("01", "Factura de Crédito Fiscal", "Valid for tax credit and deduction of costs and expenses.", true, true);

    /// <summary>Gets NCF type 02 (Factura de Consumo).</summary>
    public static NcfType Consumer => new("02", "Factura de Consumo", "Valid for final consumers. Does not deduct tax credit.", false, false);

    /// <summary>Gets NCF type 03 (Nota de Débito).</summary>
    public static NcfType DebitNote => new("03", "Nota de Débito", "Modifies the value of previously issued documents by increasing the balance.", true, true);

    /// <summary>Gets NCF type 04 (Nota de Crédito).</summary>
    public static NcfType CreditNote => new("04", "Nota de Crédito", "Modifies the value of previously issued documents by decreasing the balance.", true, true);

    /// <summary>Gets NCF type 11 (Registro de Proveedores Informales).</summary>
    public static NcfType InformalSuppliers => new("11", "Registro de Proveedores Informales", "Issued by the buyer for purchases from informal suppliers not registered with DGII.", true, false);

    /// <summary>Gets NCF type 12 (Registro Único de Ingresos).</summary>
    public static NcfType SingleIncomeRegister => new("12", "Registro Único de Ingresos", "Daily summary of sales to consumers below the identification threshold.", false, false);

    /// <summary>Gets NCF type 13 (Registro de Gastos Menores).</summary>
    public static NcfType MinorExpenses => new("13", "Registro de Gastos Menores", "Voucher issued for minor and petty cash purchases.", true, false);

    /// <summary>Gets NCF type 14 (Regímenes Especiales).</summary>
    public static NcfType SpecialRegimes => new("14", "Regímenes Especiales", "Issued to taxpayers under special tax exemption regimes (Free Zones, etc.).", true, true);

    /// <summary>Gets NCF type 15 (Gubernamental).</summary>
    public static NcfType Governmental => new("15", "Gubernamental", "Issued to government institutions of the Dominican state.", true, true);

    /// <summary>Gets NCF type 16 (Exportaciones).</summary>
    public static NcfType Exports => new("16", "Exportaciones", "Issued for export sales of goods or services exempt from ITBIS.", false, false);

    /// <summary>Gets NCF type 17 (Pagos al Exterior).</summary>
    public static NcfType ForeignPayments => new("17", "Pagos al Exterior", "Issued for payments for services rendered from abroad subject to ISR withholding.", true, false);

    /// <summary>
    /// Creates a validated <see cref="NcfType"/> from a 2-digit code string.
    /// </summary>
    /// <param name="code">The 2-digit NCF type code.</param>
    /// <returns>A <see cref="Result{NcfType}"/> containing the created instance or a validation error.</returns>
    public static Result<NcfType> Create(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return Result<NcfType>.Failure(Error.Validation(
                "NcfType.Required", "NCF Type code is required."));
        }

        return CreateFromSpan(code.AsSpan());
    }

    private static Result<NcfType> CreateFromSpan(ReadOnlySpan<char> code)
    {
        ReadOnlySpan<char> trimmed = code.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<NcfType>.Failure(Error.Validation(
                "NcfType.Required", "NCF Type code is required."));
        }

        return trimmed switch
        {
            "01" => Result<NcfType>.Success(CreditFiscal),
            "02" => Result<NcfType>.Success(Consumer),
            "03" => Result<NcfType>.Success(DebitNote),
            "04" => Result<NcfType>.Success(CreditNote),
            "11" => Result<NcfType>.Success(InformalSuppliers),
            "12" => Result<NcfType>.Success(SingleIncomeRegister),
            "13" => Result<NcfType>.Success(MinorExpenses),
            "14" => Result<NcfType>.Success(SpecialRegimes),
            "15" => Result<NcfType>.Success(Governmental),
            "16" => Result<NcfType>.Success(Exports),
            "17" => Result<NcfType>.Success(ForeignPayments),
            _ => Result<NcfType>.Failure(Error.Validation(
                "NcfType.Invalid",
                trimmed.Length <= 16
                    ? $"Unknown NCF Type code '{trimmed.ToString()}'. Valid types are: 01, 02, 03, 04, 11, 12, 13, 14, 15, 16, 17."
                    : "Unknown NCF Type code. Valid types are: 01, 02, 03, 04, 11, 12, 13, 14, 15, 16, 17."))
        };
    }

    /// <inheritdoc/>
    public int CompareTo(NcfType other) => string.Compare(Code, other.Code, StringComparison.Ordinal);

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not an <see cref="NcfType"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is NcfType other
            ? CompareTo(other)
            : throw new ArgumentException("Object is not an NcfType", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="NcfType"/> is less than the right <see cref="NcfType"/>.
    /// </summary>
    /// <param name="left">The first <see cref="NcfType"/> to compare.</param>
    /// <param name="right">The second <see cref="NcfType"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(NcfType left, NcfType right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="NcfType"/> is less than or equal to the right <see cref="NcfType"/>.
    /// </summary>
    /// <param name="left">The first <see cref="NcfType"/> to compare.</param>
    /// <param name="right">The second <see cref="NcfType"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(NcfType left, NcfType right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="NcfType"/> is greater than the right <see cref="NcfType"/>.
    /// </summary>
    /// <param name="left">The first <see cref="NcfType"/> to compare.</param>
    /// <param name="right">The second <see cref="NcfType"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(NcfType left, NcfType right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="NcfType"/> is greater than or equal to the right <see cref="NcfType"/>.
    /// </summary>
    /// <param name="left">The first <see cref="NcfType"/> to compare.</param>
    /// <param name="right">The second <see cref="NcfType"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(NcfType left, NcfType right) => left.CompareTo(right) >= 0;

    /// <inheritdoc/>
    public override string ToString() => Code;

    /// <summary>
    /// Parses a string into a validated <see cref="NcfType"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="NcfType"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a recognized DGII NCF type code.</exception>
    public static NcfType Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="NcfType"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="NcfType"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a recognized DGII NCF type code.</exception>
    public static NcfType Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res) ? res : throw new FormatException("Invalid NcfType.");

    /// <summary>
    /// Attempts to parse a character span into an <see cref="NcfType"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="NcfType"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out NcfType result)
    {
        Result<NcfType> res = CreateFromSpan(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into an <see cref="NcfType"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="NcfType"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out NcfType result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }
}
