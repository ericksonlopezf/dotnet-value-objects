// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.Peru;

/// <summary>
/// Represents a Peruvian SPOT Detraction Bank Account Number (Cuenta de Detracciones Banco de la Nación)
/// governed by Decreto Legislativo N° 940 and SUNAT regulations.
/// </summary>
/// <remarks>
/// <para>Validation rule: exactly 11 non-zero ASCII numeric digits starting with the mandatory prefix <c>"00"</c>.</para>
/// </remarks>
[SensitiveData]
[DebuggerDisplay("{ToMaskedString(),nq}")]
[ValueObject]
public readonly record struct DetractionAccount : IValueObject<DetractionAccount>, ISpanParsable<DetractionAccount>, IComparable<DetractionAccount>, IComparable, IFormattable
{
    private const int MaxInputLength = 64;

    private readonly string _accountNumber;

    private DetractionAccount(string accountNumber) => _accountNumber = accountNumber;

    /// <summary>
    /// Gets the 11-digit detraction account string.
    /// </summary>
    public string AccountNumber => _accountNumber ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this <see cref="DetractionAccount"/> instance was initialized through a factory rather than <c>default(DetractionAccount)</c>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_accountNumber);

    /// <summary>
    /// Creates a validated <see cref="DetractionAccount"/> from an 11-digit string.
    /// </summary>
    /// <param name="value">The 11-digit account number string.</param>
    /// <returns>A <see cref="Result{DetractionAccount}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<DetractionAccount> Create(string? value) =>
        value is null
            ? Result<DetractionAccount>.Failure(Error.Validation("DetractionAccount.InvalidLength", "The Banco de la Nacion detraction account must contain exactly 11 digits."))
            : Create(value.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="DetractionAccount"/> from a character span.
    /// </summary>
    /// <param name="input">The character span representation.</param>
    /// <returns>A <see cref="Result{DetractionAccount}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<DetractionAccount> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxInputLength)
        {
            return Result<DetractionAccount>.Failure(Error.Validation(
                "DetractionAccount.InvalidLength", "The detraction account input exceeds the maximum allowed length."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.Length != 11)
        {
            return Result<DetractionAccount>.Failure(Error.Validation(
                "DetractionAccount.InvalidLength", "The Banco de la Nacion detraction account must contain exactly 11 digits."));
        }

        foreach (char c in trimmed)
        {
            if (!char.IsAsciiDigit(c))
            {
                return Result<DetractionAccount>.Failure(Error.Validation(
                    "DetractionAccount.InvalidCharacters", "The detraction account must only contain ASCII numeric digits."));
            }
        }

        if (!trimmed.StartsWith("00", StringComparison.Ordinal))
        {
            return Result<DetractionAccount>.Failure(Error.Validation(
                "DetractionAccount.InvalidPrefix", "The Banco de la Nacion detraction account must start with '00'."));
        }

        if (trimmed is "00000000000")
        {
            return Result<DetractionAccount>.Failure(Error.Validation(
                "DetractionAccount.InvalidAccount", "The Banco de la Nacion detraction account cannot consist of all zeros."));
        }

        return Result<DetractionAccount>.Success(new DetractionAccount(trimmed.ToString()));
    }

    /// <summary>
    /// Returns a PII-redacted representation of the detraction account leaving only the last 4 digits visible.
    /// </summary>
    /// <returns>The masked account string (e.g. <c>"*******3456"</c>), or <see cref="string.Empty"/> when uninitialized.</returns>
    public string ToMaskedString()
    {
        if (!IsInitialized || _accountNumber.Length != 11)
        {
            return string.Empty;
        }

        Span<char> masked = stackalloc char[11];
        masked[..7].Fill('*');
        _accountNumber.AsSpan(7, 4).CopyTo(masked[7..]);
        return new string(masked);
    }

    /// <inheritdoc/>
    public override string ToString() => AccountNumber;

    /// <summary>
    /// Formats the detraction account according to the specified format specifier (<c>"G"</c> for raw or <c>"M"</c> for masked).
    /// </summary>
    /// <param name="format">The format specifier (<c>null</c>, <c>""</c>, <c>"G"</c>, <c>"g"</c>, <c>"M"</c>, or <c>"m"</c>).</param>
    /// <param name="formatProvider">An optional format provider (unused).</param>
    /// <returns>The formatted detraction account string.</returns>
    /// <exception cref="FormatException"><paramref name="format"/> is not a supported format specifier.</exception>
    public string ToString(string? format, IFormatProvider? formatProvider) =>
        format switch
        {
            null or "" or "G" or "g" => AccountNumber,
            "M" or "m" => ToMaskedString(),
            _ => throw new FormatException($"The '{format}' format string is not supported.")
        };

    /// <inheritdoc/>
    public int CompareTo(DetractionAccount other)
    {
        if (!IsInitialized)
        {
            return other.IsInitialized ? -1 : 0;
        }

        if (!other.IsInitialized)
        {
            return 1;
        }

        return string.Compare(_accountNumber, other._accountNumber, StringComparison.Ordinal);
    }

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="DetractionAccount"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is DetractionAccount other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(DetractionAccount)}.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="DetractionAccount"/> is less than the right <see cref="DetractionAccount"/>.
    /// </summary>
    /// <param name="left">The first <see cref="DetractionAccount"/> to compare.</param>
    /// <param name="right">The second <see cref="DetractionAccount"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(DetractionAccount left, DetractionAccount right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="DetractionAccount"/> is less than or equal to the right <see cref="DetractionAccount"/>.
    /// </summary>
    /// <param name="left">The first <see cref="DetractionAccount"/> to compare.</param>
    /// <param name="right">The second <see cref="DetractionAccount"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(DetractionAccount left, DetractionAccount right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="DetractionAccount"/> is greater than the right <see cref="DetractionAccount"/>.
    /// </summary>
    /// <param name="left">The first <see cref="DetractionAccount"/> to compare.</param>
    /// <param name="right">The second <see cref="DetractionAccount"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(DetractionAccount left, DetractionAccount right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="DetractionAccount"/> is greater than or equal to the right <see cref="DetractionAccount"/>.
    /// </summary>
    /// <param name="left">The first <see cref="DetractionAccount"/> to compare.</param>
    /// <param name="right">The second <see cref="DetractionAccount"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(DetractionAccount left, DetractionAccount right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="DetractionAccount"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="DetractionAccount"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 11-digit Banco de la Nación detraction account.</exception>
    public static DetractionAccount Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return TryParse(s.AsSpan(), provider, out var res) ? res : throw new FormatException("Invalid DetractionAccount value.");
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="DetractionAccount"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="DetractionAccount"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 11-digit Banco de la Nación detraction account.</exception>
    public static DetractionAccount Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res) ? res : throw new FormatException("Invalid DetractionAccount value.");

    /// <summary>
    /// Attempts to parse a character span into a <see cref="DetractionAccount"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="DetractionAccount"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out DetractionAccount result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="DetractionAccount"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="DetractionAccount"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out DetractionAccount result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }
}
