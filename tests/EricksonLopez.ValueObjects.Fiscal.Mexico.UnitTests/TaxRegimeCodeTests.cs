// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using AwesomeAssertions;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Fiscal.Mexico;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Mexico.UnitTests;

public sealed class TaxRegimeCodeTests
{
    [Theory]
    [InlineData("601", "General de Ley Personas Morales", false, true)]
    [InlineData("603", "Personas Morales con Fines no Lucrativos", false, true)]
    [InlineData("605", "Sueldos y Salarios", true, false)]
    [InlineData("606", "Arrendamiento", true, false)]
    [InlineData("607", "Régimen de Enajenación o Adquisición de Bienes", true, false)]
    [InlineData("608", "Demás ingresos", true, false)]
    [InlineData("610", "Residentes en el Extranjero sin Establecimiento Permanente en México", true, true)]
    [InlineData("611", "Ingresos por Dividendos (socios y accionistas)", true, false)]
    [InlineData("612", "Personas Físicas con Actividades Empresariales y Profesionales", true, false)]
    [InlineData("614", "Ingresos por intereses", true, false)]
    [InlineData("615", "Régimen de los ingresos por obtención de premios", true, false)]
    [InlineData("616", "Sin obligaciones fiscales", true, false)]
    [InlineData("620", "Sociedades Cooperativas de Producción que optan por diferir sus ingresos", false, true)]
    [InlineData("621", "Incorporación Fiscal", true, false)]
    [InlineData("622", "Actividades Agrícolas, Ganaderas, Silvícolas y Pesqueras", false, true)]
    [InlineData("623", "Opcional para Grupos de Sociedades", false, true)]
    [InlineData("624", "Coordinados", false, true)]
    [InlineData("625", "Régimen de las Actividades Empresariales con ingresos a través de Plataformas Tecnológicas", true, false)]
    [InlineData("626", "Régimen Simplificado de Confianza", true, true)]
    [InlineData("  601  ", "General de Ley Personas Morales", false, true)]
    public void Create_All19OfficialSatCodes_ExtractsAllProperties(
        string input,
        string expectedDescription,
        bool appliesToPhysical,
        bool appliesToMoral)
    {
        var result = TaxRegimeCode.Create(input);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeAssignableTo<IValueObject<TaxRegimeCode>>();
        result.Value.Code.Should().Be(input.Trim());
        result.Value.Description.Should().Be(expectedDescription);
        result.Value.AppliesToPhysical.Should().Be(appliesToPhysical);
        result.Value.AppliesToMoral.Should().Be(appliesToMoral);
        result.Value.ToString().Should().Be($"{input.Trim()} - {expectedDescription}");

        var roundTripped = TaxRegimeCode.Parse(result.Value.ToString(), CultureInfo.InvariantCulture);
        roundTripped.Should().Be(result.Value);
    }

    [Fact]
    public void StaticProperties_All19OfficialSatRegimes_AreExposed()
    {
        TaxRegimeCode.GeneralLegalEntities.Code.Should().Be("601");
        TaxRegimeCode.NonProfitLegalEntities.Code.Should().Be("603");
        TaxRegimeCode.WagesAndSalaries.Code.Should().Be("605");
        TaxRegimeCode.Leasing.Code.Should().Be("606");
        TaxRegimeCode.DisposalOrAcquisitionOfGoods.Code.Should().Be("607");
        TaxRegimeCode.OtherIncomes.Code.Should().Be("608");
        TaxRegimeCode.ForeignResidents.Code.Should().Be("610");
        TaxRegimeCode.DividendIncomes.Code.Should().Be("611");
        TaxRegimeCode.BusinessActivities.Code.Should().Be("612");
        TaxRegimeCode.InterestIncomes.Code.Should().Be("614");
        TaxRegimeCode.PrizeIncomes.Code.Should().Be("615");
        TaxRegimeCode.WithoutTaxObligations.Code.Should().Be("616");
        TaxRegimeCode.ProductionCooperatives.Code.Should().Be("620");
        TaxRegimeCode.FiscalIncorporation.Code.Should().Be("621");
        TaxRegimeCode.AgriculturalActivities.Code.Should().Be("622");
        TaxRegimeCode.OptionalCorporateGroups.Code.Should().Be("623");
        TaxRegimeCode.Coordinated.Code.Should().Be("624");
        TaxRegimeCode.TechnologicalPlatforms.Code.Should().Be("625");
        TaxRegimeCode.SimplifiedTrustRegime.Code.Should().Be("626");

        TaxRegimeCode.Create("605 - Sueldos y Salarios e Ingresos Asimilados a Salarios").IsSuccess.Should().BeTrue();
    }

    [Theory]
    [InlineData("000")]
    [InlineData("invalid")]
    [InlineData("60")]
    [InlineData("6000")]
    [InlineData("ABC")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_InvalidFormat_ReturnsError(string? input)
    {
        var result = TaxRegimeCode.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().StartWith("TaxRegimeCode.Invalid");
    }

    [Fact]
    public void Create_OversizedOrControlDescription_ReturnsError()
    {
        TaxRegimeCode.Create("999 - " + new string('X', 200)).Error.Code.Should().Be("TaxRegimeCode.InvalidLength");
        TaxRegimeCode.Create("999 - ").Error.Code.Should().Be("TaxRegimeCode.InvalidDescription");
        TaxRegimeCode.Create("999 - Bad\0Desc").Error.Code.Should().Be("TaxRegimeCode.InvalidDescription");
        TaxRegimeCode.Create("999 - Bad\uD800Desc").Error.Code.Should().Be("TaxRegimeCode.InvalidDescription");
    }

    [Theory]
    [InlineData("٦٠١")]
    [InlineData("６０１")]
    public void Create_NonAsciiDigits_ReturnsInvalidCharactersError(string input)
    {
        var result = TaxRegimeCode.Create(input);
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("TaxRegimeCode.InvalidCharacters");
    }

    [Theory]
    [InlineData("999")]
    [InlineData("600")]
    public void Create_UnknownButValidFormatCode_ReturnsDynamicCatalog_WithCodeBasedEquality(string input)
    {
        var bare = TaxRegimeCode.Create(input).Value;
        var withDesc = TaxRegimeCode.Create($"{input} - Custom Regime").Value;

        bare.Code.Should().Be(input);
        bare.Description.Should().Be("Tax Regime (Dynamic Catalog)");
        bare.AppliesToPhysical.Should().BeFalse();
        bare.AppliesToMoral.Should().BeFalse();

        (bare == withDesc).Should().BeTrue();
        bare.Equals(withDesc).Should().BeTrue();
        bare.GetHashCode().Should().Be(withDesc.GetHashCode());
        bare.CompareTo(withDesc).Should().Be(0);
    }

    [Fact]
    public void TaxRegimeCode_DefaultState_ComparisonOperatorsAndNonGenericComparable()
    {
        var r1 = TaxRegimeCode.GeneralLegalEntities;
        var r2 = TaxRegimeCode.SimplifiedTrustRegime;
        var r1Clone = TaxRegimeCode.Create("601").Value;
        TaxRegimeCode def = default;

        (r1 < r2).Should().BeTrue();
        (r1 <= r2).Should().BeTrue();
        (r2 > r1).Should().BeTrue();
        (r2 >= r1).Should().BeTrue();

        (r1 < r1Clone).Should().BeFalse();
        (r1 > r1Clone).Should().BeFalse();
        (r1 <= r1Clone).Should().BeTrue();
        (r1 >= r1Clone).Should().BeTrue();
        r1.CompareTo(r2).Should().BeNegative();
        r2.CompareTo(r1).Should().BePositive();
        r1.CompareTo(r1Clone).Should().Be(0);

        def.CompareTo(default).Should().Be(0);
        def.Equals(default).Should().BeTrue();
        def.GetHashCode().Should().Be(0);
        def.CompareTo(r1).Should().BeNegative();
        r1.CompareTo(def).Should().BePositive();

        ((IComparable)r1).CompareTo(null).Should().Be(1);
        ((IComparable)r1).CompareTo(r2).Should().BeNegative();
        Action wrongType = () => ((IComparable)r1).CompareTo("wrong");
        wrongType.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void TaxRegimeCode_DefaultState_ParseAndTryParse()
    {
        var parsed1 = TaxRegimeCode.Parse("601", CultureInfo.InvariantCulture);
        parsed1.Code.Should().Be("601");

        var parsed2 = TaxRegimeCode.Parse("601".AsSpan(), CultureInfo.InvariantCulture);
        parsed2.Code.Should().Be("601");

        TaxRegimeCode.TryParse("601", null, out var tryRes1).Should().BeTrue();
        tryRes1.Code.Should().Be("601");

        TaxRegimeCode.TryParse("601".AsSpan(), null, out var tryRes2).Should().BeTrue();
        tryRes2.Code.Should().Be("601");

        Action nullParse = () => TaxRegimeCode.Parse(null!, CultureInfo.InvariantCulture);
        nullParse.Should().Throw<ArgumentNullException>();

        Action invalidParseStr = () => TaxRegimeCode.Parse("secret-regime", CultureInfo.InvariantCulture);
        invalidParseStr.Should().Throw<FormatException>()
            .Which.Message.Should().NotContain("secret-regime");

        Action invalidParseSpan = () => TaxRegimeCode.Parse("secret-regime".AsSpan(), CultureInfo.InvariantCulture);
        invalidParseSpan.Should().Throw<FormatException>()
            .Which.Message.Should().NotContain("secret-regime");

        TaxRegimeCode.TryParse("invalid", null, out var tryFail1).Should().BeFalse();
        tryFail1.Should().Be(default(TaxRegimeCode));

        TaxRegimeCode.TryParse((string?)null, null, out var tryFailNull).Should().BeFalse();
        tryFailNull.Should().Be(default(TaxRegimeCode));

        TaxRegimeCode.TryParse("invalid".AsSpan(), null, out var tryFail2).Should().BeFalse();
        tryFail2.Should().Be(default(TaxRegimeCode));
    }

    [Fact]
    public void Create_MismatchedDescription_ReturnsFailure()
    {
        var res = TaxRegimeCode.Create("601 - Fake Description");
        res.IsFailure.Should().BeTrue();
        res.Error.Code.Should().Be("TaxRegimeCode.InvalidDescription");
        res.Error.Description.Should().NotContain("Fake Description");

        var emptySep = TaxRegimeCode.Create(" - ");
        emptySep.IsFailure.Should().BeTrue();
    }

    [Fact]
    public void DefaultState_ToStringAndIsInitialized()
    {
        default(TaxRegimeCode).Code.Should().Be(string.Empty);
        default(TaxRegimeCode).Description.Should().Be(string.Empty);
        default(TaxRegimeCode).ToString().Should().Be(string.Empty);
        default(TaxRegimeCode).IsInitialized.Should().BeFalse();
        TaxRegimeCode.GeneralLegalEntities.IsInitialized.Should().BeTrue();
    }
}
