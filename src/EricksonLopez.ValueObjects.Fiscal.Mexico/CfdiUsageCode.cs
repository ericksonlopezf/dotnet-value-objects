// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.Mexico;

/// <summary>
/// Represents an official SAT CFDI Usage Code (<c>c_UsoCFDI</c>, Anexo 20 CFDI 4.0).
/// </summary>
/// <remarks>
/// <para>Common codes:
/// <list type="bullet">
///   <item><term>G01</term><description>Acquisition of merchandise (Adquisición de mercancías)</description></item>
///   <item><term>G02</term><description>Returns, discounts or bonuses (Devoluciones, descuentos o bonificaciones)</description></item>
///   <item><term>G03</term><description>General expenses (Gastos en general)</description></item>
///   <item><term>CP01</term><description>Payments (Pagos)</description></item>
///   <item><term>CN01</term><description>Payroll (Nómina)</description></item>
///   <item><term>S01</term><description>Without tax effects (Sin efectos fiscales)</description></item>
/// </list>
/// </para>
/// </remarks>
[RegulatoryRule("CAT.VAL.002")]
[ValueObject]
public readonly record struct CfdiUsageCode : IValueObject<CfdiUsageCode>, ISpanParsable<CfdiUsageCode>, IComparable<CfdiUsageCode>, IComparable
{
    private const int MaxRawInputLength = 128;

    /// <summary>Gets CFDI usage G01 (Adquisición de mercancías).</summary>
    public static CfdiUsageCode GoodsAcquisition => new("G01", "Adquisición de mercancías");

    /// <summary>Gets CFDI usage G02 (Devoluciones, descuentos o bonificaciones).</summary>
    public static CfdiUsageCode ReturnsDiscounts => new("G02", "Devoluciones, descuentos o bonificaciones");

    /// <summary>Gets CFDI usage G03 (Gastos en general).</summary>
    public static CfdiUsageCode GeneralExpenses => new("G03", "Gastos en general");

    /// <summary>Gets CFDI usage CP01 (Pagos).</summary>
    public static CfdiUsageCode Payments => new("CP01", "Pagos");

    /// <summary>Gets CFDI usage CN01 (Nómina).</summary>
    public static CfdiUsageCode Payroll => new("CN01", "Nómina");

    /// <summary>Gets CFDI usage S01 (Sin efectos fiscales).</summary>
    public static CfdiUsageCode WithoutTaxEffects => new("S01", "Sin efectos fiscales");

    private readonly string _code;
    private readonly string _description;

    private CfdiUsageCode(string code, string description)
    {
        _code = code;
        _description = description;
    }

    /// <summary>
    /// Gets the SAT CFDI usage code.
    /// </summary>
    public string Code => _code ?? string.Empty;

    /// <summary>
    /// Gets the official description.
    /// </summary>
    public string Description => _description ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this <see cref="CfdiUsageCode"/> instance was initialized through a factory rather than <c>default(CfdiUsageCode)</c>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_code);

    /// <summary>
    /// Creates a validated <see cref="CfdiUsageCode"/> from an official code string.
    /// </summary>
    /// <param name="code">The SAT CFDI usage code (e.g. <c>G01</c>, <c>CP01</c>, <c>S01</c>).</param>
    /// <returns>A <see cref="Result{CfdiUsageCode}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<CfdiUsageCode> Create(string? code) =>
        Create(code.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="CfdiUsageCode"/> from a character span.
    /// Accepts bare code (<c>"G01"</c>, <c>"g01"</c>) or canonical formatted string (<c>"G01 - Adquisición de mercancías"</c>).
    /// </summary>
    /// <param name="input">A character span containing the SAT CFDI usage code.</param>
    /// <returns>A <see cref="Result{CfdiUsageCode}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<CfdiUsageCode> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxRawInputLength)
        {
            return Result<CfdiUsageCode>.Failure(Error.Validation(
                "CfdiUsageCode.InvalidLength", "The CFDI usage input exceeds the maximum allowed length."));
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

        if (codeSpan.Length is < 3 or > 4)
        {
            return Result<CfdiUsageCode>.Failure(Error.Validation(
                "CfdiUsageCode.InvalidLength", "The CFDI usage code must contain 3 or 4 characters ([A-Z]{1,2}[0-9]{2})."));
        }

        Span<char> upperCode = stackalloc char[codeSpan.Length];
        for (int i = 0; i < codeSpan.Length; i++)
        {
            char c = codeSpan[i];
            if (!char.IsAsciiLetterOrDigit(c))
            {
                return Result<CfdiUsageCode>.Failure(Error.Validation(
                    "CfdiUsageCode.InvalidCharacters", "The CFDI usage code must only contain ASCII letters or digits."));
            }

            upperCode[i] = char.ToUpperInvariant(c);
        }

        int letterPrefixCount = upperCode.Length - 2;
        for (int i = 0; i < letterPrefixCount; i++)
        {
            if (!char.IsAsciiLetterUpper(upperCode[i]))
            {
                return Result<CfdiUsageCode>.Failure(Error.Validation(
                    "CfdiUsageCode.InvalidFormat", "The CFDI usage code must match the SAT pattern [A-Z]{1,2}[0-9]{2}."));
            }
        }

        if (!char.IsAsciiDigit(upperCode[^2]) || !char.IsAsciiDigit(upperCode[^1]) ||
            (upperCode[^2] == '0' && upperCode[^1] == '0'))
        {
            return Result<CfdiUsageCode>.Failure(Error.Validation(
                "CfdiUsageCode.InvalidFormat", "The CFDI usage code must end with two non-zero digits ([0-9]{2} != 00)."));
        }

        if (sepIndex >= 0)
        {
            if (descSpan.IsEmpty || ContainsDisallowedDescriptionChar(descSpan))
            {
                return Result<CfdiUsageCode>.Failure(Error.Validation(
                    "CfdiUsageCode.InvalidDescription", "The CFDI usage description is empty or contains disallowed control characters."));
            }
        }

        CfdiUsageCode matched;
        bool isKnown = true;
        switch (upperCode)
        {
            case "G01":
                matched = GoodsAcquisition;
                break;
            case "G02":
                matched = ReturnsDiscounts;
                break;
            case "G03":
                matched = GeneralExpenses;
                break;
            case "CP01":
                matched = Payments;
                break;
            case "CN01":
                matched = Payroll;
                break;
            case "S01":
                matched = WithoutTaxEffects;
                break;
            default:
                isKnown = false;
                string dynamicDesc = sepIndex >= 0 ? descSpan.ToString() : "CFDI Usage (Dynamic Catalog)";
                matched = new CfdiUsageCode(upperCode.ToString(), dynamicDesc);
                break;
        }

        if (isKnown && sepIndex >= 0 && !descSpan.Equals(matched.Description.AsSpan(), StringComparison.OrdinalIgnoreCase))
        {
            return Result<CfdiUsageCode>.Failure(Error.Validation(
                "CfdiUsageCode.InvalidDescription", "The provided description does not match the official SAT CFDI usage description."));
        }

        return Result<CfdiUsageCode>.Success(matched);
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
    public bool Equals(CfdiUsageCode other) =>
        IsInitialized == other.IsInitialized &&
        string.Equals(_code, other._code, StringComparison.Ordinal);

    /// <inheritdoc/>
    public override int GetHashCode() =>
        IsInitialized ? StringComparer.Ordinal.GetHashCode(_code) : 0;

    /// <inheritdoc/>
    public override string ToString() => IsInitialized ? $"{_code} - {_description}" : string.Empty;

    /// <inheritdoc/>
    public int CompareTo(CfdiUsageCode other)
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
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not of type <see cref="CfdiUsageCode"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is CfdiUsageCode other
            ? CompareTo(other)
            : throw new ArgumentException("Object must be of type CfdiUsageCode.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="CfdiUsageCode"/> is less than the right <see cref="CfdiUsageCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="CfdiUsageCode"/> to compare.</param>
    /// <param name="right">The second <see cref="CfdiUsageCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(CfdiUsageCode left, CfdiUsageCode right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="CfdiUsageCode"/> is less than or equal to the right <see cref="CfdiUsageCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="CfdiUsageCode"/> to compare.</param>
    /// <param name="right">The second <see cref="CfdiUsageCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(CfdiUsageCode left, CfdiUsageCode right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="CfdiUsageCode"/> is greater than the right <see cref="CfdiUsageCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="CfdiUsageCode"/> to compare.</param>
    /// <param name="right">The second <see cref="CfdiUsageCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(CfdiUsageCode left, CfdiUsageCode right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="CfdiUsageCode"/> is greater than or equal to the right <see cref="CfdiUsageCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="CfdiUsageCode"/> to compare.</param>
    /// <param name="right">The second <see cref="CfdiUsageCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(CfdiUsageCode left, CfdiUsageCode right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="CfdiUsageCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="CfdiUsageCode"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid SAT CFDI usage code.</exception>
    public static CfdiUsageCode Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="CfdiUsageCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="CfdiUsageCode"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid SAT CFDI usage code.</exception>
    public static CfdiUsageCode Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        var res = Create(s);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into a <see cref="CfdiUsageCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="CfdiUsageCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out CfdiUsageCode result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="CfdiUsageCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="CfdiUsageCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out CfdiUsageCode result) =>
        TryParse(s.AsSpan(), provider, out result);
}
