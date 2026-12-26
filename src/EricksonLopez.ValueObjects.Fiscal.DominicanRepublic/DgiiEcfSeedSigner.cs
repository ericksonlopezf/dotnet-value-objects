// Copyright © Erickson Lopez. MIT License.
using System;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Signs and verifies DGII e-CF authentication challenge seeds (<c>Semilla</c>)
/// and validates X.509 digital certificates according to Dominican Republic DGII e-CF technical specifications (RSA-SHA256 PKCS#1 v1.5, &gt;= 2048-bit).
/// </summary>
[RegulatoryRule("DO.DGII.ECF.SEC.002")]
public static class DgiiEcfSeedSigner
{
    /// <summary>
    /// Represents the minimum RSA modulus key size in bits mandated for DGII e-CF digital signatures.
    /// </summary>
    public const int MinimumRsaKeySizeBits = 2048;

    /// <summary>
    /// Validates whether an X.509 certificate satisfies DGII requirements for digital signing
    /// (private key presence, RSA key size &gt;= 2048 bits, validity window, and DigitalSignature key usage).
    /// </summary>
    /// <param name="certificate">The X.509 certificate to validate.</param>
    /// <param name="asOf">Optional reference timestamp; defaults to <see cref="EcfAuthSeed.AmbientTimeProvider"/> UTC now.</param>
    /// <returns>A <see cref="Result{T}"/> indicating whether the certificate is valid for signing.</returns>
    public static Result<bool> ValidateSigningCertificate(X509Certificate2? certificate, DateTimeOffset? asOf = null)
    {
        if (certificate is null)
        {
            return Result<bool>.Failure(Error.Validation(
                "DgiiEcfSeedSigner.CertificateRequired",
                "An X.509 certificate is required for DGII digital signature operations."));
        }

        if (!certificate.HasPrivateKey)
        {
            return Result<bool>.Failure(Error.Validation(
                "DgiiEcfSeedSigner.PrivateKeyRequired",
                "The X.509 certificate does not contain a private key."));
        }

        using RSA? rsa = certificate.GetRSAPrivateKey();
        if (rsa is null)
        {
            return Result<bool>.Failure(Error.Validation(
                "DgiiEcfSeedSigner.RsaPrivateKeyUnavailable",
                "Could not extract an RSA private key from the X.509 certificate."));
        }

        if (rsa.KeySize < MinimumRsaKeySizeBits)
        {
            return Result<bool>.Failure(Error.Validation(
                "DgiiEcfSeedSigner.WeakRsaKey",
                $"The X.509 certificate RSA key size ({rsa.KeySize} bits) is below the required {MinimumRsaKeySizeBits}-bit minimum."));
        }

        DateTimeOffset now = asOf ?? EcfAuthSeed.AmbientTimeProvider.GetUtcNow();
        DateTimeOffset notBefore = new DateTimeOffset(certificate.NotBefore.ToUniversalTime(), TimeSpan.Zero);
        DateTimeOffset notAfter = new DateTimeOffset(certificate.NotAfter.ToUniversalTime(), TimeSpan.Zero);

        if (now < notBefore || now > notAfter)
        {
            return Result<bool>.Failure(Error.Validation(
                "DgiiEcfSeedSigner.CertificateExpiredOrNotYetValid",
                "The X.509 certificate is expired or not yet valid for the reference timestamp."));
        }

        foreach (X509Extension ext in certificate.Extensions)
        {
            if (ext is X509KeyUsageExtension keyUsage &&
                !keyUsage.KeyUsages.HasFlag(X509KeyUsageFlags.DigitalSignature))
            {
                return Result<bool>.Failure(Error.Validation(
                    "DgiiEcfSeedSigner.DigitalSignatureKeyUsageMissing",
                    "The X.509 certificate KeyUsage extension does not grant the DigitalSignature flag."));
            }
        }

        return Result<bool>.Success(true);
    }

    /// <summary>
    /// Signs a validated <see cref="EcfAuthSeed"/> using RSA-SHA256 (PKCS#1 v1.5 padding) and returns the Base64-encoded signature.
    /// </summary>
    /// <param name="seed">The authentication challenge seed to sign.</param>
    /// <param name="certificate">The X.509 certificate containing the RSA private key.</param>
    /// <param name="asOf">Optional reference timestamp for expiration and certificate validity verification.</param>
    /// <returns>A <see cref="Result{T}"/> containing the Base64-encoded RSA-SHA256 signature.</returns>
    public static Result<string> SignSeed(EcfAuthSeed? seed, X509Certificate2? certificate, DateTimeOffset? asOf = null)
    {
        if (seed is null)
        {
            return Result<string>.Failure(Error.Validation(
                "DgiiEcfSeedSigner.SeedRequired",
                "The authentication seed instance cannot be null."));
        }

        bool expired = asOf.HasValue ? seed.IsExpiredAsOf(asOf.Value) : seed.IsExpired;
        if (expired)
        {
            return Result<string>.Failure(Error.Validation(
                "DgiiEcfSeedSigner.SeedExpired",
                "Cannot sign an expired DGII authentication seed."));
        }

        return SignRawSeed(seed.SeedValue, certificate, asOf);
    }

    /// <summary>
    /// Signs a raw seed string using RSA-SHA256 (PKCS#1 v1.5 padding) after validating the X.509 signing certificate.
    /// </summary>
    /// <param name="seedValue">The raw seed string to sign.</param>
    /// <param name="certificate">The X.509 certificate containing the RSA private key.</param>
    /// <param name="asOf">Optional reference timestamp for certificate validity verification.</param>
    /// <returns>A <see cref="Result{T}"/> containing the Base64-encoded RSA-SHA256 signature.</returns>
    public static Result<string> SignRawSeed(string? seedValue, X509Certificate2? certificate, DateTimeOffset? asOf = null)
    {
        if (string.IsNullOrWhiteSpace(seedValue))
        {
            return Result<string>.Failure(Error.Validation(
                "DgiiEcfSeedSigner.SeedEmpty",
                "The seed string cannot be null or empty."));
        }

        Result<bool> certCheck = ValidateSigningCertificate(certificate, asOf);
        if (certCheck.IsFailure)
        {
            return Result<string>.Failure(certCheck.Error);
        }

        using RSA? rsa = certificate!.GetRSAPrivateKey();
        if (rsa is null)
        {
            return Result<string>.Failure(Error.Validation(
                "DgiiEcfSeedSigner.RsaPrivateKeyUnavailable",
                "Could not extract an RSA private key from the X.509 certificate."));
        }

        byte[] seedBytes = Encoding.UTF8.GetBytes(seedValue);
        byte[] signedBytes = rsa.SignData(seedBytes, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return Result<string>.Success(Convert.ToBase64String(signedBytes));
    }

    /// <summary>
    /// Verifies a Base64-encoded RSA-SHA256 signature against a raw seed string using the public key of the specified X.509 certificate.
    /// </summary>
    /// <param name="seedValue">The original seed string.</param>
    /// <param name="base64Signature">The Base64-encoded RSA-SHA256 signature.</param>
    /// <param name="certificate">The X.509 certificate containing the RSA public key.</param>
    /// <returns>A <see cref="Result{T}"/> indicating whether the signature is authentic.</returns>
    public static Result<bool> VerifySeedSignature(string? seedValue, string? base64Signature, X509Certificate2? certificate)
    {
        if (string.IsNullOrWhiteSpace(seedValue) || string.IsNullOrWhiteSpace(base64Signature) || certificate is null)
        {
            return Result<bool>.Success(false);
        }

        using RSA? rsa = certificate.GetRSAPublicKey();
        if (rsa is null)
        {
            return Result<bool>.Failure(Error.Validation(
                "DgiiEcfSeedSigner.RsaPublicKeyUnavailable",
                "Could not extract an RSA public key from the X.509 certificate."));
        }

        if (rsa.KeySize < MinimumRsaKeySizeBits)
        {
            return Result<bool>.Failure(Error.Validation(
                "DgiiEcfSeedSigner.WeakRsaKey",
                $"The X.509 certificate RSA key size ({rsa.KeySize} bits) is below the required {MinimumRsaKeySizeBits}-bit minimum."));
        }

        try
        {
            byte[] seedBytes = Encoding.UTF8.GetBytes(seedValue);
            byte[] signatureBytes = Convert.FromBase64String(base64Signature);
            bool valid = rsa.VerifyData(seedBytes, signatureBytes, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            return Result<bool>.Success(valid);
        }
        catch (FormatException)
        {
            return Result<bool>.Success(false);
        }
    }
}
