// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents a cryptographically hashed password (Argon2, BCrypt, scrypt, PBKDF2, ASP.NET Core Identity, etc.).
/// Guarantees that raw plaintext passwords are never stored or logged in domain aggregates,
/// and enforces constant-time equality comparison against timing side-channel attacks.
/// </summary>
[SensitiveData(mask: "***HASHED***")]
[DebuggerDisplay("{ToString(),nq}")]
public sealed record PasswordHash : StringValueObject<PasswordHash>
{
    private const int MinLength = 20;
    private const int MaxLength = 512;
    private const int PreAllocationCeiling = 1024;

    /// <inheritdoc/>
    protected override bool IsSensitive => true;

    /// <inheritdoc/>
    protected override string Mask => "***HASHED***";

    private PasswordHash(string value) : base(value, normalizeUnicode: false) { }

    /// <summary>
    /// Creates a new <see cref="PasswordHash"/> instance after validating printable ASCII KDF structure and length.
    /// </summary>
    /// <param name="value">The raw password hash string.</param>
    /// <returns>A <see cref="Result{PasswordHash}"/> containing the created instance or a validation error.</returns>
    public static Result<PasswordHash> Create(string? value)
    {
        if (value is null || string.IsNullOrWhiteSpace(value))
        {
            return Result<PasswordHash>.Failure(Error.Validation(
                "PasswordHash.Required", "PasswordHash is required."));
        }

        if (value.Length > PreAllocationCeiling)
        {
            return Result<PasswordHash>.Failure(Error.Validation(
                "PasswordHash.TooLong", "PasswordHash must contain at most 512 characters."));
        }

        if (StringPipeline.ContainsUnpairedSurrogate(value.AsSpan()))
        {
            return Result<PasswordHash>.Failure(Error.Validation(
                "PasswordHash.ControlCharacters", "Password hash must contain only printable ASCII characters."));
        }

        ReadOnlySpan<char> trimmedSpan = value.AsSpan().Trim();
        if (trimmedSpan.Length < MinLength)
        {
            return Result<PasswordHash>.Failure(Error.Validation(
                "PasswordHash.TooShort", "PasswordHash must contain at least 20 characters."));
        }

        if (trimmedSpan.Length > MaxLength)
        {
            return Result<PasswordHash>.Failure(Error.Validation(
                "PasswordHash.TooLong", "PasswordHash must contain at most 512 characters."));
        }

        for (int i = 0; i < trimmedSpan.Length; i++)
        {
            char c = trimmedSpan[i];
            if (char.IsWhiteSpace(c))
            {
                return Result<PasswordHash>.Failure(Error.Validation(
                    "PasswordHash.ContainsWhitespace", "Password hash cannot contain whitespace."));
            }

            if (char.IsControl(c) || c is < '!' or > '~')
            {
                return Result<PasswordHash>.Failure(Error.Validation(
                    "PasswordHash.ControlCharacters", "Password hash must contain only printable ASCII characters."));
            }
        }

        if (!IsRecognizedKdfFormat(trimmedSpan))
        {
            return Result<PasswordHash>.Failure(Error.Validation(
                "PasswordHash.InvalidFormat",
                "Value does not match a recognized KDF password hash format (Argon2, BCrypt, scrypt, PBKDF2, crypt, or ASP.NET Core Identity)."));
        }

        return Result<PasswordHash>.Success(new PasswordHash(trimmedSpan.ToString()));
    }

    /// <inheritdoc/>
    protected override bool ValueEquals(string left, string right) =>
        StringPipeline.FixedTimeEquals(left, right);

    /// <summary>
    /// Compares the current instance with another <see cref="PasswordHash"/> using branchless constant-time ordinal ordering.
    /// </summary>
    /// <param name="other">The other password hash instance to compare against.</param>
    /// <returns>A value indicating the relative order of the instances being compared.</returns>
    public override int CompareTo(PasswordHash? other)
    {
        if (other is null) return 1;
        if (ReferenceEquals(this, other)) return 0;
        return StringPipeline.FixedTimeCompareTo(Value, other.Value);
    }

    /// <inheritdoc/>
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);

    private static bool IsRecognizedKdfFormat(ReadOnlySpan<char> v)
    {
        return v.StartsWith("$argon2id$".AsSpan(), StringComparison.Ordinal) ||
               v.StartsWith("$argon2i$".AsSpan(), StringComparison.Ordinal) ||
               v.StartsWith("$argon2d$".AsSpan(), StringComparison.Ordinal) ||
               v.StartsWith("$2a$".AsSpan(), StringComparison.Ordinal) ||
               v.StartsWith("$2b$".AsSpan(), StringComparison.Ordinal) ||
               v.StartsWith("$2x$".AsSpan(), StringComparison.Ordinal) ||
               v.StartsWith("$2y$".AsSpan(), StringComparison.Ordinal) ||
               v.StartsWith("$scrypt$".AsSpan(), StringComparison.Ordinal) ||
               v.StartsWith("$pbkdf2".AsSpan(), StringComparison.Ordinal) ||
               v.StartsWith("PBKDF2".AsSpan(), StringComparison.Ordinal) ||
               v.StartsWith("AQAAAA".AsSpan(), StringComparison.Ordinal) ||
               v.StartsWith("$5$".AsSpan(), StringComparison.Ordinal) ||
               v.StartsWith("$6$".AsSpan(), StringComparison.Ordinal) ||
               v.StartsWith("$sha1$".AsSpan(), StringComparison.Ordinal);
    }
}
