// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;
using EricksonLopez.ValueObjects.UnitTests;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.UnitTests;

public sealed class EcfTypeTests
{
    [Fact]
    public void EcfType_Properties_AreAccurate()
    {
        // 31
        EcfType.ElectronicCreditFiscal.Code.Should().Be("31");
        EcfType.ElectronicCreditFiscal.Name.Should().Be("Factura de Crédito Fiscal Electrónica");
        EcfType.ElectronicCreditFiscal.Description.Should().Be("Electronic invoice (e-CF) used to support costs, expenses and ITBIS tax credit.");
        EcfType.ElectronicCreditFiscal.TaxCreditEligible.Should().BeTrue();
        EcfType.ElectronicCreditFiscal.RequiresBuyerTaxpayerId.Should().BeTrue();

        // 32
        EcfType.ElectronicConsumer.Code.Should().Be("32");
        EcfType.ElectronicConsumer.Name.Should().Be("Factura de Consumo Electrónica");
        EcfType.ElectronicConsumer.Description.Should().Be("Electronic invoice (e-CF) issued for final consumers.");
        EcfType.ElectronicConsumer.TaxCreditEligible.Should().BeFalse();
        EcfType.ElectronicConsumer.RequiresBuyerTaxpayerId.Should().BeFalse();

        // 33
        EcfType.ElectronicDebitNote.Code.Should().Be("33");
        EcfType.ElectronicDebitNote.Name.Should().Be("Nota de Débito Electrónica");
        EcfType.ElectronicDebitNote.Description.Should().Be("Electronic debit note used to increase the value of previously issued documents.");
        EcfType.ElectronicDebitNote.TaxCreditEligible.Should().BeTrue();
        EcfType.ElectronicDebitNote.RequiresBuyerTaxpayerId.Should().BeTrue();

        // 34
        EcfType.ElectronicCreditNote.Code.Should().Be("34");
        EcfType.ElectronicCreditNote.Name.Should().Be("Nota de Crédito Electrónica");
        EcfType.ElectronicCreditNote.Description.Should().Be("Electronic credit note used to cancel or decrease the value of previously issued documents.");
        EcfType.ElectronicCreditNote.TaxCreditEligible.Should().BeTrue();
        EcfType.ElectronicCreditNote.RequiresBuyerTaxpayerId.Should().BeTrue();

        // 41
        EcfType.ElectronicPurchases.Code.Should().Be("41");
        EcfType.ElectronicPurchases.Name.Should().Be("Compras Electrónico");
        EcfType.ElectronicPurchases.Description.Should().Be("Electronic invoice issued by the buyer for informal suppliers.");
        EcfType.ElectronicPurchases.TaxCreditEligible.Should().BeTrue();
        EcfType.ElectronicPurchases.RequiresBuyerTaxpayerId.Should().BeFalse();

        // 43
        EcfType.ElectronicMinorExpenses.Code.Should().Be("43");
        EcfType.ElectronicMinorExpenses.Name.Should().Be("Gastos Menores Electrónico");
        EcfType.ElectronicMinorExpenses.Description.Should().Be("Electronic invoice issued for minor and petty cash expenses.");
        EcfType.ElectronicMinorExpenses.TaxCreditEligible.Should().BeTrue();
        EcfType.ElectronicMinorExpenses.RequiresBuyerTaxpayerId.Should().BeFalse();

        // 44
        EcfType.ElectronicSpecialRegimes.Code.Should().Be("44");
        EcfType.ElectronicSpecialRegimes.Name.Should().Be("Regímenes Especiales Electrónico");
        EcfType.ElectronicSpecialRegimes.Description.Should().Be("Electronic invoice issued to entities under tax exemption special regimes.");
        EcfType.ElectronicSpecialRegimes.TaxCreditEligible.Should().BeTrue();
        EcfType.ElectronicSpecialRegimes.RequiresBuyerTaxpayerId.Should().BeTrue();

        // 45
        EcfType.ElectronicGovernmental.Code.Should().Be("45");
        EcfType.ElectronicGovernmental.Name.Should().Be("Gubernamental Electrónico");
        EcfType.ElectronicGovernmental.Description.Should().Be("Electronic invoice issued to government institutions of the Dominican state.");
        EcfType.ElectronicGovernmental.TaxCreditEligible.Should().BeTrue();
        EcfType.ElectronicGovernmental.RequiresBuyerTaxpayerId.Should().BeTrue();

        // 46
        EcfType.ElectronicExports.Code.Should().Be("46");
        EcfType.ElectronicExports.Name.Should().Be("Exportaciones Electrónico");
        EcfType.ElectronicExports.Description.Should().Be("Electronic invoice issued for export sales exempt from ITBIS.");
        EcfType.ElectronicExports.TaxCreditEligible.Should().BeFalse();
        EcfType.ElectronicExports.RequiresBuyerTaxpayerId.Should().BeFalse();

        // 47
        EcfType.ElectronicForeignPayments.Code.Should().Be("47");
        EcfType.ElectronicForeignPayments.Name.Should().Be("Pagos al Exterior Electrónico");
        EcfType.ElectronicForeignPayments.Description.Should().Be("Electronic invoice issued for payments to foreign service providers subject to ISR withholding.");
        EcfType.ElectronicForeignPayments.TaxCreditEligible.Should().BeTrue();
        EcfType.ElectronicForeignPayments.RequiresBuyerTaxpayerId.Should().BeFalse();
    }

    [Fact]
    public void Create_KnownCodes_ReturnInstances()
    {
        EcfType.Create("31").Value.Should().Be(EcfType.ElectronicCreditFiscal);
        EcfType.Create("32").Value.Should().Be(EcfType.ElectronicConsumer);
        EcfType.Create("33").Value.Should().Be(EcfType.ElectronicDebitNote);
        EcfType.Create("34").Value.Should().Be(EcfType.ElectronicCreditNote);
        EcfType.Create("41").Value.Should().Be(EcfType.ElectronicPurchases);
        EcfType.Create("43").Value.Should().Be(EcfType.ElectronicMinorExpenses);
        EcfType.Create("44").Value.Should().Be(EcfType.ElectronicSpecialRegimes);
        EcfType.Create("45").Value.Should().Be(EcfType.ElectronicGovernmental);
        EcfType.Create("46").Value.Should().Be(EcfType.ElectronicExports);
        EcfType.Create("47").Value.Should().Be(EcfType.ElectronicForeignPayments);

        EcfType.ElectronicCreditFiscal.Name.Should().Be("Factura de Crédito Fiscal Electrónica");
        EcfType.ElectronicCreditFiscal.Description.Should().Contain("ITBIS tax credit");
        EcfType.ElectronicCreditFiscal.ToString().Should().Be("31");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_NullOrWhitespace_ReturnsRequiredError(string? invalid)
    {
        var result = EcfType.Create(invalid);
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("EcfType.Required");
    }

    [Fact]
    public void Create_UnknownCode_ReturnsInvalidError()
    {
        var result = EcfType.Create("99");
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("EcfType.Invalid");
        result.Error.Description.Should().Be("Unknown e-CF Type code '99'. Valid e-CF types are: 31, 32, 33, 34, 41, 43, 44, 45, 46, 47.");
    }


    [Fact]
    public void EcfType_ComparisonsAndOperators_Exhaustive()
    {
        var a = EcfType.ElectronicCreditFiscal; // "31"
        var aCopy = EcfType.Create("31").Value;
        var b = EcfType.ElectronicConsumer;     // "32"

        a.ShouldSatisfyEqualityContract(aCopy, b, (x, y) => x == y, (x, y) => x != y);
        a.ShouldSatisfyComparisonContract(aCopy, b,
            (x, y) => x < y,
            (x, y) => x <= y,
            (x, y) => x > y,
            (x, y) => x >= y);

        a.CompareTo((object)aCopy).Should().Be(0);

        Action invalidObj = () => a.CompareTo("not-an-ecftype");
        invalidObj.Should().Throw<ArgumentException>()
            .WithMessage("*Object is not an EcfType*");
    }

    [Fact]
    public void Parse_And_TryParse_SucceedsAndFailsCorrectly()
    {
        var p1 = EcfType.Parse("31", System.Globalization.CultureInfo.InvariantCulture);
        p1.Code.Should().Be("31");

        var p2 = EcfType.Parse("31".AsSpan(), System.Globalization.CultureInfo.InvariantCulture);
        p2.Code.Should().Be("31");

        EcfType.TryParse("31", null, out var try1).Should().BeTrue();
        try1.Code.Should().Be("31");

        EcfType.TryParse("31".AsSpan(), null, out var try2).Should().BeTrue();
        try2.Code.Should().Be("31");

        Action act1 = () => EcfType.Parse("invalid", System.Globalization.CultureInfo.InvariantCulture);
        act1.Should().Throw<FormatException>();

        Action act2 = () => EcfType.Parse("invalid".AsSpan(), System.Globalization.CultureInfo.InvariantCulture);
        act2.Should().Throw<FormatException>();

        EcfType.TryParse("invalid", null, out var fail1).Should().BeFalse();
        fail1.Should().Be(default(EcfType));

        EcfType.TryParse((string?)null, null, out var failNull).Should().BeFalse();
        failNull.Should().Be(default(EcfType));

        EcfType.TryParse("invalid".AsSpan(), null, out var fail2).Should().BeFalse();
        fail2.Should().Be(default(EcfType));
    }

    [Fact]
    public void DefaultState_ToStringAndIsInitialized()
    {
        default(EcfType).ToString().Should().Be(string.Empty);
        default(EcfType).IsInitialized.Should().BeFalse();
        EcfType.ElectronicCreditFiscal.IsInitialized.Should().BeTrue();
    }
}





