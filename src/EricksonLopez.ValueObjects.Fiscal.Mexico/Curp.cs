// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.Mexico;

/// <summary>
/// Represents a Mexican CURP (Clave Única de Registro de Población)
/// issued by the Secretaría de Gobernación (RENAPO) and verified in tax declarations.
/// </summary>
/// <remarks>
/// <para>Structure: exactly 18 uppercase ASCII alphanumeric characters validated against
/// real calendar birth dates, official state codes, RENAPO Anexo 2 inconvenient prefixes,
/// and the official RENAPO Base-37 Modulo-10 check digit.</para>
/// </remarks>
[RegulatoryRule("BASE.ID.007")]
[SensitiveData]
[DebuggerDisplay("{ToMaskedString(),nq}")]
[ValueObject]
public readonly record struct Curp : IValueObject<Curp>, ISpanParsable<Curp>, IFormattable, IComparable<Curp>, IComparable
{
    private const int MaxRawInputLength = 128;

    private readonly string _value;

    private Curp(string value) => _value = value;

    /// <summary>
    /// Gets a value indicating whether this <see cref="Curp"/> instance was initialized through a factory rather than <c>default(Curp)</c>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_value);

    /// <summary>
    /// Gets the 18-character uppercase CURP string.
    /// </summary>
    public string Value => _value ?? string.Empty;

    /// <summary>
    /// Gets the 2-character federal entity state code (positions 12-13).
    /// </summary>
    public string StateCode => _value is not null ? _value.Substring(11, 2) : string.Empty;

    /// <summary>
    /// Gets the gender character ('H' for Hombre, 'M' for Mujer, 'X' for No Binario, position 11).
    /// </summary>
    public char Gender => _value is not null ? _value[10] : '\0';

    /// <summary>
    /// Creates a validated <see cref="Curp"/> from an 18-character string.
    /// </summary>
    /// <param name="value">The raw 18-character CURP string.</param>
    /// <returns>A <see cref="Result{Curp}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Curp> Create(string? value) =>
        Create(value.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="Curp"/> from a character span.
    /// </summary>
    /// <param name="input">A character span containing the 18-character CURP.</param>
    /// <returns>A <see cref="Result{Curp}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Curp> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxRawInputLength)
        {
            return Result<Curp>.Failure(Error.Validation(
                "Curp.InvalidLength", "The CURP must contain exactly 18 alphanumeric characters."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.Length != 18)
        {
            return Result<Curp>.Failure(Error.Validation(
                "Curp.InvalidLength", "The CURP must contain exactly 18 alphanumeric characters."));
        }

        Span<char> buffer = stackalloc char[18];
        for (int i = 0; i < 18; i++)
        {
            char c = trimmed[i];
            if (!char.IsAsciiLetterOrDigit(c))
            {
                return Result<Curp>.Failure(Error.Validation(
                    "Curp.InvalidCharacters", "The CURP can only contain ASCII alphanumeric characters."));
            }

            buffer[i] = char.ToUpperInvariant(c);
        }

        for (int i = 0; i < 4; i++)
        {
            if (!char.IsAsciiLetter(buffer[i]))
            {
                return Result<Curp>.Failure(Error.Validation(
                    "Curp.InvalidInitialLetters", "The first 4 characters of the CURP must be letters."));
            }
        }

        if (IsInconvenientPrefix(buffer[..4]))
        {
            return Result<Curp>.Failure(Error.Validation(
                "Curp.InconvenientWord", "The initial 4-letter prefix of the CURP is disallowed by RENAPO Anexo 2."));
        }

        for (int i = 4; i < 10; i++)
        {
            if (!char.IsAsciiDigit(buffer[i]))
            {
                return Result<Curp>.Failure(Error.Validation(
                    "Curp.InvalidBirthDate", "Positions 5 to 10 of the CURP must represent a valid birth date (YYMMDD)."));
            }
        }

        int century = char.IsAsciiDigit(buffer[16]) ? 1900 : 2000;
        int year = century + (buffer[4] - '0') * 10 + (buffer[5] - '0');
        int month = (buffer[6] - '0') * 10 + (buffer[7] - '0');
        int day = (buffer[8] - '0') * 10 + (buffer[9] - '0');

        if (month is < 1 or > 12 || day < 1 || day > DateTime.DaysInMonth(year, month))
        {
            return Result<Curp>.Failure(Error.Validation(
                "Curp.InvalidBirthDate", "Positions 5 to 10 of the CURP do not represent a valid calendar date."));
        }

        char gender = buffer[10];
        if (gender is not ('H' or 'M' or 'X'))
        {
            return Result<Curp>.Failure(Error.Validation(
                "Curp.InvalidGender", "Position 11 of the CURP must indicate gender ('H' for Hombre, 'M' for Mujer, or 'X')."));
        }

        if (!IsValidStateCode(buffer[11], buffer[12]))
        {
            return Result<Curp>.Failure(Error.Validation(
                "Curp.InvalidStateCode", "Positions 12 and 13 of the CURP must be a valid Mexican federal entity state code."));
        }

        for (int i = 13; i < 16; i++)
        {
            if (!IsConsonant(buffer[i]))
            {
                return Result<Curp>.Failure(Error.Validation(
                    "Curp.InvalidConsonants", "Positions 14 to 16 of the CURP must be internal consonants (excluding vowels)."));
            }
        }

        if (!char.IsAsciiDigit(buffer[17]))
        {
            return Result<Curp>.Failure(Error.Validation(
                "Curp.InvalidVerificationDigit", "Position 18 of the CURP must be a valid numeric Modulo 10 check digit."));
        }

        int expectedDv = CalculateVerificationDigit(buffer[..17]);
        if (buffer[17] - '0' != expectedDv)
        {
            return Result<Curp>.Failure(Error.Validation(
                "Curp.InvalidVerificationDigit", "Position 18 of the CURP does not match the official RENAPO Modulo 10 check digit."));
        }

        return Result<Curp>.Success(new Curp(buffer.ToString()));
    }

    /// <summary>
    /// Computes the official RENAPO Base-37 Modulo-10 verification digit (0 to 9) for the first 17 characters of a CURP.
    /// </summary>
    /// <param name="first17Chars">A 17-character span containing the first 17 CURP characters.</param>
    /// <returns>The computed Modulo-10 verification digit (0 to 9).</returns>
    /// <exception cref="ArgumentException"><paramref name="first17Chars"/> does not contain 17 valid RENAPO characters.</exception>
    public static int CalculateVerificationDigit(ReadOnlySpan<char> first17Chars)
    {
        if (first17Chars.Length != 17)
        {
            throw new ArgumentException("CURP check digit calculation requires exactly 17 characters.", nameof(first17Chars));
        }

        int sum = 0;
        for (int i = 0; i < 17; i++)
        {
            int val = GetRenapoCharValue(char.ToUpperInvariant(first17Chars[i]));
            if (val < 0)
            {
                throw new ArgumentException("CURP contains invalid characters for check digit calculation.", nameof(first17Chars));
            }

            sum += val * (18 - i);
        }

        int remainder = sum % 10;
        return remainder == 0 ? 0 : 10 - remainder;
    }

    /// <summary>
    /// Returns a PII-masked representation of the CURP leaving only the last 4 characters visible,
    /// or <see cref="string.Empty"/> when uninitialized.
    /// </summary>
    /// <returns>The masked CURP string.</returns>
    public string ToMaskedString()
    {
        if (!IsInitialized)
        {
            return string.Empty;
        }

        return string.Create(18, _value, static (span, val) =>
        {
            span[..14].Fill('*');
            val.AsSpan(14, 4).CopyTo(span[14..]);
        });
    }

    private static int GetRenapoCharValue(char c) => c switch
    {
        >= '0' and <= '9' => c - '0',
        >= 'A' and <= 'N' => c - 'A' + 10,
        'Ñ' => 24,
        >= 'O' and <= 'Z' => c - 'O' + 25,
        _ => -1
    };

    private static bool IsValidStateCode(char c1, char c2) => (c1, c2) switch
    {
        ('A', 'S') or ('B', 'C') or ('B', 'S') or ('C', 'C') or ('C', 'L') or ('C', 'M')
            or ('C', 'S') or ('C', 'H') or ('D', 'F') or ('D', 'G') or ('G', 'T') or ('G', 'R')
            or ('H', 'G') or ('J', 'C') or ('M', 'C') or ('M', 'N') or ('M', 'S') or ('N', 'T')
            or ('N', 'L') or ('O', 'C') or ('P', 'L') or ('Q', 'T') or ('Q', 'R') or ('S', 'P')
            or ('S', 'L') or ('S', 'R') or ('T', 'C') or ('T', 'S') or ('T', 'L') or ('V', 'Z')
            or ('Y', 'N') or ('Z', 'S') or ('N', 'E') => true,
        _ => false
    };

    private static bool IsConsonant(char c) =>
        char.IsAsciiLetter(c) && c is not ('A' or 'E' or 'I' or 'O' or 'U');

    private static bool IsInconvenientPrefix(ReadOnlySpan<char> prefix) =>
        prefix is "BACA" or "BAKA" or "BUEI" or "BUEY" or "CACA" or "CACO" or "CAGA" or "CAGO" or "CAKA" or "CAKO"
            or "COGE" or "COGI" or "COJA" or "COJE" or "COJI" or "COJO" or "COLA" or "CULO" or "FALO" or "FETO"
            or "GETA" or "GUEI" or "GUEY" or "JETA" or "JOTO" or "KACA" or "KACO" or "KAGA" or "KAGO" or "KAKA"
            or "KAKO" or "KOGE" or "KOGI" or "KOJA" or "KOJE" or "KOJI" or "KOJO" or "KOLA" or "KULO" or "LILO"
            or "LOCA" or "LOCO" or "LOKA" or "LOKO" or "MAME" or "MAMO" or "MEAR" or "MEAS" or "MEON" or "MIAR"
            or "MION" or "MOCO" or "MOKO" or "MULA" or "MULO" or "NACA" or "NACO" or "PEDA" or "PEDO" or "PENE"
            or "PIPI" or "PITO" or "POPO" or "PUTA" or "PUTO" or "QULO" or "RATA" or "ROBA" or "ROBE" or "ROBO"
            or "RUIN" or "SENO" or "TETA" or "VACA" or "VAGA" or "VAGO" or "VAKA" or "VUEI" or "VUEY" or "WUEI"
            or "WUEY";

    /// <inheritdoc/>
    public override string ToString() => _value ?? string.Empty;

    /// <summary>
    /// Formats the CURP according to the specified format specifier (<c>"M"</c> for PII-masked, <c>"G"</c> or empty for canonical unmasked).
    /// </summary>
    /// <param name="format">The format specifier (<c>"M"</c> for masked; <c>"G"</c>, <see langword="null"/>, or empty for canonical).</param>
    /// <param name="formatProvider">An optional format provider.</param>
    /// <returns>The formatted CURP representation.</returns>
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
    public int CompareTo(Curp other)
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
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not of type <see cref="Curp"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is Curp other
            ? CompareTo(other)
            : throw new ArgumentException("Object must be of type Curp.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="Curp"/> is less than the right <see cref="Curp"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Curp"/> to compare.</param>
    /// <param name="right">The second <see cref="Curp"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(Curp left, Curp right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="Curp"/> is less than or equal to the right <see cref="Curp"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Curp"/> to compare.</param>
    /// <param name="right">The second <see cref="Curp"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(Curp left, Curp right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="Curp"/> is greater than the right <see cref="Curp"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Curp"/> to compare.</param>
    /// <param name="right">The second <see cref="Curp"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(Curp left, Curp right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="Curp"/> is greater than or equal to the right <see cref="Curp"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Curp"/> to compare.</param>
    /// <param name="right">The second <see cref="Curp"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(Curp left, Curp right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="Curp"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Curp"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid Mexican CURP.</exception>
    public static Curp Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="Curp"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Curp"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid Mexican CURP.</exception>
    public static Curp Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        var res = Create(s);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into a <see cref="Curp"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Curp"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Curp result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="Curp"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Curp"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out Curp result) =>
        TryParse(s.AsSpan(), provider, out result);
}
