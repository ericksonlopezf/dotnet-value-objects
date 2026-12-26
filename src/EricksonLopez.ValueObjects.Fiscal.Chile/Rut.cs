// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.Chile;

/// <summary>
/// Represents a Chilean RUT (Rol Único Tributario) / RUN (Rol Único Nacional)
/// administered by the SII (Servicio de Impuestos Internos) and Registro Civil.
/// </summary>
/// <remarks>
/// <para>Structure: a base number between 1 and 99,999,999 and a Modulo 11 verification digit (<c>'0'</c>-<c>'9'</c> or <c>'K'</c>).</para>
/// <para>Formats: canonical <c>"12345678-K"</c>, or formatted with thousands dots <c>"12.345.678-K"</c>.</para>
/// </remarks>
[RegulatoryRule("CL.RUT.001")]
[SensitiveData]
[DebuggerDisplay("{ToMaskedString(),nq}")]
[ValueObject]
public readonly record struct Rut : IValueObject<Rut>, ISpanParsable<Rut>, IUtf8SpanParsable<Rut>, IComparable<Rut>, IComparable, IFormattable
{
    private const int MaxInputLength = 64;
    private const int MinBody = 1;
    private const int MaxBody = 99_999_999;

    private readonly int _body;
    private readonly char _dv;

    private Rut(int body, char dv)
    {
        _body = body;
        _dv = dv;
    }

    /// <summary>
    /// Gets the base numeric sequence of the RUT.
    /// </summary>
    public int Body => _body;

    /// <summary>
    /// Gets a value indicating whether this instance has been explicitly initialized and does not represent the default struct state.
    /// </summary>
    public bool IsInitialized => _body > 0;

    /// <summary>
    /// Gets the uppercase verification check digit (DV, '0'-'9' or 'K').
    /// </summary>
    public char Dv => _dv;

    /// <summary>
    /// Creates a validated <see cref="Rut"/> from a numeric body value, computing its check digit.
    /// </summary>
    /// <param name="body">The RUT body integer value between 1 and 99,999,999.</param>
    /// <returns>A <see cref="Result{Rut}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Rut> Create(int body)
    {
        if (body is < MinBody or > MaxBody)
        {
            return Result<Rut>.Failure(Error.Validation(
                "Rut.OutOfRange", "The RUT body must be an integer between 1 and 99999999."));
        }

        char dv = CalculateVerificationDigit(body);
        return Result<Rut>.Success(new Rut(body, dv));
    }

    /// <summary>
    /// Creates a validated <see cref="Rut"/> from a raw or formatted text span (e.g. <c>"12.345.678-K"</c>, <c>"12345678-K"</c>, or <c>"12345678K"</c>).
    /// </summary>
    /// <param name="input">A character span containing the RUT in any recognized format.</param>
    /// <returns>A <see cref="Result{Rut}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Rut> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxInputLength)
        {
            return Result<Rut>.Failure(Error.Validation(
                "Rut.OutOfRange", "The RUT input exceeds the maximum allowed length."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<Rut>.Failure(Error.Validation(
                "Rut.Required", "The RUT is required."));
        }

        int hyphenIndex = trimmed.IndexOf('-');
        ReadOnlySpan<char> bodySpan;
        char rawDv;

        if (hyphenIndex >= 0)
        {
            bodySpan = trimmed[..hyphenIndex];
            ReadOnlySpan<char> dvSpan = trimmed[(hyphenIndex + 1)..];
            if (dvSpan.Length != 1)
            {
                return Result<Rut>.Failure(Error.Validation(
                    "Rut.InvalidDv", "The check digit must be 1 character ('0'-'9' or 'K')."));
            }

            rawDv = dvSpan[0];
        }
        else
        {
            bodySpan = trimmed[..^1];
            rawDv = trimmed[^1];
        }

        Span<char> cleanDigits = stackalloc char[8];
        int bodyCount = 0;
        bool hasLeadingOrTrailingDot = !bodySpan.IsEmpty && (bodySpan[0] == '.' || bodySpan[^1] == '.');
        bool prevWasDot = false;
        bool hasConsecutiveDots = false;

        foreach (char c in bodySpan)
        {
            if (char.IsAsciiDigit(c))
            {
                prevWasDot = false;
                if (bodyCount >= 8)
                {
                    return Result<Rut>.Failure(Error.Validation(
                        "Rut.OutOfRange", "The RUT body cannot exceed 8 numeric digits."));
                }

                cleanDigits[bodyCount++] = c;
            }
            else if (c == '.')
            {
                if (prevWasDot)
                {
                    hasConsecutiveDots = true;
                }

                prevWasDot = true;
            }
            else
            {
                return Result<Rut>.Failure(Error.Validation(
                    "Rut.InvalidCharacters", "The RUT body contains invalid characters."));
            }
        }

        if (bodyCount == 0)
        {
            return Result<Rut>.Failure(Error.Validation(
                "Rut.InvalidBody", "The RUT body is invalid."));
        }

        if (hasLeadingOrTrailingDot || hasConsecutiveDots)
        {
            return Result<Rut>.Failure(Error.Validation(
                "Rut.InvalidCharacters", "The RUT body contains misplaced dot separators."));
        }

        if (!int.TryParse(cleanDigits[..bodyCount], NumberStyles.None, CultureInfo.InvariantCulture, out int body))
        {
            return Result<Rut>.Failure(Error.Validation(
                "Rut.InvalidBody", "The RUT body is invalid."));
        }

        if (body < MinBody)
        {
            return Result<Rut>.Failure(Error.Validation(
                "Rut.OutOfRange", "The RUT body must be an integer between 1 and 99999999."));
        }

        char providedDv = rawDv is 'k' or 'K' ? 'K' : rawDv;
        if (!char.IsAsciiDigit(providedDv) && providedDv != 'K')
        {
            return Result<Rut>.Failure(Error.Validation(
                "Rut.InvalidDv", "The check digit must be an ASCII digit ('0'-'9') or 'K'."));
        }

        char computedDv = CalculateVerificationDigit(body);
        if (providedDv != computedDv)
        {
            return Result<Rut>.Failure(Error.Validation(
                "Rut.InvalidVerificationDigit",
                "The RUT verification check digit does not match the SII Modulo 11 checksum."));
        }

        return Result<Rut>.Success(new Rut(body, computedDv));
    }

    /// <summary>
    /// Creates a validated <see cref="Rut"/> from a nullable string.
    /// </summary>
    /// <param name="input">A string containing the RUT in any recognized format.</param>
    /// <returns>A <see cref="Result{Rut}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Rut> Create(string? input) =>
        input is null
            ? Result<Rut>.Failure(Error.Validation("Rut.Required", "The RUT is required."))
            : Create(input.AsSpan());

    /// <summary>
    /// Calculates the official Modulo 11 check digit for a Chilean RUT body.
    /// </summary>
    /// <param name="body">The strictly positive integer body of the RUT.</param>
    /// <returns>The calculated check digit character ('0'-'9' or 'K').</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="body"/> is less than or equal to zero.</exception>
    public static char CalculateVerificationDigit(int body)
    {
        if (body <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(body), "The RUT body must be greater than zero.");
        }

        ReadOnlySpan<int> weights = [2, 3, 4, 5, 6, 7];
        int sum = 0;
        int current = body;
        int weightIndex = 0;

        while (current > 0)
        {
            int digit = current % 10;
            sum += digit * weights[weightIndex];
            weightIndex = (weightIndex + 1) % weights.Length;
            current /= 10;
        }

        int remainder = sum % 11;
        int dvNumber = 11 - remainder;

        return dvNumber switch
        {
            11 => '0',
            10 => 'K',
            _ => (char)('0' + dvNumber)
        };
    }

    /// <summary>
    /// Formats the RUT in canonical format without dots: <c>12345678-K</c>.
    /// </summary>
    /// <returns>The canonically formatted RUT string, or <see cref="string.Empty"/> when uninitialized.</returns>
    public string ToCanonicalString() => IsInitialized
        ? $"{_body.ToString(CultureInfo.InvariantCulture)}-{_dv}"
        : string.Empty;

    /// <summary>
    /// Formats the RUT with culture-independent thousands dot separators: <c>12.345.678-K</c>.
    /// </summary>
    /// <returns>The formatted RUT string with thousands separators, or <see cref="string.Empty"/> when uninitialized.</returns>
    public string ToFormattedString()
    {
        if (!IsInitialized)
        {
            return string.Empty;
        }

        Span<char> digits = stackalloc char[8];
        _body.TryFormat(digits, out int len, provider: CultureInfo.InvariantCulture);

        int dotCount = (len - 1) / 3;
        int totalLen = len + dotCount + 2;
        Span<char> buffer = stackalloc char[12];
        int writePos = 0;

        for (int i = 0; i < len; i++)
        {
            if (i > 0 && (len - i) % 3 == 0)
            {
                buffer[writePos++] = '.';
            }

            buffer[writePos++] = digits[i];
        }

        buffer[writePos++] = '-';
        buffer[writePos] = _dv;
        return new string(buffer[..totalLen]);
    }

    /// <summary>
    /// Returns a PII-redacted representation of the RUT leaving at most the last 2 body digits and verification digit visible.
    /// </summary>
    /// <returns>The masked RUT string (e.g. <c>"******78-5"</c>), or <see cref="string.Empty"/> when uninitialized.</returns>
    public string ToMaskedString()
    {
        if (!IsInitialized)
        {
            return string.Empty;
        }

        Span<char> digits = stackalloc char[8];
        _body.TryFormat(digits, out int len, provider: CultureInfo.InvariantCulture);

        int visibleBodyDigits = len switch
        {
            <= 1 => 0,
            2 => 1,
            _ => 2
        };

        int maskCount = len - visibleBodyDigits;
        Span<char> buffer = stackalloc char[10];
        buffer[..maskCount].Fill('*');
        digits.Slice(maskCount, visibleBodyDigits).CopyTo(buffer[maskCount..]);
        buffer[len] = '-';
        buffer[len + 1] = _dv;
        return new string(buffer[..(len + 2)]);
    }

    /// <inheritdoc/>
    public override string ToString() => ToCanonicalString();

    /// <summary>
    /// Formats the RUT using the specified format string (<c>"G"</c> for canonical or <c>"M"</c> for masked).
    /// </summary>
    /// <param name="format">The format specifier (<c>null</c>, <c>""</c>, <c>"G"</c>, <c>"g"</c>, <c>"M"</c>, or <c>"m"</c>).</param>
    /// <param name="formatProvider">An optional format provider (unused).</param>
    /// <returns>The formatted RUT string, or <see cref="string.Empty"/> when uninitialized.</returns>
    /// <exception cref="FormatException"><paramref name="format"/> is not a supported format specifier.</exception>
    public string ToString(string? format, IFormatProvider? formatProvider) =>
        format switch
        {
            null or "" or "G" or "g" => ToCanonicalString(),
            "M" or "m" => ToMaskedString(),
            _ => throw new FormatException($"The '{format}' format string is not supported.")
        };

    /// <inheritdoc/>
    public int CompareTo(Rut other)
    {
        if (!IsInitialized)
        {
            return other.IsInitialized ? -1 : 0;
        }

        if (!other.IsInitialized)
        {
            return 1;
        }

        return _body.CompareTo(other._body);
    }

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="Rut"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is Rut other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(Rut)}.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="Rut"/> is less than the right <see cref="Rut"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Rut"/> to compare.</param>
    /// <param name="right">The second <see cref="Rut"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(Rut left, Rut right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="Rut"/> is less than or equal to the right <see cref="Rut"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Rut"/> to compare.</param>
    /// <param name="right">The second <see cref="Rut"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(Rut left, Rut right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="Rut"/> is greater than the right <see cref="Rut"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Rut"/> to compare.</param>
    /// <param name="right">The second <see cref="Rut"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(Rut left, Rut right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="Rut"/> is greater than or equal to the right <see cref="Rut"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Rut"/> to compare.</param>
    /// <param name="right">The second <see cref="Rut"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(Rut left, Rut right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="Rut"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Rut"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid Chilean RUT.</exception>
    public static Rut Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return TryParse(s.AsSpan(), provider, out var res) ? res : throw new FormatException("Invalid RUT value.");
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="Rut"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Rut"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid Chilean RUT.</exception>
    public static Rut Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res) ? res : throw new FormatException("Invalid RUT value.");

    /// <summary>
    /// Attempts to parse a character span into a <see cref="Rut"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Rut"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Rut result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="Rut"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Rut"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out Rut result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>
    /// Parses a UTF-8 byte span into a validated <see cref="Rut"/> instance.
    /// </summary>
    /// <param name="utf8Text">The UTF-8 encoded RUT text to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Rut"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="utf8Text"/> is not a valid UTF-8 Chilean RUT representation.</exception>
    public static Rut Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider = null) =>
        TryParse(utf8Text, provider, out var res) ? res : throw new FormatException("Invalid UTF-8 RUT representation.");

    /// <summary>
    /// Attempts to parse a UTF-8 byte span into a <see cref="Rut"/> instance.
    /// </summary>
    /// <param name="utf8Text">The UTF-8 encoded RUT text to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Rut"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="utf8Text"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out Rut result)
    {
        if (utf8Text.Length > MaxInputLength)
        {
            result = default;
            return false;
        }

        Span<char> chars = stackalloc char[MaxInputLength];
        int written = Encoding.UTF8.GetChars(utf8Text, chars);
        return TryParse(chars[..written], provider, out result);
    }
}
