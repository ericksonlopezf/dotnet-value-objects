// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.Argentina;

/// <summary>
/// Represents an Argentine Provincial Tax Jurisdiction Code (SIFERE / Convenio Multilateral).
/// </summary>
/// <remarks>
/// <para>Valid range: strictly between <c>901</c> (CABA) and <c>924</c> (Tucumán).</para>
/// </remarks>
[ValueObject]
public readonly record struct JurisdictionCode : IValueObject<JurisdictionCode>, ISpanParsable<JurisdictionCode>, IComparable<JurisdictionCode>, IComparable
{
    private const int MaxInputLength = 256;

    /// <summary>Gets the Ciudad Autónoma de Buenos Aires jurisdiction (901).</summary>
    public static JurisdictionCode Caba => new(901, "Ciudad Autónoma de Buenos Aires");

    /// <summary>Gets the Buenos Aires province jurisdiction (902).</summary>
    public static JurisdictionCode BuenosAires => new(902, "Buenos Aires");

    /// <summary>Gets the Córdoba province jurisdiction (904).</summary>
    public static JurisdictionCode Cordoba => new(904, "Córdoba");

    /// <summary>Gets the Santa Fe province jurisdiction (921).</summary>
    public static JurisdictionCode SantaFe => new(921, "Santa Fe");

    /// <summary>Gets the Mendoza province jurisdiction (913).</summary>
    public static JurisdictionCode Mendoza => new(913, "Mendoza");

    private readonly int _code;
    private readonly string _name;

    private JurisdictionCode(int code, string name)
    {
        _code = code;
        _name = name;
    }

    /// <summary>
    /// Gets the 3-digit integer jurisdiction code (e.g. 901).
    /// </summary>
    public int Code => _code;

    /// <summary>
    /// Gets the jurisdiction name.
    /// </summary>
    public string Name => _name ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this <see cref="JurisdictionCode"/> instance was initialized through a factory rather than <c>default(JurisdictionCode)</c>.
    /// </summary>
    public bool IsInitialized => _name is not null;

    /// <summary>
    /// Creates a validated <see cref="JurisdictionCode"/> from an integer value.
    /// </summary>
    /// <param name="code">The 3-digit integer jurisdiction code (between 901 and 924).</param>
    /// <returns>A <see cref="Result{JurisdictionCode}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<JurisdictionCode> Create(int code)
    {
        if (code is < 901 or > 924)
        {
            return Result<JurisdictionCode>.Failure(Error.Validation(
                "JurisdictionCode.OutOfRange",
                $"The SIFERE jurisdiction code must be between 901 and 924. Received: {code.ToString(CultureInfo.InvariantCulture)}."));
        }

        string name = GetJurisdictionName(code);
        return Result<JurisdictionCode>.Success(new JurisdictionCode(code, name));
    }

    /// <summary>
    /// Creates a validated <see cref="JurisdictionCode"/> from a text span.
    /// Accepts bare code (<c>"901"</c>) or canonical formatted string (<c>"901 - Ciudad Autónoma de Buenos Aires"</c>).
    /// </summary>
    /// <param name="input">A character span containing the numeric jurisdiction code or canonical string.</param>
    /// <returns>A <see cref="Result{JurisdictionCode}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<JurisdictionCode> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxInputLength)
        {
            return Result<JurisdictionCode>.Failure(Error.Validation(
                "JurisdictionCode.InvalidFormat", "The jurisdiction code exceeds the maximum allowed length."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<JurisdictionCode>.Failure(Error.Validation(
                "JurisdictionCode.InvalidFormat", "The jurisdiction code is required."));
        }

        ReadOnlySpan<char> codeSpan = trimmed;
        ReadOnlySpan<char> descSpan = default;
        int sepIndex = trimmed.IndexOf(" - ", StringComparison.Ordinal);
        if (sepIndex >= 0)
        {
            codeSpan = trimmed[..sepIndex].Trim();
            descSpan = trimmed[(sepIndex + 3)..].Trim();
        }

        if (!int.TryParse(codeSpan, NumberStyles.None, CultureInfo.InvariantCulture, out int code))
        {
            return Result<JurisdictionCode>.Failure(Error.Validation(
                "JurisdictionCode.InvalidFormat", "The jurisdiction code must be numeric."));
        }

        var result = Create(code);
        if (result.IsFailure)
        {
            return result;
        }

        if (sepIndex >= 0 && !descSpan.Equals(result.Value.Name.AsSpan(), StringComparison.OrdinalIgnoreCase))
        {
            return Result<JurisdictionCode>.Failure(Error.Validation(
                "JurisdictionCode.InvalidDescription",
                $"The provided description does not match the official jurisdiction name '{result.Value.Name}'."));
        }

        return result;
    }

    /// <summary>
    /// Creates a validated <see cref="JurisdictionCode"/> from a nullable string.
    /// </summary>
    /// <param name="input">A string containing the numeric jurisdiction code.</param>
    /// <returns>A <see cref="Result{JurisdictionCode}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<JurisdictionCode> Create(string? input) =>
        input is null
            ? Result<JurisdictionCode>.Failure(Error.Validation("JurisdictionCode.InvalidFormat", "The jurisdiction code is required."))
            : Create(input.AsSpan());

    private static string GetJurisdictionName(int code)
    {
        ReadOnlySpan<string> names =
        [
            "Ciudad Autónoma de Buenos Aires",
            "Buenos Aires",
            "Catamarca",
            "Córdoba",
            "Corrientes",
            "Chaco",
            "Chubut",
            "Entre Ríos",
            "Formosa",
            "Jujuy",
            "La Pampa",
            "La Rioja",
            "Mendoza",
            "Misiones",
            "Neuquén",
            "Río Negro",
            "Salta",
            "San Juan",
            "San Luis",
            "Santa Cruz",
            "Santa Fe",
            "Santiago del Estero",
            "Tierra del Fuego",
            "Tucumán"
        ];

        return names[code - 901];
    }

    /// <inheritdoc/>
    public bool Equals(JurisdictionCode other) => IsInitialized == other.IsInitialized && _code == other._code;

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(IsInitialized, _code);

    /// <inheritdoc/>
    public override string ToString() => IsInitialized ? $"{_code.ToString(CultureInfo.InvariantCulture)} - {_name}" : string.Empty;

    /// <inheritdoc/>
    public int CompareTo(JurisdictionCode other)
    {
        if (!IsInitialized)
        {
            return other.IsInitialized ? -1 : 0;
        }

        if (!other.IsInitialized)
        {
            return 1;
        }

        return _code.CompareTo(other._code);
    }

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="JurisdictionCode"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is JurisdictionCode other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(JurisdictionCode)}.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="JurisdictionCode"/> is less than the right <see cref="JurisdictionCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="JurisdictionCode"/> to compare.</param>
    /// <param name="right">The second <see cref="JurisdictionCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(JurisdictionCode left, JurisdictionCode right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="JurisdictionCode"/> is less than or equal to the right <see cref="JurisdictionCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="JurisdictionCode"/> to compare.</param>
    /// <param name="right">The second <see cref="JurisdictionCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(JurisdictionCode left, JurisdictionCode right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="JurisdictionCode"/> is greater than the right <see cref="JurisdictionCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="JurisdictionCode"/> to compare.</param>
    /// <param name="right">The second <see cref="JurisdictionCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(JurisdictionCode left, JurisdictionCode right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="JurisdictionCode"/> is greater than or equal to the right <see cref="JurisdictionCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="JurisdictionCode"/> to compare.</param>
    /// <param name="right">The second <see cref="JurisdictionCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(JurisdictionCode left, JurisdictionCode right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="JurisdictionCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="JurisdictionCode"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is <see langword="null"/> or is not a valid Argentine SIFERE jurisdiction code.</exception>
    public static JurisdictionCode Parse(string s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res)
            ? res
            : throw new FormatException(s is not null && s.Length <= 32 ? $"Invalid JurisdictionCode: '{s}'." : "Invalid JurisdictionCode.");

    /// <summary>
    /// Parses a character span into a validated <see cref="JurisdictionCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="JurisdictionCode"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid Argentine SIFERE jurisdiction code.</exception>
    public static JurisdictionCode Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid JurisdictionCode: '{s.ToString()}'." : "Invalid JurisdictionCode.");

    /// <summary>
    /// Attempts to parse a character span into a <see cref="JurisdictionCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="JurisdictionCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out JurisdictionCode result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="JurisdictionCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="JurisdictionCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out JurisdictionCode result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }
}
