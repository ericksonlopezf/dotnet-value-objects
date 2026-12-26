// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.Argentina;

/// <summary>
/// Represents an Argentine Fiscal Voucher Class Letter (Letra de Comprobante: A, B, C, E, M, T, R)
/// defined by ARCA/AFIP (Resolución General 1415/2003).
/// </summary>
[ValueObject]
public readonly record struct VoucherLetter : IValueObject<VoucherLetter>, ISpanParsable<VoucherLetter>, IComparable<VoucherLetter>, IComparable
{
    private const int MaxInputLength = 64;

    /// <summary>Gets voucher letter 'A'.</summary>
    public static VoucherLetter A => new('A');

    /// <summary>Gets voucher letter 'B'.</summary>
    public static VoucherLetter B => new('B');

    /// <summary>Gets voucher letter 'C'.</summary>
    public static VoucherLetter C => new('C');

    /// <summary>Gets voucher letter 'E'.</summary>
    public static VoucherLetter E => new('E');

    /// <summary>Gets voucher letter 'M'.</summary>
    public static VoucherLetter M => new('M');

    /// <summary>Gets voucher letter 'T'.</summary>
    public static VoucherLetter T => new('T');

    /// <summary>Gets voucher letter 'R'.</summary>
    public static VoucherLetter R => new('R');

    private readonly char _letter;

    private VoucherLetter(char letter) => _letter = letter;

    /// <summary>
    /// Gets the character representation of the voucher letter.
    /// </summary>
    public char Letter => _letter;

    /// <summary>
    /// Gets a value indicating whether this <see cref="VoucherLetter"/> instance was initialized through a factory rather than <c>default(VoucherLetter)</c>.
    /// </summary>
    public bool IsInitialized => _letter != '\0';

    /// <summary>
    /// Creates a validated <see cref="VoucherLetter"/> from a character.
    /// </summary>
    /// <param name="letter">The voucher class letter character (A, B, C, E, M, T, or R).</param>
    /// <returns>A <see cref="Result{VoucherLetter}"/> containing the matched letter or a domain validation error.</returns>
    public static Result<VoucherLetter> Create(char letter)
    {
        char upper = char.ToUpperInvariant(letter);
        return upper switch
        {
            'A' => Result<VoucherLetter>.Success(A),
            'B' => Result<VoucherLetter>.Success(B),
            'C' => Result<VoucherLetter>.Success(C),
            'E' => Result<VoucherLetter>.Success(E),
            'M' => Result<VoucherLetter>.Success(M),
            'T' => Result<VoucherLetter>.Success(T),
            'R' => Result<VoucherLetter>.Success(R),
            _ => Result<VoucherLetter>.Failure(Error.Validation(
                "VoucherLetter.InvalidLetter",
                char.IsAsciiLetterOrDigit(letter)
                    ? $"The voucher letter '{letter}' is invalid (allowed: A, B, C, E, M, T, R)."
                    : "The voucher letter is invalid (allowed: A, B, C, E, M, T, R)."))
        };
    }

    /// <summary>
    /// Creates a validated <see cref="VoucherLetter"/> from a text span.
    /// </summary>
    /// <param name="input">A character span containing a single voucher letter character.</param>
    /// <returns>A <see cref="Result{VoucherLetter}"/> containing the matched letter or a domain validation error.</returns>
    public static Result<VoucherLetter> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxInputLength)
        {
            return Result<VoucherLetter>.Failure(Error.Validation(
                "VoucherLetter.InvalidLength", "The voucher letter must contain exactly 1 character."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.Length != 1)
        {
            return Result<VoucherLetter>.Failure(Error.Validation(
                "VoucherLetter.InvalidLength", "The voucher letter must contain exactly 1 character."));
        }

        return Create(trimmed[0]);
    }

    /// <summary>
    /// Creates a validated <see cref="VoucherLetter"/> from a nullable string.
    /// </summary>
    /// <param name="input">A string containing a single voucher letter character.</param>
    /// <returns>A <see cref="Result{VoucherLetter}"/> containing the matched letter or a domain validation error.</returns>
    public static Result<VoucherLetter> Create(string? input) =>
        input is null
            ? Result<VoucherLetter>.Failure(Error.Validation("VoucherLetter.InvalidLength", "The voucher letter must contain exactly 1 character."))
            : Create(input.AsSpan());

    /// <inheritdoc/>
    public override string ToString() => IsInitialized ? _letter.ToString() : string.Empty;

    /// <inheritdoc/>
    public int CompareTo(VoucherLetter other)
    {
        if (!IsInitialized)
        {
            return other.IsInitialized ? -1 : 0;
        }

        if (!other.IsInitialized)
        {
            return 1;
        }

        return _letter.CompareTo(other._letter);
    }

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="VoucherLetter"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is VoucherLetter other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(VoucherLetter)}.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="VoucherLetter"/> is less than the right <see cref="VoucherLetter"/>.
    /// </summary>
    /// <param name="left">The first <see cref="VoucherLetter"/> to compare.</param>
    /// <param name="right">The second <see cref="VoucherLetter"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(VoucherLetter left, VoucherLetter right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="VoucherLetter"/> is less than or equal to the right <see cref="VoucherLetter"/>.
    /// </summary>
    /// <param name="left">The first <see cref="VoucherLetter"/> to compare.</param>
    /// <param name="right">The second <see cref="VoucherLetter"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(VoucherLetter left, VoucherLetter right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="VoucherLetter"/> is greater than the right <see cref="VoucherLetter"/>.
    /// </summary>
    /// <param name="left">The first <see cref="VoucherLetter"/> to compare.</param>
    /// <param name="right">The second <see cref="VoucherLetter"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(VoucherLetter left, VoucherLetter right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="VoucherLetter"/> is greater than or equal to the right <see cref="VoucherLetter"/>.
    /// </summary>
    /// <param name="left">The first <see cref="VoucherLetter"/> to compare.</param>
    /// <param name="right">The second <see cref="VoucherLetter"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(VoucherLetter left, VoucherLetter right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="VoucherLetter"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="VoucherLetter"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is <see langword="null"/> or is not a valid Argentine voucher letter.</exception>
    public static VoucherLetter Parse(string s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res)
            ? res
            : throw new FormatException(s is not null && s.Length <= 32 ? $"Invalid VoucherLetter: '{s}'." : "Invalid VoucherLetter.");

    /// <summary>
    /// Parses a character span into a validated <see cref="VoucherLetter"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="VoucherLetter"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid Argentine voucher letter.</exception>
    public static VoucherLetter Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid VoucherLetter: '{s.ToString()}'." : "Invalid VoucherLetter.");

    /// <summary>
    /// Attempts to parse a character span into a <see cref="VoucherLetter"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="VoucherLetter"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out VoucherLetter result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="VoucherLetter"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="VoucherLetter"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out VoucherLetter result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }
}
