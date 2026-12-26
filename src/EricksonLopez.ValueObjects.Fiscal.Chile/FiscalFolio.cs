// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.Chile;

/// <summary>
/// Represents a Chilean Fiscal Folio Number (DTE Folio)
/// authorized by the SII via CAF (Folio Authorization Code).
/// </summary>
/// <remarks>
/// <para>Validation rule: strictly positive integer between 1 and 2,147,483,647 (<see cref="int.MaxValue"/>).</para>
/// </remarks>
[ValueObject]
public readonly record struct FiscalFolio : IValueObject<FiscalFolio>, ISpanParsable<FiscalFolio>, IComparable<FiscalFolio>, IComparable
{
    private const int MaxInputLength = 64;

    private readonly int _value;

    private FiscalFolio(int value) => _value = value;

    /// <summary>
    /// Gets the integer folio value.
    /// </summary>
    public int Value => _value;

    /// <summary>
    /// Gets a value indicating whether this <see cref="FiscalFolio"/> instance was initialized through a factory rather than <c>default(FiscalFolio)</c>.
    /// </summary>
    public bool IsInitialized => _value > 0;

    /// <summary>
    /// Creates a validated <see cref="FiscalFolio"/> from an integer value.
    /// </summary>
    /// <param name="value">The strictly positive folio integer value.</param>
    /// <returns>A <see cref="Result{FiscalFolio}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<FiscalFolio> Create(int value)
    {
        if (value <= 0)
        {
            return Result<FiscalFolio>.Failure(Error.Validation(
                "FiscalFolio.OutOfRange", "The fiscal folio must be an integer greater than zero."));
        }

        return Result<FiscalFolio>.Success(new FiscalFolio(value));
    }

    /// <summary>
    /// Creates a validated <see cref="FiscalFolio"/> from a text span.
    /// </summary>
    /// <param name="input">A character span containing the numeric folio value.</param>
    /// <returns>A <see cref="Result{FiscalFolio}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<FiscalFolio> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxInputLength)
        {
            return Result<FiscalFolio>.Failure(Error.Validation(
                "FiscalFolio.InvalidFormat", "The fiscal folio input exceeds the maximum allowed length."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<FiscalFolio>.Failure(Error.Validation(
                "FiscalFolio.InvalidFormat", "The fiscal folio must be a valid integer."));
        }

        int digitStart = trimmed[0] == '-' ? 1 : 0;
        if (digitStart == trimmed.Length)
        {
            return Result<FiscalFolio>.Failure(Error.Validation(
                "FiscalFolio.InvalidFormat", "The fiscal folio must be a valid integer."));
        }

        for (int i = digitStart; i < trimmed.Length; i++)
        {
            if (!char.IsAsciiDigit(trimmed[i]))
            {
                return Result<FiscalFolio>.Failure(Error.Validation(
                    "FiscalFolio.InvalidFormat", "The fiscal folio must contain only ASCII numeric digits."));
            }
        }

        if (!int.TryParse(trimmed, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int value))
        {
            return Result<FiscalFolio>.Failure(Error.Validation(
                "FiscalFolio.InvalidFormat", "The fiscal folio must be a valid integer."));
        }

        return Create(value);
    }

    /// <summary>
    /// Creates a validated <see cref="FiscalFolio"/> from a nullable string.
    /// </summary>
    /// <param name="input">A string containing the numeric folio value.</param>
    /// <returns>A <see cref="Result{FiscalFolio}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<FiscalFolio> Create(string? input) =>
        input is null
            ? Result<FiscalFolio>.Failure(Error.Validation("FiscalFolio.InvalidFormat", "The fiscal folio must be a valid integer."))
            : Create(input.AsSpan());

    /// <inheritdoc/>
    public override string ToString() => IsInitialized ? _value.ToString(CultureInfo.InvariantCulture) : string.Empty;

    /// <inheritdoc/>
    public int CompareTo(FiscalFolio other)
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
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="FiscalFolio"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is FiscalFolio other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(FiscalFolio)}.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="FiscalFolio"/> is less than the right <see cref="FiscalFolio"/>.
    /// </summary>
    /// <param name="left">The first <see cref="FiscalFolio"/> to compare.</param>
    /// <param name="right">The second <see cref="FiscalFolio"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(FiscalFolio left, FiscalFolio right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="FiscalFolio"/> is less than or equal to the right <see cref="FiscalFolio"/>.
    /// </summary>
    /// <param name="left">The first <see cref="FiscalFolio"/> to compare.</param>
    /// <param name="right">The second <see cref="FiscalFolio"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(FiscalFolio left, FiscalFolio right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="FiscalFolio"/> is greater than the right <see cref="FiscalFolio"/>.
    /// </summary>
    /// <param name="left">The first <see cref="FiscalFolio"/> to compare.</param>
    /// <param name="right">The second <see cref="FiscalFolio"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(FiscalFolio left, FiscalFolio right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="FiscalFolio"/> is greater than or equal to the right <see cref="FiscalFolio"/>.
    /// </summary>
    /// <param name="left">The first <see cref="FiscalFolio"/> to compare.</param>
    /// <param name="right">The second <see cref="FiscalFolio"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(FiscalFolio left, FiscalFolio right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="FiscalFolio"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="FiscalFolio"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a strictly positive integer within <see cref="int"/> range.</exception>
    public static FiscalFolio Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return TryParse(s.AsSpan(), provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid FiscalFolio: '{s}'." : "Invalid FiscalFolio.");
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="FiscalFolio"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="FiscalFolio"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a strictly positive integer within <see cref="int"/> range.</exception>
    public static FiscalFolio Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid FiscalFolio: '{s.ToString()}'." : "Invalid FiscalFolio.");

    /// <summary>
    /// Attempts to parse a character span into a <see cref="FiscalFolio"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="FiscalFolio"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out FiscalFolio result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="FiscalFolio"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="FiscalFolio"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out FiscalFolio result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }
}
