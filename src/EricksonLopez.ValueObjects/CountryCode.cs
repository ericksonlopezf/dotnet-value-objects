// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents a validated uppercase ISO 3166-1 alpha-2 country code backed by a deterministic lookup
/// to ISO alpha-3, numeric-3, and Dominican Republic DGII Formato 609 codes via <see cref="IsoCountry"/>.
/// </summary>
public readonly record struct CountryCode :
    IValueObject<CountryCode>,
    IComparable<CountryCode>,
    IComparable,
    IParsable<CountryCode>,
    ISpanParsable<CountryCode>
{
    private readonly string _value;

    /// <summary>
    /// Gets the canonical two-letter uppercase ISO 3166-1 alpha-2 country code (e.g., <c>"DO"</c>, <c>"US"</c>).
    /// </summary>
    public string Value => _value ?? string.Empty;

    /// <summary>
    /// Gets the ISO 3166-1 alpha-2 code (alias for <see cref="Value"/>).
    /// </summary>
    public string Alpha2 => Value;

    /// <summary>
    /// Gets the ISO 3166-1 alpha-3 code when known in <see cref="IsoCountry.All"/>, or <see cref="string.Empty"/>.
    /// </summary>
    public string Alpha3 => IsoCountry.TryGetByAlpha2(Value, out var iso) && iso is not null ? iso.Alpha3 : string.Empty;

    /// <summary>
    /// Gets the three-digit ISO 3166-1 numeric code when known in <see cref="IsoCountry.All"/>, or <see cref="string.Empty"/>.
    /// </summary>
    public string NumericCode => IsoCountry.TryGetByAlpha2(Value, out var iso) && iso is not null ? iso.NumericCode : string.Empty;

    /// <summary>
    /// Gets the three-digit DGII Formato 609 country code for Dominican Republic tax reporting when known, or <see cref="string.Empty"/>.
    /// </summary>
    public string DgiiCode => IsoCountry.TryGetByAlpha2(Value, out var iso) && iso is not null ? iso.DgiiCode : string.Empty;

    /// <summary>
    /// Gets a value indicating whether this <see cref="CountryCode"/> was initialized via a factory rather than <c>default(CountryCode)</c>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_value);

    /// <summary>
    /// Gets a value indicating whether this <see cref="CountryCode"/> is uninitialized (<c>default(CountryCode)</c>).
    /// </summary>
    public bool IsEmpty => !IsInitialized;

    internal CountryCode(string alpha2) => _value = alpha2;

    /// <summary>
    /// Creates a validated <see cref="CountryCode"/> from an ISO 3166-1 alpha-2, alpha-3, numeric-3 / DGII 609 code, or common country name.
    /// </summary>
    /// <param name="value">The raw country code or alias.</param>
    /// <returns>A <see cref="Result{CountryCode}"/> containing the validated code or a validation error.</returns>
    public static Result<CountryCode> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Result<CountryCode>.Failure(Error.Validation(
                "CountryCode.Required",
                "Country code is required."));
        }

        return Create(value!.AsSpan());
    }

    /// <summary>
    /// Creates a validated <see cref="CountryCode"/> from a character span.
    /// </summary>
    /// <param name="value">The character span containing an ISO 3166-1 code or alias.</param>
    /// <returns>A <see cref="Result{CountryCode}"/> containing the validated code or a validation error.</returns>
    public static Result<CountryCode> Create(ReadOnlySpan<char> value)
    {
        var trimmed = value.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<CountryCode>.Failure(Error.Validation(
                "CountryCode.Required",
                "Country code is required."));
        }

        if (trimmed.Length == 2 && char.IsAsciiLetter(trimmed[0]) && char.IsAsciiLetter(trimmed[1]))
        {
            if (IsoCountry.TryGetByAlpha2(trimmed, out var isoMatch) && isoMatch is not null)
            {
                return Result<CountryCode>.Success(isoMatch.Code);
            }

            return Result<CountryCode>.Failure(Error.Validation(
                "CountryCode.InvalidFormat",
                $"'{trimmed.ToString().ToUpperInvariant()}' is not an official ISO 3166-1 alpha-2 country code."));
        }

        if (trimmed.Length == 3)
        {
            if (IsoCountry.TryGetByAlpha3Span(trimmed, out var byAlpha3) && byAlpha3 is not null)
            {
                return Result<CountryCode>.Success(byAlpha3.Code);
            }

            if (IsoCountry.TryGetByDgiiCodeSpan(trimmed, out var byDgii) && byDgii is not null)
            {
                return Result<CountryCode>.Success(byDgii.Code);
            }
        }

        if (IsoCountry.TryGetByNameSpan(trimmed, out var byName) && byName is not null)
        {
            return Result<CountryCode>.Success(byName.Code);
        }

        return Result<CountryCode>.Failure(Error.Validation(
            "CountryCode.InvalidFormat",
            $"'{trimmed.ToString()}' is not a valid ISO 3166-1 alpha-2, known alpha-3, or DGII 609 country code."));
    }

    /// <summary>
    /// Resolves full <see cref="IsoCountry"/> metadata when this code exists in the standard ISO-3166 catalog.
    /// </summary>
    /// <returns>The matching <see cref="IsoCountry"/> entry, or <see langword="null"/> if not in the catalog.</returns>
    public IsoCountry? ToIsoCountry() =>
        IsoCountry.TryGetByAlpha2(Value, out var entry) ? entry : null;

    /// <inheritdoc />
    public int CompareTo(CountryCode other) => string.Compare(Value, other.Value, StringComparison.Ordinal);

    /// <inheritdoc />
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="CountryCode"/>.</exception>
    public int CompareTo(object? obj) =>
        obj is null
            ? 1
            : obj is CountryCode other
                ? CompareTo(other)
                : throw new ArgumentException("Object is not a CountryCode.", nameof(obj));

    /// <summary>Determines whether <paramref name="left"/> precedes <paramref name="right"/> ordinally.</summary>
    public static bool operator <(CountryCode left, CountryCode right) => left.CompareTo(right) < 0;

    /// <summary>Determines whether <paramref name="left"/> precedes or equals <paramref name="right"/> ordinally.</summary>
    public static bool operator <=(CountryCode left, CountryCode right) => left.CompareTo(right) <= 0;

    /// <summary>Determines whether <paramref name="left"/> follows <paramref name="right"/> ordinally.</summary>
    public static bool operator >(CountryCode left, CountryCode right) => left.CompareTo(right) > 0;

    /// <summary>Determines whether <paramref name="left"/> follows or equals <paramref name="right"/> ordinally.</summary>
    public static bool operator >=(CountryCode left, CountryCode right) => left.CompareTo(right) >= 0;

    /// <summary>Gets the Dominican Republic (<c>DO</c>, DGII <c>214</c>) country code.</summary>
    public static CountryCode DO => new("DO");

    /// <summary>Gets the United States (<c>US</c>, DGII <c>840</c>) country code.</summary>
    public static CountryCode US => new("US");

    /// <summary>Gets the Puerto Rico (<c>PR</c>, DGII <c>630</c>) country code.</summary>
    public static CountryCode PR => new("PR");

    /// <summary>Gets the Spain (<c>ES</c>, DGII <c>724</c>) country code.</summary>
    public static CountryCode ES => new("ES");

    /// <summary>Gets the Mexico (<c>MX</c>, DGII <c>484</c>) country code.</summary>
    public static CountryCode MX => new("MX");

    /// <summary>Gets the Colombia (<c>CO</c>, DGII <c>170</c>) country code.</summary>
    public static CountryCode CO => new("CO");

    /// <summary>Gets the Panama (<c>PA</c>, DGII <c>591</c>) country code.</summary>
    public static CountryCode PA => new("PA");

    /// <summary>Gets the Canada (<c>CA</c>, DGII <c>124</c>) country code.</summary>
    public static CountryCode CA => new("CA");

    /// <summary>Gets the China (<c>CN</c>, DGII <c>156</c>) country code.</summary>
    public static CountryCode CN => new("CN");

    /// <summary>Gets the Brazil (<c>BR</c>, DGII <c>076</c>) country code.</summary>
    public static CountryCode BR => new("BR");

    /// <summary>Gets the Chile (<c>CL</c>, DGII <c>152</c>) country code.</summary>
    public static CountryCode CL => new("CL");

    /// <summary>Gets the Argentina (<c>AR</c>, DGII <c>032</c>) country code.</summary>
    public static CountryCode AR => new("AR");

    /// <summary>Gets the Peru (<c>PE</c>, DGII <c>604</c>) country code.</summary>
    public static CountryCode PE => new("PE");

    /// <inheritdoc />
    public override string ToString() => Value;

    /// <summary>
    /// Parses a string into a <see cref="CountryCode"/>.
    /// </summary>
    /// <param name="s">The string to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <returns>The parsed <see cref="CountryCode"/>.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is invalid.</exception>
    public static CountryCode Parse(string s, IFormatProvider? provider = null)
    {
        var result = Create(s);
        return result.IsSuccess ? result.Value : throw new FormatException(result.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="CountryCode"/>.
    /// </summary>
    /// <param name="s">The string to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <param name="result">When this method returns, contains the parsed code if valid; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if valid; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out CountryCode result)
    {
        var res = Create(s);
        if (res.IsSuccess)
        {
            result = res.Value;
            return true;
        }

        result = default;
        return false;
    }

    /// <summary>
    /// Parses a character span into a <see cref="CountryCode"/>.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <returns>The parsed <see cref="CountryCode"/>.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is invalid.</exception>
    public static CountryCode Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        var res = Create(s);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into a <see cref="CountryCode"/>.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <param name="result">When this method returns, contains the parsed code if valid; otherwise <c>default</c>.</param>
    /// <returns><see langword="true"/> if valid; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out CountryCode result)
    {
        var res = Create(s);
        if (res.IsSuccess)
        {
            result = res.Value;
            return true;
        }

        result = default;
        return false;
    }
}
