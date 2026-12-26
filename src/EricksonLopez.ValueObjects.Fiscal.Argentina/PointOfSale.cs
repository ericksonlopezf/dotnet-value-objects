// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.Argentina;

/// <summary>
/// Represents an Argentine Fiscal Point of Sale (Punto de Venta)
/// registered before ARCA/AFIP (Resolución General 1415/2003 and RG 4290/2018).
/// </summary>
/// <remarks>
/// <para>Rules: numeric value strictly between 1 and 99,998. The standard format is 5 digits zero-padded (<c>00001</c>).</para>
/// </remarks>
[RegulatoryRule("DOC.SEQ.002")]
[ValueObject]
public readonly record struct PointOfSale : IValueObject<PointOfSale>, ISpanParsable<PointOfSale>, IComparable<PointOfSale>, IComparable
{
    private const int MaxInputLength = 64;
    private const int MinPointOfSale = 1;
    private const int MaxPointOfSale = 99_998;

    private readonly int _value;

    private PointOfSale(int value) => _value = value;

    /// <summary>
    /// Gets the integer value of the point of sale.
    /// </summary>
    public int Value => _value;

    /// <summary>
    /// Gets a value indicating whether this <see cref="PointOfSale"/> instance was initialized through a factory rather than <c>default(PointOfSale)</c>.
    /// </summary>
    public bool IsInitialized => _value is >= MinPointOfSale and <= MaxPointOfSale;

    /// <summary>
    /// Creates a validated <see cref="PointOfSale"/> from an integer value.
    /// </summary>
    /// <param name="value">The point of sale integer value (between 1 and 99,998).</param>
    /// <returns>A <see cref="Result{PointOfSale}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<PointOfSale> Create(int value)
    {
        if (value is < MinPointOfSale or > MaxPointOfSale)
        {
            return Result<PointOfSale>.Failure(Error.Validation(
                "PointOfSale.OutOfRange",
                $"The point of sale must be between 1 and 99998. Received: {value.ToString(CultureInfo.InvariantCulture)}."));
        }

        return Result<PointOfSale>.Success(new PointOfSale(value));
    }

    /// <summary>
    /// Creates a validated <see cref="PointOfSale"/> from a numeric text span.
    /// </summary>
    /// <param name="input">A character span containing the numeric point of sale value.</param>
    /// <returns>A <see cref="Result{PointOfSale}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<PointOfSale> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxInputLength)
        {
            return Result<PointOfSale>.Failure(Error.Validation(
                "PointOfSale.InvalidFormat", "The point of sale exceeds the maximum allowed length."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.IsEmpty || trimmed.Length > 5 ||
            !int.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out int number))
        {
            return Result<PointOfSale>.Failure(Error.Validation(
                "PointOfSale.InvalidFormat", "The point of sale must be a valid 1 to 5 digit ASCII integer."));
        }

        return Create(number);
    }

    /// <summary>
    /// Creates a validated <see cref="PointOfSale"/> from a nullable string.
    /// </summary>
    /// <param name="input">A string containing the numeric point of sale value.</param>
    /// <returns>A <see cref="Result{PointOfSale}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<PointOfSale> Create(string? input) =>
        input is null
            ? Result<PointOfSale>.Failure(Error.Validation("PointOfSale.InvalidFormat", "The point of sale must be a valid integer."))
            : Create(input.AsSpan());

    /// <summary>
    /// Gets the point of sale formatted as a 5-digit zero-padded string (<c>00001</c>), or <see cref="string.Empty"/> if uninitialized.
    /// </summary>
    public string Formatted => IsInitialized ? _value.ToString("D5", CultureInfo.InvariantCulture) : string.Empty;

    /// <inheritdoc/>
    public override string ToString() => Formatted;

    /// <inheritdoc/>
    public int CompareTo(PointOfSale other)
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
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="PointOfSale"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is PointOfSale other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(PointOfSale)}.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="PointOfSale"/> is less than the right <see cref="PointOfSale"/>.
    /// </summary>
    /// <param name="left">The first <see cref="PointOfSale"/> to compare.</param>
    /// <param name="right">The second <see cref="PointOfSale"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(PointOfSale left, PointOfSale right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="PointOfSale"/> is less than or equal to the right <see cref="PointOfSale"/>.
    /// </summary>
    /// <param name="left">The first <see cref="PointOfSale"/> to compare.</param>
    /// <param name="right">The second <see cref="PointOfSale"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(PointOfSale left, PointOfSale right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="PointOfSale"/> is greater than the right <see cref="PointOfSale"/>.
    /// </summary>
    /// <param name="left">The first <see cref="PointOfSale"/> to compare.</param>
    /// <param name="right">The second <see cref="PointOfSale"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(PointOfSale left, PointOfSale right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="PointOfSale"/> is greater than or equal to the right <see cref="PointOfSale"/>.
    /// </summary>
    /// <param name="left">The first <see cref="PointOfSale"/> to compare.</param>
    /// <param name="right">The second <see cref="PointOfSale"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(PointOfSale left, PointOfSale right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="PointOfSale"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="PointOfSale"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is <see langword="null"/> or is not a valid Argentine point of sale.</exception>
    public static PointOfSale Parse(string s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res)
            ? res
            : throw new FormatException(s is not null && s.Length <= 32 ? $"Invalid PointOfSale: '{s}'." : "Invalid PointOfSale.");

    /// <summary>
    /// Parses a character span into a validated <see cref="PointOfSale"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="PointOfSale"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid Argentine point of sale.</exception>
    public static PointOfSale Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid PointOfSale: '{s.ToString()}'." : "Invalid PointOfSale.");

    /// <summary>
    /// Attempts to parse a character span into a <see cref="PointOfSale"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="PointOfSale"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out PointOfSale result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="PointOfSale"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="PointOfSale"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out PointOfSale result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }
}
