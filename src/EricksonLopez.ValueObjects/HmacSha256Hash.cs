// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Text.RegularExpressions;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents a cryptographically secure 64-character hexadecimal HMAC-SHA256 hash (e.g. for API key signatures or webhook payloads).
/// </summary>
/// <remarks>
/// Must be exactly 64 hexadecimal characters, normalized to lowercase, and compared in constant time.
/// </remarks>
[SensitiveData(mask: "****************************************************************")]
[DebuggerDisplay("{" + nameof(ToString) + "()}")]
public sealed partial record HmacSha256Hash : StringValueObject<HmacSha256Hash>
{
    [GeneratedRegex(@"^[a-f0-9]{64}$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 250)]
    private static partial Regex Hex64Regex();

    /// <inheritdoc/>
    protected override bool IsSensitive => true;

    /// <inheritdoc/>
    protected override string Mask => "****************************************************************";

    private HmacSha256Hash(string value) : base(value, normalizeUnicode: false) { }

    /// <summary>
    /// Creates a new <see cref="HmacSha256Hash"/> instance after validating format and length.
    /// </summary>
    /// <param name="value">The raw HMAC-SHA256 hash hexadecimal string.</param>
    /// <returns>A <see cref="Result{HmacSha256Hash}"/> containing the created instance or a validation error.</returns>
    public static Result<HmacSha256Hash> Create(string? value)
    {
        return StringPipeline.Required(
            value,
            nameof(HmacSha256Hash),
            64,
            64,
            static n => new HmacSha256Hash(n),
            static raw => raw.Trim().ToLowerInvariant(),
            Hex64Regex(),
            "HMAC-SHA256 hash must be exactly 64 hexadecimal characters.");
    }

    /// <inheritdoc/>
    protected override bool ValueEquals(string left, string right) =>
        StringPipeline.FixedTimeEquals(left, right);

    /// <summary>
    /// Compares the current instance with another <see cref="HmacSha256Hash"/> using branchless constant-time ordinal ordering.
    /// </summary>
    /// <param name="other">The other HMAC-SHA256 hash instance to compare against.</param>
    /// <returns>A value indicating the relative order of the digests being compared.</returns>
    public override int CompareTo(HmacSha256Hash? other)
    {
        if (other is null) return 1;
        if (ReferenceEquals(this, other)) return 0;
        return StringPipeline.FixedTimeCompareTo(Value, other.Value);
    }

    /// <inheritdoc/>
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);

    /// <summary>
    /// Hydrates an instance from trusted persistence storage, enforcing canonical lowercase normalization and 64-char hex structure.
    /// </summary>
    /// <param name="value">The valid 64-character hex hash string.</param>
    /// <returns>The hydrated <see cref="HmacSha256Hash"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="value"/> is not a 64-character ASCII hexadecimal digest.</exception>
    internal static HmacSha256Hash Hydrate(string value)
    {
        ArgumentNullException.ThrowIfNull(value, nameof(value));

        string normalized = value.Trim().ToLowerInvariant();
        if (normalized.Length != 64 || !IsLowerAsciiHex64(normalized.AsSpan()))
        {
            throw new ArgumentException("HMAC-SHA256 hash must be exactly 64 hexadecimal characters.", nameof(value));
        }

        return new HmacSha256Hash(normalized);
    }

    private static bool IsLowerAsciiHex64(ReadOnlySpan<char> span)
    {
        for (int i = 0; i < span.Length; i++)
        {
            char c = span[i];
            if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f')))
            {
                return false;
            }
        }

        return true;
    }
}
