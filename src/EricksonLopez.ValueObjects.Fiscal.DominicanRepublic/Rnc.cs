// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Represents a Dominican Republic fiscal identifier: RNC (9 digits, Registro Nacional del Contribuyente)
/// or Cédula de Identidad (11 digits).
/// Validates format and DGII Mod-11 / JCE Mod-10 check digits.
/// </summary>
/// <remarks>
/// <para>Validation rules: exactly 9 or 11 ASCII digits with a valid check digit, stored as digits only.</para>
/// <para>Geographic boundary: this Value Object is specific to the Dominican Republic.
/// The Modulo 11 check digit algorithm and 9/11-digit format are defined by the DGII
/// (Dirección General de Impuestos Internos) and must not be applied to fiscal identifiers
/// from other jurisdictions (such as Mexico RFC, Spain NIF, Colombia NIT, or USA EIN).</para>
/// <para>For multi-country deployments, each jurisdiction defines its own fiscal identifier Value Object
/// within its bounded context. The core <see cref="EricksonLopez.ValueObjects.NationalId"/>
/// provides a format-agnostic fallback when jurisdiction-specific validation is not required.</para>
/// </remarks>
[RegulatoryRule("DO.RNC.001")]
[SensitiveData]
[DebuggerDisplay("{ToMaskedString(),nq}")]
public sealed record Rnc : StringValueObject<Rnc>, IParsable<Rnc>, ISpanParsable<Rnc>, IFormattable
{
    private const int MaxInputLength = 32;

    private Rnc(string value) : base(value) { }

    /// <summary>
    /// Reconstitutes an instance from persistence storage without validation.
    /// </summary>
    internal static Rnc Reconstitute(string value) => new(value);

    /// <summary>
    /// Hydrates an instance from persistence storage, stripping dashes and whitespace while enforcing maximum length and ASCII digit constraints.
    /// </summary>
    /// <param name="value">The raw stored identifier string.</param>
    /// <returns>A hydrated <see cref="Rnc"/> instance.</returns>
    /// <exception cref="ArgumentException"><paramref name="value"/> exceeds 32 characters or contains non-digit, non-hyphen, non-whitespace characters.</exception>
    public static Rnc Hydrate(string? value)
    {
        if (value is null || value.Length == 0)
        {
            return new Rnc(string.Empty);
        }

        if (value.Length > MaxInputLength)
        {
            throw new ArgumentException("RNC input exceeds maximum allowed length.", nameof(value));
        }

        if (string.IsNullOrWhiteSpace(value))
        {
            return new Rnc(string.Empty);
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

        return new Rnc(new string(buffer[..count]));
    }

    /// <summary>
    /// Creates a validated <see cref="Rnc"/> instance from a raw or formatted 9-digit RNC or 11-digit Cédula string.
    /// </summary>
    /// <param name="value">The raw or formatted identifier string.</param>
    /// <returns>A <see cref="Result{Rnc}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Rnc> Create(string? value)
    {
        if (value is null || value.Length == 0)
        {
            return Result<Rnc>.Failure(Error.Validation(
                "Rnc.Required", "RNC is required."));
        }

        if (value.Length > MaxInputLength)
        {
            return Result<Rnc>.Failure(Error.Validation(
                "Rnc.InvalidLength", "RNC input exceeds maximum allowed length."));
        }

        return CreateFromSpan(value.AsSpan());
    }

    private static Result<Rnc> CreateFromSpan(ReadOnlySpan<char> value)
    {
        if (value.Length > MaxInputLength)
        {
            return Result<Rnc>.Failure(Error.Validation(
                "Rnc.InvalidLength", "RNC input exceeds maximum allowed length."));
        }

        if (value.IsEmpty || value.IsWhiteSpace())
        {
            return Result<Rnc>.Failure(Error.Validation(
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
                return Result<Rnc>.Failure(Error.Validation(
                    "Rnc.InvalidCharacters", "RNC/Cédula must contain only numeric digits, hyphens, or whitespace."));
            }
        }

        if (exceededMaxDigits || (digitCount != 9 && digitCount != 11))
        {
            return Result<Rnc>.Failure(Error.Validation(
                "Rnc.InvalidLength", "RNC/Cédula must contain exactly 9 or 11 numeric digits."));
        }

        ReadOnlySpan<char> digits = digitsBuffer[..digitCount];

        if (HasRepeatedDigits(digits))
        {
            return Result<Rnc>.Failure(Error.Validation(
                "Rnc.InvalidPattern", "RNC/Cédula cannot consist of repeated identical digits."));
        }

        if (digitCount == 9)
        {
            if (!DgiiChecksum.ValidateRnc(digits))
            {
                return Result<Rnc>.Failure(Error.Validation(
                    "Rnc.InvalidCheckDigit", "RNC has an invalid DGII Modulo 11 check digit."));
            }

            return Result<Rnc>.Success(new Rnc(new string(digits)));
        }

        // digitCount == 11 (Dominican personal Cédula)
        if (!CedulaChecksum.ValidateSeries(digits))
        {
            return Result<Rnc>.Failure(Error.Validation(
                "Rnc.InvalidCheckDigit", "Dominican Cédula has an invalid JCE series according to DGII (valid ranges: 001-155, 223-229, or 402)."));
        }

        if (!CedulaChecksum.ValidateCedula(digits))
        {
            return Result<Rnc>.Failure(Error.Validation(
                "Rnc.InvalidCheckDigit", "Dominican Cédula has an invalid Modulo 10 check digit."));
        }

        return Result<Rnc>.Success(new Rnc(new string(digits)));
    }

    /// <summary>
    /// Attempts to create a validated <see cref="Rnc"/> instance from a raw or formatted string.
    /// </summary>
    /// <param name="value">The raw or formatted identifier string.</param>
    /// <returns>A <see cref="Result{Rnc}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Rnc> TryCreate(string? value) => Create(value);

    /// <summary>
    /// Gets a value indicating whether this identifier is a 9-digit corporate RNC.
    /// </summary>
    public bool IsRnc => Value.Length == 9;

    /// <summary>
    /// Gets a value indicating whether this identifier is an 11-digit personal Cédula.
    /// </summary>
    public bool IsCedula => Value.Length == 11;

    /// <summary>
    /// Gets a value indicating whether this taxpayer is a physical person (Cédula holder).
    /// </summary>
    public bool IsPhysicalPerson => IsCedula;

    /// <summary>
    /// Gets a value indicating whether this taxpayer is a legal entity (corporate RNC holder).
    /// </summary>
    public bool IsLegalEntity => IsRnc;

    /// <summary>
    /// Gets the identifier formatted in the official DGII/JCE standard format:
    /// <c>X-XX-XXXXX-X</c> for 9-digit RNC, or <c>XXX-XXXXXXX-X</c> for 11-digit Cédula.
    /// </summary>
    public string Formatted => Value.Length switch
    {
        9 => $"{Value[0]}-{Value[1..3]}-{Value[3..8]}-{Value[8]}",
        11 => $"{Value[..3]}-{Value[3..10]}-{Value[10]}",
        _ => Value
    };

    /// <summary>
    /// Returns a PII-redacted representation of the RNC (<c>*-**-**XXX-X</c>) or Cédula (<c>***-****XXX-X</c>) suitable for logs and debuggers.
    /// </summary>
    /// <returns>The masked identifier string.</returns>
    public string ToMaskedString() => Value.Length switch
    {
        9 => $"*-**-**{Value[5..8]}-{Value[8]}",
        11 => $"***-****{Value[7..10]}-{Value[10]}",
        0 => string.Empty,
        _ => "***"
    };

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

    /// <summary>
    /// Converts this <see cref="Rnc"/> reference value object into its zero-allocation <see cref="RncStruct"/> counterpart.
    /// </summary>
    /// <returns>An equivalent <see cref="RncStruct"/> instance.</returns>
    public RncStruct ToStruct() => RncStruct.FromClass(this);

    /// <summary>
    /// Creates a heap-allocated <see cref="Rnc"/> instance from a validated <see cref="RncStruct"/>.
    /// </summary>
    /// <param name="rncStruct">The source struct instance.</param>
    /// <returns>A validated <see cref="Rnc"/> instance.</returns>
    /// <exception cref="ArgumentException"><paramref name="rncStruct"/> is empty, uninitialized, or contains an invalid identifier.</exception>
    public static Rnc FromStruct(RncStruct rncStruct)
    {
        if (rncStruct.IsEmpty)
        {
            throw new ArgumentException("Cannot create Rnc from an empty or uninitialized RncStruct.", nameof(rncStruct));
        }

        Result<Rnc> validated = CreateFromSpan(rncStruct.Value.AsSpan());
        if (validated.IsFailure)
        {
            throw new ArgumentException(validated.Error.Description, nameof(rncStruct));
        }

        return validated.Value;
    }

    /// <summary>
    /// Parses a string into a validated <see cref="Rnc"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Rnc"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid Dominican RNC or Cédula.</exception>
    public static Rnc Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Attempts to parse a string into an <see cref="Rnc"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Rnc"/> if parsing succeeded; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [NotNullWhen(true)] out Rnc? result)
    {
        if (s is null)
        {
            result = null;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="Rnc"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Rnc"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid Dominican RNC or Cédula.</exception>
    public static Rnc Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        Result<Rnc> res = CreateFromSpan(s);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into an <see cref="Rnc"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Rnc"/> if parsing succeeded; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, [NotNullWhen(true)] out Rnc? result)
    {
        Result<Rnc> res = CreateFromSpan(s);
        if (res.IsSuccess)
        {
            result = res.Value;
            return true;
        }

        result = null;
        return false;
    }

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
