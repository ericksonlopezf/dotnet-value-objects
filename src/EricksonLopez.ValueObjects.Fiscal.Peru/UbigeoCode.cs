// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.Peru;

/// <summary>
/// Represents a Peruvian 6-digit Ubigeo Code (INEI Geographic Location Code / SUNAT Catalog No. 13),
/// required for electronic invoicing, tax addresses, and dispatch guides.
/// </summary>
/// <remarks>
/// <para>Structure: exactly 6 ASCII numeric digits covering Department (<c>01..25</c>), non-zero Province (2 digits), and non-zero District (2 digits), e.g. <c>"150101"</c> (Lima, Lima, Lima).</para>
/// </remarks>
[ValueObject]
public readonly record struct UbigeoCode : IValueObject<UbigeoCode>, ISpanParsable<UbigeoCode>, IComparable<UbigeoCode>, IComparable
{
    private const int MaxInputLength = 64;

    private readonly string _code;

    private UbigeoCode(string code) => _code = code;

    /// <summary>
    /// Gets a value indicating whether this <see cref="UbigeoCode"/> instance was initialized through a factory rather than <c>default(UbigeoCode)</c>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_code);

    /// <summary>
    /// Gets the 6-digit Ubigeo string.
    /// </summary>
    public string Code => _code ?? string.Empty;

    /// <summary>
    /// Gets the 2-digit Department code (<c>"01"</c> to <c>"25"</c>).
    /// </summary>
    public string DepartmentCode => _code is not null && _code.Length >= 2 ? _code[..2] : string.Empty;

    /// <summary>
    /// Gets the 2-digit Province code.
    /// </summary>
    public string ProvinceCode => _code is not null && _code.Length >= 4 ? _code[2..4] : string.Empty;

    /// <summary>
    /// Gets the 2-digit District code.
    /// </summary>
    public string DistrictCode => _code is not null && _code.Length >= 6 ? _code[4..] : string.Empty;

    /// <summary>
    /// Creates a validated <see cref="UbigeoCode"/> from a 6-digit string.
    /// </summary>
    /// <param name="code">The 6-digit Ubigeo code string.</param>
    /// <returns>A <see cref="Result{UbigeoCode}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<UbigeoCode> Create(string? code) =>
        code is null
            ? Result<UbigeoCode>.Failure(Error.Validation("UbigeoCode.InvalidLength", "The Ubigeo code must contain exactly 6 numeric digits."))
            : Create(code.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="UbigeoCode"/> from a character span.
    /// </summary>
    /// <param name="input">The 6-digit character span representation.</param>
    /// <returns>A <see cref="Result{UbigeoCode}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<UbigeoCode> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxInputLength)
        {
            return Result<UbigeoCode>.Failure(Error.Validation(
                "UbigeoCode.InvalidLength", "The Ubigeo code input exceeds the maximum allowed length."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.Length != 6)
        {
            return Result<UbigeoCode>.Failure(Error.Validation(
                "UbigeoCode.InvalidLength", "The Ubigeo code must contain exactly 6 numeric digits."));
        }

        foreach (char c in trimmed)
        {
            if (!char.IsAsciiDigit(c))
            {
                return Result<UbigeoCode>.Failure(Error.Validation(
                    "UbigeoCode.InvalidCharacters", "The Ubigeo code must only contain ASCII numeric digits."));
            }
        }

        int department = ((trimmed[0] - '0') * 10) + (trimmed[1] - '0');
        if (department is < 1 or > 25)
        {
            return Result<UbigeoCode>.Failure(Error.Validation(
                "UbigeoCode.InvalidDepartment", "The Ubigeo department code must be between '01' and '25'."));
        }

        if (trimmed[2..4] is "00")
        {
            return Result<UbigeoCode>.Failure(Error.Validation(
                "UbigeoCode.InvalidProvince", "The Ubigeo province code cannot be '00'."));
        }

        if (trimmed[4..6] is "00")
        {
            return Result<UbigeoCode>.Failure(Error.Validation(
                "UbigeoCode.InvalidDistrict", "The Ubigeo district code cannot be '00'."));
        }

        return Result<UbigeoCode>.Success(new UbigeoCode(trimmed.ToString()));
    }

    /// <inheritdoc/>
    public override string ToString() => Code;

    /// <inheritdoc/>
    public int CompareTo(UbigeoCode other)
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
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="UbigeoCode"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is UbigeoCode other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(UbigeoCode)}.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="UbigeoCode"/> is less than the right <see cref="UbigeoCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="UbigeoCode"/> to compare.</param>
    /// <param name="right">The second <see cref="UbigeoCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(UbigeoCode left, UbigeoCode right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="UbigeoCode"/> is less than or equal to the right <see cref="UbigeoCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="UbigeoCode"/> to compare.</param>
    /// <param name="right">The second <see cref="UbigeoCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(UbigeoCode left, UbigeoCode right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="UbigeoCode"/> is greater than the right <see cref="UbigeoCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="UbigeoCode"/> to compare.</param>
    /// <param name="right">The second <see cref="UbigeoCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(UbigeoCode left, UbigeoCode right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="UbigeoCode"/> is greater than or equal to the right <see cref="UbigeoCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="UbigeoCode"/> to compare.</param>
    /// <param name="right">The second <see cref="UbigeoCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(UbigeoCode left, UbigeoCode right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="UbigeoCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="UbigeoCode"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 6-digit INEI/SUNAT Ubigeo code.</exception>
    public static UbigeoCode Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return TryParse(s.AsSpan(), provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid UbigeoCode: '{s}'." : "Invalid UbigeoCode.");
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="UbigeoCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="UbigeoCode"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 6-digit INEI/SUNAT Ubigeo code.</exception>
    public static UbigeoCode Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid UbigeoCode: '{s.ToString()}'." : "Invalid UbigeoCode.");

    /// <summary>
    /// Attempts to parse a character span into a <see cref="UbigeoCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="UbigeoCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out UbigeoCode result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="UbigeoCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="UbigeoCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out UbigeoCode result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }
}
