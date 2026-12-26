// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Represents a traditional Dominican Republic NCF (Número de Comprobante Fiscal) Series B.
/// Format: 11 characters: <c>B</c> + 2 digits type + 8 digits sequential number (e.g. <c>B0100000001</c>).
/// </summary>
public sealed record Ncf : StringValueObject<Ncf>, IParsable<Ncf>, ISpanParsable<Ncf>
{
    /// <summary>Represents the traditional NCF series prefix ('B').</summary>
    public const char Series = 'B';

    /// <summary>Gets the traditional NCF type.</summary>
    public NcfType Type { get; }

    /// <summary>Gets the 8-digit sequential number.</summary>
    public int Sequence { get; }

    private Ncf(string value, NcfType type, int sequence) : base(value)
    {
        Type = type;
        Sequence = sequence;
    }

    /// <summary>
    /// Creates an <see cref="Ncf"/> from a raw 11-character string (e.g. <c>B0100000001</c>).
    /// </summary>
    /// <param name="value">The raw 11-character traditional NCF string.</param>
    /// <returns>A <see cref="Result{Ncf}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Ncf> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Result<Ncf>.Failure(Error.Validation(
                "Ncf.Required", "NCF is required."));
        }

        return CreateFromSpan(value.AsSpan());
    }

    private static Result<Ncf> CreateFromSpan(ReadOnlySpan<char> value)
    {
        ReadOnlySpan<char> trimmed = value.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<Ncf>.Failure(Error.Validation(
                "Ncf.Required", "NCF is required."));
        }

        if (trimmed.Length != 11 || (trimmed[0] != 'B' && trimmed[0] != 'b'))
        {
            return Result<Ncf>.Failure(Error.Validation(
                "Ncf.InvalidFormat",
                "NCF is invalid. Format must be 'B' followed by a 2-digit type (01, 02, 03, 04, 11-17) and an 8-digit sequence (11 chars total)."));
        }

        string typeCode = trimmed.Slice(1, 2).ToString();
        Result<NcfType> typeResult = NcfType.Create(typeCode);
        if (typeResult.IsFailure)
        {
            return Result<Ncf>.Failure(Error.Validation(
                "Ncf.InvalidFormat",
                "NCF is invalid. Format must be 'B' followed by a 2-digit type (01, 02, 03, 04, 11-17) and an 8-digit sequence (11 chars total)."));
        }

        ReadOnlySpan<char> seqSpan = trimmed.Slice(3, 8);
        foreach (char c in seqSpan)
        {
            if (!char.IsAsciiDigit(c))
            {
                return Result<Ncf>.Failure(Error.Validation(
                    "Ncf.InvalidFormat",
                    "NCF sequence must consist exclusively of 8 ASCII numeric digits."));
            }
        }

        int sequence = int.Parse(seqSpan, NumberStyles.None, CultureInfo.InvariantCulture);
        if (sequence <= 0)
        {
            return Result<Ncf>.Failure(Error.Validation(
                "Ncf.InvalidSequence", "NCF sequence must be greater than zero."));
        }

        string normalized = $"B{typeResult.Value.Code}{sequence.ToString("D8", CultureInfo.InvariantCulture)}";
        return Result<Ncf>.Success(new Ncf(normalized, typeResult.Value, sequence));
    }

    /// <summary>
    /// Creates an <see cref="Ncf"/> from a strongly-typed <see cref="NcfType"/> and integer sequence.
    /// </summary>
    /// <param name="type">The traditional NCF document type.</param>
    /// <param name="sequence">The sequential number between 1 and 99,999,999.</param>
    /// <returns>A <see cref="Result{Ncf}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Ncf> Create(NcfType type, int sequence)
    {
        if (!type.IsInitialized)
        {
            return Result<Ncf>.Failure(Error.Validation(
                "Ncf.InvalidType", "NCF document type must be initialized."));
        }

        if (sequence is <= 0 or > 99_999_999)
        {
            return Result<Ncf>.Failure(Error.Validation(
                "Ncf.SequenceOutOfRange",
                $"NCF sequence must be between 1 and 99,999,999. Given: {sequence}."));
        }

        string formatted = $"B{type.Code}{sequence.ToString("D8", CultureInfo.InvariantCulture)}";
        return Result<Ncf>.Success(new Ncf(formatted, type, sequence));
    }

    /// <summary>
    /// Parses a string into a validated <see cref="Ncf"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Ncf"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 11-character Series B NCF.</exception>
    public static Ncf Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Attempts to parse a string into an <see cref="Ncf"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Ncf"/> if parsing succeeded; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [NotNullWhen(true)] out Ncf? result)
    {
        if (s is null)
        {
            result = null;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="Ncf"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Ncf"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 11-character Series B NCF.</exception>
    public static Ncf Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        Result<Ncf> res = CreateFromSpan(s);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into an <see cref="Ncf"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Ncf"/> if parsing succeeded; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, [NotNullWhen(true)] out Ncf? result)
    {
        Result<Ncf> res = CreateFromSpan(s);
        if (res.IsSuccess)
        {
            result = res.Value;
            return true;
        }

        result = null;
        return false;
    }
}
