// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Threading;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Represents an immutable Value Object for a DGII e-CF authentication challenge seed token (<c>Semilla</c>).
/// Used in the DGII Web Services authentication handshake flow for digital signature exchange.
/// </summary>
[SensitiveData]
[RegulatoryRule("DO.DGII.ECF.SEC.001")]
[DebuggerDisplay("{ToString(),nq}")]
public sealed record EcfAuthSeed : IValueObject<EcfAuthSeed>
{
    private const int DefaultExpirationMinutes = 5;
    private const int MinimumSeedLength = 8;
    private const int MaximumSeedLength = 2048;
    private static readonly AsyncLocal<TimeProvider?> CustomTimeProvider = new();

    /// <summary>Gets or sets the ambient <see cref="TimeProvider"/> for expiration checks.</summary>
    public static TimeProvider AmbientTimeProvider
    {
        get => CustomTimeProvider.Value ?? TimeProvider.System;
        set => CustomTimeProvider.Value = value;
    }

    /// <summary>Gets the raw cryptographic seed string value.</summary>
    public string SeedValue { get; }

    /// <summary>Gets the raw cryptographic seed string value (equivalent to <see cref="SeedValue"/>).</summary>
    public string Value => SeedValue;

    /// <summary>Gets the RNC of the receiver or issuer requesting or receiving the seed.</summary>
    public string ReceiverRnc { get; }

    /// <summary>Gets the taxpayer RNC associated with this seed (equivalent to <see cref="ReceiverRnc"/>).</summary>
    public string TaxpayerRnc => ReceiverRnc;

    /// <summary>Gets the taxpayer RNC associated with this seed (equivalent to <see cref="ReceiverRnc"/>).</summary>
    public string RNC => ReceiverRnc;

    /// <summary>Gets the generation timestamp (UTC).</summary>
    public DateTimeOffset GeneratedAt { get; }

    /// <summary>Gets the expiration timestamp (UTC).</summary>
    public DateTimeOffset ExpiresAt { get; }

    private EcfAuthSeed(string seedValue, string receiverRnc, DateTimeOffset generatedAt, DateTimeOffset expiresAt)
    {
        SeedValue = seedValue;
        ReceiverRnc = receiverRnc;
        GeneratedAt = generatedAt;
        ExpiresAt = expiresAt;
    }

    /// <summary>Gets a value indicating whether the seed challenge token has expired based on current UTC time.</summary>
    public bool IsExpired => AmbientTimeProvider.GetUtcNow() > ExpiresAt;

    /// <summary>Checks whether the seed is expired as of a specific timestamp.</summary>
    /// <param name="asOf">The timestamp to evaluate.</param>
    /// <returns><see langword="true"/> if the seed is expired as of the specified timestamp; otherwise, <see langword="false"/>.</returns>
    public bool IsExpiredAsOf(DateTimeOffset asOf) => asOf > ExpiresAt;

    /// <summary>Determines whether the seed is expired as of the specified timestamp.</summary>
    /// <param name="asOf">The timestamp to evaluate.</param>
    /// <returns><see langword="true"/> if the seed is expired as of the specified timestamp; otherwise, <see langword="false"/>.</returns>
    public bool IsExpiredAt(DateTimeOffset asOf) => asOf > ExpiresAt;

    /// <summary>Gets the remaining validity time before expiration.</summary>
    public TimeSpan RemainingTime
    {
        get
        {
            DateTimeOffset now = AmbientTimeProvider.GetUtcNow();
            return now >= ExpiresAt ? TimeSpan.Zero : ExpiresAt - now;
        }
    }

    /// <summary>
    /// Creates a validated <see cref="EcfAuthSeed"/> instance.
    /// </summary>
    /// <param name="seedValue">The challenge seed string.</param>
    /// <param name="receiverRnc">The receiver taxpayer identification number.</param>
    /// <param name="generatedAt">The generation timestamp.</param>
    /// <param name="expiresAt">The expiration timestamp.</param>
    /// <returns>A <see cref="Result{EcfAuthSeed}"/> containing the validated seed or an error.</returns>
    public static Result<EcfAuthSeed> Create(
        string? seedValue,
        string? receiverRnc,
        DateTimeOffset generatedAt,
        DateTimeOffset expiresAt)
    {
        if (string.IsNullOrWhiteSpace(seedValue))
        {
            return Result<EcfAuthSeed>.Failure(Error.Validation(
                "EcfAuthSeed.Required", "Seed value is required."));
        }

        if (seedValue.Length > MaximumSeedLength * 2)
        {
            return Result<EcfAuthSeed>.Failure(Error.Validation(
                "EcfAuthSeed.TooLong", $"Seed value cannot exceed {MaximumSeedLength} characters."));
        }

        string cleanSeed = seedValue.Trim();
        if (cleanSeed.Length < MinimumSeedLength)
        {
            return Result<EcfAuthSeed>.Failure(Error.Validation(
                "EcfAuthSeed.TooShort", $"Seed value must contain at least {MinimumSeedLength} characters."));
        }

        if (cleanSeed.Length > MaximumSeedLength)
        {
            return Result<EcfAuthSeed>.Failure(Error.Validation(
                "EcfAuthSeed.TooLong", $"Seed value cannot exceed {MaximumSeedLength} characters."));
        }

        if (ContainsInvalidSeedCharacters(cleanSeed.AsSpan()))
        {
            return Result<EcfAuthSeed>.Failure(Error.Validation(
                "EcfAuthSeed.InvalidCharacters", "Seed value must not contain control characters or unpaired UTF-16 surrogates."));
        }

        if (string.IsNullOrWhiteSpace(receiverRnc))
        {
            return Result<EcfAuthSeed>.Failure(Error.Validation(
                "EcfAuthSeed.RncRequired", "Receiver RNC is required for authentication seed."));
        }

        var rncCheck = RncStruct.Create(receiverRnc);
        if (rncCheck.IsFailure)
        {
            return Result<EcfAuthSeed>.Failure(Error.Validation(
                "EcfAuthSeed.InvalidRnc", "Receiver RNC is not a valid Dominican taxpayer identifier."));
        }

        if (expiresAt <= generatedAt)
        {
            return Result<EcfAuthSeed>.Failure(Error.Validation(
                "EcfAuthSeed.InvalidExpiration", "Expiration timestamp must be greater than generation timestamp."));
        }

        return Result<EcfAuthSeed>.Success(new EcfAuthSeed(cleanSeed, rncCheck.Value.Value, generatedAt, expiresAt));
    }

    /// <summary>
    /// Creates a validated <see cref="EcfAuthSeed"/> instance accepting strongly typed <see cref="Rnc"/>.
    /// </summary>
    /// <param name="seedValue">The challenge seed string.</param>
    /// <param name="taxpayerRnc">The validated taxpayer RNC.</param>
    /// <param name="generatedAt">The generation timestamp.</param>
    /// <param name="expiresAt">The expiration timestamp.</param>
    /// <returns>A <see cref="Result{EcfAuthSeed}"/> containing the validated seed or an error.</returns>
    public static Result<EcfAuthSeed> Create(
        string? seedValue,
        Rnc? taxpayerRnc,
        DateTimeOffset generatedAt,
        DateTimeOffset expiresAt) =>
        Create(seedValue, taxpayerRnc?.Value, generatedAt, expiresAt);

    /// <summary>
    /// Creates a validated seed with standard expiration duration (5 minutes).
    /// </summary>
    /// <param name="seedValue">The challenge seed string.</param>
    /// <param name="taxpayerRnc">The validated taxpayer RNC.</param>
    /// <param name="generatedAt">The generation timestamp.</param>
    /// <param name="expirationMinutes">The expiration window in minutes.</param>
    /// <returns>A <see cref="Result{EcfAuthSeed}"/> containing the validated seed or an error.</returns>
    public static Result<EcfAuthSeed> CreateWithStandardExpiration(
        string? seedValue,
        Rnc? taxpayerRnc,
        DateTimeOffset generatedAt,
        int expirationMinutes = DefaultExpirationMinutes) =>
        Create(seedValue, taxpayerRnc?.Value, generatedAt, generatedAt.AddMinutes(expirationMinutes));

    /// <summary>
    /// Creates a new validated seed with the specified expiration in minutes.
    /// </summary>
    /// <param name="seedValue">The challenge seed string.</param>
    /// <param name="receiverRnc">The receiver taxpayer identification number.</param>
    /// <param name="expirationMinutes">The expiration duration in minutes.</param>
    /// <returns>A new <see cref="EcfAuthSeed"/> instance.</returns>
    /// <exception cref="ArgumentException"><paramref name="seedValue"/>, <paramref name="receiverRnc"/>, or <paramref name="expirationMinutes"/> violates domain invariants.</exception>
    public static EcfAuthSeed CreateWithExpiration(string seedValue, string receiverRnc, int expirationMinutes = DefaultExpirationMinutes)
    {
        DateTimeOffset now = AmbientTimeProvider.GetUtcNow();
        var res = Create(seedValue, receiverRnc, now, now.AddMinutes(expirationMinutes));
        if (res.IsFailure)
        {
            throw new ArgumentException(res.Error.Description, res.Error.Code);
        }

        return res.Value;
    }

    /// <summary>
    /// Reconstitutes a seed from external XML data after validating required invariants.
    /// </summary>
    /// <param name="seedValue">The challenge seed string.</param>
    /// <param name="receiverRnc">The receiver taxpayer identification number.</param>
    /// <param name="generatedAt">The generation timestamp.</param>
    /// <param name="expiresAt">The expiration timestamp.</param>
    /// <returns>A reconstituted <see cref="EcfAuthSeed"/> instance.</returns>
    /// <exception cref="ArgumentException">The seed value, receiver RNC, or timestamp window violates domain invariants.</exception>
    public static EcfAuthSeed FromXml(string seedValue, string receiverRnc, DateTimeOffset generatedAt, DateTimeOffset expiresAt)
    {
        Result<EcfAuthSeed> validated = Create(seedValue, receiverRnc, generatedAt, expiresAt);
        if (validated.IsFailure)
        {
            throw new ArgumentException(validated.Error.Description, validated.Error.Code);
        }

        return validated.Value;
    }

    /// <summary>
    /// Validates that the seed has not expired.
    /// </summary>
    /// <exception cref="InvalidOperationException">The seed has expired.</exception>
    public void ValidateExpiration()
    {
        if (IsExpired)
        {
            throw new InvalidOperationException("SEED_EXPIRED");
        }
    }

    /// <summary>
    /// Generates a cryptographically strong 256-bit challenge seed using <see cref="RandomNumberGenerator"/> for the specified receiver RNC.
    /// </summary>
    /// <param name="receiverRnc">The receiver taxpayer identification number.</param>
    /// <param name="expirationMinutes">The expiration duration in minutes.</param>
    /// <param name="timeProvider">An optional time provider.</param>
    /// <returns>A newly generated <see cref="EcfAuthSeed"/> instance.</returns>
    /// <exception cref="ArgumentException"><paramref name="receiverRnc"/> is null, whitespace, or not a valid Dominican taxpayer identifier.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="expirationMinutes"/> is less than or equal to zero.</exception>
    public static EcfAuthSeed Generate(string receiverRnc, int expirationMinutes = DefaultExpirationMinutes, TimeProvider? timeProvider = null)
    {
        if (string.IsNullOrWhiteSpace(receiverRnc))
        {
            throw new ArgumentException("Receiver RNC is required.", nameof(receiverRnc));
        }

        if (expirationMinutes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(expirationMinutes), "Expiration minutes must be positive.");
        }

        var rncCheck = RncStruct.Create(receiverRnc);
        if (rncCheck.IsFailure)
        {
            throw new ArgumentException("Receiver RNC is not a valid Dominican taxpayer identifier.", nameof(receiverRnc));
        }

        DateTimeOffset now = timeProvider?.GetUtcNow() ?? AmbientTimeProvider.GetUtcNow();
        Span<byte> entropy = stackalloc byte[32];
        RandomNumberGenerator.Fill(entropy);
        string token = Convert.ToHexString(entropy);
        return new EcfAuthSeed(token, rncCheck.Value.Value, now, now.AddMinutes(expirationMinutes));
    }

    /// <summary>Reconstitutes an instance from persistence storage.</summary>
    /// <param name="seedValue">The challenge seed string.</param>
    /// <param name="receiverRnc">The receiver taxpayer identification number.</param>
    /// <param name="generatedAt">The generation timestamp.</param>
    /// <param name="expiresAt">The expiration timestamp.</param>
    /// <returns>A reconstituted <see cref="EcfAuthSeed"/> instance.</returns>
    public static EcfAuthSeed Reconstitute(string seedValue, string receiverRnc, DateTimeOffset generatedAt, DateTimeOffset expiresAt) =>
        new(seedValue ?? string.Empty, receiverRnc?.Trim() ?? string.Empty, generatedAt, expiresAt);

    /// <summary>
    /// Returns a redacted representation of the authentication seed preventing challenge token and full RNC leakage in logs.
    /// </summary>
    /// <returns>The redacted string summary.</returns>
    public override string ToString()
    {
        string maskedRnc = ReceiverRnc.Length <= 4
            ? "****"
            : string.Concat(new string('*', ReceiverRnc.Length - 4), ReceiverRnc.AsSpan(ReceiverRnc.Length - 4));
        return $"EcfAuthSeed[***REDACTED***] RNC:{maskedRnc} Exp:{ExpiresAt:HH:mm:ss}";
    }

    /// <summary>
    /// Determines whether the specified <see cref="EcfAuthSeed"/> is equal to the current instance using constant-time comparison on <see cref="SeedValue"/>.
    /// </summary>
    /// <param name="other">The other seed instance to compare.</param>
    /// <returns><see langword="true"/> if both seeds represent identical challenge tokens, taxpayer RNCs, and timestamps; otherwise, <see langword="false"/>.</returns>
    public bool Equals(EcfAuthSeed? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;

        bool seedMatches = CryptographicOperations.FixedTimeEquals(
            System.Runtime.InteropServices.MemoryMarshal.AsBytes(SeedValue.AsSpan()),
            System.Runtime.InteropServices.MemoryMarshal.AsBytes(other.SeedValue.AsSpan()));

        return seedMatches
            && string.Equals(ReceiverRnc, other.ReceiverRnc, StringComparison.Ordinal)
            && GeneratedAt.Equals(other.GeneratedAt)
            && ExpiresAt.Equals(other.ExpiresAt);
    }

    /// <inheritdoc/>
    public override int GetHashCode() =>
        HashCode.Combine(
            StringComparer.Ordinal.GetHashCode(SeedValue),
            StringComparer.Ordinal.GetHashCode(ReceiverRnc),
            GeneratedAt,
            ExpiresAt);

    private static bool ContainsInvalidSeedCharacters(ReadOnlySpan<char> span)
    {
        for (int i = 0; i < span.Length; i++)
        {
            char c = span[i];
            if (char.IsControl(c))
            {
                return true;
            }

            if (char.IsHighSurrogate(c))
            {
                if (i + 1 >= span.Length || !char.IsLowSurrogate(span[i + 1]))
                {
                    return true;
                }

                i++;
            }
            else if (char.IsLowSurrogate(c))
            {
                return true;
            }
        }

        return false;
    }
}
