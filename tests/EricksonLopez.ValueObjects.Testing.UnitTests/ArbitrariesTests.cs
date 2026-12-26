// Copyright © Erickson Lopez. MIT License.
using AwesomeAssertions;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;
using EricksonLopez.ValueObjects.Testing.Arbitraries;
using FsCheck;
using FsCheck.Fluent;
using Xunit;

namespace EricksonLopez.ValueObjects.Testing.UnitTests;

/// <summary>
/// Property-based FsCheck integration tests verifying <c>Prop.ForAll</c> execution over <c>EricksonLopez.ValueObjects.Testing</c> Arbitraries.
/// </summary>
public sealed class ArbitrariesTests
{
    [Fact]
    public void CedulaArbitrary_PropForAll_ValidAndInvalid_HoldAcrossQuickConfig()
    {
        Prop.ForAll(CedulaArbitrary.GenerateValid(), static raw =>
        {
            var cedulaRes = Cedula.Create(raw);
            var rncRes = Rnc.Create(raw);
            return cedulaRes.IsSuccess && rncRes.IsSuccess && rncRes.Value.IsCedula;
        }).Check(Config.QuickThrowOnFailure.WithMaxTest(60));

        Prop.ForAll(CedulaArbitrary.GenerateInvalid(), static raw =>
            Cedula.Create(raw).IsFailure && !CedulaChecksum.ValidateCedula(raw))
            .Check(Config.QuickThrowOnFailure.WithMaxTest(60));
    }

    [Fact]
    public void RncArbitrary_And_TaxIdArbitrary_PropForAll_ValidAndInvalid_HoldAcrossQuickConfig()
    {
        Prop.ForAll(RncArbitrary.GenerateValid(), static raw =>
        {
            var rncRes = Rnc.Create(raw);
            var rncStructRes = RncStruct.Create(raw);
            return rncRes.IsSuccess && rncRes.Value.IsRnc && rncStructRes.IsSuccess;
        }).Check(Config.QuickThrowOnFailure.WithMaxTest(60));

        Prop.ForAll(RncArbitrary.GenerateInvalid(), static raw =>
            Rnc.Create(raw).IsFailure && !DgiiChecksum.ValidateRnc(raw))
            .Check(Config.QuickThrowOnFailure.WithMaxTest(60));

        Prop.ForAll(TaxIdArbitrary.GenerateValid(), static raw => TaxpayerId.Create(raw).IsSuccess)
            .Check(Config.QuickThrowOnFailure.WithMaxTest(60));

        Prop.ForAll(TaxIdArbitrary.GenerateInvalid(), static raw => TaxpayerId.Create(raw).IsFailure)
            .Check(Config.QuickThrowOnFailure.WithMaxTest(60));
    }

    [Fact]
    public void MoneyArbitrary_And_PercentageArbitrary_PropForAll_PreserveInvariants()
    {
        Prop.ForAll(MoneyArbitrary.GenerateMultiCurrency(), static m =>
        {
            Money[] alloc = m.Allocate(1, 1, 1);
            return m.IsInitialized && alloc.Length == 3 &&
                   (alloc[0].Amount + alloc[1].Amount + alloc[2].Amount == m.Amount);
        }).Check(Config.QuickThrowOnFailure.WithMaxTest(60));

        Prop.ForAll(PercentageArbitrary.Generate(), static p =>
            p.IsInitialized && p.Value >= 0m && p.Value <= 100m)
            .Check(Config.QuickThrowOnFailure.WithMaxTest(60));
    }
}
