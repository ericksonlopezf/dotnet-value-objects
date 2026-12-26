// Copyright © Erickson Lopez. MIT License.
using System;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using AwesomeAssertions;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.UnitTests;

public sealed class DgiiEcfSeedSignerTests
{
    private static X509Certificate2 CreateTestCertificate(
        DateTimeOffset notBefore,
        DateTimeOffset notAfter,
        bool includePrivateKey = true)
    {
        using var rsa = RSA.Create(2048);
        var req = new CertificateRequest(
            "CN=DGII e-CF Test Taxpayer, O=ContosoRetail, C=DO",
            rsa,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);

        using var certWithKey = req.CreateSelfSigned(notBefore, notAfter);
        if (!includePrivateKey)
        {
            return X509CertificateLoader.LoadCertificate(certWithKey.Export(X509ContentType.Cert));
        }

        byte[] pfxBytes = certWithKey.Export(X509ContentType.Pfx, "test-pass");
        return X509CertificateLoader.LoadPkcs12(pfxBytes, "test-pass", X509KeyStorageFlags.Exportable);
    }

    [Fact]
    public void ValidateSigningCertificate_WithValidActiveCertificateAndPrivateKey_ShouldReturnSuccess()
    {
        var now = new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);
        using var cert = CreateTestCertificate(now.AddDays(-10), now.AddDays(355));

        var result = DgiiEcfSeedSigner.ValidateSigningCertificate(cert, now);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void ValidateSigningCertificate_WithExpiredCertificate_ShouldReturnFailure()
    {
        var now = new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);
        using var cert = CreateTestCertificate(now.AddDays(-400), now.AddDays(-1));

        var result = DgiiEcfSeedSigner.ValidateSigningCertificate(cert, now);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DgiiEcfSeedSigner.CertificateExpiredOrNotYetValid");
    }

    [Fact]
    public void ValidateSigningCertificate_WithoutPrivateKey_ShouldReturnFailure()
    {
        var now = new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);
        using var cert = CreateTestCertificate(now.AddDays(-10), now.AddDays(355), includePrivateKey: false);

        var result = DgiiEcfSeedSigner.ValidateSigningCertificate(cert, now);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DgiiEcfSeedSigner.PrivateKeyRequired");
    }

    [Fact]
    public void SignSeed_And_VerifySeedSignature_WithValidEcfAuthSeed_ShouldRoundTripSuccessfully()
    {
        var now = DateTimeOffset.UtcNow;
        using var cert = CreateTestCertificate(now.AddDays(-10), now.AddDays(355));
        var rnc = Rnc.Create("101000015").Value;
        var seed = EcfAuthSeed.Create("f8b4e2a0-91c3-4d5e-8a7b-1234567890ab", rnc, now, now.AddMinutes(5)).Value;

        var signResult = DgiiEcfSeedSigner.SignSeed(seed, cert);

        signResult.IsSuccess.Should().BeTrue();
        var verifyResult = DgiiEcfSeedSigner.VerifySeedSignature(seed.SeedValue, signResult.Value, cert);
        verifyResult.IsSuccess.Should().BeTrue();
        verifyResult.Value.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void SignRawSeed_WithEmptyOrWhitespaceValue_ShouldReturnFailure(string invalidSeed)
    {
        var now = new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);
        using var cert = CreateTestCertificate(now.AddDays(-10), now.AddDays(355));

        var result = DgiiEcfSeedSigner.SignRawSeed(invalidSeed, cert);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DgiiEcfSeedSigner.SeedEmpty");
    }
}
