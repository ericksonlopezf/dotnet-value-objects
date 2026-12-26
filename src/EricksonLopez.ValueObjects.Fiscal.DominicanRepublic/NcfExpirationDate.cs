// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Represents the statutory expiration date of DGII-authorized NCF Series B sequences.
/// Under DGII regulations, traditional sequences expire on December 31st of the year following authorization.
/// Immutable, allocation-free readonly struct.
/// </summary>
[ValueObject]
public readonly record struct NcfExpirationDate :
    IValueObject<NcfExpirationDate>,
    IComparable<NcfExpirationDate>,
    IComparable,
    IParsable<NcfExpirationDate>,
    ISpanParsable<NcfExpirationDate>
{
    /// <summary>Gets the statutory expiration date.</summary>
    public DateOnly Value { get; }

    /// <summary>
    /// Gets a value indicating whether this <see cref="NcfExpirationDate"/> instance was initialized through a factory rather than <c>default(NcfExpirationDate)</c>.
    /// </summary>
    public bool IsInitialized => Value != DateOnly.MinValue;

    private NcfExpirationDate(DateOnly value)
    {
        Value = value;
    }

    /// <summary>
    /// Creates an <see cref="NcfExpirationDate"/> from a specific <see cref="DateOnly"/>.
    /// </summary>
    /// <param name="value">The calendar expiration date.</param>
    /// <returns>A <see cref="Result{NcfExpirationDate}"/> containing the validated instance or a validation error.</returns>
    public static Result<NcfExpirationDate> Create(DateOnly value)
    {
        if (value == DateOnly.MinValue || value == DateOnly.MaxValue)
        {
            return Result<NcfExpirationDate>.Failure(Error.Validation(
                "NcfExpirationDate.OutOfRange", "Expiration date cannot be MinValue or MaxValue."));
        }

        return Result<NcfExpirationDate>.Success(new NcfExpirationDate(value));
    }

    /// <summary>
    /// Creates an <see cref="NcfExpirationDate"/> from a string in ISO (<c>yyyy-MM-dd</c>) or Dominican (<c>dd/MM/yyyy</c>) format.
    /// </summary>
    /// <param name="value">The formatted date string (<c>yyyy-MM-dd</c> or <c>dd/MM/yyyy</c>).</param>
    /// <returns>A <see cref="Result{NcfExpirationDate}"/> containing the validated instance or a validation error.</returns>
    public static Result<NcfExpirationDate> Create(string? value) =>
        value is null
            ? Result<NcfExpirationDate>.Failure(Error.Validation("NcfExpirationDate.Required", "Expiration date is required."))
            : Create(value.AsSpan());

    /// <summary>
    /// Creates an <see cref="NcfExpirationDate"/> from a character span in ISO (<c>yyyy-MM-dd</c>) or Dominican (<c>dd/MM/yyyy</c>) format.
    /// Ambiguous US <c>MM/dd/yyyy</c> strings are strictly rejected.
    /// </summary>
    /// <param name="input">The span representation of the expiration date.</param>
    /// <returns>A <see cref="Result{NcfExpirationDate}"/> containing the validated instance or a validation error.</returns>
    public static Result<NcfExpirationDate> Create(ReadOnlySpan<char> input)
    {
        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<NcfExpirationDate>.Failure(Error.Validation(
                "NcfExpirationDate.Required", "Expiration date is required."));
        }

        if (!DateOnly.TryParseExact(trimmed, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date) &&
            !DateOnly.TryParseExact(trimmed, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
        {
            return Result<NcfExpirationDate>.Failure(Error.Validation(
                "NcfExpirationDate.InvalidFormat", "Expiration date must be in 'yyyy-MM-dd' or 'dd/MM/yyyy' format."));
        }

        return Create(date);
    }

    /// <summary>
    /// Calculates the standard statutory DGII expiration date from the authorization year
    /// (December 31st of the following calendar year).
    /// </summary>
    /// <param name="authorizationYear">The statutory authorization year (1–9997).</param>
    /// <returns>The calculated statutory <see cref="NcfExpirationDate"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="authorizationYear"/> is outside [1, 9997].</exception>
    public static NcfExpirationDate FromAuthorizationYear(int authorizationYear)
    {
        if (authorizationYear is < 1 or > 9997)
        {
            throw new ArgumentOutOfRangeException(nameof(authorizationYear), "Authorization year must be between 1 and 9997.");
        }

        return new NcfExpirationDate(new DateOnly(authorizationYear + 1, 12, 31));
    }

    /// <summary>
    /// Checks whether this sequence has expired relative to the given date.
    /// </summary>
    /// <param name="currentDate">The reference date to evaluate.</param>
    /// <returns><see langword="true"/> if expired relative to the specified date; otherwise, <see langword="false"/>.</returns>
    public bool IsExpired(DateOnly currentDate) => currentDate > Value;

    /// <inheritdoc/>
    public int CompareTo(NcfExpirationDate other) => Value.CompareTo(other.Value);

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not an <see cref="NcfExpirationDate"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is NcfExpirationDate other
            ? CompareTo(other)
            : throw new ArgumentException("Object is not an NcfExpirationDate", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="NcfExpirationDate"/> is less than the right <see cref="NcfExpirationDate"/>.
    /// </summary>
    /// <param name="left">The first <see cref="NcfExpirationDate"/> to compare.</param>
    /// <param name="right">The second <see cref="NcfExpirationDate"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(NcfExpirationDate left, NcfExpirationDate right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="NcfExpirationDate"/> is less than or equal to the right <see cref="NcfExpirationDate"/>.
    /// </summary>
    /// <param name="left">The first <see cref="NcfExpirationDate"/> to compare.</param>
    /// <param name="right">The second <see cref="NcfExpirationDate"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(NcfExpirationDate left, NcfExpirationDate right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="NcfExpirationDate"/> is greater than the right <see cref="NcfExpirationDate"/>.
    /// </summary>
    /// <param name="left">The first <see cref="NcfExpirationDate"/> to compare.</param>
    /// <param name="right">The second <see cref="NcfExpirationDate"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(NcfExpirationDate left, NcfExpirationDate right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="NcfExpirationDate"/> is greater than or equal to the right <see cref="NcfExpirationDate"/>.
    /// </summary>
    /// <param name="left">The first <see cref="NcfExpirationDate"/> to compare.</param>
    /// <param name="right">The second <see cref="NcfExpirationDate"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(NcfExpirationDate left, NcfExpirationDate right) => left.CompareTo(right) >= 0;

    /// <inheritdoc/>
    public override string ToString() => IsInitialized ? Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : string.Empty;

    /// <summary>
    /// Parses a string into a validated <see cref="NcfExpirationDate"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="NcfExpirationDate"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid NCF expiration date.</exception>
    public static NcfExpirationDate Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="NcfExpirationDate"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="NcfExpirationDate"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid NCF expiration date.</exception>
    public static NcfExpirationDate Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res) ? res : throw new FormatException("Invalid NcfExpirationDate.");

    /// <summary>
    /// Attempts to parse a character span into an <see cref="NcfExpirationDate"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="NcfExpirationDate"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out NcfExpirationDate result)
    {
        Result<NcfExpirationDate> res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into an <see cref="NcfExpirationDate"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="NcfExpirationDate"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out NcfExpirationDate result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }
}
