// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.Argentina;

/// <summary>
/// Represents an Argentine Fiscal Voucher Sequential Number (Número de Comprobante)
/// authorized by ARCA/AFIP (Resolución General 1415/2003).
/// </summary>
/// <remarks>
/// <para>Rules: numeric value strictly between 1 and 99,999,999. The standard format is 8 digits zero-padded (<c>00000001</c>).</para>
/// </remarks>
[RegulatoryRule("DOC.SEQ.002")]
[ValueObject]
public readonly record struct VoucherNumber : IValueObject<VoucherNumber>, ISpanParsable<VoucherNumber>, IComparable<VoucherNumber>, IComparable
{
    private const int MaxInputLength = 64;

    private readonly int _value;

    private VoucherNumber(int value) => _value = value;

    /// <summary>
    /// Gets the integer sequential value.
    /// </summary>
    public int Value => _value;

    /// <summary>
    /// Gets a value indicating whether this <see cref="VoucherNumber"/> instance was initialized through a factory rather than <c>default(VoucherNumber)</c>.
    /// </summary>
    public bool IsInitialized => _value is >= 1 and <= 99_999_999;

    /// <summary>
    /// Creates a validated <see cref="VoucherNumber"/> from an integer value.
    /// </summary>
    /// <param name="value">The sequential voucher number (between 1 and 99,999,999).</param>
    /// <returns>A <see cref="Result{VoucherNumber}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<VoucherNumber> Create(int value)
    {
        if (value is < 1 or > 99_999_999)
        {
            return Result<VoucherNumber>.Failure(Error.Validation(
                "VoucherNumber.OutOfRange",
                $"The voucher number must be between 1 and 99999999. Received: {value.ToString(CultureInfo.InvariantCulture)}."));
        }

        return Result<VoucherNumber>.Success(new VoucherNumber(value));
    }

    /// <summary>
    /// Creates a validated <see cref="VoucherNumber"/> from a numeric text span.
    /// </summary>
    /// <param name="input">A character span containing the numeric voucher number.</param>
    /// <returns>A <see cref="Result{VoucherNumber}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<VoucherNumber> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxInputLength)
        {
            return Result<VoucherNumber>.Failure(Error.Validation(
                "VoucherNumber.InvalidFormat", "The voucher number exceeds the maximum allowed length."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.IsEmpty || trimmed.Length > 8 ||
            !int.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out int number))
        {
            return Result<VoucherNumber>.Failure(Error.Validation(
                "VoucherNumber.InvalidFormat", "The voucher number must be a valid 1 to 8 digit ASCII integer."));
        }

        return Create(number);
    }

    /// <summary>
    /// Creates a validated <see cref="VoucherNumber"/> from a nullable string.
    /// </summary>
    /// <param name="input">A string containing the numeric voucher number.</param>
    /// <returns>A <see cref="Result{VoucherNumber}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<VoucherNumber> Create(string? input) =>
        input is null
            ? Result<VoucherNumber>.Failure(Error.Validation("VoucherNumber.InvalidFormat", "The voucher number must be a valid integer."))
            : Create(input.AsSpan());

    /// <summary>
    /// Gets the voucher number formatted as an 8-digit zero-padded string (<c>00000001</c>), or <see cref="string.Empty"/> if uninitialized.
    /// </summary>
    public string Formatted => IsInitialized ? _value.ToString("D8", CultureInfo.InvariantCulture) : string.Empty;

    /// <inheritdoc/>
    public override string ToString() => Formatted;

    /// <inheritdoc/>
    public int CompareTo(VoucherNumber other)
    {
        if (!IsInitialized)
        {
            return other.IsInitialized ? -1 : 0;
        }

        if (!other.IsInitialized)
        {
            return 1;
        }

        return _value.CompareTo(other._value);
    }

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="VoucherNumber"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is VoucherNumber other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(VoucherNumber)}.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="VoucherNumber"/> is less than the right <see cref="VoucherNumber"/>.
    /// </summary>
    /// <param name="left">The first <see cref="VoucherNumber"/> to compare.</param>
    /// <param name="right">The second <see cref="VoucherNumber"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(VoucherNumber left, VoucherNumber right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="VoucherNumber"/> is less than or equal to the right <see cref="VoucherNumber"/>.
    /// </summary>
    /// <param name="left">The first <see cref="VoucherNumber"/> to compare.</param>
    /// <param name="right">The second <see cref="VoucherNumber"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(VoucherNumber left, VoucherNumber right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="VoucherNumber"/> is greater than the right <see cref="VoucherNumber"/>.
    /// </summary>
    /// <param name="left">The first <see cref="VoucherNumber"/> to compare.</param>
    /// <param name="right">The second <see cref="VoucherNumber"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(VoucherNumber left, VoucherNumber right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="VoucherNumber"/> is greater than or equal to the right <see cref="VoucherNumber"/>.
    /// </summary>
    /// <param name="left">The first <see cref="VoucherNumber"/> to compare.</param>
    /// <param name="right">The second <see cref="VoucherNumber"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(VoucherNumber left, VoucherNumber right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="VoucherNumber"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="VoucherNumber"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is <see langword="null"/> or is not a valid Argentine voucher number.</exception>
    public static VoucherNumber Parse(string s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res)
            ? res
            : throw new FormatException(s is not null && s.Length <= 32 ? $"Invalid VoucherNumber: '{s}'." : "Invalid VoucherNumber.");

    /// <summary>
    /// Parses a character span into a validated <see cref="VoucherNumber"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="VoucherNumber"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid Argentine voucher number.</exception>
    public static VoucherNumber Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid VoucherNumber: '{s.ToString()}'." : "Invalid VoucherNumber.");

    /// <summary>
    /// Attempts to parse a character span into a <see cref="VoucherNumber"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="VoucherNumber"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out VoucherNumber result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="VoucherNumber"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="VoucherNumber"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out VoucherNumber result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }
}
