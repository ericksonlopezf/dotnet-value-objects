// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using AwesomeAssertions;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Chile.UnitTests;

public sealed class ChileStrykerBoundaryTests
{
    [Fact]
    public void DteTypeCode_NullEmptyDefaultParseAndComparison_KillsRemainingMutants()
    {
        default(DteTypeCode).Name.Should().BeEmpty();
        default(DteTypeCode).Equals(DteTypeCode.ElectronicInvoice).Should().BeFalse();

        var nullRes = DteTypeCode.Create((string?)null);
        nullRes.IsFailure.Should().BeTrue();
        nullRes.Error.Code.Should().Be("DteTypeCode.InvalidFormat");
        nullRes.Error.Description.Should().Be("The DTE code is required.");

        var sepStartRes = DteTypeCode.Create(" - Factura");
        sepStartRes.IsFailure.Should().BeTrue();
        sepStartRes.Error.Code.Should().Be("DteTypeCode.InvalidFormat");

        var wrongDesc = DteTypeCode.Create("33 - Wrong");
        wrongDesc.IsFailure.Should().BeTrue();
        wrongDesc.Error.Code.Should().Be("DteTypeCode.InvalidDescription");
        wrongDesc.Error.Description.Should().Contain("Factura Electrónica");

        Action parseNull = () => _ = DteTypeCode.Parse(null!, CultureInfo.InvariantCulture);
        parseNull.Should().Throw<ArgumentNullException>();

        string bad32 = new string('x', 32);
        string bad33 = new string('x', 33);
        Action parse32 = () => _ = DteTypeCode.Parse(bad32, CultureInfo.InvariantCulture);
        Action parse33 = () => _ = DteTypeCode.Parse(bad33, CultureInfo.InvariantCulture);
        Action parseSpan32 = () => _ = DteTypeCode.Parse(bad32.AsSpan(), CultureInfo.InvariantCulture);
        Action parseSpan33 = () => _ = DteTypeCode.Parse(bad33.AsSpan(), CultureInfo.InvariantCulture);

        parse32.Should().Throw<FormatException>().Which.Message.Should().Be($"Invalid DteTypeCode: '{bad32}'.");
        parse33.Should().Throw<FormatException>().Which.Message.Should().Be("Invalid DteTypeCode.");
        parseSpan32.Should().Throw<FormatException>().Which.Message.Should().Be($"Invalid DteTypeCode: '{bad32}'.");
        parseSpan33.Should().Throw<FormatException>().Which.Message.Should().Be("Invalid DteTypeCode.");

        Action cmpBad = () => _ = ((IComparable)DteTypeCode.ElectronicInvoice).CompareTo("bad");
        cmpBad.Should().Throw<ArgumentException>().Which.Message.Should().Contain("Object must be of type DteTypeCode.");
    }

    [Fact]
    public void TaxRateVat_NullParseExceptionsAndComparison_KillsRemainingMutants()
    {
        var nullRes = TaxRateVat.Create((string?)null);
        nullRes.IsFailure.Should().BeTrue();
        nullRes.Error.Code.Should().Be("TaxRateVat.InvalidFormat");
        nullRes.Error.Description.Should().Be("The VAT rate must be a valid decimal number.");

        var clp = Money.Create(1000m, CurrencyCode.CLP, 0).Value;
        Action uninitRate = () => _ = default(TaxRateVat).CalculateTax(clp);
        Action uninitMoney = () => _ = TaxRateVat.General19.CalculateTax(default);
        uninitRate.Should().Throw<DomainException>().Which.Message.Should().Be("Cannot calculate tax using an uninitialized TaxRateVat.");
        uninitMoney.Should().Throw<DomainException>().Which.Message.Should().Be("Cannot calculate tax on an uninitialized Money value.");

        TaxRateVat.Exempt0.Equals(TaxRateVat.General19).Should().BeFalse();
        default(TaxRateVat).Equals(TaxRateVat.Exempt0).Should().BeFalse();

        Action parseNull = () => _ = TaxRateVat.Parse(null!, CultureInfo.InvariantCulture);
        parseNull.Should().Throw<ArgumentNullException>();

        string bad32 = new string('x', 32);
        string bad33 = new string('x', 33);
        Action parse32 = () => _ = TaxRateVat.Parse(bad32, CultureInfo.InvariantCulture);
        Action parse33 = () => _ = TaxRateVat.Parse(bad33, CultureInfo.InvariantCulture);
        Action parseSpan32 = () => _ = TaxRateVat.Parse(bad32.AsSpan(), CultureInfo.InvariantCulture);
        Action parseSpan33 = () => _ = TaxRateVat.Parse(bad33.AsSpan(), CultureInfo.InvariantCulture);

        parse32.Should().Throw<FormatException>().Which.Message.Should().Be($"Invalid TaxRateVat: '{bad32}'.");
        parse33.Should().Throw<FormatException>().Which.Message.Should().Be("Invalid TaxRateVat.");
        parseSpan32.Should().Throw<FormatException>().Which.Message.Should().Be($"Invalid TaxRateVat: '{bad32}'.");
        parseSpan33.Should().Throw<FormatException>().Which.Message.Should().Be("Invalid TaxRateVat.");

        Action cmpBad = () => _ = ((IComparable)TaxRateVat.General19).CompareTo("bad");
        cmpBad.Should().Throw<ArgumentException>().Which.Message.Should().Contain("Object must be of type TaxRateVat.");
    }

    [Fact]
    public void WithholdingRate_NullParseExceptionsAndComparison_KillsRemainingMutants()
    {
        var nullRes = WithholdingRate.Create((string?)null);
        nullRes.IsFailure.Should().BeTrue();
        nullRes.Error.Code.Should().Be("WithholdingRate.InvalidFormat");
        nullRes.Error.Description.Should().Be("The withholding rate must be a valid decimal number.");

        var clp = Money.Create(1000m, CurrencyCode.CLP, 0).Value;
        var rate = WithholdingRate.Create(10m).Value;
        Action uninitRate = () => _ = default(WithholdingRate).CalculateWithholding(clp);
        Action uninitMoney = () => _ = rate.CalculateWithholding(default);
        uninitRate.Should().Throw<DomainException>().Which.Message.Should().Be("Cannot calculate withholding using an uninitialized WithholdingRate.");
        uninitMoney.Should().Throw<DomainException>().Which.Message.Should().Be("Cannot calculate withholding on an uninitialized Money value.");

        Action parseNull = () => _ = WithholdingRate.Parse(null!, CultureInfo.InvariantCulture);
        parseNull.Should().Throw<ArgumentNullException>();

        string bad32 = new string('x', 32);
        string bad33 = new string('x', 33);
        Action parse32 = () => _ = WithholdingRate.Parse(bad32, CultureInfo.InvariantCulture);
        Action parse33 = () => _ = WithholdingRate.Parse(bad33, CultureInfo.InvariantCulture);
        Action parseSpan32 = () => _ = WithholdingRate.Parse(bad32.AsSpan(), CultureInfo.InvariantCulture);
        Action parseSpan33 = () => _ = WithholdingRate.Parse(bad33.AsSpan(), CultureInfo.InvariantCulture);

        parse32.Should().Throw<FormatException>().Which.Message.Should().Be($"Invalid WithholdingRate: '{bad32}'.");
        parse33.Should().Throw<FormatException>().Which.Message.Should().Be("Invalid WithholdingRate.");
        parseSpan32.Should().Throw<FormatException>().Which.Message.Should().Be($"Invalid WithholdingRate: '{bad32}'.");
        parseSpan33.Should().Throw<FormatException>().Which.Message.Should().Be("Invalid WithholdingRate.");

        Action cmpBad = () => _ = ((IComparable)rate).CompareTo("bad");
        cmpBad.Should().Throw<ArgumentException>().Which.Message.Should().Contain("Object must be of type WithholdingRate.");
    }

    [Fact]
    public void FiscalFolio_NullParseExceptionsAndComparison_KillsRemainingMutants()
    {
        var nullRes = FiscalFolio.Create((string?)null);
        nullRes.IsFailure.Should().BeTrue();
        nullRes.Error.Code.Should().Be("FiscalFolio.InvalidFormat");
        nullRes.Error.Description.Should().Be("The fiscal folio must be a valid integer.");

        FiscalFolio.Create("123a").IsFailure.Should().BeTrue();
        var folio = FiscalFolio.Create(42).Value;

        Action parseNull = () => _ = FiscalFolio.Parse(null!, CultureInfo.InvariantCulture);
        parseNull.Should().Throw<ArgumentNullException>();

        string bad32 = new string('x', 32);
        string bad33 = new string('x', 33);
        Action parse32 = () => _ = FiscalFolio.Parse(bad32, CultureInfo.InvariantCulture);
        Action parse33 = () => _ = FiscalFolio.Parse(bad33, CultureInfo.InvariantCulture);
        Action parseSpan32 = () => _ = FiscalFolio.Parse(bad32.AsSpan(), CultureInfo.InvariantCulture);
        Action parseSpan33 = () => _ = FiscalFolio.Parse(bad33.AsSpan(), CultureInfo.InvariantCulture);

        parse32.Should().Throw<FormatException>().Which.Message.Should().Be($"Invalid FiscalFolio: '{bad32}'.");
        parse33.Should().Throw<FormatException>().Which.Message.Should().Be("Invalid FiscalFolio.");
        parseSpan32.Should().Throw<FormatException>().Which.Message.Should().Be($"Invalid FiscalFolio: '{bad32}'.");
        parseSpan33.Should().Throw<FormatException>().Which.Message.Should().Be("Invalid FiscalFolio.");

        Action cmpBad = () => _ = ((IComparable)folio).CompareTo("bad");
        cmpBad.Should().Throw<ArgumentException>().Which.Message.Should().Contain("Object must be of type FiscalFolio.");
    }

    [Fact]
    public void Rut_NullOutOfRangeMaskingAndComparison_KillsRemainingMutants()
    {
        var nullRes = Rut.Create((string?)null);
        nullRes.IsFailure.Should().BeTrue();
        nullRes.Error.Code.Should().Be("Rut.Required");
        nullRes.Error.Description.Should().Be("The RUT is required.");

        Action outOfRange = () => _ = Rut.CalculateVerificationDigit(0);
        outOfRange.Should().Throw<ArgumentOutOfRangeException>().Which.Message.Should().Contain("The RUT body must be greater than zero.");

        var rut = Rut.Create("76.192.083-9").Value;
        rut.ToMaskedString().Should().Be("******83-9");
        Action badFmt = () => _ = rut.ToString("Z", CultureInfo.InvariantCulture);
        badFmt.Should().Throw<FormatException>().Which.Message.Should().Be("The 'Z' format string is not supported.");

        Action parseNull = () => _ = Rut.Parse((string)null!, CultureInfo.InvariantCulture);
        parseNull.Should().Throw<ArgumentNullException>();

        Action cmpBad = () => _ = ((IComparable)rut).CompareTo("bad");
        cmpBad.Should().Throw<ArgumentException>().Which.Message.Should().Contain("Object must be of type Rut.");
    }

    [Fact]
    public void DocumentReference_WhitespaceReasonAndPartialState_KillsRemainingMutants()
    {
        var folio = FiscalFolio.Create(1).Value;
        var date = new DateOnly(2026, 4, 15);
        var valid = DocumentReference.Create(DteTypeCode.ElectronicInvoice, folio, date, 1, "  test  ").Value;
        valid.IsInitialized.Should().BeTrue();
        valid.Reason.Should().Be("test");
        DocumentReference.Create(DteTypeCode.ElectronicInvoice, folio, date, 2).Value.IsInitialized.Should().BeTrue();
        DocumentReference.Create(DteTypeCode.ElectronicInvoice, folio, date, 3).Value.IsInitialized.Should().BeTrue();
    }
}
