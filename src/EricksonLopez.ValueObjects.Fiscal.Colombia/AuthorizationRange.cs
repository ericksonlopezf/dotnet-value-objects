// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.Colombia;

/// <summary>
/// Represents an immutable numbering authorization range granted by the DIAN for electronic invoicing.
/// </summary>
/// <remarks>
/// <para>Validation rules:
/// <list type="bullet">
///   <item><description><see cref="From"/> must be strictly greater than zero.</description></item>
///   <item><description><see cref="To"/> must be greater than or equal to <see cref="From"/>.</description></item>
/// </list>
/// </para>
/// </remarks>
[ValueObject]
public readonly record struct AuthorizationRange : IValueObject<AuthorizationRange>, ISpanParsable<AuthorizationRange>, IComparable<AuthorizationRange>, IComparable
{
    private const int MaxRawInputLength = 128;

    /// <summary>Gets the starting sequence number of the authorized range.</summary>
    public long From { get; }

    /// <summary>Gets the ending sequence number of the authorized range.</summary>
    public long To { get; }

    /// <summary>
    /// Gets a value indicating whether this <see cref="AuthorizationRange"/> instance was initialized through a factory rather than <c>default(AuthorizationRange)</c>.
    /// </summary>
    public bool IsInitialized => From > 0L;

    private AuthorizationRange(long from, long to)
    {
        From = from;
        To = to;
    }

    /// <summary>
    /// Creates a validated <see cref="AuthorizationRange"/> instance.
    /// </summary>
    /// <param name="from">The starting authorized sequence number.</param>
    /// <param name="to">The ending authorized sequence number.</param>
    /// <returns>A <see cref="Result{AuthorizationRange}"/> containing the validated instance or a validation error.</returns>
    public static Result<AuthorizationRange> Create(long from, long to)
    {
        if (from <= 0)
        {
            return Result<AuthorizationRange>.Failure(Error.Validation(
                "AuthorizationRange.InvalidFrom", "The initial range sequence number must be greater than zero."));
        }

        if (to < from)
        {
            return Result<AuthorizationRange>.Failure(Error.Validation(
                "AuthorizationRange.InvalidTo", "The end range sequence number cannot be less than the starting sequence number."));
        }

        return Result<AuthorizationRange>.Success(new AuthorizationRange(from, to));
    }

    /// <summary>
    /// Creates a validated <see cref="AuthorizationRange"/> from a character span representation like <c>"[1..100]"</c> or <c>"1..100"</c>.
    /// </summary>
    /// <param name="input">The span representation of the authorization range.</param>
    /// <returns>A <see cref="Result{AuthorizationRange}"/> containing the validated instance or a validation error.</returns>
    public static Result<AuthorizationRange> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxRawInputLength)
        {
            return Result<AuthorizationRange>.Failure(Error.Validation(
                "AuthorizationRange.InvalidFormat", "Authorization range input exceeds the maximum allowed length."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<AuthorizationRange>.Failure(Error.Validation(
                "AuthorizationRange.Required", "Authorization range is required."));
        }

        if (trimmed.Length >= 2 && trimmed[0] == '[' && trimmed[^1] == ']')
        {
            trimmed = trimmed[1..^1].Trim();
        }

        int dotDotIndex = trimmed.IndexOf("..");
        if (dotDotIndex == -1)
        {
            return Result<AuthorizationRange>.Failure(Error.Validation(
                "AuthorizationRange.InvalidFormat", "Authorization range must be in '[From..To]' format."));
        }

        ReadOnlySpan<char> fromSpan = trimmed[..dotDotIndex].Trim();
        ReadOnlySpan<char> toSpan = trimmed[(dotDotIndex + 2)..].Trim();

        if (!long.TryParse(fromSpan, NumberStyles.None, CultureInfo.InvariantCulture, out long from) ||
            !long.TryParse(toSpan, NumberStyles.None, CultureInfo.InvariantCulture, out long to))
        {
            return Result<AuthorizationRange>.Failure(Error.Validation(
                "AuthorizationRange.InvalidFormat", "Range bounds must be valid unsigned ASCII integers."));
        }

        return Create(from, to);
    }

    /// <summary>
    /// Creates a validated <see cref="AuthorizationRange"/> from a string representation like <c>"[1..100]"</c> or <c>"1..100"</c>.
    /// </summary>
    /// <param name="input">The string representation of the authorization range.</param>
    /// <returns>A <see cref="Result{AuthorizationRange}"/> containing the validated instance or a validation error.</returns>
    public static Result<AuthorizationRange> Create(string? input) =>
        Create(input.AsSpan());

    /// <summary>
    /// Determines whether a specific invoice sequence number is within this authorized range.
    /// </summary>
    /// <param name="sequenceNumber">The invoice sequence number to check.</param>
    /// <returns><see langword="true"/> if this range is initialized and the sequence number is within the authorized bounds; otherwise, <see langword="false"/>.</returns>
    public bool Contains(long sequenceNumber) => IsInitialized && sequenceNumber >= From && sequenceNumber <= To;

    /// <summary>
    /// Gets the total capacity of sequences in this range, or <c>0</c> when uninitialized.
    /// </summary>
    public long TotalCount => IsInitialized ? To - From + 1 : 0L;

    /// <inheritdoc/>
    public override string ToString() => IsInitialized
        ? $"[{From.ToString(CultureInfo.InvariantCulture)}..{To.ToString(CultureInfo.InvariantCulture)}]"
        : string.Empty;

    /// <inheritdoc/>
    public int CompareTo(AuthorizationRange other)
    {
        int fromComp = From.CompareTo(other.From);
        return fromComp != 0 ? fromComp : To.CompareTo(other.To);
    }

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not of type <see cref="AuthorizationRange"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is AuthorizationRange other
            ? CompareTo(other)
            : throw new ArgumentException("Object must be of type AuthorizationRange.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="AuthorizationRange"/> is less than the right <see cref="AuthorizationRange"/>.
    /// </summary>
    /// <param name="left">The first <see cref="AuthorizationRange"/> to compare.</param>
    /// <param name="right">The second <see cref="AuthorizationRange"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(AuthorizationRange left, AuthorizationRange right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="AuthorizationRange"/> is less than or equal to the right <see cref="AuthorizationRange"/>.
    /// </summary>
    /// <param name="left">The first <see cref="AuthorizationRange"/> to compare.</param>
    /// <param name="right">The second <see cref="AuthorizationRange"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(AuthorizationRange left, AuthorizationRange right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="AuthorizationRange"/> is greater than the right <see cref="AuthorizationRange"/>.
    /// </summary>
    /// <param name="left">The first <see cref="AuthorizationRange"/> to compare.</param>
    /// <param name="right">The second <see cref="AuthorizationRange"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(AuthorizationRange left, AuthorizationRange right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="AuthorizationRange"/> is greater than or equal to the right <see cref="AuthorizationRange"/>.
    /// </summary>
    /// <param name="left">The first <see cref="AuthorizationRange"/> to compare.</param>
    /// <param name="right">The second <see cref="AuthorizationRange"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(AuthorizationRange left, AuthorizationRange right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="AuthorizationRange"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="AuthorizationRange"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid DIAN authorization range.</exception>
    public static AuthorizationRange Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="AuthorizationRange"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="AuthorizationRange"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid DIAN authorization range.</exception>
    public static AuthorizationRange Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        var res = Create(s);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into an <see cref="AuthorizationRange"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="AuthorizationRange"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out AuthorizationRange result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into an <see cref="AuthorizationRange"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="AuthorizationRange"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out AuthorizationRange result) =>
        TryParse(s.AsSpan(), provider, out result);
}
