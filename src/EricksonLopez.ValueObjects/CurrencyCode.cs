// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents an official ISO 4217 three-letter currency code.
/// </summary>
/// <remarks>
/// Encapsulates zero-allocation ISO 4217 catalog validation, standard minor-unit decimal scale metadata, and ordinal comparison.
/// </remarks>
public readonly partial record struct CurrencyCode :
    IValueObject<CurrencyCode>,
    IComparable<CurrencyCode>,
    IComparable,
    IParsable<CurrencyCode>,
    ISpanParsable<CurrencyCode>
{
    // Complete sorted official ISO 4217 active currency, funds, precious metals, and standard codes catalog.
    private static readonly string[] s_iso4217Codes =
    [
        "AED", "AFN", "ALL", "AMD", "ANG", "AOA", "ARS", "AUD", "AWG", "AZN",
        "BAM", "BBD", "BDT", "BGN", "BHD", "BIF", "BMD", "BND", "BOB", "BOV", "BRL", "BSD", "BTN", "BWP", "BYN", "BZD",
        "CAD", "CDF", "CHE", "CHF", "CHW", "CLF", "CLP", "CNY", "COP", "COU", "CRC", "CUP", "CVE", "CZK",
        "DJF", "DKK", "DOP", "DZD",
        "EGP", "ERN", "ETB", "EUR",
        "FJD", "FKP",
        "GBP", "GEL", "GHS", "GIP", "GMD", "GNF", "GTQ", "GYD",
        "HKD", "HNL", "HTG", "HUF",
        "IDR", "ILS", "INR", "IQD", "IRR", "ISK",
        "JMD", "JOD", "JPY",
        "KES", "KGS", "KHR", "KMF", "KPW", "KRW", "KWD", "KYD", "KZT",
        "LAK", "LBP", "LKR", "LRD", "LSL", "LYD",
        "MAD", "MDL", "MGA", "MKD", "MMK", "MNT", "MOP", "MRU", "MUR", "MVR", "MWK", "MXN", "MXV", "MYR", "MZN",
        "NAD", "NGN", "NIO", "NOK", "NPR", "NZD",
        "OMR",
        "PAB", "PEN", "PGK", "PHP", "PKR", "PLN", "PYG",
        "QAR",
        "RON", "RSD", "RUB", "RWF",
        "SAR", "SBD", "SCR", "SDG", "SEK", "SGD", "SHP", "SLE", "SLL", "SOS", "SRD", "SSP", "STN", "SVC", "SYP", "SZL",
        "THB", "TJS", "TMT", "TND", "TOP", "TRY", "TTD", "TWD", "TZS",
        "UAH", "UGX", "USD", "USN", "UYI", "UYU", "UYW", "UZS",
        "VED", "VES", "VND", "VUV",
        "WST",
        "XAF", "XAG", "XAU", "XBA", "XBB", "XBC", "XBD", "XCD", "XCG", "XDR", "XOF", "XPD", "XPF", "XPT", "XSU", "XTS", "XUA", "XXX",
        "YER",
        "ZAR", "ZMW", "ZWG", "ZWL"
    ];

    private static readonly int[] s_packedCodes = BuildPackedCodes(s_iso4217Codes);

    private readonly string _value;

    /// <summary>
    /// Gets the three-letter ISO 4217 currency code string.
    /// </summary>
    public string Value => _value ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this <see cref="CurrencyCode"/> instance was initialized through a factory rather than <c>default(CurrencyCode)</c>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_value);

    private CurrencyCode(string value) => _value = value;

    /// <summary>
    /// Creates a validated <see cref="CurrencyCode"/> instance from an ISO 4217 code string.
    /// </summary>
    /// <param name="value">The raw three-letter currency string.</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the validated currency code, or a validation failure.</returns>
    public static Result<CurrencyCode> Create(string? value)
    {
        if (value is null || string.IsNullOrWhiteSpace(value))
        {
            return Result<CurrencyCode>.Failure(Error.Validation(
                "CurrencyCode.Required", "Currency code is required."));
        }

        ReadOnlySpan<char> trimmed = value.AsSpan().Trim();
        if (TryResolveIso4217(trimmed, out string? canonical))
        {
            return Result<CurrencyCode>.Success(new CurrencyCode(canonical!));
        }

        if (trimmed.Length != 3 || !IsThreeAsciiLetters(trimmed))
        {
            string preview = value.Length <= 16 && !ContainsControlOrSurrogate(value.AsSpan())
                ? value
                : trimmed[..Math.Min(trimmed.Length, 16)].ToString();

            return Result<CurrencyCode>.Failure(Error.Validation(
                "CurrencyCode.InvalidFormat",
                $"Currency code must be exactly 3 uppercase letters (ISO 4217), got '{preview}'."));
        }

        return Result<CurrencyCode>.Failure(Error.Validation(
            "CurrencyCode.InvalidFormat",
            "Currency code is not a recognized ISO 4217 currency code."));
    }

    /// <summary>
    /// Creates a validated <see cref="CurrencyCode"/> instance from a character span without heap allocations on valid codes.
    /// </summary>
    /// <param name="value">The character span containing the three-letter ISO 4217 code.</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the validated currency code, or a validation failure.</returns>
    public static Result<CurrencyCode> Create(ReadOnlySpan<char> value)
    {
        ReadOnlySpan<char> trimmed = value.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<CurrencyCode>.Failure(Error.Validation(
                "CurrencyCode.Required", "Currency code is required."));
        }

        if (TryResolveIso4217(trimmed, out string? canonical))
        {
            return Result<CurrencyCode>.Success(new CurrencyCode(canonical!));
        }

        return Result<CurrencyCode>.Failure(Error.Validation(
            "CurrencyCode.InvalidFormat",
            "Currency code must be a recognized 3-letter ISO 4217 code."));
    }

    /// <summary>
    /// Gets the standard number of minor-unit decimal places defined by ISO 4217 Table A.1 for this currency.
    /// </summary>
    public int DecimalPlaces => Value switch
    {
        // 0 decimal places (Note: MGA and MRU have 1/5 subdivisions coded as minor unit 2 in ISO 4217 Table A.1)
        "BIF" or "CLP" or "DJF" or "GNF" or "ISK" or "JPY" or "KMF" or "KRW" or
        "PYG" or "RWF" or "UGX" or "UYI" or "VND" or "VUV" or "XAF" or "XOF" or "XPF" => 0,

        // 3 decimal places
        "BHD" or "IQD" or "JOD" or "KWD" or "LYD" or "OMR" or "TND" => 3,

        // 4 decimal places
        "CLF" or "UYW" => 4,

        // All others (including MGA, MRU, USD, EUR, DOP, GBP, and default) use 2
        _ => 2,
    };

    /// <summary>
    /// Compares this currency code with another currency code based on initialization state and ordinal character order.
    /// </summary>
    /// <param name="other">The other currency code to compare with.</param>
    /// <returns>A value indicating the relative order of the currency codes being compared.</returns>
    public int CompareTo(CurrencyCode other)
    {
        if (!IsInitialized)
        {
            return other.IsInitialized ? -1 : 0;
        }

        if (!other.IsInitialized)
        {
            return 1;
        }

        return string.Compare(Value, other.Value, StringComparison.Ordinal);
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not of type <see cref="CurrencyCode"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is CurrencyCode other
            ? CompareTo(other)
            : throw new ArgumentException("Object is not a CurrencyCode", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left currency code is less than the right currency code.
    /// </summary>
    /// <param name="left">The first currency code to compare.</param>
    /// <param name="right">The second currency code to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(CurrencyCode left, CurrencyCode right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left currency code is less than or equal to the right currency code.
    /// </summary>
    /// <param name="left">The first currency code to compare.</param>
    /// <param name="right">The second currency code to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(CurrencyCode left, CurrencyCode right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left currency code is greater than the right currency code.
    /// </summary>
    /// <param name="left">The first currency code to compare.</param>
    /// <param name="right">The second currency code to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(CurrencyCode left, CurrencyCode right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left currency code is greater than or equal to the right currency code.
    /// </summary>
    /// <param name="left">The first currency code to compare.</param>
    /// <param name="right">The second currency code to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(CurrencyCode left, CurrencyCode right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Gets the Dominican Peso (DOP) currency code.
    /// </summary>
    public static CurrencyCode DOP => new("DOP");

    /// <summary>
    /// Gets the United States Dollar (USD) currency code.
    /// </summary>
    public static CurrencyCode USD => new("USD");

    /// <summary>
    /// Gets the Euro (EUR) currency code.
    /// </summary>
    public static CurrencyCode EUR => new("EUR");

    /// <summary>
    /// Gets the British Pound Sterling (GBP) currency code.
    /// </summary>
    public static CurrencyCode GBP => new("GBP");

    /// <summary>
    /// Gets the Japanese Yen (JPY) currency code.
    /// </summary>
    public static CurrencyCode JPY => new("JPY");

    /// <summary>
    /// Gets the Bahraini Dinar (BHD) currency code.
    /// </summary>
    public static CurrencyCode BHD => new("BHD");

    /// <summary>
    /// Gets the Kuwaiti Dinar (KWD) currency code.
    /// </summary>
    public static CurrencyCode KWD => new("KWD");

    /// <summary>
    /// Gets the Argentine Peso (ARS) currency code.
    /// </summary>
    public static CurrencyCode ARS => new("ARS");

    /// <summary>
    /// Gets the Chilean Peso (CLP) currency code (0 minor units).
    /// </summary>
    public static CurrencyCode CLP => new("CLP");

    /// <summary>
    /// Gets the Chilean Unidad de Fomento (CLF) currency code (4 minor units).
    /// </summary>
    public static CurrencyCode CLF => new("CLF");

    /// <summary>
    /// Gets the Colombian Peso (COP) currency code.
    /// </summary>
    public static CurrencyCode COP => new("COP");

    /// <summary>
    /// Gets the Mexican Peso (MXN) currency code.
    /// </summary>
    public static CurrencyCode MXN => new("MXN");

    /// <summary>
    /// Gets the Peruvian Sol (PEN) currency code.
    /// </summary>
    public static CurrencyCode PEN => new("PEN");

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(CurrencyCode other) => string.Equals(_value, other._value, StringComparison.Ordinal);

    /// <inheritdoc/>
    public override int GetHashCode() => _value is null ? 0 : StringComparer.Ordinal.GetHashCode(_value);

    /// <inheritdoc/>
    public override string ToString() => Value;

    /// <summary>
    /// Parses a string into a <see cref="CurrencyCode"/>.
    /// </summary>
    /// <param name="s">The string to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <returns>The parsed <see cref="CurrencyCode"/>.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not in a valid currency code format.</exception>
    public static CurrencyCode Parse(string s, IFormatProvider? provider = null)
    {
        var result = Create(s);
        return result.IsSuccess ? result.Value : throw new FormatException(result.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="CurrencyCode"/>.
    /// </summary>
    /// <param name="s">The string to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <param name="result">When this method returns, contains the parsed currency code if successful; otherwise, default.</param>
    /// <returns><see langword="true"/> if parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out CurrencyCode result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>
    /// Parses a span of characters into a <see cref="CurrencyCode"/>.
    /// </summary>
    /// <param name="s">The span of characters to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <returns>The parsed <see cref="CurrencyCode"/>.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not in a valid currency code format.</exception>
    public static CurrencyCode Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        if (TryParse(s, provider, out var result))
        {
            return result;
        }

        ReadOnlySpan<char> preview = s.Length <= 16 ? s : s[..16];
        throw new FormatException($"Cannot parse '{preview.ToString()}' as CurrencyCode.");
    }

    /// <summary>
    /// Attempts to parse a span of characters into a <see cref="CurrencyCode"/> with zero heap allocations.
    /// </summary>
    /// <param name="s">The span of characters to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <param name="result">When this method returns, contains the parsed currency code if successful; otherwise, default.</param>
    /// <returns><see langword="true"/> if parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out CurrencyCode result)
    {
        ReadOnlySpan<char> trimmed = s.Trim();
        if (TryResolveIso4217(trimmed, out string? canonical))
        {
            result = new CurrencyCode(canonical!);
            return true;
        }

        result = default;
        return false;
    }

    private static bool TryResolveIso4217(ReadOnlySpan<char> trimmed, [NotNullWhen(true)] out string? canonical)
    {
        if (trimmed.Length != 3 || !IsThreeAsciiLetters(trimmed))
        {
            canonical = null;
            return false;
        }

        int packed = PackAsciiUpper(trimmed[0], trimmed[1], trimmed[2]);
        int index = Array.BinarySearch(s_packedCodes, packed);
        if (index < 0)
        {
            canonical = null;
            return false;
        }

        canonical = s_iso4217Codes[index];
        return true;
    }

    private static bool IsThreeAsciiLetters(ReadOnlySpan<char> span) =>
        span.Length == 3 &&
        IsAsciiLetterChar(span[0]) &&
        IsAsciiLetterChar(span[1]) &&
        IsAsciiLetterChar(span[2]);

    private static bool IsAsciiLetterChar(char c) =>
        (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');

    private static int PackAsciiUpper(char c0, char c1, char c2)
    {
        int u0 = c0 >= 'a' ? c0 - 32 : c0;
        int u1 = c1 >= 'a' ? c1 - 32 : c1;
        int u2 = c2 >= 'a' ? c2 - 32 : c2;
        return (u0 << 16) | (u1 << 8) | u2;
    }

    private static int[] BuildPackedCodes(string[] codes)
    {
        int[] packed = new int[codes.Length];
        for (int i = 0; i < codes.Length; i++)
        {
            string code = codes[i];
            packed[i] = (code[0] << 16) | (code[1] << 8) | code[2];
        }

        return packed;
    }

    private static bool ContainsControlOrSurrogate(ReadOnlySpan<char> span)
    {
        for (int i = 0; i < span.Length; i++)
        {
            char c = span[i];
            if (char.IsControl(c) || char.IsSurrogate(c))
            {
                return true;
            }
        }

        return false;
    }
}
