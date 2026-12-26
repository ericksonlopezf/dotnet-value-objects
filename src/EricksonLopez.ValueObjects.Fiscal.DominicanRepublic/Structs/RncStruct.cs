// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Represents a Dominican Republic fiscal identifier (9-digit corporate RNC or 11-digit personal Cédula) as a zero-allocation stack value object.
/// </summary>
/// <remarks>
/// <para>Validates DGII Modulo 11 for RNC and JCE/DGII Modulo 10 (Luhn) for Cédula without heap allocations in high-throughput pipelines.</para>
/// </remarks>
[SensitiveData]
[DebuggerDisplay("{ToMaskedString(),nq}")]
public readonly record struct RncStruct :
    IValueObject<RncStruct>,
    IEquatable<RncStruct>,
    IComparable<RncStruct>,
    IComparable,
    IParsable<RncStruct>,
    ISpanParsable<RncStruct>,
    IFormattable
{
    private const int MaxInputLength = 32;

    /// <summary>
    /// Represents an empty or uninitialized <see cref="RncStruct"/>.
    /// </summary>
    public static RncStruct Empty => default;

    private readonly string? _value;

    /// <summary>
    /// Gets the cleaned, validated RNC/Cédula value (digits only).
    /// </summary>
    public string Value => _value ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this instance was initialized through a factory rather than <c>default(RncStruct)</c>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_value);

    /// <summary>
    /// Gets a value indicating whether this identifier is empty or uninitialized.
    /// </summary>
    public bool IsEmpty => string.IsNullOrEmpty(Value);

    /// <summary>
    /// Gets a value indicating whether this identifier has a valid, non-empty value.
    /// </summary>
    public bool HasValue => !string.IsNullOrEmpty(Value);

    /// <summary>
    /// Gets a value indicating whether this identifier is a 9-digit corporate RNC.
    /// </summary>
    public bool IsRnc => Value is { Length: 9 };

    /// <summary>
    /// Gets a value indicating whether this identifier is an 11-digit personal Cédula.
    /// </summary>
    public bool IsCedula => Value is { Length: 11 };

    /// <summary>
    /// Gets a value indicating whether this taxpayer is a legal entity (corporate RNC holder).
    /// </summary>
    public bool IsLegalEntity => IsRnc;

    /// <summary>
    /// Gets a value indicating whether this taxpayer is a physical person (Cédula holder).
    /// </summary>
    public bool IsPhysicalPerson => IsCedula;

    /// <summary>
    /// Gets the identifier formatted in the official DGII/JCE standard format
    /// (<c>X-XX-XXXXX-X</c> for 9-digit RNC, or <c>XXX-XXXXXXX-X</c> for 11-digit Cédula),
    /// or <see cref="string.Empty"/> when uninitialized.
    /// </summary>
    public string Formatted => _value switch
    {
        { Length: 9 } v => $"{v[0]}-{v[1..3]}-{v[3..8]}-{v[8]}",
        { Length: 11 } v => $"{v[..3]}-{v[3..10]}-{v[10]}",
        { Length: > 0 } v => v,
        _ => string.Empty
    };

    /// <summary>
    /// Returns a PII-redacted representation of the RNC (<c>*-**-**XXX-X</c>) or Cédula (<c>***-****XXX-X</c>) suitable for logs and debuggers.
    /// </summary>
    /// <returns>The masked identifier string, or <see cref="string.Empty"/> when uninitialized.</returns>
    public string ToMaskedString() => _value switch
    {
        { Length: 9 } v => $"*-**-**{v[5..8]}-{v[8]}",
        { Length: 11 } v => $"***-****{v[7..10]}-{v[10]}",
        { Length: > 0 } => "***",
        _ => string.Empty
    };

    /// <summary>
    /// Initializes a new instance of <see cref="RncStruct"/> with a raw or pre-normalized value.
    /// Intended for persistence mappers, deserializers, and hydration.
    /// </summary>
    /// <param name="value">The underlying RNC or Cédula digit value.</param>
    public RncStruct(string value) => _value = string.IsNullOrEmpty(value) ? null : value;

    /// <summary>
    /// Creates a validated <see cref="RncStruct"/> instance from a raw or formatted 9-digit RNC or 11-digit Cédula string.
    /// </summary>
    /// <param name="value">The raw or formatted RNC / Cédula string.</param>
    /// <param name="validateCheckDigit">Whether to strictly enforce DGII Modulo 11 and JCE Modulo 10 check digits (default true).</param>
    /// <returns>A <see cref="Result{RncStruct}"/> containing the validated struct or a domain validation error.</returns>
    public static Result<RncStruct> Create(string? value, bool validateCheckDigit = true)
    {
        if (value is null || value.Length == 0)
        {
            return Result<RncStruct>.Failure(Error.Validation(
                "Rnc.Required", "RNC is required."));
        }

        if (value.Length > MaxInputLength)
        {
            return Result<RncStruct>.Failure(Error.Validation(
                "Rnc.InvalidLength", "RNC input exceeds maximum allowed length."));
        }

        return CreateFromSpan(value.AsSpan(), validateCheckDigit);
    }

    private static Result<RncStruct> CreateFromSpan(ReadOnlySpan<char> value, bool validateCheckDigit)
    {
        if (value.Length > MaxInputLength)
        {
            return Result<RncStruct>.Failure(Error.Validation(
                "Rnc.InvalidLength", "RNC input exceeds maximum allowed length."));
        }

        if (value.IsEmpty || value.IsWhiteSpace())
        {
            return Result<RncStruct>.Failure(Error.Validation(
                "Rnc.Required", "RNC is required."));
        }

        Span<char> digitsBuffer = stackalloc char[11];
        int digitCount = 0;
        bool exceededMaxDigits = false;
        foreach (char c in value)
        {
            if (char.IsAsciiDigit(c))
            {
                if (digitCount >= 11)
                {
                    exceededMaxDigits = true;
                }
                else
                {
                    digitsBuffer[digitCount++] = c;
                }
            }
            else if (c != '-' && !char.IsWhiteSpace(c))
            {
                return Result<RncStruct>.Failure(Error.Validation(
                    "Rnc.InvalidCharacters", "RNC/Cédula must contain only numeric digits, hyphens, or whitespace."));
            }
        }

        if (exceededMaxDigits || (digitCount != 9 && digitCount != 11))
        {
            return Result<RncStruct>.Failure(Error.Validation(
                "Rnc.InvalidLength", "RNC/Cédula must contain exactly 9 or 11 numeric digits."));
        }

        ReadOnlySpan<char> digits = digitsBuffer[..digitCount];

        if (HasRepeatedDigits(digits))
        {
            return Result<RncStruct>.Failure(Error.Validation(
                "Rnc.InvalidPattern", "RNC/Cédula cannot consist of repeated identical digits."));
        }

        if (!validateCheckDigit)
        {
            return Result<RncStruct>.Success(new RncStruct(digits.ToString()));
        }

        if (digitCount == 9)
        {
            if (!DgiiChecksum.ValidateRnc(digits))
            {
                return Result<RncStruct>.Failure(Error.Validation(
                    "Rnc.InvalidCheckDigit", "RNC has an invalid DGII Modulo 11 check digit."));
            }

            return Result<RncStruct>.Success(new RncStruct(digits.ToString()));
        }

        // digitCount == 11 (Dominican personal Cédula)
        if (!CedulaChecksum.ValidateSeries(digits))
        {
            return Result<RncStruct>.Failure(Error.Validation(
                "Rnc.InvalidCheckDigit", "Dominican Cédula has an invalid JCE series according to DGII (valid ranges: 001-155, 223-229, or 402)."));
        }

        if (!CedulaChecksum.ValidateCedula(digits))
        {
            return Result<RncStruct>.Failure(Error.Validation(
                "Rnc.InvalidCheckDigit", "Dominican Cédula has an invalid Modulo 10 check digit."));
        }

        return Result<RncStruct>.Success(new RncStruct(digits.ToString()));
    }

    /// <summary>
    /// Creates an <see cref="RncStruct"/> with syntactic format validation (9 or 11 ASCII digits) without checking mathematical check digits.
    /// Useful for mock test fixtures or offline scenarios.
    /// </summary>
    /// <param name="value">The raw or formatted RNC / Cédula string.</param>
    /// <returns>A <see cref="Result{RncStruct}"/> containing the validated struct or a domain validation error.</returns>
    public static Result<RncStruct> CreateFormatOnly(string? value) => Create(value, validateCheckDigit: false);

    /// <summary>
    /// Creates an <see cref="RncStruct"/> from a pre-validated value without checksum re-validation, enforcing maximum length and ASCII digit constraints.
    /// Use only when the value is known to be valid (e.g. from an authoritative database).
    /// </summary>
    /// <param name="value">A pre-validated RNC or Cédula string.</param>
    /// <returns>An <see cref="RncStruct"/> instance.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> exceeds 32 characters or contains non-ASCII-digit, non-hyphen, non-whitespace characters.</exception>
    public static RncStruct Unsafe(string? value)
    {
        if (value is null || value.Length == 0)
        {
            return default;
        }

        if (value.Length > MaxInputLength)
        {
            throw new ArgumentException("RNC input exceeds maximum allowed length.", nameof(value));
        }

        if (string.IsNullOrWhiteSpace(value))
        {
            return default;
        }

        Span<char> buffer = stackalloc char[MaxInputLength];
        int count = 0;
        foreach (char c in value)
        {
            if (char.IsAsciiDigit(c))
            {
                buffer[count++] = c;
            }
            else if (c != '-' && !char.IsWhiteSpace(c))
            {
                throw new ArgumentException("RNC input contains invalid characters.", nameof(value));
            }
        }

        return count == 0 ? default : new RncStruct(buffer[..count].ToString());
    }

    /// <summary>
    /// Attempts to parse and validate an RNC string.
    /// </summary>
    /// <param name="value">The RNC string to validate and parse.</param>
    /// <param name="result">When this method returns, contains the parsed struct if successful, or <c>default</c>.</param>
    /// <returns><see langword="true"/> if successfully parsed and valid; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? value, out RncStruct result)
    {
        if (value is null || value.Length == 0)
        {
            result = default;
            return false;
        }

        return TryParse(value.AsSpan(), provider: null, out result);
    }

    /// <summary>
    /// Parses a string into a validated <see cref="RncStruct"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="RncStruct"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid Dominican RNC or Cédula.</exception>
    public static RncStruct Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Attempts to parse a string into an <see cref="RncStruct"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="RncStruct"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out RncStruct result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="RncStruct"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="RncStruct"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid Dominican RNC or Cédula.</exception>
    public static RncStruct Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        Result<RncStruct> res = CreateFromSpan(s, validateCheckDigit: true);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into an <see cref="RncStruct"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="RncStruct"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out RncStruct result)
    {
        Result<RncStruct> res = CreateFromSpan(s, validateCheckDigit: true);
        if (res.IsSuccess)
        {
            result = res.Value;
            return true;
        }

        result = default;
        return false;
    }

    /// <summary>
    /// Converts this struct to the heap-allocated <see cref="Rnc"/> class instance.
    /// </summary>
    /// <returns>A new <see cref="Rnc"/> class instance, or <see langword="null"/> when empty.</returns>
    /// <exception cref="InvalidOperationException"><see cref="Value"/> is not a valid 9-digit RNC or 11-digit Cedula.</exception>
    public Rnc? ToClass()
    {
        if (IsEmpty)
        {
            return null;
        }

        Result<Rnc> res = Rnc.Create(Value);
        return res.IsSuccess ? res.Value : throw new InvalidOperationException(res.Error.Description);
    }

    /// <summary>
    /// Creates an <see cref="RncStruct"/> from an existing <see cref="Rnc"/> class instance.
    /// </summary>
    /// <param name="rnc">The class instance to convert from.</param>
    /// <returns>An <see cref="RncStruct"/> instance.</returns>
    public static RncStruct FromClass(Rnc? rnc) =>
        rnc is null ? default : Unsafe(rnc.Value);

    /// <summary>Implicitly converts an <see cref="RncStruct"/> to its string representation.</summary>
    /// <param name="rnc">The source <see cref="RncStruct"/>.</param>
    /// <returns>The underlying RNC or Cédula string, or <see cref="string.Empty"/> when uninitialized.</returns>
    public static implicit operator string(RncStruct rnc) => rnc.Value;

    /// <summary>Implicitly converts an <see cref="Rnc"/> class instance to a zero-allocation <see cref="RncStruct"/>.</summary>
    /// <param name="rnc">The source <see cref="Rnc"/> class instance.</param>
    /// <returns>An equivalent <see cref="RncStruct"/>, or <c>default</c> when <paramref name="rnc"/> is <see langword="null"/>.</returns>
    public static implicit operator RncStruct(Rnc? rnc) => FromClass(rnc);

    /// <summary>Implicitly converts an <see cref="RncStruct"/> to an <see cref="Rnc"/> class instance.</summary>
    /// <param name="rnc">The source <see cref="RncStruct"/>.</param>
    /// <returns>A validated <see cref="Rnc"/> class instance.</returns>
    /// <exception cref="ArgumentException"><paramref name="rnc"/> is empty, uninitialized, or contains an invalid identifier.</exception>
    public static implicit operator Rnc(RncStruct rnc) => Rnc.FromStruct(rnc);

    /// <inheritdoc/>
    public override string ToString() => Value;

    /// <summary>
    /// Formats the RNC or Cédula according to the specified format specifier (<c>"M"</c> for masked, <c>"G"</c> or empty for canonical unmasked).
    /// </summary>
    /// <param name="format">The format specifier (<c>"M"</c> for masked; <c>"G"</c>, <see langword="null"/>, or empty for canonical).</param>
    /// <param name="formatProvider">An optional format provider.</param>
    /// <returns>The formatted identifier representation.</returns>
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
    public int CompareTo(RncStruct other)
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

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not an <see cref="RncStruct"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is RncStruct other
            ? CompareTo(other)
            : throw new ArgumentException($"Object is not an {nameof(RncStruct)}.", nameof(obj));
    }

    /// <summary>Determines whether <paramref name="left"/> is less than <paramref name="right"/>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(RncStruct left, RncStruct right) => left.CompareTo(right) < 0;

    /// <summary>Determines whether <paramref name="left"/> is less than or equal to <paramref name="right"/>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(RncStruct left, RncStruct right) => left.CompareTo(right) <= 0;

    /// <summary>Determines whether <paramref name="left"/> is greater than <paramref name="right"/>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(RncStruct left, RncStruct right) => left.CompareTo(right) > 0;

    /// <summary>Determines whether <paramref name="left"/> is greater than or equal to <paramref name="right"/>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(RncStruct left, RncStruct right) => left.CompareTo(right) >= 0;

    private static bool HasRepeatedDigits(ReadOnlySpan<char> digits)
    {
        for (int i = 1; i < digits.Length; i++)
        {
            if (digits[i] != digits[0])
            {
                return false;
            }
        }

        return true;
    }
}
