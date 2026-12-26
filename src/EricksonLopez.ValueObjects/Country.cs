// Copyright © Erickson Lopez. MIT License.
using System;
using System.Text.RegularExpressions;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents an ISO 3166-1 alpha-2 two-letter country code.
/// </summary>
public sealed partial record Country : StringValueObject<Country>
{
    [GeneratedRegex(@"^[A-Z]{2}$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 250)]
    private static partial Regex CountryCodePattern();

    private Country(string value) : base(value) { }

    /// <summary>
    /// Creates a validated <see cref="Country"/> instance from an ISO 3166-1 alpha-2 code string.
    /// </summary>
    /// <param name="value">The two-letter country code string.</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the validated country code, or a validation failure.</returns>
    public static Result<Country> Create(string? value)
    {
        return StringPipeline.Required(value, nameof(Country), 2, 2,
            static n => new Country(n), StringPipeline.NormalizeTrimUpper,
            CountryCodePattern(), "Country must be an ISO 3166-1 alpha-2 code (e.g., 'DO', 'US', 'ES').");
    }

    /// <summary>
    /// Creates a validated <see cref="Country"/> instance after normalizing localized country names,
    /// ISO 3166-1 alpha-3 codes, and numeric codes to their canonical ISO 3166-1 alpha-2 code.
    /// </summary>
    /// <param name="value">The country name or code string.</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the normalized country code, or a validation failure.</returns>
    public static Result<Country> CreateNormalized(string? value)
    {
        if (value is null || string.IsNullOrWhiteSpace(value))
        {
            return Create(value);
        }

        return Create(NormalizeAlias(value.AsSpan()));
    }

    /// <summary>
    /// Creates a validated <see cref="Country"/> instance from a character span after normalizing localized
    /// country names and ISO 3166-1 alpha-3 codes to their canonical ISO 3166-1 alpha-2 code.
    /// </summary>
    /// <param name="value">The country name or code character span.</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the normalized country code, or a validation failure.</returns>
    public static Result<Country> CreateNormalized(ReadOnlySpan<char> value)
    {
        if (value.IsWhiteSpace())
        {
            return Create(string.Empty);
        }

        return Create(NormalizeAlias(value));
    }

    /// <summary>
    /// Converts this <see cref="Country"/> value object into its zero-allocation <see cref="CountryCode"/> struct counterpart.
    /// </summary>
    /// <returns>An equivalent <see cref="CountryCode"/> struct instance.</returns>
    public CountryCode ToCountryCode() => new(Value);

    /// <summary>
    /// Resolves full <see cref="IsoCountry"/> metadata when this country code exists in the standard ISO 3166-1 catalog.
    /// </summary>
    /// <returns>The matching <see cref="IsoCountry"/> entry, or <see langword="null"/> if not found.</returns>
    public IsoCountry? ToIsoCountry() => IsoCountry.TryGetByAlpha2(Value, out var iso) ? iso : null;

    private static string NormalizeAlias(ReadOnlySpan<char> value)
    {
        ReadOnlySpan<char> trimmed = value.Trim();

        if (trimmed.Length == 2 && char.IsAsciiLetter(trimmed[0]) && char.IsAsciiLetter(trimmed[1]))
        {
            if (IsoCountry.TryGetByAlpha2(trimmed, out IsoCountry? iso) && iso is not null)
            {
                return iso.Alpha2;
            }

            return string.Create(2, (trimmed[0], trimmed[1]), static (dst, src) =>
            {
                dst[0] = char.ToUpperInvariant(src.Item1);
                dst[1] = char.ToUpperInvariant(src.Item2);
            });
        }

        Result<IsoCountry> resolved = IsoCountry.FromCodeSpan(trimmed);
        return resolved.IsSuccess ? resolved.Value.Alpha2 : trimmed.ToString();
    }
}
