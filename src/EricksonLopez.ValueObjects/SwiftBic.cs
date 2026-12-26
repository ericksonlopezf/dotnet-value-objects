// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents a Business Identifier Code (SWIFT/BIC) compliant with ISO 9362.
/// </summary>
/// <remarks>
/// Supports 8-character (primary or head office) and 11-character (specific branch) formats.
/// </remarks>
public sealed record SwiftBic : StringValueObject<SwiftBic>
{
    private const int MaxRawInputLength = 128;

    // Complete sorted ISO 3166-1 alpha-2 country/territory codes (249 official entries) + SWIFT-assigned 'XK' (Kosovo).
    private static readonly ushort[] s_iso3166Alpha2Packed = BuildPackedAlpha2(
    [
        "AD", "AE", "AF", "AG", "AI", "AL", "AM", "AO", "AQ", "AR", "AS", "AT", "AU", "AW", "AX", "AZ",
        "BA", "BB", "BD", "BE", "BF", "BG", "BH", "BI", "BJ", "BL", "BM", "BN", "BO", "BQ", "BR", "BS", "BT", "BV", "BW", "BY", "BZ",
        "CA", "CC", "CD", "CF", "CG", "CH", "CI", "CK", "CL", "CM", "CN", "CO", "CR", "CU", "CV", "CW", "CX", "CY", "CZ",
        "DE", "DJ", "DK", "DM", "DO", "DZ",
        "EC", "EE", "EG", "EH", "ER", "ES", "ET",
        "FI", "FJ", "FK", "FM", "FO", "FR",
        "GA", "GB", "GD", "GE", "GF", "GG", "GH", "GI", "GL", "GM", "GN", "GP", "GQ", "GR", "GS", "GT", "GU", "GW", "GY",
        "HK", "HM", "HN", "HR", "HT", "HU",
        "ID", "IE", "IL", "IM", "IN", "IO", "IQ", "IR", "IS", "IT",
        "JE", "JM", "JO", "JP",
        "KE", "KG", "KH", "KI", "KM", "KN", "KP", "KR", "KW", "KY", "KZ",
        "LA", "LB", "LC", "LI", "LK", "LR", "LS", "LT", "LU", "LV", "LY",
        "MA", "MC", "MD", "ME", "MF", "MG", "MH", "MK", "ML", "MM", "MN", "MO", "MP", "MQ", "MR", "MS", "MT", "MU", "MV", "MW", "MX", "MY", "MZ",
        "NA", "NC", "NE", "NF", "NG", "NI", "NL", "NO", "NP", "NR", "NU", "NZ",
        "OM",
        "PA", "PE", "PF", "PG", "PH", "PK", "PL", "PM", "PN", "PR", "PS", "PT", "PW", "PY",
        "QA",
        "RE", "RO", "RS", "RU", "RW",
        "SA", "SB", "SC", "SD", "SE", "SG", "SH", "SI", "SJ", "SK", "SL", "SM", "SN", "SO", "SR", "SS", "ST", "SV", "SX", "SY", "SZ",
        "TC", "TD", "TF", "TG", "TH", "TJ", "TK", "TL", "TM", "TN", "TO", "TR", "TT", "TV", "TW", "TZ",
        "UA", "UG", "UM", "US", "UY", "UZ",
        "VA", "VC", "VE", "VG", "VI", "VN", "VU",
        "WF", "WS",
        "XK",
        "YE", "YT",
        "ZA", "ZM", "ZW"
    ]);

    private SwiftBic(string value) : base(value) { }

    /// <summary>Gets the 4-letter bank identifier code.</summary>
    public string BankCode => Value[..4];

    /// <summary>Gets the 2-letter ISO 3166-1 alpha-2 country code.</summary>
    public string CountryCode => Value[4..6];

    /// <summary>Gets the 2-character location code.</summary>
    public string LocationCode => Value[6..8];

    /// <summary>Gets the 3-character branch code, or <see langword="null"/> if this is an 8-character head office code.</summary>
    public string? BranchCode => Value.Length == 11 ? Value[8..11] : null;

    /// <summary>Gets a value indicating whether this BIC represents a primary or head office (8 characters).</summary>
    public bool IsHeadOffice => Value.Length == 8;

    /// <summary>Reconstitutes an instance from persistence storage without validation.</summary>
    internal static SwiftBic Reconstitute(string value) => new(value);

    /// <summary>Hydrates an instance from persistence storage.</summary>
    internal static SwiftBic Hydrate(string value) => new(value);

    /// <summary>
    /// Creates a validated <see cref="SwiftBic"/> instance conforming to ISO 9362 specifications.
    /// </summary>
    /// <param name="value">The raw 8- or 11-character SWIFT/BIC string.</param>
    /// <returns>A <see cref="Result{SwiftBic}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<SwiftBic> Create(string? value)
    {
        if (value is null)
        {
            return Result<SwiftBic>.Failure(Error.Validation(
                "SwiftBic.Required", "SWIFT/BIC code is required."));
        }

        ReadOnlySpan<char> rawSpan = value.AsSpan();
        ReadOnlySpan<char> trimmed = rawSpan.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<SwiftBic>.Failure(Error.Validation(
                "SwiftBic.Required", "SWIFT/BIC code is required."));
        }

        if (rawSpan.Length > MaxRawInputLength && trimmed.Length is not (8 or 11))
        {
            return Result<SwiftBic>.Failure(Error.Validation(
                "SwiftBic.InvalidLength", "SWIFT/BIC code must be exactly 8 or 11 characters long."));
        }

        if (trimmed.Length is not (8 or 11))
        {
            return Result<SwiftBic>.Failure(Error.Validation(
                "SwiftBic.InvalidLength", "SWIFT/BIC code must be exactly 8 or 11 characters long."));
        }

        Span<char> buffer = stackalloc char[11];
        Span<char> normalized = buffer[..trimmed.Length];

        // Bank code (positions 1-4 / indices 0-3) must be ASCII alphabetic
        for (int i = 0; i < 4; i++)
        {
            char c = trimmed[i];
            if (!IsAsciiLetter(c))
            {
                return Result<SwiftBic>.Failure(Error.Validation(
                    "SwiftBic.InvalidBankCode", "SWIFT/BIC bank code (first 4 characters) must be letters."));
            }

            normalized[i] = ToUpperAscii(c);
        }

        // Country code (positions 5-6 / indices 4-5) must be a valid ISO 3166-1 alpha-2 code
        for (int i = 4; i < 6; i++)
        {
            char c = trimmed[i];
            if (!IsAsciiLetter(c))
            {
                return Result<SwiftBic>.Failure(Error.Validation(
                    "SwiftBic.InvalidCountryCode", "SWIFT/BIC country code (positions 5-6) must be letters."));
            }

            normalized[i] = ToUpperAscii(c);
        }

        if (!IsRecognizedCountryAlpha2(normalized[4], normalized[5]))
        {
            return Result<SwiftBic>.Failure(Error.Validation(
                "SwiftBic.InvalidCountryCode", "SWIFT/BIC country code (positions 5-6) must be a valid ISO 3166-1 alpha-2 code."));
        }

        // Location code (positions 7-8 / indices 6-7) must be ASCII alphanumeric, and position 7 cannot be '0' or '1' per ISO 9362
        for (int i = 6; i < 8; i++)
        {
            char c = trimmed[i];
            if (!IsAsciiLetterOrDigit(c))
            {
                return Result<SwiftBic>.Failure(Error.Validation(
                    "SwiftBic.InvalidLocationCode", "SWIFT/BIC location code (positions 7-8) must be alphanumeric."));
            }

            normalized[i] = ToUpperAscii(c);
        }

        if (normalized[6] is '0' or '1')
        {
            return Result<SwiftBic>.Failure(Error.Validation(
                "SwiftBic.InvalidLocationCode", "SWIFT/BIC location code (position 7) must not be '0' or '1' per ISO 9362."));
        }

        // Branch code (positions 9-11 / indices 8-10, if 11 chars) must be ASCII alphanumeric
        if (normalized.Length == 11)
        {
            for (int i = 8; i < 11; i++)
            {
                char c = trimmed[i];
                if (!IsAsciiLetterOrDigit(c))
                {
                    return Result<SwiftBic>.Failure(Error.Validation(
                        "SwiftBic.InvalidBranchCode", "SWIFT/BIC branch code (positions 9-11) must be alphanumeric."));
                }

                normalized[i] = ToUpperAscii(c);
            }
        }

        return Result<SwiftBic>.Success(new SwiftBic(normalized.ToString()));
    }

    private static bool IsAsciiLetter(char c) =>
        (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');

    private static bool IsAsciiDigit(char c) =>
        c >= '0' && c <= '9';

    private static bool IsAsciiLetterOrDigit(char c) =>
        IsAsciiLetter(c) || IsAsciiDigit(c);

    private static char ToUpperAscii(char c) =>
        (c >= 'a' && c <= 'z') ? (char)(c - 32) : c;

    private static bool IsRecognizedCountryAlpha2(char upper0, char upper1)
    {
        ushort packed = (ushort)((upper0 << 8) | upper1);
        if (Array.BinarySearch(s_iso3166Alpha2Packed, packed) >= 0)
        {
            return true;
        }

        Span<char> pair = stackalloc char[2];
        pair[0] = upper0;
        pair[1] = upper1;
        return IsoCountry.TryGetByAlpha2(pair.ToString(), out _);
    }

    private static ushort[] BuildPackedAlpha2(string[] codes)
    {
        ushort[] packed = new ushort[codes.Length];
        for (int i = 0; i < codes.Length; i++)
        {
            string code = codes[i];
            packed[i] = (ushort)((code[0] << 8) | code[1]);
        }

        return packed;
    }
}
