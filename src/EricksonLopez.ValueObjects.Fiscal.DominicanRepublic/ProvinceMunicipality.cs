// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Represents a Dominican Republic Province and Municipality code according to the official DGII catalog.
/// </summary>
/// <remarks>
/// <para>Format: <c>PPMMM</c> where <c>PP</c> = Province (01-32) and <c>MMM</c> = Municipality (001-999).</para>
/// </remarks>
[RegulatoryRule("DO.DGII.CAT.002")]
public sealed record ProvinceMunicipality : StringValueObject<ProvinceMunicipality>, IParsable<ProvinceMunicipality>, ISpanParsable<ProvinceMunicipality>
{
    private static readonly FrozenDictionary<string, string> ProvinceNames = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["01"] = "Distrito Nacional",
        ["02"] = "Azua",
        ["03"] = "Baoruco",
        ["04"] = "Barahona",
        ["05"] = "Dajabón",
        ["06"] = "Duarte",
        ["07"] = "Elías Piña",
        ["08"] = "El Seibo",
        ["09"] = "Espaillat",
        ["10"] = "Independencia",
        ["11"] = "La Altagracia",
        ["12"] = "La Romana",
        ["13"] = "La Vega",
        ["14"] = "María Trinidad Sánchez",
        ["15"] = "Monte Cristi",
        ["16"] = "Pedernales",
        ["17"] = "Peravia",
        ["18"] = "Puerto Plata",
        ["19"] = "Hermanas Mirabal",
        ["20"] = "Samaná",
        ["21"] = "San Cristóbal",
        ["22"] = "San Juan",
        ["23"] = "San Pedro de Macorís",
        ["24"] = "Sánchez Ramírez",
        ["25"] = "Santiago",
        ["26"] = "Santiago Rodríguez",
        ["27"] = "Valverde",
        ["28"] = "Monseñor Nouel",
        ["29"] = "Monte Plata",
        ["30"] = "Hato Mayor",
        ["31"] = "San José de Ocoa",
        ["32"] = "Santo Domingo"
    }.ToFrozenDictionary(StringComparer.Ordinal);

    private ProvinceMunicipality(string value) : base(value) { }

    /// <summary>Gets the full 5-digit code (<c>PPMMM</c>).</summary>
    public string Code => Value;

    /// <summary>Gets the 2-digit province code (<c>PP</c>).</summary>
    public string ProvinceCode => Value[..2];

    /// <summary>Gets the 3-digit municipality code (<c>MMM</c>).</summary>
    public string MunicipalityCode => Value[2..];

    /// <summary>Gets the official DGII name of the province.</summary>
    public string ProvinceName => ProvinceNames.GetValueOrDefault(ProvinceCode, "Unknown");

    /// <summary>Reconstitutes an instance from persistence storage without validation.</summary>
    internal static ProvinceMunicipality Reconstitute(string value) => new(value);

    /// <summary>Hydrates an instance from persistence storage.</summary>
    internal static ProvinceMunicipality Hydrate(string value) => new(value);

    /// <summary>
    /// Creates a validated <see cref="ProvinceMunicipality"/> instance from a 5-digit string.
    /// </summary>
    /// <param name="value">The 5-digit <c>PPMMM</c> string.</param>
    /// <returns>A <see cref="Result{ProvinceMunicipality}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<ProvinceMunicipality> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Result<ProvinceMunicipality>.Failure(Error.Validation(
                "ProvinceMunicipality.Required", "Province/Municipality code is required."));
        }

        return CreateFromSpan(value.AsSpan());
    }

    private static Result<ProvinceMunicipality> CreateFromSpan(ReadOnlySpan<char> value)
    {
        ReadOnlySpan<char> trimmed = value.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<ProvinceMunicipality>.Failure(Error.Validation(
                "ProvinceMunicipality.Required", "Province/Municipality code is required."));
        }

        if (trimmed.Length != 5)
        {
            return Result<ProvinceMunicipality>.Failure(Error.Validation(
                "ProvinceMunicipality.InvalidLength", "Province/Municipality code must be exactly 5 numeric digits."));
        }

        for (int i = 0; i < 5; i++)
        {
            if (!char.IsAsciiDigit(trimmed[i]))
            {
                return Result<ProvinceMunicipality>.Failure(Error.Validation(
                    "ProvinceMunicipality.InvalidFormat", "Province/Municipality code must contain only digits."));
            }
        }

        ReadOnlySpan<char> provinceSpan = trimmed[..2];
        if (!ProvinceNames.GetAlternateLookup<ReadOnlySpan<char>>().ContainsKey(provinceSpan))
        {
            return Result<ProvinceMunicipality>.Failure(Error.Validation(
                "ProvinceMunicipality.InvalidProvince", $"Province code '{provinceSpan.ToString()}' is outside the valid DGII range (01-32)."));
        }

        ReadOnlySpan<char> municipalitySpan = trimmed[2..];
        if (municipalitySpan is "000")
        {
            return Result<ProvinceMunicipality>.Failure(Error.Validation(
                "ProvinceMunicipality.InvalidMunicipality", "Municipality code '000' is outside the valid DGII range (001-999)."));
        }

        return Result<ProvinceMunicipality>.Success(new ProvinceMunicipality(trimmed.ToString()));
    }

    /// <summary>
    /// Attempts to create a <see cref="ProvinceMunicipality"/> instance without throwing exceptions.
    /// </summary>
    /// <param name="value">The raw input code string.</param>
    /// <param name="result">When this method returns, contains the created instance if successful; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if the instance was successfully created; otherwise, <see langword="false"/>.</returns>
    public static bool TryCreate(string? value, [NotNullWhen(true)] out ProvinceMunicipality? result)
    {
        Result<ProvinceMunicipality> res = Create(value);
        if (res.IsSuccess)
        {
            result = res.Value;
            return true;
        }

        result = null;
        return false;
    }

    /// <summary>Gets the formatted display name: ProvinceName (Code).</summary>
    public string DisplayName => $"{ProvinceName} ({Value})";

    /// <summary>
    /// Parses a string into a validated <see cref="ProvinceMunicipality"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="ProvinceMunicipality"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 5-digit DGII province/municipality code.</exception>
    public static ProvinceMunicipality Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="ProvinceMunicipality"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="ProvinceMunicipality"/> if parsing succeeded; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [NotNullWhen(true)] out ProvinceMunicipality? result)
    {
        if (s is null)
        {
            result = null;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="ProvinceMunicipality"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="ProvinceMunicipality"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 5-digit DGII province/municipality code.</exception>
    public static ProvinceMunicipality Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        Result<ProvinceMunicipality> res = CreateFromSpan(s);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into a <see cref="ProvinceMunicipality"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="ProvinceMunicipality"/> if parsing succeeded; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, [NotNullWhen(true)] out ProvinceMunicipality? result)
    {
        Result<ProvinceMunicipality> res = CreateFromSpan(s);
        if (res.IsSuccess)
        {
            result = res.Value;
            return true;
        }

        result = null;
        return false;
    }
}
