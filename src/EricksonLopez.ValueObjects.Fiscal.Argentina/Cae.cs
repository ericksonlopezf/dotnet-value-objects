// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.Argentina;

/// <summary>
/// Represents an Argentine Electronic Authorization Code (CAE)
/// granted by ARCA/AFIP for standard electronic invoices (RG 4291/18).
/// </summary>
/// <remarks>
/// <para>Structure: exactly 14 non-zero ASCII numeric digits and an associated expiration date (<see cref="ExpirationDate"/>). When parsed from a bare 14-digit string without an embedded date, <see cref="ExpirationDate"/> defaults to <see cref="DateOnly.MaxValue"/>.</para>
/// </remarks>
[ValueObject]
public readonly record struct Cae : IValueObject<Cae>, ISpanParsable<Cae>, IComparable<Cae>, IComparable
{
    private const int MaxInputLength = 128;
    private static readonly string[] ExpirationDateFormats = ["yyyy-MM-dd", "yyyyMMdd"];

    private readonly string _code;
    private readonly DateOnly _expirationDate;

    private Cae(string code, DateOnly expirationDate)
    {
        _code = code;
        _expirationDate = expirationDate;
    }

    /// <summary>
    /// Gets the 14-digit CAE code.
    /// </summary>
    public string Code => _code ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this instance has been explicitly initialized and does not represent the default struct state.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_code);

    /// <summary>
    /// Gets the authorization expiration date.
    /// </summary>
    public DateOnly ExpirationDate => _expirationDate;

    /// <summary>
    /// Determines whether this CAE authorization is expired relative to the specified date.
    /// </summary>
    /// <param name="currentDate">The reference date to evaluate expiration against.</param>
    /// <returns><see langword="true"/> if the authorization is expired; otherwise, <see langword="false"/>.</returns>
    public bool IsExpired(DateOnly currentDate) => !IsInitialized || currentDate > _expirationDate;

    /// <summary>
    /// Creates a validated <see cref="Cae"/> instance from a string, which may be either a bare 14-digit code
    /// or a canonical formatted string with an expiration date (e.g. <c>"12345678901234 (Vto: 2026-12-31)"</c>).
    /// </summary>
    /// <param name="input">The authorization string to validate and construct.</param>
    /// <returns>A <see cref="Result{Cae}"/> containing the created <see cref="Cae"/> or a validation error.</returns>
    public static Result<Cae> Create(string? input) =>
        input is null
            ? Result<Cae>.Failure(Error.Validation("Cae.InvalidLength", "The CAE must contain exactly 14 numeric digits."))
            : Create(input.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="Cae"/> instance from a character span, which may be either a bare 14-digit code
    /// or a canonical formatted string with an expiration date (e.g. <c>"12345678901234 (Vto: 2026-12-31)"</c>).
    /// </summary>
    /// <param name="input">The character span representing the authorization string.</param>
    /// <returns>A <see cref="Result{Cae}"/> containing the created <see cref="Cae"/> or a validation error.</returns>
    public static Result<Cae> Create(ReadOnlySpan<char> input) =>
        TryParseInternal(input, explicitExpirationDate: null);

    /// <summary>
    /// Creates a validated <see cref="Cae"/> instance from a 14-digit code and an expiration date.
    /// </summary>
    /// <param name="code">The 14-digit authorization code string (bare or formatted).</param>
    /// <param name="expirationDate">The authorization expiration date.</param>
    /// <returns>A <see cref="Result{Cae}"/> containing the created <see cref="Cae"/> or a validation error.</returns>
    public static Result<Cae> Create(string? code, DateOnly expirationDate) =>
        code is null
            ? Result<Cae>.Failure(Error.Validation("Cae.InvalidLength", "The CAE must contain exactly 14 numeric digits."))
            : Create(code.AsSpan(), expirationDate);

    /// <summary>
    /// Creates a validated <see cref="Cae"/> instance from a character span and an expiration date.
    /// </summary>
    /// <param name="input">The character span representing the 14-digit authorization code (bare or formatted).</param>
    /// <param name="expirationDate">The authorization expiration date.</param>
    /// <returns>A <see cref="Result{Cae}"/> containing the created <see cref="Cae"/> or a validation error.</returns>
    public static Result<Cae> Create(ReadOnlySpan<char> input, DateOnly expirationDate) =>
        TryParseInternal(input, explicitExpirationDate: expirationDate);

    private static Result<Cae> TryParseInternal(
        ReadOnlySpan<char> input,
        DateOnly? explicitExpirationDate)
    {
        if (input.Length > MaxInputLength)
        {
            return Result<Cae>.Failure(Error.Validation(
                "Cae.InvalidLength", "The CAE input exceeds the maximum allowed length."));
        }

        if (explicitExpirationDate.HasValue && explicitExpirationDate.Value == default)
        {
            return Result<Cae>.Failure(Error.Validation(
                "Cae.InvalidExpirationDate", "The expiration date cannot be the default uninitialized date."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<Cae>.Failure(Error.Validation(
                "Cae.InvalidLength", "The CAE must contain exactly 14 numeric digits."));
        }

        int openParenIndex = trimmed.IndexOf('(');
        if (openParenIndex == -1)
        {
            if (trimmed.Length != 14)
            {
                return Result<Cae>.Failure(Error.Validation(
                    "Cae.InvalidLength", "The CAE must contain exactly 14 numeric digits."));
            }

            foreach (char c in trimmed)
            {
                if (!char.IsAsciiDigit(c))
                {
                    return Result<Cae>.Failure(Error.Validation(
                        "Cae.InvalidCharacters", "The CAE must only contain ASCII numeric characters."));
                }
            }

            if (trimmed is "00000000000000")
            {
                return Result<Cae>.Failure(Error.Validation(
                    "Cae.InvalidCode", "The CAE authorization code cannot consist of all zeros."));
            }

            DateOnly expiration = explicitExpirationDate ?? DateOnly.MaxValue;
            return Result<Cae>.Success(new Cae(trimmed.ToString(), expiration));
        }

        ReadOnlySpan<char> codePart = trimmed[..openParenIndex].Trim();
        if (codePart.Length != 14)
        {
            return Result<Cae>.Failure(Error.Validation(
                "Cae.InvalidLength", "The CAE must contain exactly 14 numeric digits."));
        }

        foreach (char c in codePart)
        {
            if (!char.IsAsciiDigit(c))
            {
                return Result<Cae>.Failure(Error.Validation(
                    "Cae.InvalidCharacters", "The CAE must only contain ASCII numeric characters."));
            }
        }

        if (codePart is "00000000000000")
        {
            return Result<Cae>.Failure(Error.Validation(
                "Cae.InvalidCode", "The CAE authorization code cannot consist of all zeros."));
        }

        ReadOnlySpan<char> parenPart = trimmed[openParenIndex..].Trim();
        if (parenPart.Length < 7 || parenPart[^1] != ')')
        {
            return Result<Cae>.Failure(Error.Validation(
                "Cae.InvalidFormat", "The CAE string format is invalid. Expected '(Vto: yyyy-MM-dd)'."));
        }

        ReadOnlySpan<char> inner = parenPart[1..^1].Trim();
        if (!inner.StartsWith("vto:", StringComparison.OrdinalIgnoreCase))
        {
            return Result<Cae>.Failure(Error.Validation(
                "Cae.InvalidFormat", "The CAE string format is invalid. Expected '(Vto: yyyy-MM-dd)'."));
        }

        ReadOnlySpan<char> dateSpan = inner[4..].Trim();
        if (!DateOnly.TryParseExact(dateSpan, ExpirationDateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate) ||
            parsedDate == default)
        {
            return Result<Cae>.Failure(Error.Validation(
                "Cae.InvalidExpirationDate", "The expiration date in the CAE string is invalid. Expected 'yyyy-MM-dd' or 'yyyyMMdd'."));
        }

        if (explicitExpirationDate.HasValue && explicitExpirationDate.Value != parsedDate)
        {
            return Result<Cae>.Failure(Error.Validation(
                "Cae.ConflictingExpirationDates", "The provided expiration date conflicts with the date embedded in the CAE string."));
        }

        return Result<Cae>.Success(new Cae(codePart.ToString(), parsedDate));
    }

    /// <inheritdoc/>
    public int CompareTo(Cae other)
    {
        if (!IsInitialized)
        {
            return other.IsInitialized ? -1 : 0;
        }

        if (!other.IsInitialized)
        {
            return 1;
        }

        int codeCmp = string.Compare(_code, other._code, StringComparison.Ordinal);
        return codeCmp != 0 ? codeCmp : _expirationDate.CompareTo(other._expirationDate);
    }

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="Cae"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is Cae other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(Cae)}.", nameof(obj));
    }

    /// <summary>Determines whether the left <see cref="Cae"/> precedes the right <see cref="Cae"/>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> precedes <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(Cae left, Cae right) => left.CompareTo(right) < 0;

    /// <summary>Determines whether the left <see cref="Cae"/> precedes or equals the right <see cref="Cae"/>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> precedes or equals <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(Cae left, Cae right) => left.CompareTo(right) <= 0;

    /// <summary>Determines whether the left <see cref="Cae"/> follows the right <see cref="Cae"/>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> follows <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(Cae left, Cae right) => left.CompareTo(right) > 0;

    /// <summary>Determines whether the left <see cref="Cae"/> follows or equals the right <see cref="Cae"/>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> follows or equals <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(Cae left, Cae right) => left.CompareTo(right) >= 0;

    /// <inheritdoc/>
    public override string ToString() =>
        IsInitialized
            ? $"{_code} (Vto: {_expirationDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)})"
            : string.Empty;

    /// <summary>
    /// Parses a string into a validated <see cref="Cae"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Cae"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is <see langword="null"/> or is not a valid Argentine CAE.</exception>
    public static Cae Parse(string s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res)
            ? res
            : throw new FormatException(s is not null && s.Length <= 32 ? $"Invalid CAE: '{s}'." : "Invalid CAE.");

    /// <summary>
    /// Parses a character span into a validated <see cref="Cae"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Cae"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid Argentine CAE.</exception>
    public static Cae Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid CAE: '{s.ToString()}'." : "Invalid CAE.");

    /// <summary>
    /// Attempts to parse a character span into a <see cref="Cae"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Cae"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Cae result)
    {
        var res = TryParseInternal(s, explicitExpirationDate: null);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="Cae"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Cae"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out Cae result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }
}
