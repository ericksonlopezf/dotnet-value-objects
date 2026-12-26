// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.Colombia;

/// <summary>
/// Represents a Colombian 5-digit DANE Municipal Code (División Político-Administrativa de Colombia - DIVIPOLA),
/// required by DIAN for territorial tax reporting (ICA) and electronic invoicing addresses.
/// </summary>
/// <remarks>
/// <para>Format: exactly 5 ASCII numeric digits: the first 2 digits represent one of the 33 official DIVIPOLA
/// Departments (<see cref="DepartmentCode"/>), and the last 3 digits represent a non-zero Municipality
/// (<see cref="MunicipalityCode"/>, <c>001..999</c>), e.g. <c>"11001"</c> (Bogotá, D.C.).</para>
/// </remarks>
[ValueObject]
public readonly record struct DaneMunicipalityCode : IValueObject<DaneMunicipalityCode>, ISpanParsable<DaneMunicipalityCode>, IComparable<DaneMunicipalityCode>, IComparable
{
    private const int MaxRawInputLength = 128;

    private readonly string _code;

    private DaneMunicipalityCode(string code) => _code = code;

    /// <summary>
    /// Gets a value indicating whether this <see cref="DaneMunicipalityCode"/> instance was initialized through a factory rather than <c>default(DaneMunicipalityCode)</c>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_code);

    /// <summary>
    /// Gets the 5-digit DANE municipal code.
    /// </summary>
    public string Code => _code ?? string.Empty;

    /// <summary>
    /// Gets the 2-digit department component.
    /// </summary>
    public string DepartmentCode => _code is not null ? _code[..2] : string.Empty;

    /// <summary>
    /// Gets the 3-digit municipality component.
    /// </summary>
    public string MunicipalityCode => _code is not null ? _code[2..] : string.Empty;

    /// <summary>
    /// Creates a validated <see cref="DaneMunicipalityCode"/> instance from a 5-digit string.
    /// </summary>
    /// <param name="code">The 5-digit DANE municipality code (2-digit department + 3-digit municipality).</param>
    /// <returns>A <see cref="Result{DaneMunicipalityCode}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<DaneMunicipalityCode> Create(string? code) =>
        Create(code.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="DaneMunicipalityCode"/> instance from a character span.
    /// </summary>
    /// <param name="input">A character span containing the 5-digit DANE municipality code.</param>
    /// <returns>A <see cref="Result{DaneMunicipalityCode}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<DaneMunicipalityCode> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxRawInputLength)
        {
            return Result<DaneMunicipalityCode>.Failure(Error.Validation(
                "DaneMunicipalityCode.InvalidLength", "The DANE municipality code must contain exactly 5 numeric digits."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.Length != 5)
        {
            return Result<DaneMunicipalityCode>.Failure(Error.Validation(
                "DaneMunicipalityCode.InvalidLength", "The DANE municipality code must contain exactly 5 numeric digits."));
        }

        foreach (char c in trimmed)
        {
            if (!char.IsAsciiDigit(c))
            {
                return Result<DaneMunicipalityCode>.Failure(Error.Validation(
                    "DaneMunicipalityCode.InvalidCharacters", "The DANE code must only contain ASCII numeric characters."));
            }
        }

        if (!IsValidDepartmentCode(trimmed[..2]))
        {
            return Result<DaneMunicipalityCode>.Failure(Error.Validation(
                "DaneMunicipalityCode.InvalidDepartment", "The first 2 digits do not correspond to a valid Colombian DANE DIVIPOLA department code."));
        }

        if (trimmed[2..].SequenceEqual("000"))
        {
            return Result<DaneMunicipalityCode>.Failure(Error.Validation(
                "DaneMunicipalityCode.InvalidMunicipality", "The 3-digit DANE municipality code cannot be '000'."));
        }

        return Result<DaneMunicipalityCode>.Success(new DaneMunicipalityCode(trimmed.ToString()));
    }

    private static bool IsValidDepartmentCode(ReadOnlySpan<char> dept) =>
        dept is "05" or "08" or "11" or "13" or "15" or "17" or "18" or "19" or "20" or "23" or "25"
            or "27" or "41" or "44" or "47" or "50" or "52" or "54" or "63" or "66" or "68" or "70"
            or "73" or "76" or "81" or "85" or "86" or "88" or "91" or "94" or "95" or "97" or "99";

    /// <inheritdoc/>
    public override string ToString() => _code ?? string.Empty;

    /// <inheritdoc/>
    public int CompareTo(DaneMunicipalityCode other)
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
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not of type <see cref="DaneMunicipalityCode"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is DaneMunicipalityCode other
            ? CompareTo(other)
            : throw new ArgumentException("Object must be of type DaneMunicipalityCode.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="DaneMunicipalityCode"/> is less than the right <see cref="DaneMunicipalityCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="DaneMunicipalityCode"/> to compare.</param>
    /// <param name="right">The second <see cref="DaneMunicipalityCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(DaneMunicipalityCode left, DaneMunicipalityCode right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="DaneMunicipalityCode"/> is less than or equal to the right <see cref="DaneMunicipalityCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="DaneMunicipalityCode"/> to compare.</param>
    /// <param name="right">The second <see cref="DaneMunicipalityCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(DaneMunicipalityCode left, DaneMunicipalityCode right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="DaneMunicipalityCode"/> is greater than the right <see cref="DaneMunicipalityCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="DaneMunicipalityCode"/> to compare.</param>
    /// <param name="right">The second <see cref="DaneMunicipalityCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(DaneMunicipalityCode left, DaneMunicipalityCode right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="DaneMunicipalityCode"/> is greater than or equal to the right <see cref="DaneMunicipalityCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="DaneMunicipalityCode"/> to compare.</param>
    /// <param name="right">The second <see cref="DaneMunicipalityCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(DaneMunicipalityCode left, DaneMunicipalityCode right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="DaneMunicipalityCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="DaneMunicipalityCode"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 5-digit DIVIPOLA municipal code.</exception>
    public static DaneMunicipalityCode Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="DaneMunicipalityCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="DaneMunicipalityCode"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 5-digit DIVIPOLA municipal code.</exception>
    public static DaneMunicipalityCode Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        var res = Create(s);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into a <see cref="DaneMunicipalityCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="DaneMunicipalityCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out DaneMunicipalityCode result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="DaneMunicipalityCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="DaneMunicipalityCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out DaneMunicipalityCode result) =>
        TryParse(s.AsSpan(), provider, out result);
}
