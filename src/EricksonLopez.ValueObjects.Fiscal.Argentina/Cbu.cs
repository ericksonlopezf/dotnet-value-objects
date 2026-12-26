// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Text;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.Argentina;

/// <summary>
/// Represents an Argentine CBU (Clave Bancaria Uniforme)
/// standardized by the Central Bank of Argentina (BCRA Comunicación "A" 2622).
/// </summary>
/// <remarks>
/// <para>Structure: exactly 22 ASCII numeric digits divided into two blocks with double Modulo 10 check digits:
/// <list type="bullet">
///   <item><term>Block 1 (8 digits)</term><description>Non-zero Bank Code (3, excluding <c>"000"</c> reserved for <see cref="Cvu"/>), Branch Code (4), Check Digit 1 (1) weighted by <c>[7, 1, 3, 9, 7, 1, 3]</c>.</description></item>
///   <item><term>Block 2 (14 digits)</term><description>Account Identifier (13), Check Digit 2 (1) weighted by <c>[3, 9, 7, 1, 3, 9, 7, 1, 3, 9, 7, 1, 3]</c>.</description></item>
/// </list>
/// </para>
/// </remarks>
[SensitiveData]
[DebuggerDisplay("{ToMaskedString(),nq}")]
[ValueObject]
public readonly record struct Cbu : IValueObject<Cbu>, ISpanParsable<Cbu>, IUtf8SpanParsable<Cbu>, IComparable<Cbu>, IComparable, IFormattable
{
    private const int MaxInputLength = 64;

    private readonly string _value;

    private Cbu(string value) => _value = value;

    internal static Cbu CreateUnchecked(string validatedDigits) => new(validatedDigits);

    /// <summary>
    /// Gets the raw 22-digit CBU string.
    /// </summary>
    public string Value => _value ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this <see cref="Cbu"/> instance was initialized through a factory rather than <c>default(Cbu)</c>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_value);

    /// <summary>
    /// Gets the 3-digit bank code.
    /// </summary>
    public string BankCode => _value is not null && _value.Length >= 3 ? _value[..3] : string.Empty;

    /// <summary>
    /// Gets the 4-digit branch code.
    /// </summary>
    public string BranchCode => _value is not null && _value.Length >= 7 ? _value[3..7] : string.Empty;

    /// <summary>
    /// Gets the 13-digit account identifier.
    /// </summary>
    public string AccountNumber => _value is not null && _value.Length >= 21 ? _value[8..21] : string.Empty;

    /// <summary>
    /// Creates a validated <see cref="Cbu"/> from a 22-digit numeric string.
    /// </summary>
    /// <param name="value">The 22-digit CBU string.</param>
    /// <returns>A <see cref="Result{Cbu}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Cbu> Create(string? value) =>
        value is null
            ? Result<Cbu>.Failure(Error.Validation("Cbu.InvalidLength", "The CBU must contain exactly 22 numeric digits."))
            : Create(value.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="Cbu"/> from a character span.
    /// </summary>
    /// <param name="input">A character span containing the 22-digit CBU digits.</param>
    /// <returns>A <see cref="Result{Cbu}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<Cbu> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxInputLength)
        {
            return Result<Cbu>.Failure(Error.Validation(
                "Cbu.InvalidLength", "The CBU input exceeds the maximum allowed length."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.Length != 22)
        {
            return Result<Cbu>.Failure(Error.Validation(
                "Cbu.InvalidLength", "The CBU must contain exactly 22 numeric digits."));
        }

        foreach (char c in trimmed)
        {
            if (!char.IsAsciiDigit(c))
            {
                return Result<Cbu>.Failure(Error.Validation(
                    "Cbu.InvalidCharacters", "The CBU must only contain ASCII numeric digits."));
            }
        }

        if (trimmed[..3] is "000")
        {
            return Result<Cbu>.Failure(Error.Validation(
                "Cbu.InvalidBankCode", "Bank code '000' is reserved for virtual PSP accounts (CVU) and is invalid for a banking CBU."));
        }

        if (trimmed[8..21] is "0000000000000")
        {
            return Result<Cbu>.Failure(Error.Validation(
                "Cbu.InvalidAccount", "The CBU account identifier cannot consist of all zeros."));
        }

        int dv1 = CalculateBlock1CheckDigit(trimmed[..7]);
        int providedDv1 = trimmed[7] - '0';
        if (dv1 != providedDv1)
        {
            return Result<Cbu>.Failure(Error.Validation(
                "Cbu.InvalidCheckDigit1", "The first check digit of the CBU does not match the BCRA Modulo 10 checksum."));
        }

        int dv2 = CalculateBlock2CheckDigit(trimmed[8..21]);
        int providedDv2 = trimmed[21] - '0';
        if (dv2 != providedDv2)
        {
            return Result<Cbu>.Failure(Error.Validation(
                "Cbu.InvalidCheckDigit2", "The second check digit of the CBU does not match the BCRA Modulo 10 checksum."));
        }

        return Result<Cbu>.Success(new Cbu(trimmed.ToString()));
    }

    /// <summary>
    /// Computes the Modulo 10 check digit for the first 7 digits (Bank + Branch).
    /// </summary>
    /// <param name="digits7">A 7-character span containing the bank and branch ASCII digits.</param>
    /// <returns>The computed check digit (0 to 9).</returns>
    /// <exception cref="ArgumentException"><paramref name="digits7"/> does not contain exactly 7 ASCII digits.</exception>
    public static int CalculateBlock1CheckDigit(ReadOnlySpan<char> digits7)
    {
        if (digits7.Length != 7)
        {
            throw new ArgumentException("Block 1 requires exactly 7 ASCII numeric digits.", nameof(digits7));
        }

        ReadOnlySpan<int> block1Weights = [7, 1, 3, 9, 7, 1, 3];
        int sum = 0;
        for (int i = 0; i < 7; i++)
        {
            char c = digits7[i];
            if (!char.IsAsciiDigit(c))
            {
                throw new ArgumentException("Block 1 must contain only ASCII numeric digits.", nameof(digits7));
            }

            sum += (c - '0') * block1Weights[i];
        }

        int remainder = sum % 10;
        return remainder == 0 ? 0 : 10 - remainder;
    }

    /// <summary>
    /// Computes the Modulo 10 check digit for the middle 13 digits (Account).
    /// </summary>
    /// <param name="digits13">A 13-character span containing the account identifier ASCII digits.</param>
    /// <returns>The computed check digit (0 to 9).</returns>
    /// <exception cref="ArgumentException"><paramref name="digits13"/> does not contain exactly 13 ASCII digits.</exception>
    public static int CalculateBlock2CheckDigit(ReadOnlySpan<char> digits13)
    {
        if (digits13.Length != 13)
        {
            throw new ArgumentException("Block 2 requires exactly 13 ASCII numeric digits.", nameof(digits13));
        }

        ReadOnlySpan<int> block2Weights = [3, 9, 7, 1, 3, 9, 7, 1, 3, 9, 7, 1, 3];
        int sum = 0;
        for (int i = 0; i < 13; i++)
        {
            char c = digits13[i];
            if (!char.IsAsciiDigit(c))
            {
                throw new ArgumentException("Block 2 must contain only ASCII numeric digits.", nameof(digits13));
            }

            sum += (c - '0') * block2Weights[i];
        }

        int remainder = sum % 10;
        return remainder == 0 ? 0 : 10 - remainder;
    }

    /// <summary>
    /// Returns a redacted representation of the CBU leaving only the last 4 characters visible.
    /// </summary>
    /// <returns>The masked CBU string (e.g. <c>"******************4565"</c>), or <see cref="string.Empty"/> when uninitialized.</returns>
    public string ToMaskedString()
    {
        if (!IsInitialized || _value.Length != 22)
        {
            return string.Empty;
        }

        Span<char> masked = stackalloc char[22];
        masked[..18].Fill('*');
        _value.AsSpan(18, 4).CopyTo(masked[18..]);
        return new string(masked);
    }

    /// <inheritdoc/>
    public override string ToString() => Value;

    /// <summary>
    /// Formats the CBU according to the specified format specifier (<c>"G"</c> for raw or <c>"M"</c> for masked).
    /// </summary>
    /// <param name="format">The format specifier (<c>null</c>, <c>""</c>, <c>"G"</c>, <c>"g"</c>, <c>"M"</c>, or <c>"m"</c>).</param>
    /// <param name="formatProvider">An optional format provider (unused).</param>
    /// <returns>The formatted CBU string.</returns>
    /// <exception cref="FormatException"><paramref name="format"/> is not a supported format specifier.</exception>
    public string ToString(string? format, IFormatProvider? formatProvider) =>
        format switch
        {
            null or "" or "G" or "g" => Value,
            "M" or "m" => ToMaskedString(),
            _ => throw new FormatException($"The '{format}' format string is not supported.")
        };

    /// <inheritdoc/>
    public int CompareTo(Cbu other)
    {
        if (!IsInitialized)
        {
            return other.IsInitialized ? -1 : 0;
        }

        if (!other.IsInitialized)
        {
            return 1;
        }

        return string.Compare(_value, other._value, StringComparison.Ordinal);
    }

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="Cbu"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is Cbu other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(Cbu)}.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="Cbu"/> is less than the right <see cref="Cbu"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cbu"/> to compare.</param>
    /// <param name="right">The second <see cref="Cbu"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(Cbu left, Cbu right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="Cbu"/> is less than or equal to the right <see cref="Cbu"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cbu"/> to compare.</param>
    /// <param name="right">The second <see cref="Cbu"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(Cbu left, Cbu right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="Cbu"/> is greater than the right <see cref="Cbu"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cbu"/> to compare.</param>
    /// <param name="right">The second <see cref="Cbu"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(Cbu left, Cbu right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="Cbu"/> is greater than or equal to the right <see cref="Cbu"/>.
    /// </summary>
    /// <param name="left">The first <see cref="Cbu"/> to compare.</param>
    /// <param name="right">The second <see cref="Cbu"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(Cbu left, Cbu right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="Cbu"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Cbu"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is <see langword="null"/> or is not a valid 22-digit Argentine CBU.</exception>
    public static Cbu Parse(string s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res) ? res : throw new FormatException("Invalid CBU value.");

    /// <summary>
    /// Parses a character span into a validated <see cref="Cbu"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Cbu"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 22-digit Argentine CBU.</exception>
    public static Cbu Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res) ? res : throw new FormatException("Invalid CBU value.");

    /// <summary>
    /// Attempts to parse a character span into a <see cref="Cbu"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Cbu"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Cbu result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="Cbu"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Cbu"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out Cbu result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>
    /// Parses a UTF-8 byte span into a validated <see cref="Cbu"/> instance.
    /// </summary>
    /// <param name="utf8Text">The UTF-8 encoded CBU text to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="Cbu"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="utf8Text"/> is not a valid UTF-8 Argentine CBU representation.</exception>
    public static Cbu Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider = null) =>
        TryParse(utf8Text, provider, out var res) ? res : throw new FormatException("Invalid UTF-8 CBU representation.");

    /// <summary>
    /// Attempts to parse a UTF-8 byte span into a <see cref="Cbu"/> instance.
    /// </summary>
    /// <param name="utf8Text">The UTF-8 encoded CBU text to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Cbu"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="utf8Text"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out Cbu result)
    {
        if (utf8Text.Length > MaxInputLength)
        {
            result = default;
            return false;
        }

        Span<char> chars = stackalloc char[MaxInputLength];
        int written = Encoding.UTF8.GetChars(utf8Text, chars);
        return TryParse(chars[..written], provider, out result);
    }
}
