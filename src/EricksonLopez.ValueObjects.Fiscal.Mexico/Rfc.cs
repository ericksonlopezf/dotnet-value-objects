// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.Mexico;

/// <summary>
/// Represents a Mexican RFC (Registro Federal de Contribuyentes)
/// issued by the SAT (Servicio de Administración Tributaria, CFF Art. 27 / Anexo 20 CFDI 4.0).
/// </summary>
/// <remarks>
/// <para>Structure:
/// <list type="bullet">
///   <item><term>Personas Morales (12 chars)</term><description>3 letters + 6 calendar date digits (<c>YYMMDD</c>) + 3 homoclave characters (<c>[A-Z0-9]{2}[0-9A]</c>, e.g. <c>"ABC680524P76"</c>).</description></item>
///   <item><term>Personas Físicas (13 chars)</term><description>4 letters + 6 calendar date digits (<c>YYMMDD</c>) + 3 homoclave characters (<c>[A-Z0-9]{2}[0-9A]</c>, e.g. <c>"GODE561231GR8"</c>).</description></item>
///   <item><term>Genéricos</term><description><c>"XAXX010101000"</c> (Público en General), <c>"XEXX010101000"</c> (Extranjeros).</description></item>
/// </list>
/// </para>
/// </remarks>
[RegulatoryRule("MX.RFC.001")]
[SensitiveData]
[DebuggerDisplay("{ToMaskedString(),nq}")]
[ValueObject]
public readonly record struct Rfc : IValueObject<Rfc>, ISpanParsable<Rfc>, IUtf8SpanParsable<Rfc>, IFormattable, IComparable<Rfc>, IComparable
{
    private const int MaxRawInputLength = 128;

    /// <summary>Represents the generic RFC constant for Mexican national general public (<c>XAXX010101000</c>).</summary>
    public const string GenericNational = "XAXX010101000";

    /// <summary>Represents the generic RFC constant for foreign customers (<c>XEXX010101000</c>).</summary>
    public const string GenericForeigner = "XEXX010101000";

    private readonly string _value;

    private Rfc(string value) => _value = value;

    /// <summary>
    /// Gets the uppercase RFC value.
    /// </summary>
    public string Value => _value ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this <see cref="Rfc"/> instance was initialized through a factory rather than <c>default(Rfc)</c>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_value);

    /// <summary>
    /// Gets a value indicating whether this RFC corresponds to a physical person (13 characters).
    /// </summary>
    public bool IsIndividual => _value is not null && _value.Length == 13;

    /// <summary>
    /// Gets a value indicating whether this RFC corresponds to a legal entity (12 characters).
    /// </summary>
    public bool IsCompany => _value is not null && _value.Length == 12;

    /// <summary>
    /// Gets a value indicating whether this RFC is the generic national public-in-general RFC (<c>XAXX010101000</c>).
    /// </summary>
    public bool IsGenericNational => _value == GenericNational;

    /// <summary>
    /// Gets a value indicating whether this RFC is the generic foreign customer RFC (<c>XEXX010101000</c>).
    /// </summary>
    public bool IsGenericForeigner => _value == GenericForeigner;

    /// <summary>
    /// Creates a validated <see cref="Rfc"/> from a 12 or 13-character string.
    /// </summary>
    /// <param name="value">The raw or formatted RFC string.</param>
    /// <returns>A <see cref="Result{Rfc}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Rfc> Create(string? value) =>
        Create(value.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="Rfc"/> from a character span.
    /// </summary>
    /// <param name="input">The span representation of the RFC.</param>
    /// <returns>A <see cref="Result{Rfc}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Rfc> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxRawInputLength)
        {
            return Result<Rfc>.Failure(Error.Validation(
                "Rfc.InvalidLength", "The RFC must contain exactly 12 characters (legal entity) or 13 characters (natural person)."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.Length is not (12 or 13))
        {
            return Result<Rfc>.Failure(Error.Validation(
                "Rfc.InvalidLength", "The RFC must contain exactly 12 characters (legal entity) or 13 characters (natural person)."));
        }

        Span<char> buffer = stackalloc char[trimmed.Length];
        for (int i = 0; i < trimmed.Length; i++)
        {
            char c = trimmed[i];
            if (!char.IsAsciiLetterOrDigit(c) && c != '&' && c != 'Ñ' && c != 'ñ')
            {
                return Result<Rfc>.Failure(Error.Validation(
                    "Rfc.InvalidCharacters", "The RFC contains characters not permitted by the SAT."));
            }

            buffer[i] = char.ToUpperInvariant(c);
        }

        int letterCount = buffer.Length == 12 ? 3 : 4;

        for (int i = 0; i < letterCount; i++)
        {
            char c = buffer[i];
            if (!char.IsAsciiLetter(c) && c != '&' && c != 'Ñ')
            {
                return Result<Rfc>.Failure(Error.Validation(
                    "Rfc.InvalidInitialLetters", $"The first {letterCount.ToString(CultureInfo.InvariantCulture)} characters of the RFC must be letters."));
            }
        }

        bool isGeneric = buffer.Length == 13 &&
                         (buffer.SequenceEqual(GenericNational) || buffer.SequenceEqual(GenericForeigner));

        if (letterCount == 4 && !isGeneric && IsInconvenientPrefix(buffer[..4]))
        {
            return Result<Rfc>.Failure(Error.Validation(
                "Rfc.InconvenientWord", "The initial 4-letter prefix of the RFC is disallowed by SAT Anexo 20."));
        }

        for (int i = letterCount; i < letterCount + 6; i++)
        {
            if (!char.IsAsciiDigit(buffer[i]))
            {
                return Result<Rfc>.Failure(Error.Validation(
                    "Rfc.InvalidDateDigits", "The date portion of the RFC must contain 6 numeric digits (YYMMDD)."));
            }
        }

        int yy = (buffer[letterCount] - '0') * 10 + (buffer[letterCount + 1] - '0');
        int mm = (buffer[letterCount + 2] - '0') * 10 + (buffer[letterCount + 3] - '0');
        int dd = (buffer[letterCount + 4] - '0') * 10 + (buffer[letterCount + 5] - '0');

        if (mm is < 1 or > 12 || dd < 1 || dd > DateTime.DaysInMonth(2000 + yy, mm))
        {
            return Result<Rfc>.Failure(Error.Validation(
                "Rfc.InvalidDate", "The date portion of the RFC (YYMMDD) is not a valid calendar date."));
        }

        char h0 = buffer[letterCount + 6];
        char h1 = buffer[letterCount + 7];
        char dv = buffer[letterCount + 8];

        if (!IsAsciiUpperAlphanumeric(h0) || !IsAsciiUpperAlphanumeric(h1) || (!char.IsAsciiDigit(dv) && dv != 'A'))
        {
            return Result<Rfc>.Failure(Error.Validation(
                "Rfc.InvalidHomoclave", "The last 3 characters of the RFC must follow the SAT homoclave pattern ([A-Z0-9]{2}[0-9A])."));
        }

        return Result<Rfc>.Success(new Rfc(buffer.ToString()));
    }

    /// <summary>
    /// Verifies whether the trailing check character matches the official SAT Anexo 20 Base-37 Modulo-11 checksum.
    /// Generic statutory RFCs (<see cref="GenericNational"/> and <see cref="GenericForeigner"/>) evaluate to <see langword="true"/>.
    /// </summary>
    /// <returns><see langword="true"/> if initialized and the check character matches the SAT Anexo 20 Modulo-11 algorithm; otherwise, <see langword="false"/>.</returns>
    public bool VerifyChecksum()
    {
        if (!IsInitialized)
        {
            return false;
        }

        if (IsGenericNational || IsGenericForeigner)
        {
            return true;
        }

        ReadOnlySpan<char> span = _value.AsSpan();
        int sum = 0;

        if (span.Length == 12)
        {
            // 12-character Persona Moral RFCs are left-padded with ' ' (value 37) at weight 13.
            sum += 37 * 13;
            for (int i = 0; i < 11; i++)
            {
                sum += GetSatAnexo20CharValue(span[i]) * (12 - i);
            }
        }
        else
        {
            for (int i = 0; i < 12; i++)
            {
                sum += GetSatAnexo20CharValue(span[i]) * (13 - i);
            }
        }

        int remainder = sum % 11;
        char expected = remainder switch
        {
            0 => '0',
            1 => 'A',
            _ => (char)('0' + (11 - remainder))
        };

        return span[^1] == expected;
    }

    /// <summary>
    /// Returns a PII-masked representation of the RFC leaving only the last 3 homoclave characters visible,
    /// or <see cref="string.Empty"/> when uninitialized.
    /// </summary>
    /// <returns>The masked RFC string.</returns>
    public string ToMaskedString()
    {
        if (!IsInitialized)
        {
            return string.Empty;
        }

        return string.Create(_value.Length, _value, static (span, val) =>
        {
            int maskLen = val.Length - 3;
            span[..maskLen].Fill('*');
            val.AsSpan(maskLen).CopyTo(span[maskLen..]);
        });
    }

    private static bool IsAsciiUpperAlphanumeric(char c) =>
        char.IsAsciiLetterUpper(c) || char.IsAsciiDigit(c);

    private static int GetSatAnexo20CharValue(char c) => c switch
    {
        '&' => 24,
        <= '9' => c - '0',
        <= 'N' => c - 'A' + 10,
        <= 'Z' => c - 'O' + 25,
        _ => 38 // 'Ñ'
    };

    private static bool IsInconvenientPrefix(ReadOnlySpan<char> prefix) =>
        prefix is "BUEI" or "BUEY" or "CACA" or "CACO" or "CAGA" or "CAGO" or "CAKA" or "CAKO"
            or "COGE" or "COJA" or "COJE" or "COJI" or "COJO" or "CULO" or "FETO" or "GUEY"
            or "JOTO" or "KACA" or "KACO" or "KAGA" or "KAGO" or "KOGE" or "KOJO" or "KAKA"
            or "KULO" or "MAME" or "MAMO" or "MEAR" or "MEAS" or "MEON" or "MION" or "MOCO"
            or "MULA" or "PEDA" or "PEDO" or "PENE" or "PUTA" or "PUTO" or "QULO" or "RATA"
            or "RUIN";

    /// <inheritdoc/>
    public override string ToString() => _value ?? string.Empty;

    /// <summary>
    /// Formats the RFC according to the specified format specifier (<c>"M"</c> for PII-masked, <c>"G"</c> or empty for canonical unmasked).
    /// </summary>
    /// <param name="format">The format specifier (<c>"M"</c> for masked; <c>"G"</c>, <see langword="null"/>, or empty for canonical).</param>
    /// <param name="formatProvider">An optional format provider.</param>
    /// <returns>The formatted RFC representation.</returns>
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
    public int CompareTo(Rfc other)
    {
        if (!IsInitialized)
        {
            return other.IsInitialized ? -1 : 0;
        }

        if (!other.IsInitialized)
        {
            return 1;
        }

        return string.Compare(_value, other._value, StringComparison.Ordinal);
    }

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not of type <see cref="Rfc"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is Rfc other
            ? CompareTo(other)
            : throw new ArgumentException("Object must be of type Rfc.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="Rfc"/> is less than the right <see cref="Rfc"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Rfc"/> to compare.</param>
    /// <param name="right">The second <see cref="Rfc"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(Rfc left, Rfc right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="Rfc"/> is less than or equal to the right <see cref="Rfc"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Rfc"/> to compare.</param>
    /// <param name="right">The second <see cref="Rfc"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(Rfc left, Rfc right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="Rfc"/> is greater than the right <see cref="Rfc"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Rfc"/> to compare.</param>
    /// <param name="right">The second <see cref="Rfc"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(Rfc left, Rfc right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="Rfc"/> is greater than or equal to the right <see cref="Rfc"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Rfc"/> to compare.</param>
    /// <param name="right">The second <see cref="Rfc"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(Rfc left, Rfc right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="Rfc"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Rfc"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid Mexican RFC.</exception>
    public static Rfc Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="Rfc"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Rfc"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid Mexican RFC.</exception>
    public static Rfc Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        var res = Create(s);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into an <see cref="Rfc"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Rfc"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Rfc result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into an <see cref="Rfc"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Rfc"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out Rfc result) =>
        TryParse(s.AsSpan(), provider, out result);

    /// <summary>
    /// Parses a UTF-8 byte span into a validated <see cref="Rfc"/> instance.
    /// </summary>
    /// <param name="utf8Text">The UTF-8 encoded RFC text to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Rfc"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="utf8Text"/> is not a valid UTF-8 Mexican RFC representation.</exception>
    public static Rfc Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider = null) =>
        TryParse(utf8Text, provider, out var res) ? res : throw new FormatException("Invalid UTF-8 RFC representation.");

    /// <summary>
    /// Attempts to parse a UTF-8 byte span into an <see cref="Rfc"/> instance.
    /// </summary>
    /// <param name="utf8Text">The UTF-8 encoded RFC text to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Rfc"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="utf8Text"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out Rfc result)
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
