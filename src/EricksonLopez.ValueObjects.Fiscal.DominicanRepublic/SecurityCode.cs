// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.CodeAnalysis;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Represents the mandatory 6-character DGII e-CF Security Code as a zero-allocation stack value object,
/// derived from the first 6 Base64 characters (<c>[A-Za-z0-9+/=]</c>) of the RSA-SHA256 XMLDSig <c>&lt;SignatureValue&gt;</c>
/// per DGII e-CF Technical Specification v1.0 and General Norm 06-2018.
/// </summary>
public readonly partial record struct SecurityCode :
    IValueObject<SecurityCode>,
    IEquatable<SecurityCode>,
    IComparable<SecurityCode>,
    IComparable,
    IParsable<SecurityCode>,
    ISpanParsable<SecurityCode>
{
    /// <summary>
    /// Represents the exact required character length for a DGII e-CF Security Code.
    /// </summary>
    public const int Length = 6;

    private readonly string? _value;

    /// <summary>
    /// Represents an uninitialized empty <see cref="SecurityCode"/>.
    /// </summary>
    public static SecurityCode Empty => default;

    /// <summary>
    /// Gets the validated 6-character Base64 security code string, or <see cref="string.Empty"/> when uninitialized.
    /// </summary>
    public string Value => _value ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this <see cref="SecurityCode"/> is uninitialized (<c>default(SecurityCode)</c>).
    /// </summary>
    public bool IsEmpty => string.IsNullOrEmpty(_value);

    /// <summary>
    /// Gets a value indicating whether this <see cref="SecurityCode"/> was initialized via a validated factory.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_value);

    private SecurityCode(string value)
    {
        _value = value;
    }

    /// <summary>
    /// Creates a validated <see cref="SecurityCode"/> from a raw string containing 6 Base64 characters (<c>[A-Za-z0-9+/=]</c>).
    /// </summary>
    /// <param name="value">The candidate 6-character security code string.</param>
    /// <returns>A <see cref="Result{SecurityCode}"/> containing the validated struct or a validation error.</returns>
    public static Result<SecurityCode> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Result<SecurityCode>.Failure(Error.Validation(
                "SecurityCode.Required", "SecurityCode is required."));
        }

        return Create(value.AsSpan());
    }

    /// <summary>
    /// Creates a validated <see cref="SecurityCode"/> from a character span with zero intermediate allocations.
    /// </summary>
    /// <param name="value">The candidate 6-character Base64 span.</param>
    /// <returns>A <see cref="Result{SecurityCode}"/> containing the validated struct or a validation error.</returns>
    public static Result<SecurityCode> Create(ReadOnlySpan<char> value)
    {
        ReadOnlySpan<char> trimmed = value.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<SecurityCode>.Failure(Error.Validation(
                "SecurityCode.Required", "SecurityCode is required."));
        }

        if (trimmed.Length < Length)
        {
            return Result<SecurityCode>.Failure(Error.Validation(
                "SecurityCode.TooShort", "Security code must be at least 6 characters."));
        }

        if (trimmed.Length > Length)
        {
            return Result<SecurityCode>.Failure(Error.Validation(
                "SecurityCode.TooLong", "Security code cannot exceed 6 characters."));
        }

        for (int i = 0; i < Length; i++)
        {
            if (!IsValidBase64Char(trimmed[i]))
            {
                return Result<SecurityCode>.Failure(Error.Validation(
                    "SecurityCode.InvalidFormat",
                    "Security code must be exactly 6 valid Base64 characters [A-Za-z0-9+/=]."));
            }
        }

        return Result<SecurityCode>.Success(new SecurityCode(trimmed.ToString()));
    }

    /// <summary>
    /// Deterministically derives the 6-character DGII <see cref="SecurityCode"/> from a raw XMLDSig <c>&lt;SignatureValue&gt;</c> string.
    /// </summary>
    /// <param name="base64SignatureValue">The Base64-encoded RSA-SHA256 XMLDSig signature value.</param>
    /// <returns>A <see cref="Result{SecurityCode}"/> containing the extracted 6-character code or a validation error.</returns>
    public static Result<SecurityCode> FromSignatureValue(string? base64SignatureValue)
    {
        if (string.IsNullOrWhiteSpace(base64SignatureValue))
        {
            return Result<SecurityCode>.Failure(Error.Validation(
                "SecurityCode.SignatureEmpty", "SignatureValue cannot be empty."));
        }

        return FromSignatureValue(base64SignatureValue.AsSpan());
    }

    /// <summary>
    /// Deterministically derives the 6-character DGII <see cref="SecurityCode"/> from a raw XMLDSig <c>&lt;SignatureValue&gt;</c>
    /// character span, ignoring XML formatting whitespace (<c>\r</c>, <c>\n</c>, <c>\t</c>, space) without intermediate string allocations.
    /// </summary>
    /// <param name="base64SignatureValue">The Base64-encoded RSA-SHA256 XMLDSig signature value span.</param>
    /// <returns>A <see cref="Result{SecurityCode}"/> containing the extracted 6-character code or a validation error.</returns>
    public static Result<SecurityCode> FromSignatureValue(ReadOnlySpan<char> base64SignatureValue)
    {
        Span<char> firstSix = stackalloc char[Length];
        int collected = 0;

        for (int i = 0; i < base64SignatureValue.Length; i++)
        {
            char c = base64SignatureValue[i];
            if (c is ' ' or '\r' or '\n' or '\t')
            {
                continue;
            }

            if (!IsValidBase64Char(c))
            {
                return Result<SecurityCode>.Failure(Error.Validation(
                    "SecurityCode.InvalidFormat",
                    "SignatureValue contains non-Base64 characters."));
            }

            if (collected < Length)
            {
                firstSix[collected] = c;
            }

            collected++;
        }

        if (collected == 0)
        {
            return Result<SecurityCode>.Failure(Error.Validation(
                "SecurityCode.SignatureEmpty", "SignatureValue cannot be empty."));
        }

        if (collected < Length)
        {
            return Result<SecurityCode>.Failure(Error.Validation(
                "SecurityCode.InsufficientChars",
                "SignatureValue does not contain at least 6 Base64 characters to derive the security code."));
        }

        return Result<SecurityCode>.Success(new SecurityCode(new string(firstSix)));
    }

    /// <summary>
    /// Parses a string into a validated <see cref="SecurityCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="SecurityCode"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 6-character Base64 DGII security code.</exception>
    public static SecurityCode Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="SecurityCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="SecurityCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out SecurityCode result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="SecurityCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="SecurityCode"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 6-character Base64 DGII security code.</exception>
    public static SecurityCode Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        Result<SecurityCode> res = Create(s);
        if (res.IsFailure)
        {
            throw new FormatException(res.Error.Description);
        }

        return res.Value;
    }

    /// <summary>
    /// Attempts to parse a character span into a <see cref="SecurityCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="SecurityCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out SecurityCode result)
    {
        Result<SecurityCode> res = Create(s);
        if (res.IsSuccess)
        {
            result = res.Value;
            return true;
        }

        result = default;
        return false;
    }

    /// <inheritdoc />
    public int CompareTo(SecurityCode other)
        => string.Compare(Value, other.Value, StringComparison.Ordinal);

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="SecurityCode"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is SecurityCode other
            ? CompareTo(other)
            : throw new ArgumentException($"Object is not a {nameof(SecurityCode)}.", nameof(obj));
    }

    /// <summary>Determines whether <paramref name="left"/> precedes <paramref name="right"/> ordinally.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> precedes <paramref name="right"/> ordinally; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(SecurityCode left, SecurityCode right) => left.CompareTo(right) < 0;

    /// <summary>Determines whether <paramref name="left"/> precedes or equals <paramref name="right"/> ordinally.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> precedes or equals <paramref name="right"/> ordinally; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(SecurityCode left, SecurityCode right) => left.CompareTo(right) <= 0;

    /// <summary>Determines whether <paramref name="left"/> follows <paramref name="right"/> ordinally.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> follows <paramref name="right"/> ordinally; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(SecurityCode left, SecurityCode right) => left.CompareTo(right) > 0;

    /// <summary>Determines whether <paramref name="left"/> follows or equals <paramref name="right"/> ordinally.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> follows or equals <paramref name="right"/> ordinally; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(SecurityCode left, SecurityCode right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Implicitly converts a <see cref="SecurityCode"/> to its underlying string representation.
    /// </summary>
    /// <param name="code">The security code instance.</param>
    /// <returns>The 6-character security code string, or <see cref="string.Empty"/> when uninitialized.</returns>
    public static implicit operator string(SecurityCode code) => code.Value;

    /// <inheritdoc />
    public override string ToString() => Value;

    internal static bool IsValidBase64Char(char c)
        => char.IsAsciiLetterOrDigit(c) || c is '+' or '/' or '=';
}
