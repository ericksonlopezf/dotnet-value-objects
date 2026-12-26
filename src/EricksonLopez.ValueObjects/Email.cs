// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Net.Mail;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents a validated RFC 5321 email address normalized to lowercase.
/// </summary>
[SensitiveData(mask: "user***@domain.com")]
[DebuggerDisplay("{ToMaskedString(),nq}")]
public readonly record struct Email : IValueObject<Email>, IComparable<Email>, IComparable, IParsable<Email>, ISpanParsable<Email>, IFormattable
{
    private readonly string _value;
    private readonly string _blindIndex;

    /// <summary>
    /// Gets the normalized email address string.
    /// </summary>
    public string Value => _value ?? string.Empty;

    /// <summary>
    /// Gets the deterministic cryptographic blind index (e.g., HMAC-SHA256) associated with the normalized email address for searchable encryption, or an empty string if not computed.
    /// </summary>
    public string BlindIndex => _blindIndex ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this <see cref="Email"/> instance was initialized through a factory rather than <c>default(Email)</c>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_value);

    private Email(string value, string blindIndex = "")
    {
        _value = value;
        _blindIndex = blindIndex ?? string.Empty;
    }

    /// <summary>
    /// Creates a validated <see cref="Email"/> instance and computes its deterministic blind index using the provided hash function.
    /// </summary>
    /// <param name="value">The raw email address string.</param>
    /// <param name="blindIndexFactory">A deterministic hash function (such as HMAC-SHA256) that computes the blind index from the normalized email string.</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the validated email and its blind index, or a validation failure.</returns>
    public static Result<Email> CreateWithBlindIndex(string? value, Func<string, string>? blindIndexFactory)
    {
        if (blindIndexFactory is null)
        {
            return Result<Email>.Failure(Error.Validation(
                "Email.HasherRequired", "A valid SHA-256 blind index factory is required."));
        }

        var res = Create(value);
        if (res.IsFailure)
        {
            return res;
        }

        string blindIndex = blindIndexFactory(res.Value.Value) ?? string.Empty;
        return Result<Email>.Success(new Email(res.Value.Value, blindIndex));
    }

    /// <summary>
    /// Creates a validated <see cref="Email"/> instance from an email address string.
    /// </summary>
    /// <param name="value">The raw email address string.</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the validated email, or a validation failure.</returns>
    public static Result<Email> Create(string? value) =>
        Create(value.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="Email"/> instance from an email address character span.
    /// </summary>
    /// <param name="value">The raw email address character span.</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the validated email, or a validation failure.</returns>
    public static Result<Email> Create(ReadOnlySpan<char> value)
    {
        ReadOnlySpan<char> trimmed = value.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<Email>.Failure(Error.Validation(
                "Email.Required", "Email is required."));
        }

        if (trimmed.Length > 512)
        {
            return Result<Email>.Failure(Error.Validation(
                "Email.TooLong", "Email must be ≤254 characters."));
        }

        if (trimmed.Contains('\r') || trimmed.Contains('\n') || trimmed.Contains('<') || trimmed.Contains('>') ||
            StringPipeline.ContainsUnpairedSurrogate(trimmed))
        {
            return Result<Email>.Failure(Error.Validation(
                "Email.InvalidFormat", "Invalid email format."));
        }

        string rawString = trimmed.ToString().Normalize(System.Text.NormalizationForm.FormC);
        if (rawString.Length > 254)
        {
            return Result<Email>.Failure(Error.Validation(
                "Email.TooLong", "Email must be ≤254 characters."));
        }

        if (StringPipeline.ContainsControlCharacters(rawString.AsSpan()))
        {
            return Result<Email>.Failure(Error.Validation(
                "Email.InvalidFormat", "Invalid email format."));
        }

        ReadOnlySpan<char> normalizedSpan = rawString.AsSpan();
        int atIndex = normalizedSpan.LastIndexOf('@');
        if (atIndex <= 0 || atIndex >= normalizedSpan.Length - 1)
        {
            return Result<Email>.Failure(Error.Validation(
                "Email.InvalidFormat", "Invalid email format."));
        }

        ReadOnlySpan<char> local = normalizedSpan[..atIndex];
        ReadOnlySpan<char> domain = normalizedSpan[(atIndex + 1)..];

        if (local.Length > 64 || domain.Length > 253 ||
            !HasValidLocalPart(local) || !HasValidDomainLabels(domain))
        {
            return Result<Email>.Failure(Error.Validation(
                "Email.InvalidFormat", "Invalid email format."));
        }

        if (!MailAddress.TryCreate(rawString, out var mailAddress) ||
            !string.Equals(mailAddress.Address, rawString, StringComparison.OrdinalIgnoreCase))
        {
            return Result<Email>.Failure(Error.Validation(
                "Email.InvalidFormat", "Invalid email format."));
        }

        return Result<Email>.Success(new Email(rawString.ToLowerInvariant()));
    }

    private static bool HasValidLocalPart(ReadOnlySpan<char> local)
    {
        if (local.IsEmpty)
        {
            return false;
        }

        bool isQuoted = local.Length >= 2 && local[0] == '"' && local[local.Length - 1] == '"';
        if (!isQuoted && (local[0] == '.' || local[local.Length - 1] == '.'))
        {
            return false;
        }

        return local.IndexOf("..".AsSpan(), StringComparison.Ordinal) < 0;
    }

    private static bool HasValidDomainLabels(ReadOnlySpan<char> domain)
    {
        if (domain.IsEmpty || domain[0] == '.' || domain[domain.Length - 1] == '.' ||
            domain.IndexOf("..".AsSpan(), StringComparison.Ordinal) >= 0)
        {
            return false;
        }

        int labelCount = 0;
        int start = 0;
        for (int i = 0; i <= domain.Length; i++)
        {
            if (i == domain.Length || domain[i] == '.')
            {
                int len = i - start;
                if (len is < 1 or > 63 || domain[start] == '-' || domain[i - 1] == '-')
                {
                    return false;
                }

                labelCount++;
                start = i + 1;
            }
        }

        return labelCount >= 2;
    }

    /// <summary>
    /// Gets the local mailbox portion of the email address preceding the <c>@</c> sign.
    /// </summary>
    public string LocalPart => Value is not null && Value.Contains('@') ? Value[..Value.LastIndexOf('@')] : string.Empty;

    /// <summary>
    /// Gets the domain portion of the email address succeeding the <c>@</c> sign.
    /// </summary>
    public string Domain => Value is not null && Value.Contains('@') ? Value[(Value.LastIndexOf('@') + 1)..] : string.Empty;

    /// <summary>
    /// Returns the email address with the local mailbox portion masked for secure diagnostic logging.
    /// </summary>
    /// <returns>The masked email address string.</returns>
    public string Masked()
    {
        if (string.IsNullOrEmpty(Value)) return string.Empty;
        int atIndex = Value.LastIndexOf('@');
        if (atIndex <= 1) return "***" + Value[atIndex..];
        return Value[..1] + "***" + Value[atIndex..];
    }

    /// <summary>
    /// Determines whether this email address is equal to another email address by comparing their canonical normalized values.
    /// </summary>
    /// <param name="other">The other email address to compare against.</param>
    /// <returns><see langword="true"/> if both email addresses have the same canonical value; otherwise, <see langword="false"/>.</returns>
    public bool Equals(Email other) => string.Equals(Value, other.Value, StringComparison.Ordinal);

    /// <inheritdoc/>
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);

    /// <summary>
    /// Compares this email address with another email address using ordinal string comparison.
    /// </summary>
    /// <param name="other">The other email address to compare against.</param>
    /// <returns>A value indicating the relative order of the email addresses being compared.</returns>
    public int CompareTo(Email other) => string.Compare(Value, other.Value, StringComparison.Ordinal);

    /// <inheritdoc/>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not of type <see cref="Email"/>.</exception>
    public int CompareTo(object? obj) =>
        obj is Email other ? CompareTo(other) : throw new ArgumentException("Object is not an Email", nameof(obj));

    /// <summary>
    /// Determines whether the left email address is less than the right email address.
    /// </summary>
    /// <param name="left">The first email address to compare.</param>
    /// <param name="right">The second email address to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(Email left, Email right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left email address is less than or equal to the right email address.
    /// </summary>
    /// <param name="left">The first email address to compare.</param>
    /// <param name="right">The second email address to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(Email left, Email right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left email address is greater than the right email address.
    /// </summary>
    /// <param name="left">The first email address to compare.</param>
    /// <param name="right">The second email address to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(Email left, Email right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left email address is greater than or equal to the right email address.
    /// </summary>
    /// <param name="left">The first email address to compare.</param>
    /// <param name="right">The second email address to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(Email left, Email right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Returns the canonical normalized email address string, ensuring round-trip fidelity with <see cref="Parse(string, IFormatProvider?)"/>.
    /// </summary>
    /// <returns>The canonical normalized email address string, or an empty string if uninitialized.</returns>
    public override string ToString() => Value ?? string.Empty;

    /// <summary>
    /// Formats the email address according to the specified format specifier.
    /// When <paramref name="format"/> is "M" or "m", returns the masked email address per ADR-013.
    /// Otherwise, returns the canonical normalized email address string.
    /// </summary>
    /// <param name="format">The format specifier (e.g., "M" for masked, "G" or null for general canonical).</param>
    /// <param name="formatProvider">An optional format provider.</param>
    /// <returns>The formatted email address string.</returns>
    public string ToString(string? format, IFormatProvider? formatProvider = null)
    {
        if (string.Equals(format, "M", StringComparison.OrdinalIgnoreCase))
        {
            return Masked();
        }

        return Value ?? string.Empty;
    }

    /// <summary>
    /// Returns the email address with the local mailbox portion masked for secure diagnostic logging per ADR-013.
    /// </summary>
    /// <returns>The masked email address string.</returns>
    public string ToMaskedString() => Masked();

    /// <summary>
    /// Parses a string into an <see cref="Email"/>.
    /// </summary>
    /// <param name="s">The string to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <returns>The parsed <see cref="Email"/>.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not in a valid email format.</exception>
    public static Email Parse(string s, IFormatProvider? provider = null)
    {
        var result = Create(s);
        return result.IsSuccess ? result.Value : throw new FormatException(result.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a string into an <see cref="Email"/>.
    /// </summary>
    /// <param name="s">The string to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <param name="result">When this method returns, contains the parsed email if successful; otherwise, default.</param>
    /// <returns><see langword="true"/> if parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out Email result)
    {
        var res = Create(s);
        if (res.IsSuccess)
        {
            result = res.Value;
            return true;
        }

        result = default;
        return false;
    }

    /// <summary>
    /// Parses a span of characters into an <see cref="Email"/>.
    /// </summary>
    /// <param name="s">The span of characters to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <returns>The parsed <see cref="Email"/>.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not in a valid email format.</exception>
    public static Email Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        var result = Create(s);
        return result.IsSuccess ? result.Value : throw new FormatException(result.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a span of characters into an <see cref="Email"/>.
    /// </summary>
    /// <param name="s">The span of characters to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <param name="result">When this method returns, contains the parsed email if successful; otherwise, default.</param>
    /// <returns><see langword="true"/> if parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Email result)
    {
        var res = Create(s);
        if (res.IsSuccess)
        {
            result = res.Value;
            return true;
        }

        result = default;
        return false;
    }
}



