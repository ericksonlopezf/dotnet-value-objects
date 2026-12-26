// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.Colombia;

/// <summary>
/// Represents a Colombian Tax Identification Number (NIT - Número de Identificación Tributaria)
/// issued by the DIAN (Dirección de Impuestos y Aduanas Nacionales).
/// </summary>
/// <remarks>
/// <para>Structure: a base numeric sequence of 6 to 15 digits and an explicit Verification Digit (DV)
/// calculated using the official DIAN Modulo 11 weighted algorithm (Orden Administrativa 004/1989).</para>
/// <para>Rules:
/// <list type="bullet">
///   <item><description>Base number must be between 100,000 and 999,999,999,999,999.</description></item>
///   <item><description>Verification digit is derived deterministically from the 15 prime factors: <c>[71, 67, 59, 53, 47, 43, 41, 37, 29, 23, 19, 17, 13, 7, 3]</c>.</description></item>
///   <item><description>Canonical format: <c>{BaseNumber}-{DV}</c> (e.g. <c>830099999-9</c>).</description></item>
/// </list>
/// </para>
/// </remarks>
[RegulatoryRule("CO.NIT.001")]
[SensitiveData]
[DebuggerDisplay("{ToMaskedString(),nq}")]
[ValueObject]
public readonly record struct Nit : IValueObject<Nit>, ISpanParsable<Nit>, IUtf8SpanParsable<Nit>, IFormattable, IComparable<Nit>, IComparable
{
    private const long MinBaseNumber = 100_000L;
    private const long MaxBaseNumber = 999_999_999_999_999L;
    private const int MaxRawInputLength = 128;
    private const int MaxTrimmedLength = 32;

    private readonly long _baseNumber;
    private readonly byte _verificationDigit;

    private Nit(long baseNumber, byte verificationDigit)
    {
        _baseNumber = baseNumber;
        _verificationDigit = verificationDigit;
    }

    /// <summary>
    /// Gets the base numeric component of the NIT (excluding the verification digit).
    /// </summary>
    public long BaseNumber => _baseNumber;

    /// <summary>
    /// Gets a value indicating whether this instance has been explicitly initialized and does not represent the default struct state.
    /// </summary>
    public bool IsInitialized => _baseNumber > 0L;

    /// <summary>
    /// Gets the computed DIAN Modulo 11 verification digit (DV, between 0 and 9).
    /// </summary>
    public byte VerificationDigit => _verificationDigit;

    /// <summary>
    /// Creates a validated <see cref="Nit"/> instance from a numeric base value, computing its verification digit.
    /// </summary>
    /// <param name="baseNumber">The base numeric NIT value (between 100,000 and 999,999,999,999,999).</param>
    /// <returns>A <see cref="Result{Nit}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Nit> Create(long baseNumber)
    {
        if (baseNumber is < MinBaseNumber or > MaxBaseNumber)
        {
            return Result<Nit>.Failure(Error.Validation(
                "Nit.OutOfRange", "The NIT base number must contain between 6 and 15 numeric digits."));
        }

        byte dv = CalculateVerificationDigit(baseNumber);
        return Result<Nit>.Success(new Nit(baseNumber, dv));
    }

    /// <summary>
    /// Creates a validated <see cref="Nit"/> instance from a formatted text representation
    /// requiring an explicit verification digit separator (e.g. <c>"830099999-9"</c> or <c>"830.099.999-9"</c>).
    /// </summary>
    /// <param name="input">The text containing the NIT and verification digit.</param>
    /// <returns>A <see cref="Result{Nit}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Nit> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxRawInputLength)
        {
            return Result<Nit>.Failure(Error.Validation(
                "Nit.OutOfRange", "The NIT input exceeds the maximum allowed length."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<Nit>.Failure(Error.Validation(
                "Nit.Required", "The NIT is required."));
        }

        if (trimmed.Length > MaxTrimmedLength)
        {
            return Result<Nit>.Failure(Error.Validation(
                "Nit.OutOfRange", "The NIT input exceeds the maximum allowed length."));
        }

        int hyphenIndex = trimmed.IndexOf('-');
        if (hyphenIndex < 0)
        {
            foreach (char c in trimmed)
            {
                if (!char.IsAsciiDigit(c) && c != '.')
                {
                    return Result<Nit>.Failure(Error.Validation(
                        "Nit.InvalidCharacters", "The NIT contains invalid characters."));
                }
            }

            return Result<Nit>.Failure(Error.Validation(
                "Nit.InvalidFormat", "The NIT text representation must include the verification digit separated by a hyphen (e.g. '800197268-4')."));
        }

        ReadOnlySpan<char> baseSpan = trimmed[..hyphenIndex];
        ReadOnlySpan<char> dvSpan = trimmed[(hyphenIndex + 1)..];

        if (baseSpan.IsEmpty || baseSpan[0] == '.' || baseSpan[^1] == '.')
        {
            return Result<Nit>.Failure(Error.Validation(
                "Nit.InvalidCharacters", "The base NIT must contain valid numeric digits."));
        }

        Span<char> cleanDigits = stackalloc char[16];
        int digitCount = 0;
        bool prevDot = false;

        foreach (char c in baseSpan)
        {
            if (char.IsAsciiDigit(c))
            {
                prevDot = false;
                if (digitCount >= 16)
                {
                    return Result<Nit>.Failure(Error.Validation(
                        "Nit.OutOfRange", "The NIT base number must contain between 6 and 15 numeric digits."));
                }

                cleanDigits[digitCount++] = c;
            }
            else if (c == '.')
            {
                if (prevDot)
                {
                    return Result<Nit>.Failure(Error.Validation(
                        "Nit.InvalidCharacters", "The base NIT contains consecutive dot separators."));
                }

                prevDot = true;
            }
            else
            {
                return Result<Nit>.Failure(Error.Validation(
                    "Nit.InvalidCharacters", "The base NIT must contain only numeric digits and optional dot separators."));
            }
        }

        long baseNumber = long.Parse(cleanDigits[..digitCount], NumberStyles.None, CultureInfo.InvariantCulture);
        if (baseNumber is < MinBaseNumber or > MaxBaseNumber)
        {
            return Result<Nit>.Failure(Error.Validation(
                "Nit.OutOfRange", "The NIT base number must contain between 6 and 15 numeric digits."));
        }

        if (dvSpan.Length != 1 || !char.IsAsciiDigit(dvSpan[0]))
        {
            return Result<Nit>.Failure(Error.Validation(
                "Nit.InvalidVerificationDigit", "The NIT verification digit must be a single ASCII digit (0-9)."));
        }

        byte computedDv = CalculateVerificationDigit(baseNumber);
        byte providedDv = (byte)(dvSpan[0] - '0');
        if (providedDv != computedDv)
        {
            return Result<Nit>.Failure(Error.Validation(
                "Nit.InvalidVerificationDigit", "The NIT verification digit is invalid."));
        }

        return Result<Nit>.Success(new Nit(baseNumber, computedDv));
    }

    /// <summary>
    /// Creates a validated <see cref="Nit"/> instance from a nullable string.
    /// </summary>
    /// <param name="input">A string containing the NIT in formatted (<c>NNNNNNNNN-D</c> or <c>NNN.NNN.NNN-D</c>) form.</param>
    /// <returns>A <see cref="Result{Nit}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Nit> Create(string? input) =>
        Create(input.AsSpan());

    /// <summary>
    /// Calculates the official DIAN Modulo 11 verification digit for a given base number.
    /// </summary>
    /// <param name="baseNumber">The base numeric NIT value (between 100,000 and 999,999,999,999,999).</param>
    /// <returns>The verification digit (0 to 9).</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="baseNumber"/> is outside <c>[100,000, 999,999,999,999,999]</c>.</exception>
    public static byte CalculateVerificationDigit(long baseNumber)
    {
        if (baseNumber is < MinBaseNumber or > MaxBaseNumber)
        {
            throw new ArgumentOutOfRangeException(
                nameof(baseNumber),
                baseNumber,
                "The NIT base number must be between 100,000 and 999,999,999,999,999.");
        }

        ReadOnlySpan<int> primeWeights = [71, 67, 59, 53, 47, 43, 41, 37, 29, 23, 19, 17, 13, 7, 3];
        Span<char> buffer = stackalloc char[15];
        baseNumber.TryFormat(buffer, out int written, provider: CultureInfo.InvariantCulture);

        int padCount = 15 - written;
        int totalSum = 0;

        for (int i = 0; i < written; i++)
        {
            int digit = buffer[i] - '0';
            int weightIndex = padCount + i;
            totalSum += digit * primeWeights[weightIndex];
        }

        int remainder = totalSum % 11;
        return remainder switch
        {
            0 => 0,
            1 => 1,
            _ => (byte)(11 - remainder)
        };
    }

    /// <summary>
    /// Formats the NIT in its canonical DIAN representation: <c>{BaseNumber}-{DV}</c>.
    /// </summary>
    /// <returns>The canonical NIT string representation, or <see cref="string.Empty"/> when uninitialized.</returns>
    public string ToCanonicalString() => IsInitialized
        ? $"{_baseNumber.ToString(CultureInfo.InvariantCulture)}-{_verificationDigit.ToString(CultureInfo.InvariantCulture)}"
        : string.Empty;

    /// <summary>
    /// Returns a PII-masked representation of the NIT leaving only the last 2 digits of the base number and the verification digit visible,
    /// or <see cref="string.Empty"/> when uninitialized.
    /// </summary>
    /// <returns>The masked NIT string.</returns>
    public string ToMaskedString()
    {
        if (!IsInitialized)
        {
            return string.Empty;
        }

        Span<char> digits = stackalloc char[15];
        _baseNumber.TryFormat(digits, out int written, provider: CultureInfo.InvariantCulture);

        int maskCount = written - 2;
        Span<char> output = stackalloc char[written + 2];
        output[..maskCount].Fill('*');
        output[maskCount] = digits[written - 2];
        output[maskCount + 1] = digits[written - 1];
        output[written] = '-';
        output[written + 1] = (char)('0' + _verificationDigit);
        return output.ToString();
    }

    /// <inheritdoc/>
    public override string ToString() => ToCanonicalString();

    /// <summary>
    /// Formats the NIT according to the specified format specifier (<c>"M"</c> for PII-masked, <c>"G"</c> or empty for canonical unmasked).
    /// </summary>
    /// <param name="format">The format specifier (<c>"M"</c> for masked; <c>"G"</c>, <see langword="null"/>, or empty for canonical).</param>
    /// <param name="formatProvider">An optional format provider.</param>
    /// <returns>The formatted NIT representation.</returns>
    /// <exception cref="FormatException"><paramref name="format"/> is not a supported format specifier.</exception>
    public string ToString(string? format, IFormatProvider? formatProvider = null)
    {
        if (string.IsNullOrEmpty(format) || string.Equals(format, "G", StringComparison.OrdinalIgnoreCase))
        {
            return ToString();
        }

        if (string.Equals(format, "M", StringComparison.OrdinalIgnoreCase))
        {
            return ToMaskedString();
        }

        throw new FormatException($"The '{format}' format string is not supported.");
    }

    /// <inheritdoc/>
    public int CompareTo(Nit other) => _baseNumber.CompareTo(other._baseNumber);

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not of type <see cref="Nit"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is Nit other
            ? CompareTo(other)
            : throw new ArgumentException("Object must be of type Nit.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="Nit"/> is less than the right <see cref="Nit"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Nit"/> to compare.</param>
    /// <param name="right">The second <see cref="Nit"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(Nit left, Nit right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="Nit"/> is less than or equal to the right <see cref="Nit"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Nit"/> to compare.</param>
    /// <param name="right">The second <see cref="Nit"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(Nit left, Nit right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="Nit"/> is greater than the right <see cref="Nit"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Nit"/> to compare.</param>
    /// <param name="right">The second <see cref="Nit"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(Nit left, Nit right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="Nit"/> is greater than or equal to the right <see cref="Nit"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Nit"/> to compare.</param>
    /// <param name="right">The second <see cref="Nit"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(Nit left, Nit right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="Nit"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Nit"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid Colombian NIT.</exception>
    public static Nit Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="Nit"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Nit"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid Colombian NIT.</exception>
    public static Nit Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        var res = Create(s);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into a <see cref="Nit"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Nit"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Nit result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="Nit"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Nit"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out Nit result) =>
        TryParse(s.AsSpan(), provider, out result);

    /// <summary>
    /// Parses a UTF-8 byte span into a validated <see cref="Nit"/> instance.
    /// </summary>
    /// <param name="utf8Text">The UTF-8 encoded NIT text to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Nit"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="utf8Text"/> is not a valid UTF-8 Colombian NIT representation.</exception>
    public static Nit Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider = null) =>
        TryParse(utf8Text, provider, out var res) ? res : throw new FormatException("Invalid UTF-8 NIT representation.");

    /// <summary>
    /// Attempts to parse a UTF-8 byte span into a <see cref="Nit"/> instance.
    /// </summary>
    /// <param name="utf8Text">The UTF-8 encoded NIT text to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Nit"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="utf8Text"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out Nit result)
    {
        if (utf8Text.Length > 64)
        {
            result = default;
            return false;
        }

        Span<char> chars = stackalloc char[64];
        int written = Encoding.UTF8.GetChars(utf8Text, chars);
        return TryParse(chars[..written], provider, out result);
    }
}
