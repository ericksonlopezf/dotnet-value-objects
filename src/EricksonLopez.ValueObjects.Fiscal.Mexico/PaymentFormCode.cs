// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.Mexico;

/// <summary>
/// Represents an official SAT Payment Form Code (<c>c_FormaPago</c>, Anexo 20 CFDI 4.0).
/// </summary>
/// <remarks>
/// <para>Common codes:
/// <list type="bullet">
///   <item><term>01</term><description>Cash (Efectivo)</description></item>
///   <item><term>02</term><description>Check (Cheque nominativo)</description></item>
///   <item><term>03</term><description>Electronic funds transfer (Transferencia electrónica de fondos)</description></item>
///   <item><term>04</term><description>Credit card (Tarjeta de crédito)</description></item>
///   <item><term>28</term><description>Debit card (Tarjeta de débito)</description></item>
///   <item><term>99</term><description>To be defined (Por definir)</description></item>
/// </list>
/// </para>
/// </remarks>
[RegulatoryRule("CAT.VAL.002")]
[ValueObject]
public readonly record struct PaymentFormCode : IValueObject<PaymentFormCode>, ISpanParsable<PaymentFormCode>, IComparable<PaymentFormCode>, IComparable
{
    private const int MaxRawInputLength = 128;

    /// <summary>Gets payment form 01 (Efectivo).</summary>
    public static PaymentFormCode Cash => new("01", "Efectivo", false);

    /// <summary>Gets payment form 02 (Cheque nominativo).</summary>
    public static PaymentFormCode Check => new("02", "Cheque nominativo", false);

    /// <summary>Gets payment form 03 (Transferencia electrónica de fondos).</summary>
    public static PaymentFormCode WireTransfer => new("03", "Transferencia electrónica de fondos", false);

    /// <summary>Gets payment form 04 (Tarjeta de crédito).</summary>
    public static PaymentFormCode CreditCard => new("04", "Tarjeta de crédito", false);

    /// <summary>Gets payment form 28 (Tarjeta de débito).</summary>
    public static PaymentFormCode DebitCard => new("28", "Tarjeta de débito", false);

    /// <summary>Gets payment form 99 (Por definir).</summary>
    public static PaymentFormCode ToBeDefined => new("99", "Por definir", true);

    private readonly string _code;
    private readonly string _description;
    private readonly bool _isDeferred;

    private PaymentFormCode(string code, string description, bool isDeferred)
    {
        _code = code;
        _description = description;
        _isDeferred = isDeferred;
    }

    /// <summary>
    /// Gets the 2-digit SAT payment form code.
    /// </summary>
    public string Code => _code ?? string.Empty;

    /// <summary>
    /// Gets the official description.
    /// </summary>
    public string Description => _description ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this <see cref="PaymentFormCode"/> instance was initialized through a factory rather than <c>default(PaymentFormCode)</c>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_code);

    /// <summary>Gets a value indicating whether this payment form represents deferred/pending definition (99).</summary>
    public bool IsDeferred => _isDeferred;

    /// <summary>
    /// Creates a validated <see cref="PaymentFormCode"/> from an official 2-digit code.
    /// </summary>
    /// <param name="code">The 2-digit SAT payment form code (e.g. <c>01</c>, <c>03</c>, <c>99</c>).</param>
    /// <returns>A <see cref="Result{PaymentFormCode}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<PaymentFormCode> Create(string? code) =>
        Create(code.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="PaymentFormCode"/> from a character span.
    /// Accepts bare code (<c>"01"</c>) or canonical formatted string (<c>"01 - Efectivo"</c>).
    /// </summary>
    /// <param name="input">A character span containing the SAT payment form code.</param>
    /// <returns>A <see cref="Result{PaymentFormCode}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<PaymentFormCode> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxRawInputLength)
        {
            return Result<PaymentFormCode>.Failure(Error.Validation(
                "PaymentFormCode.InvalidLength", "The payment form input exceeds the maximum allowed length."));
        }

        int sepIndex = input.IndexOf(" - ");
        ReadOnlySpan<char> codeSpan;
        ReadOnlySpan<char> descSpan = default;
        if (sepIndex >= 0)
        {
            codeSpan = input[..sepIndex].Trim();
            descSpan = input[(sepIndex + 3)..].Trim();
        }
        else
        {
            codeSpan = input.Trim();
        }

        if (codeSpan.Length != 2)
        {
            return Result<PaymentFormCode>.Failure(Error.Validation(
                "PaymentFormCode.InvalidLength", "The payment form code must contain exactly 2 characters."));
        }

        foreach (char c in codeSpan)
        {
            if (!char.IsAsciiDigit(c))
            {
                return Result<PaymentFormCode>.Failure(Error.Validation(
                    "PaymentFormCode.InvalidCharacters", "The payment form code must only contain ASCII numeric digits."));
            }
        }

        if (codeSpan is "00")
        {
            return Result<PaymentFormCode>.Failure(Error.Validation(
                "PaymentFormCode.InvalidCode", "The payment form code '00' is not valid in SAT c_FormaPago."));
        }

        if (sepIndex >= 0)
        {
            if (descSpan.IsEmpty || ContainsDisallowedDescriptionChar(descSpan))
            {
                return Result<PaymentFormCode>.Failure(Error.Validation(
                    "PaymentFormCode.InvalidDescription", "The payment form description is empty or contains disallowed control characters."));
            }
        }

        PaymentFormCode matched;
        bool isKnown = true;
        switch (codeSpan)
        {
            case "01":
                matched = Cash;
                break;
            case "02":
                matched = Check;
                break;
            case "03":
                matched = WireTransfer;
                break;
            case "04":
                matched = CreditCard;
                break;
            case "28":
                matched = DebitCard;
                break;
            case "99":
                matched = ToBeDefined;
                break;
            default:
                isKnown = false;
                string dynamicDesc = sepIndex >= 0 ? descSpan.ToString() : "Payment Form (Dynamic Catalog)";
                matched = new PaymentFormCode(codeSpan.ToString(), dynamicDesc, false);
                break;
        }

        if (isKnown && sepIndex >= 0 && !descSpan.Equals(matched.Description.AsSpan(), StringComparison.OrdinalIgnoreCase))
        {
            return Result<PaymentFormCode>.Failure(Error.Validation(
                "PaymentFormCode.InvalidDescription", "The provided description does not match the official SAT payment form description."));
        }

        return Result<PaymentFormCode>.Success(matched);
    }

    private static bool ContainsDisallowedDescriptionChar(ReadOnlySpan<char> span)
    {
        foreach (char c in span)
        {
            if (char.IsControl(c) || char.IsSurrogate(c))
            {
                return true;
            }
        }

        return false;
    }

    /// <inheritdoc/>
    public bool Equals(PaymentFormCode other) =>
        IsInitialized == other.IsInitialized &&
        string.Equals(_code, other._code, StringComparison.Ordinal);

    /// <inheritdoc/>
    public override int GetHashCode() =>
        IsInitialized ? StringComparer.Ordinal.GetHashCode(_code) : 0;

    /// <inheritdoc/>
    public override string ToString() => IsInitialized ? $"{_code} - {_description}" : string.Empty;

    /// <inheritdoc/>
    public int CompareTo(PaymentFormCode other)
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
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not of type <see cref="PaymentFormCode"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is PaymentFormCode other
            ? CompareTo(other)
            : throw new ArgumentException("Object must be of type PaymentFormCode.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="PaymentFormCode"/> is less than the right <see cref="PaymentFormCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="PaymentFormCode"/> to compare.</param>
    /// <param name="right">The second <see cref="PaymentFormCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(PaymentFormCode left, PaymentFormCode right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="PaymentFormCode"/> is less than or equal to the right <see cref="PaymentFormCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="PaymentFormCode"/> to compare.</param>
    /// <param name="right">The second <see cref="PaymentFormCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(PaymentFormCode left, PaymentFormCode right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="PaymentFormCode"/> is greater than the right <see cref="PaymentFormCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="PaymentFormCode"/> to compare.</param>
    /// <param name="right">The second <see cref="PaymentFormCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(PaymentFormCode left, PaymentFormCode right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="PaymentFormCode"/> is greater than or equal to the right <see cref="PaymentFormCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="PaymentFormCode"/> to compare.</param>
    /// <param name="right">The second <see cref="PaymentFormCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(PaymentFormCode left, PaymentFormCode right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="PaymentFormCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="PaymentFormCode"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid SAT payment form code.</exception>
    public static PaymentFormCode Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="PaymentFormCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="PaymentFormCode"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid SAT payment form code.</exception>
    public static PaymentFormCode Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        var res = Create(s);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into a <see cref="PaymentFormCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="PaymentFormCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out PaymentFormCode result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="PaymentFormCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="PaymentFormCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out PaymentFormCode result) =>
        TryParse(s.AsSpan(), provider, out result);
}
