// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.Mexico;

/// <summary>
/// Represents a Mexican Carta Porte 3.1 Identifier (IdCCP),
/// mandated by the SAT (<c>CartaPorte31.xsd</c>) for goods transportation CFDI supplements.
/// </summary>
/// <remarks>
/// <para>Structure: exactly 36 characters following the RFC 4122 8-4-4-4-12 UUID structure
/// whose first 3 hexadecimal characters are <c>"CCC"</c>
/// (<c>CCC[a-fA-F0-9]{5}-[a-fA-F0-9]{4}-[a-fA-F0-9]{4}-[a-fA-F0-9]{4}-[a-fA-F0-9]{12}</c>).</para>
/// </remarks>
[ValueObject]
public readonly record struct IdCcp : IValueObject<IdCcp>, ISpanParsable<IdCcp>, IComparable<IdCcp>, IComparable
{
    private const int MaxRawInputLength = 128;

    /// <summary>
    /// Represents the fixed 3-character hexadecimal prefix (<c>"CCC"</c>) for Carta Porte 3.0/3.1 identifiers.
    /// </summary>
    public const string Prefix = "CCC";

    private readonly FiscalUuid _uuid;

    private IdCcp(FiscalUuid uuid) => _uuid = uuid;

    /// <summary>
    /// Gets the underlying 36-character <see cref="FiscalUuid"/> starting with <c>"CCC"</c>.
    /// </summary>
    public FiscalUuid Uuid => _uuid;

    /// <summary>
    /// Gets a value indicating whether this instance has been explicitly initialized and does not represent the default struct state.
    /// </summary>
    public bool IsInitialized => _uuid.IsInitialized;

    /// <summary>
    /// Creates a validated 36-character <see cref="IdCcp"/> from an initialized <see cref="FiscalUuid"/>
    /// by setting the first 3 hexadecimal characters of its 8-4-4-4-12 representation to <c>"CCC"</c>.
    /// </summary>
    /// <param name="uuid">The source validated fiscal UUID.</param>
    /// <returns>A <see cref="Result{IdCcp}"/> containing the validated 36-character instance or a domain validation error.</returns>
    public static Result<IdCcp> Create(FiscalUuid uuid)
    {
        if (!uuid.IsInitialized)
        {
            return Result<IdCcp>.Failure(Error.Validation(
                "IdCcp.Empty", "Cannot create an IdCCP from an uninitialized FiscalUuid."));
        }

        Span<char> buffer = stackalloc char[36];
        uuid.Value.TryFormat(buffer, out _, "D");
        buffer[0] = 'C';
        buffer[1] = 'C';
        buffer[2] = 'C';

        Guid ccpGuid = Guid.ParseExact(buffer, "D");
        return Result<IdCcp>.Success(new IdCcp(FiscalUuid.Create(ccpGuid).Value));
    }

    /// <summary>
    /// Converts an initialized <see cref="FiscalUuid"/> into a 36-character <see cref="IdCcp"/>
    /// by replacing the first 3 hexadecimal characters with <c>"CCC"</c>.
    /// </summary>
    /// <param name="uuid">The source initialized fiscal UUID.</param>
    /// <returns>A valid 36-character <see cref="IdCcp"/> instance.</returns>
    /// <exception cref="ArgumentException"><paramref name="uuid"/> is uninitialized.</exception>
    public static IdCcp FromUuid(FiscalUuid uuid)
    {
        var result = Create(uuid);
        if (result.IsFailure)
        {
            throw new ArgumentException(result.Error.Description, nameof(uuid));
        }

        return result.Value;
    }

    /// <summary>
    /// Creates a validated <see cref="IdCcp"/> from a 36-character string.
    /// </summary>
    /// <param name="value">The raw or formatted 36-character IdCCP string.</param>
    /// <returns>A <see cref="Result{IdCcp}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<IdCcp> Create(string? value) =>
        Create(value.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="IdCcp"/> from a character span.
    /// </summary>
    /// <param name="input">The span representation of the 36-character IdCCP.</param>
    /// <returns>A <see cref="Result{IdCcp}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<IdCcp> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxRawInputLength)
        {
            return Result<IdCcp>.Failure(Error.Validation(
                "IdCcp.InvalidLength", "The Carta Porte IdCCP must contain exactly 36 characters (CCCxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx)."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.Length != 36)
        {
            return Result<IdCcp>.Failure(Error.Validation(
                "IdCcp.InvalidLength", "The Carta Porte IdCCP must contain exactly 36 characters (CCCxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx)."));
        }

        if (!trimmed.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
        {
            return Result<IdCcp>.Failure(Error.Validation(
                "IdCcp.InvalidPrefix", "The IdCCP must start with the 'CCC' prefix."));
        }

        if (!Guid.TryParseExact(trimmed, "D", out Guid parsedGuid))
        {
            return Result<IdCcp>.Failure(Error.Validation(
                "IdCcp.InvalidFormat", "The IdCCP must follow the 36-character SAT Carta Porte UUID pattern (CCCxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx)."));
        }

        return Result<IdCcp>.Success(new IdCcp(FiscalUuid.Create(parsedGuid).Value));
    }

    /// <summary>
    /// Gets the IdCCP formatted in canonical 36-character uppercase SAT format: <c>CCCXXXXX-XXXX-XXXX-XXXX-XXXXXXXXXXXX</c>.
    /// </summary>
    public string Formatted => _uuid.IsInitialized ? _uuid.Formatted : string.Empty;

    /// <inheritdoc/>
    public override string ToString() => Formatted;

    /// <inheritdoc/>
    public int CompareTo(IdCcp other) => _uuid.CompareTo(other._uuid);

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not of type <see cref="IdCcp"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is IdCcp other
            ? CompareTo(other)
            : throw new ArgumentException("Object must be of type IdCcp.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="IdCcp"/> is less than the right <see cref="IdCcp"/>.
    /// </summary>
    /// <param name="left">The first <see cref="IdCcp"/> to compare.</param>
    /// <param name="right">The second <see cref="IdCcp"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(IdCcp left, IdCcp right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="IdCcp"/> is less than or equal to the right <see cref="IdCcp"/>.
    /// </summary>
    /// <param name="left">The first <see cref="IdCcp"/> to compare.</param>
    /// <param name="right">The second <see cref="IdCcp"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(IdCcp left, IdCcp right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="IdCcp"/> is greater than the right <see cref="IdCcp"/>.
    /// </summary>
    /// <param name="left">The first <see cref="IdCcp"/> to compare.</param>
    /// <param name="right">The second <see cref="IdCcp"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(IdCcp left, IdCcp right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="IdCcp"/> is greater than or equal to the right <see cref="IdCcp"/>.
    /// </summary>
    /// <param name="left">The first <see cref="IdCcp"/> to compare.</param>
    /// <param name="right">The second <see cref="IdCcp"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(IdCcp left, IdCcp right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="IdCcp"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="IdCcp"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 36-character SAT Carta Porte UUID with the <c>"CCC"</c> prefix.</exception>
    public static IdCcp Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="IdCcp"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="IdCcp"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 36-character SAT Carta Porte UUID with the <c>"CCC"</c> prefix.</exception>
    public static IdCcp Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        var res = Create(s);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into an <see cref="IdCcp"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="IdCcp"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out IdCcp result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into an <see cref="IdCcp"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="IdCcp"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out IdCcp result) =>
        TryParse(s.AsSpan(), provider, out result);
}
