// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Represents a polymorphic Dominican Taxpayer Identifier (either an <see cref="Rnc"/> or a <see cref="Cedula"/>).
/// Automatically determines the taxpayer type by digit length and executes the corresponding DGII/JCE checksum validation.
/// </summary>
[ValueObject]
[SensitiveData]
[DebuggerDisplay("{ToMaskedString(),nq}")]
public sealed record TaxpayerId : ValueObject, IParsable<TaxpayerId>, ISpanParsable<TaxpayerId>, IFormattable
{
    private const int MaxInputLength = 32;

    /// <summary>Gets the raw digits value.</summary>
    public string Value { get; }

    /// <summary>Gets the taxpayer identification type.</summary>
    public TaxpayerIdType Type { get; }

    /// <summary>Gets the formatted identifier (e.g. 1-01-00001-5 or 001-0000001-5).</summary>
    public string Formatted { get; }

    /// <summary>Gets the strongly-typed <see cref="Rnc"/> if this taxpayer is a corporate or business entity.</summary>
    public Rnc? AsRnc { get; }

    /// <summary>Gets the strongly-typed <see cref="Cedula"/> if this taxpayer is a personal national ID.</summary>
    public Cedula? AsCedula { get; }

    private TaxpayerId(string value, TaxpayerIdType type, string formatted, Rnc? rnc, Cedula? cedula)
    {
        if (!Enum.IsDefined(type))
        {
            throw new ArgumentOutOfRangeException(nameof(type), "Taxpayer identification type is not defined.");
        }

        Value = value;
        Type = type;
        Formatted = formatted;
        AsRnc = rnc;
        AsCedula = cedula;
    }

    /// <summary>
    /// Creates a <see cref="TaxpayerId"/> from a pre-validated <see cref="Rnc"/>.
    /// </summary>
    /// <param name="rnc">The pre-validated Dominican RNC.</param>
    /// <returns>A new <see cref="TaxpayerId"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="rnc"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="rnc"/> is neither a valid 9-digit RNC nor a valid 11-digit Cédula.</exception>
    public static TaxpayerId FromRnc(Rnc rnc)
    {
        ArgumentNullException.ThrowIfNull(rnc, nameof(rnc));
        if (rnc.IsCedula)
        {
            Result<Cedula> cedulaResult = Cedula.Create(rnc.Value);
            if (cedulaResult.IsSuccess)
            {
                return FromCedula(cedulaResult.Value);
            }
        }

        if (!rnc.IsRnc)
        {
            throw new ArgumentException("Rnc instance does not contain a valid 9-digit RNC or 11-digit Cédula.", nameof(rnc));
        }

        return new TaxpayerId(rnc.Value, TaxpayerIdType.Rnc, rnc.Formatted, rnc, null);
    }

    /// <summary>
    /// Creates a <see cref="TaxpayerId"/> from a pre-validated <see cref="Cedula"/>.
    /// </summary>
    /// <param name="cedula">The pre-validated Dominican Cédula.</param>
    /// <returns>A new <see cref="TaxpayerId"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="cedula"/> is <see langword="null"/>.</exception>
    public static TaxpayerId FromCedula(Cedula cedula)
    {
        ArgumentNullException.ThrowIfNull(cedula, nameof(cedula));
        return new TaxpayerId(cedula.Value, TaxpayerIdType.Cedula, cedula.Formatted, null, cedula);
    }

    /// <summary>
    /// Parses and validates a raw or formatted string as either an RNC (9 digits) or Cédula (11 digits).
    /// </summary>
    /// <param name="value">The raw or formatted identifier string.</param>
    /// <returns>A <see cref="Result{TaxpayerId}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<TaxpayerId> Create(string? value)
    {
        if (value is null || value.Length == 0)
        {
            return Result<TaxpayerId>.Failure(Error.Validation(
                "TaxpayerId.Required", "Taxpayer identifier (RNC or Cedula) is required."));
        }

        if (value.Length > MaxInputLength)
        {
            return Result<TaxpayerId>.Failure(Error.Validation(
                "TaxpayerId.InvalidLength", "Taxpayer identifier exceeds maximum allowed length."));
        }

        return CreateFromSpan(value.AsSpan());
    }

    /// <summary>
    /// Parses and validates a raw or formatted string enforcing a specific defined <see cref="TaxpayerIdType"/>.
    /// </summary>
    /// <param name="value">The raw or formatted identifier string.</param>
    /// <param name="expectedType">The required taxpayer identification type.</param>
    /// <returns>A <see cref="Result{TaxpayerId}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<TaxpayerId> Create(string? value, TaxpayerIdType expectedType)
    {
        if (!Enum.IsDefined(expectedType))
        {
            return Result<TaxpayerId>.Failure(Error.Validation(
                "TaxpayerId.InvalidType", "Taxpayer identification type is not defined."));
        }

        Result<TaxpayerId> result = Create(value);
        if (result.IsFailure)
        {
            return result;
        }

        if (result.Value.Type != expectedType)
        {
            return Result<TaxpayerId>.Failure(Error.Validation(
                "TaxpayerId.TypeMismatch", $"Taxpayer identifier does not match expected type '{expectedType}'."));
        }

        return result;
    }

    private static Result<TaxpayerId> CreateFromSpan(ReadOnlySpan<char> value)
    {
        if (value.Length > MaxInputLength)
        {
            return Result<TaxpayerId>.Failure(Error.Validation(
                "TaxpayerId.InvalidLength", "Taxpayer identifier exceeds maximum allowed length."));
        }

        if (value.IsEmpty || value.IsWhiteSpace())
        {
            return Result<TaxpayerId>.Failure(Error.Validation(
                "TaxpayerId.Required", "Taxpayer identifier (RNC or Cedula) is required."));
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
                return Result<TaxpayerId>.Failure(Error.Validation(
                    "TaxpayerId.InvalidCharacters",
                    "Taxpayer identifier must contain only numeric digits, hyphens, or whitespace."));
            }
        }

        if (!exceededMaxDigits && digitCount == 9)
        {
            Result<Rnc> rncResult = Rnc.Create(new string(digitsBuffer[..9]));
            return rncResult.IsFailure
                ? Result<TaxpayerId>.Failure(rncResult.Error)
                : Result<TaxpayerId>.Success(FromRnc(rncResult.Value));
        }

        if (!exceededMaxDigits && digitCount == 11)
        {
            Result<Cedula> cedulaResult = Cedula.Create(new string(digitsBuffer[..11]));
            return cedulaResult.IsFailure
                ? Result<TaxpayerId>.Failure(cedulaResult.Error)
                : Result<TaxpayerId>.Success(FromCedula(cedulaResult.Value));
        }

        return Result<TaxpayerId>.Failure(Error.Validation(
            "TaxpayerId.InvalidLength",
            "Taxpayer identifier must have 9 digits (RNC) or 11 digits (Cedula)."));
    }

    /// <summary>
    /// Returns a PII-redacted representation of the taxpayer identifier (<c>*-**-**XXX-X</c> or <c>***-****XXX-X</c>) suitable for logs and debuggers.
    /// </summary>
    /// <returns>The masked taxpayer identifier string.</returns>
    public string ToMaskedString()
    {
        if (AsCedula is not null)
        {
            return AsCedula.ToMaskedString();
        }

        if (AsRnc is not null)
        {
            return AsRnc.ToMaskedString();
        }

        return Value.Length switch
        {
            9 => $"*-**-**{Value[5..8]}-{Value[8]}",
            11 => $"***-****{Value[7..10]}-{Value[10]}",
            0 => string.Empty,
            _ => "***"
        };
    }

    /// <inheritdoc/>
    public override string ToString() => Value;

    /// <summary>
    /// Formats the taxpayer identifier according to the specified format specifier (<c>"M"</c> for masked, <c>"G"</c> or empty for canonical unmasked).
    /// </summary>
    /// <param name="format">The format specifier (<c>"M"</c> for masked; <c>"G"</c>, <see langword="null"/>, or empty for canonical).</param>
    /// <param name="formatProvider">An optional format provider.</param>
    /// <returns>The formatted taxpayer identifier representation.</returns>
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
    /// Parses a string into a validated <see cref="TaxpayerId"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="TaxpayerId"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid Dominican RNC or Cédula.</exception>
    public static TaxpayerId Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="TaxpayerId"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="TaxpayerId"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid Dominican RNC or Cédula.</exception>
    public static TaxpayerId Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        Result<TaxpayerId> res = CreateFromSpan(s);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into a <see cref="TaxpayerId"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="TaxpayerId"/> if parsing succeeded; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, [NotNullWhen(true)] out TaxpayerId? result)
    {
        Result<TaxpayerId> res = CreateFromSpan(s);
        result = res.IsSuccess ? res.Value : null;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="TaxpayerId"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="TaxpayerId"/> if parsing succeeded; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [NotNullWhen(true)] out TaxpayerId? result)
    {
        if (s is null)
        {
            result = null;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }
}
