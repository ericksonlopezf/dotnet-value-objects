// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Fiscal.Argentina;
using EricksonLopez.ValueObjects.Fiscal.Chile;
using EricksonLopez.ValueObjects.Fiscal.Colombia;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;
using EricksonLopez.ValueObjects.Fiscal.Mexico;
using EricksonLopez.ValueObjects.Fiscal.Peru;
using EricksonLopez.ValueObjects.Samples.Support;

namespace EricksonLopez.ValueObjects.Samples.Levels;

/// <summary>
/// Level 04: Multi-Country Fiscal Domains &amp; Compile-Time Roslyn Tooling.
/// Demonstrates official regulatory validation algorithms across 6 Latin American tax authorities
/// alongside compile-time Source Generator synthesis and Analyzer diagnostics (<c>ELVO001</c>–<c>ELVO004</c>).
/// </summary>
public sealed class Level04_MultiCountryFiscalDomains : ILevel
{
    /// <inheritdoc />
    public int LevelNumber => 4;

    /// <inheritdoc />
    public string Title => "Multi-Country Fiscal Domains & Compile-Time Tooling";

    /// <inheritdoc />
    public Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n===============================================================================");
        Console.WriteLine(" [LEVEL 04] MULTI-COUNTRY FISCAL DOMAINS & COMPILE-TIME ROSLYN TOOLING");
        Console.WriteLine("===============================================================================");
        Console.ResetColor();

        // 1. DOMINICAN REPUBLIC (DGII)
        Console.WriteLine("[1. Dominican Republic - Fiscal.DominicanRepublic]");
        Rnc rnc = Rnc.Create("1-31-88073-8").Value;
        Cedula cedula = Cedula.Create("001-1234567-3").Value;
        Ncf ncf = Ncf.Create("B0100000001").Value;
        ElectronicNcf encf = ElectronicNcf.Create("E310000000001").Value;
        FiscalPeriod fiscalPeriodDo = FiscalPeriod.Create(2026, 8).Value;
        SecurityCode secCode = SecurityCode.Create("aB39Zq").Value;

        Console.WriteLine($"  - Corporate RNC       : {rnc}");
        Console.WriteLine($"  - National ID (Cedula): {cedula.ToMaskedString()} (Masked)");
        Console.WriteLine($"  - Traditional NCF     : {ncf} (Type: {ncf.Type})");
        Console.WriteLine($"  - Electronic e-NCF    : {encf} (e-CF Type: {encf.Type})");
        Console.WriteLine($"  - Fiscal Period       : {fiscalPeriodDo}");
        Console.WriteLine($"  - Security Code       : {secCode}");

        // 2. MEXICO (SAT - CFDI 4.0 & Carta Porte)
        Console.WriteLine("\n[2. Mexico - Fiscal.Mexico]");
        Rfc rfc = Rfc.Create("ABC680524P76").Value;
        Curp curp = Curp.Create("GODE561231HDFRRN00").Value;
        CfdiUsageCode cfdiUsage = CfdiUsageCode.Create("G01").Value;
        TaxRegimeCode taxRegime = TaxRegimeCode.Create("601").Value;
        PaymentFormCode paymentForm = PaymentFormCode.Create("01").Value;
        FiscalUuid uuid = FiscalUuid.Create(Guid.NewGuid()).Value;
        IdCcp idCcp = IdCcp.FromUuid(uuid);
        PedimentoNumber pedimento = PedimentoNumber.Create("234739990001234").Value;

        Console.WriteLine($"  - Taxpayer RFC        : {rfc} (ChecksumValid={rfc.VerifyChecksum()})");
        Console.WriteLine($"  - Individual CURP     : {curp.ToMaskedString()} (Masked)");
        Console.WriteLine($"  - CFDI Usage          : {cfdiUsage}, TaxRegime={taxRegime}, PaymentForm={paymentForm}");
        Console.WriteLine($"  - Fiscal Folio UUID   : {uuid} -> IdCcp={idCcp}");
        Console.WriteLine($"  - Pedimento Number    : {pedimento}");

        // 3. COLOMBIA (DIAN - Electronic Invoicing)
        Console.WriteLine("\n[3. Colombia - Fiscal.Colombia]");
        Nit nit = Nit.Create("800197268-4").Value;
        Cufe cufe = Cufe.Create(new string('0', 96)).Value;
        Cude cude = Cude.Create(new string('a', 96)).Value;
        Cune cune = Cune.Create(new string('b', 96)).Value;
        AuthorizationRange authRange = AuthorizationRange.Create(1, 50_000).Value;
        RejectionReasonCode rejCode = RejectionReasonCode.Inconsistencies;
        CiiuCode ciiu = CiiuCode.Create("6201").Value;
        DaneMunicipalityCode dane = DaneMunicipalityCode.Create("11001").Value;
        TaxTypeCode taxType = TaxTypeCode.Create("01").Value;

        Console.WriteLine($"  - NIT with Modulo 11 DV: {nit} (Base: {nit.BaseNumber}, DV: {nit.VerificationDigit})");
        Console.WriteLine($"  - CUFE/CUDE/CUNE       : {cufe.Value[..12]}... / {cude.Value[..12]}... / {cune.Value[..12]}...");
        Console.WriteLine($"  - AuthRange(1..50k)    : Contains(100)={authRange.Contains(100)}, Rejection={rejCode.Code}, CIIU={ciiu}, DANE={dane}, TaxType={taxType}");

        // 4. ARGENTINA (AFIP - Electronic Invoicing & CBU/CVU)
        Console.WriteLine("\n[4. Argentina - Fiscal.Argentina]");
        Cuit cuit = Cuit.Create("20-12345678-6").Value;
        Cuil cuil = Cuil.Create("27-23456789-1").Value;
        Cdi cdi = Cdi.Create("20-12345678-6").Value;
        Cbu cbu = Cbu.Create("0720000700000001234565").Value;
        Cvu cvu = Cvu.Create("0000001700000001234565").Value;
        Caea caea = Caea.Create("12345678901234", new DateOnly(2026, 8, 31)).Value;
        Cai cai = Cai.Create("12345678901234", new DateOnly(2026, 12, 31)).Value;
        JurisdictionCode juris = JurisdictionCode.BuenosAires;
        PointOfSale pos = PointOfSale.Create(1).Value;
        VoucherNumber voucherNum = VoucherNumber.Create(42).Value;
        VoucherLetter voucherLetter = VoucherLetter.Create("A").Value;
        VoucherType voucherType = VoucherType.Create(1).Value;
        VatRate vatRate = VatRate.Create(21.0m).Value;
        Money netArs = Money.Create(1000.00m, CurrencyCode.ARS).Value;
        Money grossArs = vatRate.WithTax(netArs);

        Console.WriteLine($"  - CUIT / CUIL / CDI    : {cuit} / {cuil} / {cdi}");
        Console.WriteLine($"  - Banking CBU / CVU    : {cbu} / {cvu}");
        Console.WriteLine($"  - CAEA / CAI / Juris   : {caea.Code} / {cai.Code} / {juris.Name}");
        Console.WriteLine($"  - AFIP Voucher         : {voucherLetter} Type {voucherType.Code} No. {pos.Value:D4}-{voucherNum.Value:D8}");
        Console.WriteLine($"  - Argentina VAT 21%    : Net={netArs} -> WithTax={grossArs}");

        // 5. CHILE (SII - DTE & RUT)
        Console.WriteLine("\n[5. Chile - Fiscal.Chile]");
        Rut rut = Rut.Create("76.192.083-9").Value;
        DteTypeCode dteType = DteTypeCode.Create(33).Value;
        FiscalFolio folio = FiscalFolio.Create(123456).Value;
        DocumentReference docRef = DocumentReference.Create(dteType, folio, new DateOnly(2026, 8, 1), 1, "Corrects billing reference").Value;
        TaxRateVat vatChile = TaxRateVat.Create(19.0m).Value;
        EricksonLopez.ValueObjects.Fiscal.Chile.WithholdingRate withRate =
            EricksonLopez.ValueObjects.Fiscal.Chile.WithholdingRate.Create(13.75m).Value;
        Money clpBase = Money.Create(100_000m, CurrencyCode.CLP).Value;
        Money clpWithheld = withRate.CalculateWithholding(clpBase);

        Console.WriteLine($"  - RUT with Modulo 11   : {rut.ToFormattedString()} (Body: {rut.Body}, DV: {rut.Dv})");
        Console.WriteLine($"  - DTE Type / Folio     : {dteType.Code} / {folio.Value}, DocRef={docRef.ReferenceCode}, VAT={vatChile.Percentage}%");
        Console.WriteLine($"  - Withholding ({withRate.Percentage}%) : {clpWithheld}");

        // 6. PERU (SUNAT - CPE & RUC)
        Console.WriteLine("\n[6. Peru - Fiscal.Peru]");
        Ruc ruc = Ruc.Create("10456789019").Value;
        Ruc rucUtf8 = Ruc.Parse("10456789019"u8, null);
        bool rucUtf8Try = Ruc.TryParse("10456789019"u8, null, out _);
        CpeTypeCode cpeType = CpeTypeCode.Create("01").Value;
        CpeIdentifier cpeId = CpeIdentifier.Create("01-F001-00000001").Value;
        AffectationTypeCode affectation = AffectationTypeCode.Create("10").Value;
        DetractionAccount detraction = DetractionAccount.Create("00051123456").Value;
        SunatProductCode sunatProd = SunatProductCode.Create("43211503", new DateOnly(2026, 8, 1)).Value;
        TaxPeriod periodPe = TaxPeriod.Create(2026, 1).Value;
        UbigeoCode ubigeo = UbigeoCode.Create("040101").Value;

        Console.WriteLine($"  - SUNAT RUC (11 d)     : {ruc} / UTF8={rucUtf8}({rucUtf8Try}) (Natural={ruc.IsNaturalPerson})");
        Console.WriteLine($"  - CPE Receipt          : {cpeId} (Type: {cpeType}, Affectation: {affectation}, Prod: {sunatProd})");
        Console.WriteLine($"  - Detraction / Period  : {detraction} / {periodPe} (Ubigeo: {ubigeo})");

        // 7. COMPILE-TIME SOURCE GENERATOR & ANALYZER HARNESS
        Console.WriteLine("\n[7. Roslyn Source Generator & Analyzer Verification]");
        ShipmentTag parsedTag = ShipmentTag.Parse("shp-2026-0042", null);
        bool trySpanTag = ShipmentTag.TryParse("SHP-2026-0099".AsSpan(), null, out ShipmentTag spanTag);
        string rawTag = (string)parsedTag;
        ShipmentTag explicitTag = (ShipmentTag)"SHP-2026-0100";
        WarehouseZoneCode zone = WarehouseZoneCode.Parse("zone-north-1", null);

        Console.WriteLine($"  - [ValueObject] ShipmentTag     : {parsedTag}, TrySpan={trySpanTag}({spanTag}), ExplicitCast={explicitTag} ('{rawTag}')");
        Console.WriteLine($"  - [ValueObject] WarehouseZone   : {zone} (Generated IParsable/JsonConverter/DapperHandler/EFConverter)");
        Console.WriteLine("  - Active Roslyn Analyzers       : ELVO001 (Ctors), ELVO002 (Create), ELVO003 (Immutability), ELVO004 (No default(T))");

        return Task.CompletedTask;
    }
}
