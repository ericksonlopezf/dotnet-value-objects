// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Represents a Dominican Republic Electronic NCF (e-CF) Series E governed by Law 32-23.
/// Format: 13 characters (<c>E</c> + 2 digits type + 10 digits sequential number, e.g. <c>E310000000001</c>),
/// or 19 characters when parsed with an embedded 6-character case-preserving <see cref="Fiscal.DominicanRepublic.SecurityCode"/>.
/// </summary>
[RegulatoryRule("DOC.SEQ.001")]
public sealed record ElectronicNcf : StringValueObject<ElectronicNcf>, IParsable<ElectronicNcf>, ISpanParsable<ElectronicNcf>
{
    /// <summary>Represents the electronic NCF series prefix ('E').</summary>
    public const char Series = 'E';

    /// <summary>Gets the electronic NCF type.</summary>
    public EcfType Type { get; }

    /// <summary>Gets the 10-digit sequential number.</summary>
    public long Sequence { get; }

    /// <summary>Gets the associated DGII 6-character security code, if present.</summary>
    public SecurityCode? SecurityCode { get; }

    private ElectronicNcf(string value, EcfType type, long sequence, SecurityCode? securityCode) : base(value)
    {
        Type = type;
        Sequence = sequence;
        SecurityCode = securityCode;
    }

    /// <summary>
    /// Creates an <see cref="ElectronicNcf"/> from a raw 13-character string (e.g. <c>E310000000001</c>)
    /// or 19-character string with embedded 6-character DGII security code.
    /// </summary>
    /// <param name="value">The raw 13-character or 19-character electronic NCF string.</param>
    /// <returns>A <see cref="Result{ElectronicNcf}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<ElectronicNcf> Create(string? value) => Create(value, null);

    /// <summary>
    /// Creates an <see cref="ElectronicNcf"/> from a raw 13-character or 19-character string and an optional <see cref="Fiscal.DominicanRepublic.SecurityCode"/>.
    /// </summary>
    /// <param name="value">The raw 13-character or 19-character electronic NCF string.</param>
    /// <param name="securityCode">The optional DGII security code to associate with the NCF.</param>
    /// <returns>A <see cref="Result{ElectronicNcf}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<ElectronicNcf> Create(string? value, SecurityCode? securityCode)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Result<ElectronicNcf>.Failure(Error.Validation(
                "ElectronicNcf.Required", "Electronic NCF (e-CF) is required."));
        }

        return CreateFromSpan(value.AsSpan(), securityCode);
    }

    private static Result<ElectronicNcf> CreateFromSpan(ReadOnlySpan<char> value, SecurityCode? securityCode)
    {
        ReadOnlySpan<char> trimmed = value.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<ElectronicNcf>.Failure(Error.Validation(
                "ElectronicNcf.Required", "Electronic NCF (e-CF) is required."));
        }

        if (securityCode.HasValue && !securityCode.Value.IsInitialized)
        {
            return Result<ElectronicNcf>.Failure(Error.Validation(
                "ElectronicNcf.InvalidSecurityCode", "Security code cannot be empty or uninitialized."));
        }

        if ((trimmed.Length != 13 && trimmed.Length != 19) || (trimmed[0] != 'E' && trimmed[0] != 'e'))
        {
            return Result<ElectronicNcf>.Failure(Error.Validation(
                "ElectronicNcf.InvalidFormat",
                "Electronic NCF is invalid. Format must be 'E' followed by a 2-digit type (31-34, 41, 43-47) and a 10-digit sequence (13 chars, or 19 chars with 6-character security code)."));
        }

        string typeCode = trimmed.Slice(1, 2).ToString();
        Result<EcfType> typeResult = EcfType.Create(typeCode);
        if (typeResult.IsFailure)
        {
            return Result<ElectronicNcf>.Failure(Error.Validation(
                "ElectronicNcf.InvalidFormat",
                "Electronic NCF is invalid. Format must be 'E' followed by a 2-digit type (31-34, 41, 43-47) and a 10-digit sequence (13 chars, or 19 chars with 6-character security code)."));
        }

        ReadOnlySpan<char> seqSpan = trimmed.Slice(3, 10);
        foreach (char c in seqSpan)
        {
            if (!char.IsAsciiDigit(c))
            {
                return Result<ElectronicNcf>.Failure(Error.Validation(
                    "ElectronicNcf.InvalidFormat",
                    "Electronic NCF sequence must consist exclusively of 10 ASCII numeric digits."));
            }
        }

        SecurityCode? resolvedSecurityCode = securityCode;
        if (trimmed.Length == 19)
        {
            Result<SecurityCode> suffixResult = Fiscal.DominicanRepublic.SecurityCode.Create(trimmed.Slice(13, 6));
            if (suffixResult.IsFailure)
            {
                return Result<ElectronicNcf>.Failure(Error.Validation(
                    "ElectronicNcf.InvalidFormat",
                    "Electronic NCF embedded 6-character security code is invalid."));
            }

            if (securityCode.HasValue && securityCode.Value != suffixResult.Value)
            {
                return Result<ElectronicNcf>.Failure(Error.Validation(
                    "ElectronicNcf.SecurityCodeMismatch",
                    "Embedded 6-character security code does not match the provided securityCode parameter."));
            }

            resolvedSecurityCode = suffixResult.Value;
        }

        long sequence = long.Parse(seqSpan, NumberStyles.None, CultureInfo.InvariantCulture);
        if (sequence <= 0)
        {
            return Result<ElectronicNcf>.Failure(Error.Validation(
                "ElectronicNcf.InvalidSequence", "e-CF sequence must be greater than zero."));
        }

        string normalized = $"E{typeResult.Value.Code}{sequence.ToString("D10", CultureInfo.InvariantCulture)}";
        return Result<ElectronicNcf>.Success(new ElectronicNcf(normalized, typeResult.Value, sequence, resolvedSecurityCode));
    }

    /// <summary>
    /// Creates an <see cref="ElectronicNcf"/> from a strongly-typed <see cref="EcfType"/> and 10-digit sequential number.
    /// </summary>
    /// <param name="type">The electronic NCF document type.</param>
    /// <param name="sequence">The sequential number between 1 and 9,999,999,999.</param>
    /// <param name="securityCode">The optional DGII security code to associate with the NCF.</param>
    /// <returns>A <see cref="Result{ElectronicNcf}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<ElectronicNcf> Create(EcfType type, long sequence, SecurityCode? securityCode = null)
    {
        if (!type.IsInitialized)
        {
            return Result<ElectronicNcf>.Failure(Error.Validation(
                "ElectronicNcf.InvalidType", "e-CF document type must be initialized."));
        }

        if (securityCode.HasValue && !securityCode.Value.IsInitialized)
        {
            return Result<ElectronicNcf>.Failure(Error.Validation(
                "ElectronicNcf.InvalidSecurityCode", "Security code cannot be empty or uninitialized."));
        }

        if (sequence is <= 0 or > 9_999_999_999L)
        {
            return Result<ElectronicNcf>.Failure(Error.Validation(
                "ElectronicNcf.SequenceOutOfRange",
                $"e-CF sequence must be between 1 and 9,999,999,999. Given: {sequence}."));
        }

        string formatted = $"E{type.Code}{sequence.ToString("D10", CultureInfo.InvariantCulture)}";
        return Result<ElectronicNcf>.Success(new ElectronicNcf(formatted, type, sequence, securityCode));
    }

    /// <summary>
    /// Returns a new instance associated with the provided DGII <see cref="Fiscal.DominicanRepublic.SecurityCode"/>.
    /// </summary>
    /// <param name="securityCode">The DGII security code to associate.</param>
    /// <returns>A new <see cref="ElectronicNcf"/> instance with the specified security code.</returns>
    /// <exception cref="ArgumentException"><paramref name="securityCode"/> is empty or uninitialized.</exception>
    public ElectronicNcf WithSecurityCode(SecurityCode securityCode)
    {
        if (securityCode.IsEmpty)
        {
            throw new ArgumentException("Security code cannot be empty or uninitialized.", nameof(securityCode));
        }

        return new ElectronicNcf(Value, Type, Sequence, securityCode);
    }

    /// <summary>Converts this class instance to a zero-allocation <see cref="EncfStruct"/> value type.</summary>
    /// <returns>An equivalent <see cref="EncfStruct"/> preserving any associated <see cref="SecurityCode"/>.</returns>
    public EncfStruct ToStruct() => EncfStruct.FromClass(this);

    /// <summary>Creates an <see cref="ElectronicNcf"/> class instance from an <see cref="EncfStruct"/>.</summary>
    /// <param name="encfStruct">The source <see cref="EncfStruct"/>.</param>
    /// <returns>A validated <see cref="ElectronicNcf"/> instance.</returns>
    /// <exception cref="InvalidOperationException"><paramref name="encfStruct"/> is uninitialized or invalid.</exception>
    public static ElectronicNcf FromStruct(EncfStruct encfStruct) =>
        encfStruct.ToClass() ?? throw new InvalidOperationException("Cannot convert an uninitialized EncfStruct to ElectronicNcf.");

    /// <inheritdoc/>
    public override int CompareTo(ElectronicNcf? other)
    {
        if (other is null) return 1;
        if (ReferenceEquals(this, other)) return 0;

        int baseCmp = base.CompareTo(other);
        if (baseCmp != 0)
        {
            return baseCmp;
        }

        string? leftSec = SecurityCode is { IsInitialized: true } ls ? ls.Value : null;
        string? rightSec = other.SecurityCode is { IsInitialized: true } rs ? rs.Value : null;
        return StringComparer.Ordinal.Compare(leftSec, rightSec);
    }

    /// <inheritdoc/>
    protected override string ToStringCore() =>
        SecurityCode is { IsInitialized: true } sc ? string.Concat(Value, sc.Value) : Value;

    /// <summary>
    /// Parses a string into a validated <see cref="ElectronicNcf"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="ElectronicNcf"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 13-character or 19-character electronic NCF.</exception>
    public static ElectronicNcf Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Attempts to parse a string into an <see cref="ElectronicNcf"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="ElectronicNcf"/> if parsing succeeded; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [NotNullWhen(true)] out ElectronicNcf? result)
    {
        if (s is null)
        {
            result = null;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="ElectronicNcf"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="ElectronicNcf"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 13-character or 19-character electronic NCF.</exception>
    public static ElectronicNcf Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        Result<ElectronicNcf> res = CreateFromSpan(s, null);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into an <see cref="ElectronicNcf"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="ElectronicNcf"/> if parsing succeeded; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, [NotNullWhen(true)] out ElectronicNcf? result)
    {
        Result<ElectronicNcf> res = CreateFromSpan(s, null);
        if (res.IsSuccess)
        {
            result = res.Value;
            return true;
        }

        result = null;
        return false;
    }
}
