// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.Mexico;

/// <summary>
/// Represents a Mexican SAT CFDI Fiscal UUID (Folio Fiscal Timbrado por PAC/SAT, Anexo 20).
/// </summary>
/// <remarks>
/// <para>Structure: exactly 36 canonical hyphenated hexadecimal characters (<c>XXXXXXXX-XXXX-XXXX-XXXX-XXXXXXXXXXXX</c>).</para>
/// </remarks>
[RegulatoryRule("DOC.SEQ.004")]
[ValueObject]
public readonly record struct FiscalUuid : IValueObject<FiscalUuid>, ISpanParsable<FiscalUuid>, IComparable<FiscalUuid>, IComparable
{
    private const int MaxRawInputLength = 128;

    private readonly Guid _value;

    private FiscalUuid(Guid value) => _value = value;

    /// <summary>
    /// Gets the underlying <see cref="Guid"/> value.
    /// </summary>
    public Guid Value => _value;

    /// <summary>
    /// Gets a value indicating whether this instance has been explicitly initialized and does not represent the default struct state.
    /// </summary>
    public bool IsInitialized => _value != Guid.Empty;

    /// <summary>
    /// Creates a validated <see cref="FiscalUuid"/> from an existing <see cref="Guid"/>.
    /// </summary>
    /// <param name="value">The <see cref="Guid"/> representing the fiscal UUID. Must not be <see cref="Guid.Empty"/>.</param>
    /// <returns>A <see cref="Result{FiscalUuid}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<FiscalUuid> Create(Guid value)
    {
        if (value == Guid.Empty)
        {
            return Result<FiscalUuid>.Failure(Error.Validation(
                "FiscalUuid.Empty", "The Fiscal Folio cannot be an empty UUID (Guid.Empty)."));
        }

        return Result<FiscalUuid>.Success(new FiscalUuid(value));
    }

    /// <summary>
    /// Creates a validated <see cref="FiscalUuid"/> from a 36-character hyphenated UUID string.
    /// </summary>
    /// <param name="value">A string containing the UUID in standard 36-character hyphenated RFC 4122 format.</param>
    /// <returns>A <see cref="Result{FiscalUuid}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<FiscalUuid> Create(string? value) =>
        Create(value.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="FiscalUuid"/> from a character span.
    /// </summary>
    /// <param name="input">A character span containing the UUID in standard 36-character hyphenated RFC 4122 format.</param>
    /// <returns>A <see cref="Result{FiscalUuid}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<FiscalUuid> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxRawInputLength)
        {
            return Result<FiscalUuid>.Failure(Error.Validation(
                "FiscalUuid.InvalidFormat", "The Fiscal Folio must be a valid 36-character hyphenated UUID (XXXXXXXX-XXXX-XXXX-XXXX-XXXXXXXXXXXX)."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.Length != 36 || !Guid.TryParseExact(trimmed, "D", out Guid parsedGuid))
        {
            return Result<FiscalUuid>.Failure(Error.Validation(
                "FiscalUuid.InvalidFormat", "The Fiscal Folio must be a valid 36-character hyphenated UUID (XXXXXXXX-XXXX-XXXX-XXXX-XXXXXXXXXXXX)."));
        }

        return Create(parsedGuid);
    }

    /// <summary>
    /// Gets the Fiscal UUID formatted in canonical 36-character uppercase format, or <see cref="string.Empty"/> when uninitialized.
    /// </summary>
    public string Formatted => IsInitialized
        ? string.Create(36, _value, static (span, guid) =>
        {
            Span<char> lower = stackalloc char[36];
            guid.TryFormat(lower, out _, "D");
            for (int i = 0; i < 36; i++)
            {
                span[i] = char.ToUpperInvariant(lower[i]);
            }
        })
        : string.Empty;

    /// <inheritdoc/>
    public override string ToString() => Formatted;

    /// <inheritdoc/>
    public int CompareTo(FiscalUuid other) => _value.CompareTo(other._value);

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not of type <see cref="FiscalUuid"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is FiscalUuid other
            ? CompareTo(other)
            : throw new ArgumentException("Object must be of type FiscalUuid.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="FiscalUuid"/> is less than the right <see cref="FiscalUuid"/>.
    /// </summary>
    /// <param name="left">The first <see cref="FiscalUuid"/> to compare.</param>
    /// <param name="right">The second <see cref="FiscalUuid"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(FiscalUuid left, FiscalUuid right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="FiscalUuid"/> is less than or equal to the right <see cref="FiscalUuid"/>.
    /// </summary>
    /// <param name="left">The first <see cref="FiscalUuid"/> to compare.</param>
    /// <param name="right">The second <see cref="FiscalUuid"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(FiscalUuid left, FiscalUuid right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="FiscalUuid"/> is greater than the right <see cref="FiscalUuid"/>.
    /// </summary>
    /// <param name="left">The first <see cref="FiscalUuid"/> to compare.</param>
    /// <param name="right">The second <see cref="FiscalUuid"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(FiscalUuid left, FiscalUuid right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="FiscalUuid"/> is greater than or equal to the right <see cref="FiscalUuid"/>.
    /// </summary>
    /// <param name="left">The first <see cref="FiscalUuid"/> to compare.</param>
    /// <param name="right">The second <see cref="FiscalUuid"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(FiscalUuid left, FiscalUuid right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="FiscalUuid"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="FiscalUuid"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid non-empty 36-character fiscal UUID.</exception>
    public static FiscalUuid Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="FiscalUuid"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="FiscalUuid"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid non-empty 36-character fiscal UUID.</exception>
    public static FiscalUuid Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        var res = Create(s);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into a <see cref="FiscalUuid"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="FiscalUuid"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out FiscalUuid result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="FiscalUuid"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="FiscalUuid"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out FiscalUuid result) =>
        TryParse(s.AsSpan(), provider, out result);
}
