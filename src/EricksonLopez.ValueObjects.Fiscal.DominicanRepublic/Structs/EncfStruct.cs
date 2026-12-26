// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Represents a Dominican Republic Electronic NCF (e-CF) Series E governed by Law 32-23 as a zero-allocation stack value type.
/// </summary>
/// <remarks>
/// <para>Format: 13 characters (<c>E</c> + 2-digit type + 10-digit sequence, e.g. <c>E310000000001</c>),
/// or 19 characters (<c>13</c> + 6-character case-preserving DGII Security Code).</para>
/// <para>Designed for high-throughput electronic invoicing pipelines without GC heap pressure.</para>
/// </remarks>
public readonly record struct EncfStruct :
    IValueObject<EncfStruct>,
    IEquatable<EncfStruct>,
    IComparable<EncfStruct>,
    IComparable,
    IParsable<EncfStruct>,
    ISpanParsable<EncfStruct>
{
    /// <summary>Represents the electronic NCF series prefix ('E').</summary>
    public const char Series = 'E';

    /// <summary>
    /// Represents an empty or uninitialized <see cref="EncfStruct"/>.
    /// </summary>
    public static EncfStruct Empty => default;

    private readonly string? _value;

    /// <summary>
    /// Gets the normalized 13-character or 19-character e-NCF string (e.g. <c>E310000000001</c>).
    /// </summary>
    public string Value => _value ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this e-NCF is empty or uninitialized.
    /// </summary>
    public bool IsEmpty => string.IsNullOrEmpty(Value);

    /// <summary>
    /// Gets a value indicating whether this e-NCF has a valid, non-empty value.
    /// </summary>
    public bool HasValue => !string.IsNullOrEmpty(Value);

    /// <summary>
    /// Gets a value indicating whether this instance was initialized through a factory rather than <c>default(EncfStruct)</c>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_value);

    /// <summary>
    /// Gets the 2-digit e-CF document type code (e.g. "31", "32", "33", "34", "41", "43", "44", "45", "46", "47").
    /// </summary>
    public string TypeCode => Value is { Length: >= 3 } ? Value.Substring(1, 2) : string.Empty;

    /// <summary>
    /// Gets the 10-digit sequential numeric value.
    /// </summary>
    public long Sequence
    {
        get
        {
            if (Value is { Length: >= 13 } &&
                long.TryParse(Value.AsSpan(3, 10), NumberStyles.None, CultureInfo.InvariantCulture, out long seq))
            {
                return seq;
            }

            return 0;
        }
    }

    /// <summary>
    /// Gets the strongly-typed <see cref="EcfType"/> document type, if valid.
    /// </summary>
    public EcfType? Type
    {
        get
        {
            string code = TypeCode;
            if (string.IsNullOrEmpty(code))
            {
                return null;
            }

            Result<EcfType> res = EcfType.Create(code);
            return res.IsSuccess ? res.Value : null;
        }
    }

    /// <summary>
    /// Gets the 6-character case-preserving DGII security code when this e-NCF is in extended 19-character format;
    /// otherwise <see cref="string.Empty"/>.
    /// </summary>
    public string SecurityCode => Value is { Length: 19 } ? Value.Substring(13, 6) : string.Empty;

    /// <summary>
    /// Gets a value indicating whether this e-NCF includes a 6-character DGII security code.
    /// </summary>
    public bool HasSecurityCode => Value is { Length: 19 };

    private EncfStruct(string value) => _value = value;

    /// <summary>
    /// Creates a validated <see cref="EncfStruct"/> from a raw 13-character or 19-character string (e.g. <c>E310000000001</c> or <c>E310000000001Ab12Zq</c>).
    /// </summary>
    /// <param name="value">The raw 13-character or 19-character electronic NCF string.</param>
    /// <returns>A <see cref="Result{EncfStruct}"/> containing the validated struct or a domain validation error.</returns>
    public static Result<EncfStruct> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Result<EncfStruct>.Failure(Error.Validation(
                "ElectronicNcf.Required", "Electronic NCF (e-CF) is required."));
        }

        return CreateFromSpan(value.AsSpan());
    }

    private static Result<EncfStruct> CreateFromSpan(ReadOnlySpan<char> value)
    {
        ReadOnlySpan<char> trimmed = value.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<EncfStruct>.Failure(Error.Validation(
                "ElectronicNcf.Required", "Electronic NCF (e-CF) is required."));
        }

        if ((trimmed.Length != 13 && trimmed.Length != 19) || (trimmed[0] != 'E' && trimmed[0] != 'e'))
        {
            return Result<EncfStruct>.Failure(Error.Validation(
                "ElectronicNcf.InvalidFormat",
                "Electronic NCF is invalid. Format must be 'E' followed by a 2-digit type (31-34, 41, 43-47) and a 10-digit sequence (13 chars total, or 19 chars with 6-character security code)."));
        }

        string typeCode = trimmed.Slice(1, 2).ToString();
        Result<EcfType> typeResult = EcfType.Create(typeCode);
        if (typeResult.IsFailure)
        {
            return Result<EncfStruct>.Failure(Error.Validation(
                "ElectronicNcf.InvalidFormat",
                "Electronic NCF is invalid. Format must be 'E' followed by a 2-digit type (31-34, 41, 43-47) and a 10-digit sequence (13 chars total, or 19 chars with 6-character security code)."));
        }

        for (int i = 3; i < 13; i++)
        {
            if (!char.IsAsciiDigit(trimmed[i]))
            {
                return Result<EncfStruct>.Failure(Error.Validation(
                    "ElectronicNcf.InvalidFormat",
                    "Electronic NCF is invalid. Sequence must consist exclusively of 10 ASCII numeric digits."));
            }
        }

        for (int i = 13; i < trimmed.Length; i++)
        {
            char sc = trimmed[i];
            if (!Fiscal.DominicanRepublic.SecurityCode.IsValidBase64Char(sc))
            {
                return Result<EncfStruct>.Failure(Error.Validation(
                    "ElectronicNcf.InvalidFormat",
                    "Electronic NCF is invalid. Security code must contain 6 valid Base64/alphanumeric characters [A-Za-z0-9+/=]."));
            }
        }

        if (!long.TryParse(trimmed.Slice(3, 10), NumberStyles.None, CultureInfo.InvariantCulture, out long seq) || seq <= 0)
        {
            return Result<EncfStruct>.Failure(Error.Validation(
                "ElectronicNcf.InvalidSequence", "e-CF sequence must be greater than zero."));
        }

        // Uppercase ONLY the first 13 chars ('e' -> 'E' + 2-digit type + 10-digit sequence) and preserve exact case on chars 13..19!
        string prefix13 = $"E{typeResult.Value.Code}{seq.ToString("D10", CultureInfo.InvariantCulture)}";
        string normalized = trimmed.Length == 19
            ? string.Concat(prefix13.AsSpan(), trimmed.Slice(13, 6))
            : prefix13;

        return Result<EncfStruct>.Success(new EncfStruct(normalized));
    }

    /// <summary>
    /// Creates an <see cref="EncfStruct"/> from a strongly-typed <see cref="EcfType"/> and 10-digit sequential number.
    /// </summary>
    /// <param name="type">The electronic NCF document type.</param>
    /// <param name="sequence">The sequential number between 1 and 9,999,999,999.</param>
    /// <returns>A <see cref="Result{EncfStruct}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<EncfStruct> Create(EcfType type, long sequence)
    {
        if (!type.IsInitialized)
        {
            return Result<EncfStruct>.Failure(Error.Validation(
                "ElectronicNcf.InvalidType", "e-CF document type must be initialized."));
        }

        if (sequence is <= 0 or > 9_999_999_999L)
        {
            return Result<EncfStruct>.Failure(Error.Validation(
                "ElectronicNcf.SequenceOutOfRange",
                $"e-CF sequence must be between 1 and 9,999,999,999. Given: {sequence}."));
        }

        string formatted = $"E{type.Code}{sequence.ToString("D10", CultureInfo.InvariantCulture)}";
        return Result<EncfStruct>.Success(new EncfStruct(formatted));
    }

    /// <summary>
    /// Creates an <see cref="EncfStruct"/> from a pre-validated value without full re-validation,
    /// uppercasing only the first 13 characters while preserving the exact case of any 6-character security code suffix.
    /// </summary>
    /// <param name="value">A pre-validated e-NCF string.</param>
    /// <returns>An <see cref="EncfStruct"/> instance.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> exceeds 64 characters.</exception>
    public static EncfStruct Unsafe(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return default;
        }

        if (value.Length > 64)
        {
            throw new ArgumentException("Electronic NCF input exceeds maximum allowed length.", nameof(value));
        }

        ReadOnlySpan<char> trimmed = value.AsSpan().Trim();
        if (trimmed.Length <= 13)
        {
            return new EncfStruct(trimmed.ToString().ToUpperInvariant());
        }

        string upperPrefix = trimmed[..13].ToString().ToUpperInvariant();
        return new EncfStruct(string.Concat(upperPrefix.AsSpan(), trimmed[13..]));
    }

    /// <summary>
    /// Attempts to parse and validate an e-NCF string.
    /// </summary>
    /// <param name="value">The e-NCF string to validate and parse.</param>
    /// <param name="result">When this method returns, contains the parsed struct if successful, or <c>default</c>.</param>
    /// <returns><see langword="true"/> if successfully parsed and valid; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? value, out EncfStruct result)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            result = default;
            return false;
        }

        return TryParse(value.AsSpan(), provider: null, out result);
    }

    /// <summary>
    /// Parses a string into a validated <see cref="EncfStruct"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="EncfStruct"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 13-character or 19-character electronic NCF.</exception>
    public static EncfStruct Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Attempts to parse a string into an <see cref="EncfStruct"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="EncfStruct"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out EncfStruct result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="EncfStruct"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="EncfStruct"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 13-character or 19-character electronic NCF.</exception>
    public static EncfStruct Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        Result<EncfStruct> res = CreateFromSpan(s);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into an <see cref="EncfStruct"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="EncfStruct"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out EncfStruct result)
    {
        Result<EncfStruct> res = CreateFromSpan(s);
        if (res.IsSuccess)
        {
            result = res.Value;
            return true;
        }

        result = default;
        return false;
    }

    /// <summary>
    /// Converts this struct to the heap-allocated <see cref="ElectronicNcf"/> class instance, or <see langword="null"/> when uninitialized (<c>default(EncfStruct)</c>).
    /// </summary>
    /// <returns>A validated <see cref="ElectronicNcf"/> class instance, or <see langword="null"/> when uninitialized.</returns>
    public ElectronicNcf? ToClass()
    {
        if (!IsInitialized)
        {
            return null;
        }

        Result<ElectronicNcf> res = ElectronicNcf.Create(Value);
        return res.IsSuccess ? res.Value : null;
    }

    /// <summary>
    /// Creates an <see cref="EncfStruct"/> from an existing <see cref="ElectronicNcf"/> class instance, preserving any associated <see cref="Fiscal.DominicanRepublic.SecurityCode"/>.
    /// </summary>
    /// <param name="ncf">The class instance to convert from.</param>
    /// <returns>An <see cref="EncfStruct"/> instance.</returns>
    public static EncfStruct FromClass(ElectronicNcf? ncf)
    {
        if (ncf is null)
        {
            return default;
        }

        return ncf.SecurityCode is { IsInitialized: true } sc
            ? new EncfStruct(string.Concat(ncf.Value, sc.Value))
            : new EncfStruct(ncf.Value);
    }

    /// <summary>Implicitly converts an <see cref="EncfStruct"/> to its string representation.</summary>
    /// <param name="encf">The source <see cref="EncfStruct"/>.</param>
    /// <returns>The underlying e-NCF string, or <see cref="string.Empty"/> when uninitialized.</returns>
    public static implicit operator string(EncfStruct encf) => encf.Value;

    /// <summary>Implicitly converts an <see cref="ElectronicNcf"/> class instance to a zero-allocation <see cref="EncfStruct"/>.</summary>
    /// <param name="ncf">The source <see cref="ElectronicNcf"/> class instance.</param>
    /// <returns>An equivalent <see cref="EncfStruct"/>, or <c>default</c> when <paramref name="ncf"/> is <see langword="null"/>.</returns>
    public static implicit operator EncfStruct(ElectronicNcf? ncf) => FromClass(ncf);

    /// <summary>Explicitly converts an <see cref="EncfStruct"/> to an <see cref="ElectronicNcf"/> class instance.</summary>
    /// <param name="encf">The source <see cref="EncfStruct"/>.</param>
    /// <returns>A validated <see cref="ElectronicNcf"/> class instance, or <see langword="null"/> when <paramref name="encf"/> is uninitialized.</returns>
    public static explicit operator ElectronicNcf?(EncfStruct encf) => encf.ToClass();

    /// <inheritdoc/>
    public override string ToString() => Value;

    /// <inheritdoc/>
    public int CompareTo(EncfStruct other) =>
        string.Compare(Value, other.Value, StringComparison.Ordinal);

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not an <see cref="EncfStruct"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is EncfStruct other
            ? CompareTo(other)
            : throw new ArgumentException($"Object is not an {nameof(EncfStruct)}.", nameof(obj));
    }

    /// <summary>Determines whether <paramref name="left"/> is less than <paramref name="right"/>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(EncfStruct left, EncfStruct right) => left.CompareTo(right) < 0;

    /// <summary>Determines whether <paramref name="left"/> is less than or equal to <paramref name="right"/>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(EncfStruct left, EncfStruct right) => left.CompareTo(right) <= 0;

    /// <summary>Determines whether <paramref name="left"/> is greater than <paramref name="right"/>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(EncfStruct left, EncfStruct right) => left.CompareTo(right) > 0;

    /// <summary>Determines whether <paramref name="left"/> is greater than or equal to <paramref name="right"/>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(EncfStruct left, EncfStruct right) => left.CompareTo(right) >= 0;
}
