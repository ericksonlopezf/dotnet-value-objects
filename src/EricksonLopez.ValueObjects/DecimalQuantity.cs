// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents a fractional decimal quantity (e.g., <c>1.500</c> kg, <c>0.250</c> L, <c>2.75</c> m)
/// for commercial, inventory, retail scale, and bill-of-materials domains where discrete integer <see cref="Quantity"/> is insufficient.
/// </summary>
public readonly record struct DecimalQuantity :
    IValueObject<DecimalQuantity>,
    IEquatable<DecimalQuantity>,
    IComparable<DecimalQuantity>,
    IComparable,
    IParsable<DecimalQuantity>,
    ISpanParsable<DecimalQuantity>
{
    private const decimal MaxQuantity = 999_999_999_999.999999m;

    /// <summary>Gets an initialized zero <see cref="DecimalQuantity"/>.</summary>
    public static DecimalQuantity Zero => new(0m);

    /// <summary>Gets the fractional decimal value.</summary>
    public decimal Value { get; }

    /// <summary>Gets a value indicating whether this instance was initialized via a factory or <see cref="Zero"/>.</summary>
    public bool IsInitialized { get; }

    /// <summary>Gets a value indicating whether this instance is uninitialized (<c>default(DecimalQuantity)</c>).</summary>
    public bool IsEmpty => !IsInitialized;

    /// <summary>Gets a value indicating whether <see cref="Value"/> is zero.</summary>
    public bool IsZero => Value == 0m;

    /// <summary>Gets a value indicating whether <see cref="Value"/> is strictly positive (&gt; 0).</summary>
    public bool IsPositive => IsInitialized && Value > 0m;

    private DecimalQuantity(decimal value)
    {
        Value = value == 0m ? 0m : value;
        IsInitialized = true;
    }

    /// <summary>
    /// Creates a validated non-negative <see cref="DecimalQuantity"/> (&gt;= 0) with at most <paramref name="maxScale"/> decimal places.
    /// </summary>
    /// <param name="value">The non-negative decimal quantity.</param>
    /// <param name="maxScale">Maximum allowed decimal scale (0–6, defaults to 6).</param>
    /// <returns>A <see cref="Result{DecimalQuantity}"/> containing the validated quantity or an error.</returns>
    public static Result<DecimalQuantity> Create(decimal value, int maxScale = 6)
    {
        if (maxScale is < 0 or > 6)
        {
            return Result<DecimalQuantity>.Failure(Error.Validation(
                "DecimalQuantity.InvalidScale", "Maximum decimal scale must be between 0 and 6."));
        }

        if (value < 0m)
        {
            return Result<DecimalQuantity>.Failure(Error.Validation(
                "DecimalQuantity.Negative", "Quantity cannot be negative."));
        }

        if (value > MaxQuantity)
        {
            return Result<DecimalQuantity>.Failure(Error.Validation(
                "DecimalQuantity.OutOfRange", "Quantity exceeds maximum supported bound."));
        }

        if (!NumericValidation.IsScaleAtMost(value, maxScale))
        {
            return Result<DecimalQuantity>.Failure(Error.Validation(
                "DecimalQuantity.TooManyDecimals", $"Quantity supports at most {maxScale} decimal places."));
        }

        return Result<DecimalQuantity>.Success(new DecimalQuantity(value));
    }

    /// <summary>
    /// Creates a validated strictly positive <see cref="DecimalQuantity"/> (&gt; 0).
    /// </summary>
    /// <param name="value">The strictly positive decimal quantity.</param>
    /// <param name="maxScale">Maximum allowed decimal scale (0–6, defaults to 6).</param>
    /// <returns>A <see cref="Result{DecimalQuantity}"/> containing the validated quantity or an error.</returns>
    public static Result<DecimalQuantity> CreatePositive(decimal value, int maxScale = 6)
    {
        if (value <= 0m)
        {
            return Result<DecimalQuantity>.Failure(Error.Validation(
                "DecimalQuantity.MustBePositive", "Quantity must be strictly greater than zero."));
        }

        return Create(value, maxScale);
    }

    /// <summary>
    /// Adds another <see cref="DecimalQuantity"/> to this instance.
    /// </summary>
    /// <param name="other">The quantity to add.</param>
    /// <returns>A <see cref="Result{DecimalQuantity}"/> containing the sum.</returns>
    public Result<DecimalQuantity> Add(DecimalQuantity other)
    {
        if (!IsInitialized || !other.IsInitialized)
        {
            return Result<DecimalQuantity>.Failure(Error.Validation(
                "DecimalQuantity.Uninitialized", "Cannot operate on an uninitialized DecimalQuantity."));
        }

        return Create(Value + other.Value);
    }

    /// <summary>
    /// Subtracts another <see cref="DecimalQuantity"/> from this instance, failing if the result would become negative.
    /// </summary>
    /// <param name="other">The quantity to subtract.</param>
    /// <returns>A <see cref="Result{DecimalQuantity}"/> containing the non-negative difference or an insufficient quantity error.</returns>
    public Result<DecimalQuantity> Subtract(DecimalQuantity other)
    {
        if (!IsInitialized || !other.IsInitialized)
        {
            return Result<DecimalQuantity>.Failure(Error.Validation(
                "DecimalQuantity.Uninitialized", "Cannot operate on an uninitialized DecimalQuantity."));
        }

        if (other.Value > Value)
        {
            return Result<DecimalQuantity>.Failure(Error.Validation(
                "DecimalQuantity.InsufficientQuantity", "Resulting quantity cannot be negative."));
        }

        return Create(Value - other.Value);
    }

    /// <inheritdoc />
    public int CompareTo(DecimalQuantity other)
    {
        if (!IsInitialized)
        {
            return other.IsInitialized ? -1 : 0;
        }

        if (!other.IsInitialized)
        {
            return 1;
        }

        return Value.CompareTo(other.Value);
    }

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="DecimalQuantity"/>.</exception>
    public int CompareTo(object? obj) =>
        obj is null
            ? 1
            : obj is DecimalQuantity other
                ? CompareTo(other)
                : throw new ArgumentException("Object is not a DecimalQuantity.", nameof(obj));

    /// <summary>
    /// Parses a string into a validated <see cref="DecimalQuantity"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <returns>A validated <see cref="DecimalQuantity"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid non-negative decimal quantity.</exception>
    public static DecimalQuantity Parse(string s, IFormatProvider? provider)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="DecimalQuantity"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="DecimalQuantity"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out DecimalQuantity result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="DecimalQuantity"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <returns>A validated <see cref="DecimalQuantity"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid non-negative decimal quantity.</exception>
    public static DecimalQuantity Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
    {
        if (!TryParse(s, provider, out DecimalQuantity parsed))
        {
            throw new FormatException("Input string is not a valid non-negative DecimalQuantity.");
        }

        return parsed;
    }

    /// <summary>
    /// Attempts to parse a character span into a <see cref="DecimalQuantity"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="DecimalQuantity"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out DecimalQuantity result)
    {
        if (decimal.TryParse(s, NumberStyles.Number, provider ?? CultureInfo.InvariantCulture, out decimal dec))
        {
            Result<DecimalQuantity> created = Create(dec);
            if (created.IsSuccess)
            {
                result = created.Value;
                return true;
            }
        }

        result = default;
        return false;
    }

    /// <summary>Determines whether <paramref name="left"/> is strictly less than <paramref name="right"/>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(DecimalQuantity left, DecimalQuantity right) => left.CompareTo(right) < 0;

    /// <summary>Determines whether <paramref name="left"/> is less than or equal to <paramref name="right"/>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(DecimalQuantity left, DecimalQuantity right) => left.CompareTo(right) <= 0;

    /// <summary>Determines whether <paramref name="left"/> is strictly greater than <paramref name="right"/>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(DecimalQuantity left, DecimalQuantity right) => left.CompareTo(right) > 0;

    /// <summary>Determines whether <paramref name="left"/> is greater than or equal to <paramref name="right"/>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(DecimalQuantity left, DecimalQuantity right) => left.CompareTo(right) >= 0;

    /// <inheritdoc />
    public override string ToString()
        => Value.ToString(CultureInfo.InvariantCulture);
}
