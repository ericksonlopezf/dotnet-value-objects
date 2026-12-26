// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.Mexico;

/// <summary>
/// Represents a Mexican Customs Declaration Number (Número de Pedimento Aduanal),
/// governed by Anexo 22 de las Reglas Generales de Comercio Exterior (SAT).
/// </summary>
/// <remarks>
/// <para>Structure: exactly 15 ASCII numeric digits structured as:
/// <list type="bullet">
///   <item><term>Validation Year (2 digits)</term><description>Last 2 digits of the validation year.</description></item>
///   <item><term>Customs Office (2 digits)</term><description>Code of the customs clearance office (must not be <c>00</c>).</description></item>
///   <item><term>Customs Patent (4 digits)</term><description>Customs broker patent number (must not be <c>0000</c>).</description></item>
///   <item><term>Sequential (7 digits)</term><description>Sequential document progress number (must not be <c>0000000</c>).</description></item>
/// </list>
/// Canonical string without spaces: <c>15 digits</c>. Formatted: <c>YY  AA  CCCC  NNNNNNN</c>.
/// </para>
/// </remarks>
[ValueObject]
public readonly record struct PedimentoNumber : IValueObject<PedimentoNumber>, ISpanParsable<PedimentoNumber>, IComparable<PedimentoNumber>, IComparable
{
    private const int MaxRawInputLength = 128;
    private const int MaxTrimmedLength = 32;

    private readonly string _digits;

    private PedimentoNumber(string digits) => _digits = digits;

    /// <summary>
    /// Gets a value indicating whether this <see cref="PedimentoNumber"/> instance was initialized through a factory rather than <c>default(PedimentoNumber)</c>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_digits);

    /// <summary>
    /// Gets the raw 15-digit pedimento string.
    /// </summary>
    public string Digits => _digits ?? string.Empty;

    /// <summary>
    /// Gets the 2-digit validation year component.
    /// </summary>
    public string Year => _digits is not null ? _digits[..2] : string.Empty;

    /// <summary>
    /// Gets the 2-digit customs office component.
    /// </summary>
    public string CustomsOffice => _digits is not null ? _digits[2..4] : string.Empty;

    /// <summary>
    /// Gets the 4-digit customs patent agent component.
    /// </summary>
    public string Patent => _digits is not null ? _digits[4..8] : string.Empty;

    /// <summary>
    /// Gets the 7-digit sequential progress component.
    /// </summary>
    public string Sequential => _digits is not null ? _digits[8..] : string.Empty;

    /// <summary>
    /// Creates a validated <see cref="PedimentoNumber"/> from a 15-digit string (with or without group spaces).
    /// </summary>
    /// <param name="value">A string containing the 15 pedimento digits, optionally separated by group spaces.</param>
    /// <returns>A <see cref="Result{PedimentoNumber}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<PedimentoNumber> Create(string? value) =>
        Create(value.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="PedimentoNumber"/> from a character span.
    /// </summary>
    /// <param name="input">A character span containing the 15 pedimento digits, optionally separated by group spaces.</param>
    /// <returns>A <see cref="Result{PedimentoNumber}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<PedimentoNumber> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxRawInputLength)
        {
            return Result<PedimentoNumber>.Failure(Error.Validation(
                "PedimentoNumber.InvalidLength", "The pedimento number must contain exactly 15 numeric digits."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.Length == 0 || trimmed.Length > MaxTrimmedLength)
        {
            return Result<PedimentoNumber>.Failure(Error.Validation(
                "PedimentoNumber.InvalidLength", "The pedimento number must contain exactly 15 numeric digits."));
        }

        Span<char> buffer = stackalloc char[15];
        int count = 0;
        int consecutiveSpaces = 0;

        foreach (char c in trimmed)
        {
            if (char.IsAsciiDigit(c))
            {
                consecutiveSpaces = 0;
                if (count >= 15)
                {
                    return Result<PedimentoNumber>.Failure(Error.Validation(
                        "PedimentoNumber.InvalidLength", "The pedimento number must contain exactly 15 numeric digits."));
                }

                buffer[count++] = c;
            }
            else if (c == ' ')
            {
                consecutiveSpaces++;
                if (count is not (2 or 4 or 8) || consecutiveSpaces > 2)
                {
                    return Result<PedimentoNumber>.Failure(Error.Validation(
                        "PedimentoNumber.InvalidFormat", "Spaces in a pedimento number are only permitted between the YY, AA, PPPP, and NNNNNNN groups."));
                }
            }
            else
            {
                return Result<PedimentoNumber>.Failure(Error.Validation(
                    "PedimentoNumber.InvalidCharacters", "The pedimento number contains disallowed characters."));
            }
        }

        if (count != 15)
        {
            return Result<PedimentoNumber>.Failure(Error.Validation(
                "PedimentoNumber.InvalidLength", "The pedimento number must contain exactly 15 numeric digits."));
        }

        if (buffer[2] == '0' && buffer[3] == '0')
        {
            return Result<PedimentoNumber>.Failure(Error.Validation(
                "PedimentoNumber.InvalidCustomsOffice", "The pedimento customs office code cannot be '00'."));
        }

        if (buffer[4..8].SequenceEqual("0000"))
        {
            return Result<PedimentoNumber>.Failure(Error.Validation(
                "PedimentoNumber.InvalidPatent", "The pedimento customs patent cannot be '0000'."));
        }

        if (buffer[8..15].SequenceEqual("0000000"))
        {
            return Result<PedimentoNumber>.Failure(Error.Validation(
                "PedimentoNumber.InvalidSequential", "The pedimento sequential number cannot be '0000000'."));
        }

        return Result<PedimentoNumber>.Success(new PedimentoNumber(buffer.ToString()));
    }

    /// <summary>
    /// Gets the pedimento formatted in the official SAT representation with double spaces: <c>YY  AA  CCCC  NNNNNNN</c>.
    /// </summary>
    public string Formatted => IsInitialized ? $"{Year}  {CustomsOffice}  {Patent}  {Sequential}" : string.Empty;

    /// <inheritdoc/>
    public override string ToString() => Formatted;

    /// <inheritdoc/>
    public int CompareTo(PedimentoNumber other)
    {
        if (!IsInitialized)
        {
            return other.IsInitialized ? -1 : 0;
        }

        if (!other.IsInitialized)
        {
            return 1;
        }

        return string.Compare(_digits, other._digits, StringComparison.Ordinal);
    }

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not of type <see cref="PedimentoNumber"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is PedimentoNumber other
            ? CompareTo(other)
            : throw new ArgumentException("Object must be of type PedimentoNumber.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="PedimentoNumber"/> is less than the right <see cref="PedimentoNumber"/>.
    /// </summary>
    /// <param name="left">The first <see cref="PedimentoNumber"/> to compare.</param>
    /// <param name="right">The second <see cref="PedimentoNumber"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(PedimentoNumber left, PedimentoNumber right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="PedimentoNumber"/> is less than or equal to the right <see cref="PedimentoNumber"/>.
    /// </summary>
    /// <param name="left">The first <see cref="PedimentoNumber"/> to compare.</param>
    /// <param name="right">The second <see cref="PedimentoNumber"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(PedimentoNumber left, PedimentoNumber right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="PedimentoNumber"/> is greater than the right <see cref="PedimentoNumber"/>.
    /// </summary>
    /// <param name="left">The first <see cref="PedimentoNumber"/> to compare.</param>
    /// <param name="right">The second <see cref="PedimentoNumber"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(PedimentoNumber left, PedimentoNumber right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="PedimentoNumber"/> is greater than or equal to the right <see cref="PedimentoNumber"/>.
    /// </summary>
    /// <param name="left">The first <see cref="PedimentoNumber"/> to compare.</param>
    /// <param name="right">The second <see cref="PedimentoNumber"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(PedimentoNumber left, PedimentoNumber right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="PedimentoNumber"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="PedimentoNumber"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 15-digit Mexican pedimento number.</exception>
    public static PedimentoNumber Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="PedimentoNumber"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="PedimentoNumber"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 15-digit Mexican pedimento number.</exception>
    public static PedimentoNumber Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        var res = Create(s);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into a <see cref="PedimentoNumber"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="PedimentoNumber"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out PedimentoNumber result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="PedimentoNumber"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="PedimentoNumber"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out PedimentoNumber result) =>
        TryParse(s.AsSpan(), provider, out result);
}
