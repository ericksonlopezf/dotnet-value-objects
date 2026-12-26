// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.Colombia;

/// <summary>
/// Represents an official DIAN rejection reason code for RADIAN Event 031 (Reclamo de la Factura Electrónica como Título Valor, Resolución 000085/2022).
/// </summary>
/// <remarks>
/// <para>Official codes:
/// <list type="bullet">
///   <item><term>01</term><description>Document with inconsistencies (Documento con inconsistencias)</description></item>
///   <item><term>02</term><description>Merchandise not fully delivered (Mercancía no entregada totalmente)</description></item>
///   <item><term>03</term><description>Merchandise partially not delivered (Mercancía no entregada parcialmente)</description></item>
///   <item><term>04</term><description>Service not rendered (Servicio no prestado)</description></item>
/// </list>
/// </para>
/// </remarks>
[ValueObject]
public readonly record struct RejectionReasonCode : IValueObject<RejectionReasonCode>, ISpanParsable<RejectionReasonCode>, IComparable<RejectionReasonCode>, IComparable
{
    private const int MaxRawInputLength = 128;

    /// <summary>Gets rejection reason 01 (Documento con inconsistencias).</summary>
    public static RejectionReasonCode Inconsistencies => new("01", "Documento con inconsistencias");

    /// <summary>Gets rejection reason 02 (Mercancía no entregada totalmente).</summary>
    public static RejectionReasonCode GoodsNotDeliveredTotally => new("02", "Mercancía no entregada totalmente");

    /// <summary>Gets rejection reason 03 (Mercancía no entregada parcialmente).</summary>
    public static RejectionReasonCode GoodsNotDeliveredPartially => new("03", "Mercancía no entregada parcialmente");

    /// <summary>Gets rejection reason 04 (Servicio no prestado).</summary>
    public static RejectionReasonCode ServiceNotRendered => new("04", "Servicio no prestado");

    private readonly string _code;
    private readonly string _description;

    private RejectionReasonCode(string code, string description)
    {
        _code = code;
        _description = description;
    }

    /// <summary>
    /// Gets the 2-digit official DIAN rejection code.
    /// </summary>
    public string Code => _code ?? string.Empty;

    /// <summary>
    /// Gets the official DIAN description for the rejection reason.
    /// </summary>
    public string Description => _description ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this <see cref="RejectionReasonCode"/> instance was initialized through a factory rather than <c>default(RejectionReasonCode)</c>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_code);

    /// <summary>
    /// Creates a validated <see cref="RejectionReasonCode"/> from an official code (<c>"01"</c>, <c>"02"</c>, <c>"03"</c>, <c>"04"</c>).
    /// </summary>
    /// <param name="code">The 2-digit RADIAN rejection reason code.</param>
    /// <returns>A <see cref="Result{RejectionReasonCode}"/> containing the matched reason or a domain validation error.</returns>
    public static Result<RejectionReasonCode> Create(string? code) =>
        Create(code.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="RejectionReasonCode"/> from a character span.
    /// Accepts bare code (<c>"01"</c>) or canonical formatted string (<c>"01 - Documento con inconsistencias"</c>).
    /// </summary>
    /// <param name="input">A character span containing the rejection reason code.</param>
    /// <returns>A <see cref="Result{RejectionReasonCode}"/> containing the matched reason or a domain validation error.</returns>
    public static Result<RejectionReasonCode> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxRawInputLength)
        {
            return Result<RejectionReasonCode>.Failure(Error.Validation(
                "RejectionReasonCode.InvalidCode", "The rejection reason input exceeds the maximum allowed length."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<RejectionReasonCode>.Failure(Error.Validation(
                "RejectionReasonCode.InvalidCode", "The rejection reason code is required."));
        }

        ReadOnlySpan<char> codeSpan = trimmed;
        ReadOnlySpan<char> descSpan = default;
        int sepIndex = trimmed.IndexOf(" - ");
        if (sepIndex >= 0)
        {
            codeSpan = trimmed[..sepIndex].Trim();
            descSpan = trimmed[(sepIndex + 3)..].Trim();
        }

        RejectionReasonCode matched;
        switch (codeSpan)
        {
            case "01":
                matched = Inconsistencies;
                break;
            case "02":
                matched = GoodsNotDeliveredTotally;
                break;
            case "03":
                matched = GoodsNotDeliveredPartially;
                break;
            case "04":
                matched = ServiceNotRendered;
                break;
            default:
                return Result<RejectionReasonCode>.Failure(Error.Validation(
                    "RejectionReasonCode.InvalidCode", "The rejection reason code is invalid for RADIAN Event 031 (allowed: 01, 02, 03, 04)."));
        }

        if (sepIndex >= 0 && !descSpan.Equals(matched.Description.AsSpan(), StringComparison.OrdinalIgnoreCase))
        {
            return Result<RejectionReasonCode>.Failure(Error.Validation(
                "RejectionReasonCode.InvalidDescription", "The provided description does not match the official RADIAN rejection reason description."));
        }

        return Result<RejectionReasonCode>.Success(matched);
    }

    /// <inheritdoc/>
    public bool Equals(RejectionReasonCode other) =>
        IsInitialized == other.IsInitialized &&
        string.Equals(_code, other._code, StringComparison.Ordinal);

    /// <inheritdoc/>
    public override int GetHashCode() =>
        IsInitialized ? StringComparer.Ordinal.GetHashCode(_code) : 0;

    /// <inheritdoc/>
    public override string ToString() => IsInitialized ? $"{_code} - {_description}" : string.Empty;

    /// <inheritdoc/>
    public int CompareTo(RejectionReasonCode other)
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
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not of type <see cref="RejectionReasonCode"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is RejectionReasonCode other
            ? CompareTo(other)
            : throw new ArgumentException("Object must be of type RejectionReasonCode.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="RejectionReasonCode"/> is less than the right <see cref="RejectionReasonCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="RejectionReasonCode"/> to compare.</param>
    /// <param name="right">The second <see cref="RejectionReasonCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(RejectionReasonCode left, RejectionReasonCode right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="RejectionReasonCode"/> is less than or equal to the right <see cref="RejectionReasonCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="RejectionReasonCode"/> to compare.</param>
    /// <param name="right">The second <see cref="RejectionReasonCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(RejectionReasonCode left, RejectionReasonCode right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="RejectionReasonCode"/> is greater than the right <see cref="RejectionReasonCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="RejectionReasonCode"/> to compare.</param>
    /// <param name="right">The second <see cref="RejectionReasonCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(RejectionReasonCode left, RejectionReasonCode right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="RejectionReasonCode"/> is greater than or equal to the right <see cref="RejectionReasonCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="RejectionReasonCode"/> to compare.</param>
    /// <param name="right">The second <see cref="RejectionReasonCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(RejectionReasonCode left, RejectionReasonCode right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="RejectionReasonCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="RejectionReasonCode"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid DIAN RADIAN rejection reason code.</exception>
    public static RejectionReasonCode Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="RejectionReasonCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="RejectionReasonCode"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid DIAN RADIAN rejection reason code.</exception>
    public static RejectionReasonCode Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        var res = Create(s);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into a <see cref="RejectionReasonCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="RejectionReasonCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out RejectionReasonCode result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="RejectionReasonCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="RejectionReasonCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out RejectionReasonCode result) =>
        TryParse(s.AsSpan(), provider, out result);
}
