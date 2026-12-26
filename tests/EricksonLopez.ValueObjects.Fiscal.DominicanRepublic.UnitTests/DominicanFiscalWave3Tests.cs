// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.UnitTests;

public sealed class DominicanFiscalWave3Tests
{
    [Fact]
    public void EcfDocumentReference_EnforcesCode05ExclusivelyForE32()
    {
        var today = new DateOnly(2026, 11, 20);

        var validE32 = EcfDocumentReference.Create("E320000000045", new DateOnly(2026, 11, 10), "5", today);
        validE32.IsSuccess.Should().BeTrue();
        validE32.Value.ModificationCode.Should().Be("05");

        var invalidE31 = EcfDocumentReference.Create("E310000000045", new DateOnly(2026, 11, 10), "05", today);
        invalidE31.IsFailure.Should().BeTrue();
        invalidE31.Error.Code.Should().Be("EcfDocumentReference.Code05RequiresE32");

        var futureDate = EcfDocumentReference.Create("E310000000045", new DateOnly(2026, 11, 25), "01", today);
        futureDate.IsFailure.Should().BeTrue();
        futureDate.Error.Code.Should().Be("EcfDocumentReference.FutureReferenceDate");
    }

    [Fact]
    public void DgiiWithholdingRate_AcceptsStatutoryRatesAndComputesAmounts()
    {
        var r10 = DgiiWithholdingRate.Create(10m, requireStatutoryRate: true);
        r10.IsSuccess.Should().BeTrue();
        r10.Value.Fraction.Should().Be(0.10m);
        r10.Value.ComputeWithholding(1500m).Value.Should().Be(150.00m);

        DgiiWithholdingRate.Create(15m, requireStatutoryRate: true).IsFailure.Should().BeTrue();
        DgiiWithholdingRate.Create(-5m).IsFailure.Should().BeTrue();
    }

    [Fact]
    public void DominicanTaxObligationResolver_ResolvesRegimesAccurately()
    {
        var period = FiscalPeriod.Create(2026, 10).Value;

        DominicanTaxObligationResolver.Resolve(DominicanTaxRegime.Rst, DominicanDeclarationType.Format606, period)
            .Value.Status.Should().Be(TaxObligationStatus.Exempt);

        DominicanTaxObligationResolver.Resolve(DominicanTaxRegime.FreeZone, DominicanDeclarationType.TaxableAssets, period)
            .Value.Status.Should().Be(TaxObligationStatus.Exempt);

        DominicanTaxObligationResolver.Resolve(DominicanTaxRegime.Ordinary, DominicanDeclarationType.It1, period)
            .Value.Status.Should().Be(TaxObligationStatus.Mandatory);
    }

    [Fact]
    public void DgiiPrevalidador_Validates608AndBuildsXorDesPackage()
    {
        string validRnc = "101000013"; // Verify valid RNC via RncStruct if needed
        if (RncStruct.Create(validRnc).IsFailure)
        {
            for (int d = 0; d <= 9; d++)
            {
                string cand = $"10100001{d}";
                if (RncStruct.Create(cand).IsSuccess)
                {
                    validRnc = cand;
                    break;
                }
            }
        }

        string content608 = $"608|{validRnc}|202610|1\nE310000000001|20261015|04";
        var report = DgiiPrevalidador.Validate608(content608, validRnc);

        report.IsSuccess.Should().BeTrue();
        report.Value.IsValid.Should().BeTrue();
        report.Value.ValidatedRowCount.Should().Be(1);

        var des = DgiiPrevalidador.BuildDesPackage($"DGII_F_608_{validRnc}_202610.TXT", content608);
        des.IsSuccess.Should().BeTrue();
        // ZIP magic PK (0x50, 0x4B) XOR 0x05 == (0x55, 0x4E)
        des.Value[0].Should().Be(0x55);
        des.Value[1].Should().Be(0x4E);
    }
}
