// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Formatting;

/// <summary>
/// Defines singular and plural Spanish legal currency descriptors for <see cref="SpanishMoneyInWords"/>.
/// </summary>
public readonly record struct CurrencyLiteralProfile : IValueObject<CurrencyLiteralProfile>
{
    /// <summary>Gets the profile for Dominican Peso (<c>DOP</c>): <c>PESO DOMINICANO</c> / <c>PESOS DOMINICANOS</c>.</summary>
    public static CurrencyLiteralProfile DOP => new("DOP", "PESO DOMINICANO", "PESOS DOMINICANOS");

    /// <summary>Gets the profile for United States Dollar (<c>USD</c>): <c>DOLAR ESTADOUNIDENSE</c> / <c>DOLARES ESTADOUNIDENSES</c>.</summary>
    public static CurrencyLiteralProfile USD => new("USD", "DOLAR ESTADOUNIDENSE", "DOLARES ESTADOUNIDENSES");

    /// <summary>Gets the profile for Euro (<c>EUR</c>): <c>EURO</c> / <c>EUROS</c>.</summary>
    public static CurrencyLiteralProfile EUR => new("EUR", "EURO", "EUROS");

    /// <summary>Gets the profile for Mexican Peso (<c>MXN</c>): <c>PESO MEXICANO</c> / <c>PESOS MEXICANOS</c>.</summary>
    public static CurrencyLiteralProfile MXN => new("MXN", "PESO MEXICANO", "PESOS MEXICANOS");

    /// <summary>Gets the profile for Colombian Peso (<c>COP</c>): <c>PESO COLOMBIANO</c> / <c>PESOS COLOMBIANOS</c>.</summary>
    public static CurrencyLiteralProfile COP => new("COP", "PESO COLOMBIANO", "PESOS COLOMBIANOS");

    private readonly string? _isoCode;
    private readonly string? _singularLabel;
    private readonly string? _pluralLabel;

    /// <summary>Gets the ISO 4217 three-letter currency code.</summary>
    public string IsoCode => _isoCode ?? string.Empty;

    /// <summary>Gets the singular Spanish currency label (used when integer amount == 1).</summary>
    public string SingularLabel => _singularLabel ?? string.Empty;

    /// <summary>Gets the plural Spanish currency label.</summary>
    public string PluralLabel => _pluralLabel ?? string.Empty;

    /// <summary>Gets a value indicating whether this profile is initialized.</summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_isoCode);

    private CurrencyLiteralProfile(string isoCode, string singularLabel, string pluralLabel)
    {
        _isoCode = isoCode;
        _singularLabel = singularLabel;
        _pluralLabel = pluralLabel;
    }

    /// <summary>
    /// Creates a custom <see cref="CurrencyLiteralProfile"/>.
    /// </summary>
    /// <param name="isoCode">The 3-letter ISO 4217 currency code.</param>
    /// <param name="singularLabel">Singular Spanish currency label.</param>
    /// <param name="pluralLabel">Plural Spanish currency label.</param>
    /// <returns>A <see cref="Result{CurrencyLiteralProfile}"/> containing the profile or a validation error.</returns>
    public static Result<CurrencyLiteralProfile> Create(string? isoCode, string? singularLabel, string? pluralLabel)
    {
        if (string.IsNullOrWhiteSpace(isoCode) || isoCode!.Trim().Length != 3)
        {
            return Result<CurrencyLiteralProfile>.Failure(Error.Validation(
                "CurrencyLiteralProfile.InvalidIsoCode", "ISO currency code must be 3 characters."));
        }

        if (string.IsNullOrWhiteSpace(singularLabel) || string.IsNullOrWhiteSpace(pluralLabel))
        {
            return Result<CurrencyLiteralProfile>.Failure(Error.Validation(
                "CurrencyLiteralProfile.MissingLabels", "Both singular and plural currency labels are required."));
        }

        return Result<CurrencyLiteralProfile>.Success(new CurrencyLiteralProfile(
            isoCode.Trim().ToUpperInvariant(),
            singularLabel!.Trim().ToUpperInvariant(),
            pluralLabel!.Trim().ToUpperInvariant()));
    }

    /// <summary>
    /// Resolves a built-in <see cref="CurrencyLiteralProfile"/> by ISO 4217 code (defaulting to <see cref="DOP"/> when null/empty).
    /// </summary>
    /// <param name="isoCode">The ISO 4217 code.</param>
    /// <returns>The matching <see cref="CurrencyLiteralProfile"/>.</returns>
    public static CurrencyLiteralProfile ResolveOrDefault(string? isoCode)
    {
        if (string.IsNullOrWhiteSpace(isoCode))
        {
            return DOP;
        }

        return isoCode!.Trim().ToUpperInvariant() switch
        {
            "DOP" => DOP,
            "USD" => USD,
            "EUR" => EUR,
            "MXN" => MXN,
            "COP" => COP,
            var other => new CurrencyLiteralProfile(other, other, other)
        };
    }

    /// <inheritdoc/>
    public override string ToString() => IsInitialized
        ? $"{IsoCode} ({SingularLabel} / {PluralLabel})"
        : string.Empty;
}
