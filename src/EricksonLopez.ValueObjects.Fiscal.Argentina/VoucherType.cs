// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.Argentina;

/// <summary>
/// Represents an official ARCA/AFIP Voucher Type Code (Tipo de Comprobante, Tabla AFIP RG 1415 / RG 1575 / Ley 27.440).
/// </summary>
[ValueObject]
public readonly record struct VoucherType : IValueObject<VoucherType>, ISpanParsable<VoucherType>, IComparable<VoucherType>, IComparable
{
    private const int MaxInputLength = 256;

    /// <summary>Gets voucher type Factura A (1).</summary>
    public static VoucherType InvoiceA => new(1, "Factura A", 'A');

    /// <summary>Gets voucher type Nota de Débito A (2).</summary>
    public static VoucherType DebitNoteA => new(2, "Nota de Débito A", 'A');

    /// <summary>Gets voucher type Nota de Crédito A (3).</summary>
    public static VoucherType CreditNoteA => new(3, "Nota de Crédito A", 'A');

    /// <summary>Gets voucher type Recibo A (4).</summary>
    public static VoucherType ReceiptA => new(4, "Recibo A", 'A');

    /// <summary>Gets voucher type Factura B (6).</summary>
    public static VoucherType InvoiceB => new(6, "Factura B", 'B');

    /// <summary>Gets voucher type Nota de Débito B (7).</summary>
    public static VoucherType DebitNoteB => new(7, "Nota de Débito B", 'B');

    /// <summary>Gets voucher type Nota de Crédito B (8).</summary>
    public static VoucherType CreditNoteB => new(8, "Nota de Crédito B", 'B');

    /// <summary>Gets voucher type Recibo B (9).</summary>
    public static VoucherType ReceiptB => new(9, "Recibo B", 'B');

    /// <summary>Gets voucher type Factura C (11).</summary>
    public static VoucherType InvoiceC => new(11, "Factura C", 'C');

    /// <summary>Gets voucher type Nota de Débito C (12).</summary>
    public static VoucherType DebitNoteC => new(12, "Nota de Débito C", 'C');

    /// <summary>Gets voucher type Nota de Crédito C (13).</summary>
    public static VoucherType CreditNoteC => new(13, "Nota de Crédito C", 'C');

    /// <summary>Gets voucher type Recibo C (15).</summary>
    public static VoucherType ReceiptC => new(15, "Recibo C", 'C');

    /// <summary>Gets voucher type Factura de Exportación E (19).</summary>
    public static VoucherType InvoiceE => new(19, "Factura de Exportación E", 'E');

    /// <summary>Gets voucher type Nota de Débito por Operaciones con el Exterior E (20).</summary>
    public static VoucherType DebitNoteE => new(20, "Nota de Débito por Operaciones con el Exterior E", 'E');

    /// <summary>Gets voucher type Nota de Crédito por Operaciones con el Exterior E (21).</summary>
    public static VoucherType CreditNoteE => new(21, "Nota de Crédito por Operaciones con el Exterior E", 'E');

    /// <summary>Gets voucher type Factura M (51).</summary>
    public static VoucherType InvoiceM => new(51, "Factura M", 'M');

    /// <summary>Gets voucher type Nota de Débito M (52).</summary>
    public static VoucherType DebitNoteM => new(52, "Nota de Débito M", 'M');

    /// <summary>Gets voucher type Nota de Crédito M (53).</summary>
    public static VoucherType CreditNoteM => new(53, "Nota de Crédito M", 'M');

    /// <summary>Gets voucher type Recibo M (54).</summary>
    public static VoucherType ReceiptM => new(54, "Recibo M", 'M');

    /// <summary>Gets voucher type Remito R (91).</summary>
    public static VoucherType RemitoR => new(91, "Remito R", 'R');

    /// <summary>Gets voucher type Factura T (195).</summary>
    public static VoucherType InvoiceT => new(195, "Factura T", 'T');

    /// <summary>Gets voucher type Nota de Débito T (196).</summary>
    public static VoucherType DebitNoteT => new(196, "Nota de Débito T", 'T');

    /// <summary>Gets voucher type Nota de Crédito T (197).</summary>
    public static VoucherType CreditNoteT => new(197, "Nota de Crédito T", 'T');

    /// <summary>Gets voucher type Factura de Crédito Electrónica MiPyME A (201).</summary>
    public static VoucherType FceInvoiceA => new(201, "Factura de Crédito Electrónica MiPyME A", 'A');

    /// <summary>Gets voucher type Nota de Débito Electrónica MiPyME A (202).</summary>
    public static VoucherType FceDebitNoteA => new(202, "Nota de Débito Electrónica MiPyME A", 'A');

    /// <summary>Gets voucher type Nota de Crédito Electrónica MiPyME A (203).</summary>
    public static VoucherType FceCreditNoteA => new(203, "Nota de Crédito Electrónica MiPyME A", 'A');

    /// <summary>Gets voucher type Factura de Crédito Electrónica MiPyME B (206).</summary>
    public static VoucherType FceInvoiceB => new(206, "Factura de Crédito Electrónica MiPyME B", 'B');

    /// <summary>Gets voucher type Nota de Débito Electrónica MiPyME B (207).</summary>
    public static VoucherType FceDebitNoteB => new(207, "Nota de Débito Electrónica MiPyME B", 'B');

    /// <summary>Gets voucher type Nota de Crédito Electrónica MiPyME B (208).</summary>
    public static VoucherType FceCreditNoteB => new(208, "Nota de Crédito Electrónica MiPyME B", 'B');

    /// <summary>Gets voucher type Factura de Crédito Electrónica MiPyME C (211).</summary>
    public static VoucherType FceInvoiceC => new(211, "Factura de Crédito Electrónica MiPyME C", 'C');

    /// <summary>Gets voucher type Nota de Débito Electrónica MiPyME C (212).</summary>
    public static VoucherType FceDebitNoteC => new(212, "Nota de Débito Electrónica MiPyME C", 'C');

    /// <summary>Gets voucher type Nota de Crédito Electrónica MiPyME C (213).</summary>
    public static VoucherType FceCreditNoteC => new(213, "Nota de Crédito Electrónica MiPyME C", 'C');

    private readonly int _code;
    private readonly string _description;
    private readonly char _letter;

    private VoucherType(int code, string description, char letter)
    {
        _code = code;
        _description = description;
        _letter = letter;
    }

    /// <summary>
    /// Gets the integer ARCA voucher type code.
    /// </summary>
    public int Code => _code;

    /// <summary>
    /// Gets the official description.
    /// </summary>
    public string Description => _description ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this <see cref="VoucherType"/> instance was initialized through a factory rather than <c>default(VoucherType)</c>.
    /// </summary>
    public bool IsInitialized => _description is not null;

    /// <summary>
    /// Gets the fiscal voucher letter ('A', 'B', 'C', 'E', 'M', 'R', or 'T').
    /// </summary>
    public char Letter => _letter;

    /// <summary>
    /// Creates a validated <see cref="VoucherType"/> from an integer code.
    /// </summary>
    /// <param name="code">The integer ARCA/AFIP voucher type code.</param>
    /// <returns>A <see cref="Result{VoucherType}"/> containing the matched type or a domain validation error.</returns>
    public static Result<VoucherType> Create(int code)
    {
        return code switch
        {
            1 => Result<VoucherType>.Success(InvoiceA),
            2 => Result<VoucherType>.Success(DebitNoteA),
            3 => Result<VoucherType>.Success(CreditNoteA),
            4 => Result<VoucherType>.Success(ReceiptA),
            6 => Result<VoucherType>.Success(InvoiceB),
            7 => Result<VoucherType>.Success(DebitNoteB),
            8 => Result<VoucherType>.Success(CreditNoteB),
            9 => Result<VoucherType>.Success(ReceiptB),
            11 => Result<VoucherType>.Success(InvoiceC),
            12 => Result<VoucherType>.Success(DebitNoteC),
            13 => Result<VoucherType>.Success(CreditNoteC),
            15 => Result<VoucherType>.Success(ReceiptC),
            19 => Result<VoucherType>.Success(InvoiceE),
            20 => Result<VoucherType>.Success(DebitNoteE),
            21 => Result<VoucherType>.Success(CreditNoteE),
            51 => Result<VoucherType>.Success(InvoiceM),
            52 => Result<VoucherType>.Success(DebitNoteM),
            53 => Result<VoucherType>.Success(CreditNoteM),
            54 => Result<VoucherType>.Success(ReceiptM),
            91 => Result<VoucherType>.Success(RemitoR),
            195 => Result<VoucherType>.Success(InvoiceT),
            196 => Result<VoucherType>.Success(DebitNoteT),
            197 => Result<VoucherType>.Success(CreditNoteT),
            201 => Result<VoucherType>.Success(FceInvoiceA),
            202 => Result<VoucherType>.Success(FceDebitNoteA),
            203 => Result<VoucherType>.Success(FceCreditNoteA),
            206 => Result<VoucherType>.Success(FceInvoiceB),
            207 => Result<VoucherType>.Success(FceDebitNoteB),
            208 => Result<VoucherType>.Success(FceCreditNoteB),
            211 => Result<VoucherType>.Success(FceInvoiceC),
            212 => Result<VoucherType>.Success(FceDebitNoteC),
            213 => Result<VoucherType>.Success(FceCreditNoteC),
            _ => Result<VoucherType>.Failure(Error.Validation(
                "VoucherType.InvalidCode",
                $"The ARCA voucher type code '{code.ToString(CultureInfo.InvariantCulture)}' is invalid."))
        };
    }

    /// <summary>
    /// Creates a validated <see cref="VoucherType"/> from a numeric text span.
    /// Accepts bare code (<c>"1"</c>) or canonical formatted string (<c>"1 - Factura A"</c>).
    /// </summary>
    /// <param name="input">A character span containing the numeric voucher type code or canonical string.</param>
    /// <returns>A <see cref="Result{VoucherType}"/> containing the matched type or a domain validation error.</returns>
    public static Result<VoucherType> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxInputLength)
        {
            return Result<VoucherType>.Failure(Error.Validation(
                "VoucherType.InvalidFormat", "The voucher type code exceeds the maximum allowed length."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<VoucherType>.Failure(Error.Validation(
                "VoucherType.InvalidFormat", "The voucher type code is required."));
        }

        ReadOnlySpan<char> codeSpan = trimmed;
        ReadOnlySpan<char> descSpan = default;
        int sepIndex = trimmed.IndexOf(" - ", StringComparison.Ordinal);
        if (sepIndex >= 0)
        {
            codeSpan = trimmed[..sepIndex].Trim();
            descSpan = trimmed[(sepIndex + 3)..].Trim();
        }

        if (!int.TryParse(codeSpan, NumberStyles.None, CultureInfo.InvariantCulture, out int code))
        {
            return Result<VoucherType>.Failure(Error.Validation(
                "VoucherType.InvalidFormat", "The voucher type code must be numeric."));
        }

        var result = Create(code);
        if (result.IsFailure)
        {
            return result;
        }

        if (sepIndex >= 0 && !descSpan.Equals(result.Value.Description.AsSpan(), StringComparison.OrdinalIgnoreCase))
        {
            return Result<VoucherType>.Failure(Error.Validation(
                "VoucherType.InvalidDescription",
                $"The provided description does not match the official voucher type description '{result.Value.Description}'."));
        }

        return result;
    }

    /// <summary>
    /// Creates a validated <see cref="VoucherType"/> from a nullable string.
    /// </summary>
    /// <param name="input">A string containing the numeric voucher type code.</param>
    /// <returns>A <see cref="Result{VoucherType}"/> containing the matched type or a domain validation error.</returns>
    public static Result<VoucherType> Create(string? input) =>
        input is null
            ? Result<VoucherType>.Failure(Error.Validation("VoucherType.InvalidFormat", "The voucher type code is required."))
            : Create(input.AsSpan());

    /// <inheritdoc/>
    public bool Equals(VoucherType other) => IsInitialized == other.IsInitialized && _code == other._code;

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(IsInitialized, _code);

    /// <inheritdoc/>
    public override string ToString() => IsInitialized ? $"{_code.ToString(CultureInfo.InvariantCulture)} - {_description}" : string.Empty;

    /// <inheritdoc/>
    public int CompareTo(VoucherType other)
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
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="VoucherType"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is VoucherType other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(VoucherType)}.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="VoucherType"/> is less than the right <see cref="VoucherType"/>.
    /// </summary>
    /// <param name="left">The first <see cref="VoucherType"/> to compare.</param>
    /// <param name="right">The second <see cref="VoucherType"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(VoucherType left, VoucherType right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="VoucherType"/> is less than or equal to the right <see cref="VoucherType"/>.
    /// </summary>
    /// <param name="left">The first <see cref="VoucherType"/> to compare.</param>
    /// <param name="right">The second <see cref="VoucherType"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(VoucherType left, VoucherType right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="VoucherType"/> is greater than the right <see cref="VoucherType"/>.
    /// </summary>
    /// <param name="left">The first <see cref="VoucherType"/> to compare.</param>
    /// <param name="right">The second <see cref="VoucherType"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(VoucherType left, VoucherType right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="VoucherType"/> is greater than or equal to the right <see cref="VoucherType"/>.
    /// </summary>
    /// <param name="left">The first <see cref="VoucherType"/> to compare.</param>
    /// <param name="right">The second <see cref="VoucherType"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(VoucherType left, VoucherType right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="VoucherType"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="VoucherType"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is <see langword="null"/> or is not a valid ARCA/AFIP voucher type code.</exception>
    public static VoucherType Parse(string s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res)
            ? res
            : throw new FormatException(s is not null && s.Length <= 32 ? $"Invalid VoucherType: '{s}'." : "Invalid VoucherType.");

    /// <summary>
    /// Parses a character span into a validated <see cref="VoucherType"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="VoucherType"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid ARCA/AFIP voucher type code.</exception>
    public static VoucherType Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid VoucherType: '{s.ToString()}'." : "Invalid VoucherType.");

    /// <summary>
    /// Attempts to parse a character span into a <see cref="VoucherType"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="VoucherType"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out VoucherType result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="VoucherType"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="VoucherType"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out VoucherType result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }
}
