// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Commercial;
using EricksonLopez.ValueObjects.Formatting;

namespace EricksonLopez.ValueObjects.Samples.Levels;

/// <summary>
/// Level 03: Real-World Enterprise Business Scenarios.
/// Demonstrates Money full API, TripleMoney, Rates, ExchangeRate, ContactInfo,
/// PhysicalDimensions/MassWeight, GS1 Barcodes, PaymentTermSchedule, and SpanishMoneyInWords.
/// </summary>
public sealed class Level03_RealWorldUseCases : ILevel
{
    /// <inheritdoc />
    public int LevelNumber => 3;

    /// <inheritdoc />
    public string Title => "Real-World Domain Scenarios";

    /// <inheritdoc />
    public Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n===============================================================================");
        Console.WriteLine(" [LEVEL 03] REAL-WORLD USE CASES: MONEY, RATES, LOGISTICS, AND COMMERCIAL TERMS");
        Console.WriteLine("===============================================================================");
        Console.ResetColor();

        Console.WriteLine("[1. Money — Full API: Creation, Arithmetic, Rounding, and Invariants]");
        Money usd100 = Money.Create(100.00m, "USD").Value;
        Money usd50 = Money.Create(50.00m, CurrencyCode.USD).Value;
        Money usdExact = Money.Create(50.00m, CurrencyCode.USD, 2).Value;
        Money zero = Money.Zero(CurrencyCode.USD);
        Money eur100 = Money.EUR(100.00m);
        Money dopRough = Money.DOP(123.456m).RoundDop();

        Console.WriteLine($"  - usd100={usd100}, usd50={usd50}, usdExact={usdExact}, eur100={eur100}, dopRound={dopRough}");
        Console.WriteLine($"  - ZeroUsd={Money.ZeroUsd}, Zero(USD)={zero}");

        Money nonNeg = Money.CreateNonNegative(75.00m, CurrencyCode.USD).Value;
        Result<Money> negResult = Money.CreateNonNegative(-10.00m, CurrencyCode.USD);
        Console.WriteLine($"  - NonNeg={nonNeg}, NegErr=[{negResult.Error.Code}]");

        Money negMoney = Money.Create(-25.00m, "USD").Value;
        Console.WriteLine($"  - Flags: IsZero={usd100.IsZero}, IsPositive={usd100.IsPositive}, Zero.IsZero={zero.IsZero}, Neg.IsNegative={negMoney.IsNegative}");

        Money sum = usd100 + usd50;
        Money diff = usd100 - usd50;
        Money mult = usd100 * 1.5m;
        Money multLeft = 2.0m * usd50;
        Money multMethod = usd100.Multiply(1.5m);
        Result<Money> tryMultMethod = usd100.TryMultiply(1.5m);
        Money neg = -usd100;
        Result<Money> divOk = usd100.Divide(4m);
        Money discounted = usd100.ApplyDiscount(10m);
        Money withTax = discounted.WithTax(18m);
        Money calcTax = discounted.CalculateTax(18m);
        Console.WriteLine($"  - Ops: sum={sum}, diff={diff}, mult={mult}/{multMethod}/{tryMultMethod.IsSuccess}, leftMult={multLeft}, neg={neg}, div4={divOk.Value}, disc10={discounted}, withTax18={withTax}, calcTax={calcTax}");

        Result<Money> crossCurrencyAdd = usd100.Add(eur100);
        Result<Money> crossCurrencySub = usd100.Subtract(eur100);
        Console.WriteLine($"  - Cross-currency Add/Sub failure: [{crossCurrencyAdd.Error.Code}] / [{crossCurrencySub.Error.Code}]");

        Money absVal = negMoney.Abs();
        Money negVal = usd100.Negate();
        Money rough = Money.Create(100.005m, "USD").Value;
        Console.WriteLine($"  - Abs={absVal}, Negate={negVal}, Banker={rough.Round()}, Commercial={rough.RoundCommercial()}, Formatted={rough.ToFormattedString()}");

        Money invoice100 = Money.Create(100.00m, "USD").Value;
        Percentage vatPct = Percentage.Create(18.0m).Value;
        Money vatAmount = invoice100.ApplyPercentage(vatPct);
        Result<Money> tryVatAmount = invoice100.TryApplyPercentage(vatPct);
        Money[] shares = invoice100.Allocate(1, 1, 1);
        Money[] parts = Money.Create(100.00m, "USD").Value.Distribute(3);
        Console.WriteLine($"  - ApplyPct(18%)={vatAmount}/{tryVatAmount.IsSuccess}, Allocate=[{shares[0]},{shares[1]},{shares[2]}], Distribute=[{parts[0]},{parts[1]},{parts[2]}]");

        Console.WriteLine($"  - Comparisons: >={usd100 >= usd50}, <={usd50 <= usd100}, IsGreater={usd100.IsGreaterThan(usd50)}, IsLess={usd50.IsLessThan(usd100)}, GTE={usd100.IsGreaterThanOrEqual(usd50)}, LTE={usd50.IsLessThanOrEqual(usd100)}");

        Span<char> buf = stackalloc char[32];
        if (usd100.TryFormat(buf, out int written, "N2".AsSpan(), null))
        {
            Console.WriteLine($"  - TryFormat N2 : {new string(buf[..written])}");
        }

        Console.WriteLine("\n[1b. TripleMoney — LC / FC / SC Multi-Currency Accounting]");
        ExchangeRate usdToDop = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 60.25m).Value;
        ExchangeRate usdToEur = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.EUR, 0.92m).Value;
        TripleMoney tm1 = TripleMoney.FromTransaction(Money.USD(100.00m), usdToDop, usdToEur).Value;
        TripleMoney tm2 = TripleMoney.Create(Money.DOP(6025.00m), Money.USD(100.00m), Money.EUR(92.00m)).Value;
        Result<TripleMoney> tmSumRes = tm1.TryAdd(tm2);
        bool tmOutOk = tm1.TryAdd(tm2, out TripleMoney tmOut);
        TripleMoney tmZero = TripleMoney.Zero(CurrencyCode.DOP, CurrencyCode.USD, CurrencyCode.EUR);
        TripleMoney tmReconstituted = TripleMoney.Reconstitute(6025m, "DOP", 100m, "USD", 92m, "EUR");
        Console.WriteLine($"  - FromTransaction : LC={tm1.LocalCurrency}, FC={tm1.ForeignCurrency}, SC={tm1.SystemCurrency}");
        Console.WriteLine($"  - TryAdd(Result)  : IsSuccess={tmSumRes.IsSuccess}, OutOk={tmOutOk}, SumFC={tmOut.ForeignCurrency}, ZeroInit={tmZero.IsInitialized}, Recon={tmReconstituted.IsInitialized}");

        Console.WriteLine("\n[2. TaxRate, DiscountRate & ExchangeRate]");
        TaxRate vatRate18 = TaxRate.Create(18.0m).Value;
        Money baseMoney = Money.Create(850.00m, "DOP").Value;
        Console.WriteLine($"  - TaxRate Exempt={TaxRate.Exempt.IsExempt}, Tax(dec)={vatRate18.CalculateTax(850m)}, Tax(Money)={vatRate18.CalculateTax(baseMoney)}");

        DiscountRate discount10 = DiscountRate.Create(10.0m).Value;
        Console.WriteLine($"  - Discount None={DiscountRate.None.IsZero}, Disc(dec)={discount10.CalculateDiscount(500m)}, Disc(Money)={discount10.CalculateDiscount(Money.USD(500m))}, Apply(Money)={discount10.ApplyTo(Money.USD(500m))}");

        Money dopConverted = usdToDop.Convert(Money.USD(100m)).Value;
        Money dopCustomScale = usdToDop.Convert(Money.USD(100m), 4).Value;
        ExchangeRate dopToUsd = usdToDop.Inverse().Value;
        Console.WriteLine($"  - Convert={dopConverted}, Convert(4dec)={dopCustomScale}, Inverse={dopToUsd}");

        Console.WriteLine("\n[3. ContactInfo, Email, FullName, and Quantity]");
        ContactInfo contact = ContactInfo.Create("ops@enterprise.com", "+1-809-555-0100", "+1-809-555-0199", "https://enterprise.com").Value;
        ContactInfo updatedContact = contact
            .WithEmail("billing@enterprise.com").Value
            .WithPhone("+1-809-555-0200").Value
            .WithSecondaryPhone("+1-809-555-0299").Value
            .WithWebsite("https://billing.enterprise.com").Value;
        Console.WriteLine($"  - ContactInfo Masked : {updatedContact.ToMaskedString()} (Empty.HasAny={ContactInfo.Empty.HasAnyContact})");

        Email email = Email.Create("john.doe@enterprise.com").Value;
        Console.WriteLine($"  - Email Local={email.LocalPart}, Domain={email.Domain}, Masked={email.Masked()}");

        FullName fullNameStr = FullName.Create("Erickson", "Lopez").Value;
        FullName fullNameTyped = FullName.Create(FirstName.Create("Maria").Value, LastName.Create("Gonzalez").Value, MiddleName.Create("Fernanda").Value).Value;
        Console.WriteLine($"  - FullName(str)={fullNameStr}, FullName(typed)={fullNameTyped}");

        Quantity q30 = Quantity.Create(30).Value;
        Quantity q10 = Quantity.Create(10).Value;
        DecimalQuantity dqPos = DecimalQuantity.CreatePositive(12.5m, 3).Value;
        UnitConversionFactor factor = UnitConversionFactor.Create(12m).Value;
        UnitConversionFactor invFactor = factor.Invert().Value;
        Console.WriteLine($"  - Quantity: 30+10={q30.Add(q10).Value.Value}, 30-10={q30.Subtract(q10).Value.Value}, DecimalQty={dqPos.Value}, FactorInvert={invFactor.Ratio}");

        // ─── 4. Logistics: MassWeight, PhysicalDimensions, ProductDimensions & Barcodes ─
        Console.WriteLine("\n[4. Logistics: MassWeight, PhysicalDimensions, and GS1 Barcodes]");
        MassWeight wKg = MassWeight.FromKilograms(2.5m).Value;
        MassWeight wG = MassWeight.FromGrams(2500m).Value;
        MassWeight wLb = MassWeight.FromPounds(5.5m).Value;
        MassWeight wOz = MassWeight.FromOunces(16m).Value;
        Console.WriteLine($"  - MassWeight: kg={wKg.ToKilograms()}, g={wKg.ToGrams()}, lb={wLb.ToPounds()}, oz={wOz.ToOunces()}, SameMass(2.5kg==2500g)={wKg.HasSameMassAs(wG)}, Convert={wG.ConvertTo(WeightUnit.Kilogram)}");

        PhysicalDimensions box = PhysicalDimensions.Create(40m, 30m, 20m, DimensionUnit.Centimeter, wKg).Value;
        PhysicalDimensions boxInMeters = box.ConvertTo(DimensionUnit.Meter);
        MassWeight volWeight = box.CalculateVolumetricWeight(5000m).Value;
        MassWeight chargeWeight = box.CalculateChargeableWeight(5000m).Value;
        ProductDimensions prodDims = ProductDimensions.Create(40m, 30m, 20m, 2.5m).Value;
        decimal prodVolKg = prodDims.CalculateVolumetricWeightKg(5000m).Value;
        Console.WriteLine($"  - PhysicalDimensions: {box} -> Meters={boxInMeters}, Vol={volWeight}, Chargeable={chargeWeight}, ProductVolKg={prodVolKg}");

        // GS1 GTIN-13 & Retail Scale Barcode
        int gtinCheck = RetailScaleBarcodeParser.ComputeGs1CheckDigit("750103131130".AsSpan());
        string gtin13 = $"750103131130{gtinCheck}";
        bool isValidGs1 = RetailScaleBarcodeParser.IsValidGs1CheckDigit(gtin13.AsSpan()) && Barcode.IsValidGs1CheckDigit(gtin13.AsSpan());
        Barcode gtinBarcode = Barcode.CreateGtin(gtin13.AsSpan()).Value;
        Barcode weightedBarcode = Barcode.Create(gtin13, enforceGs1CheckDigitForNumeric: true).Value;

        int scaleCheck = RetailScaleBarcodeParser.ComputeGs1CheckDigit("210012301500".AsSpan());
        string scaleCode = $"210012301500{scaleCheck}";
        Barcode scaleBarcode = Barcode.CreateWeighted(scaleCode.AsSpan()).Value;
        bool parsedScale = scaleBarcode.TryParseRetailScale(out RetailScaleBarcodeData scaleData, RetailScaleEncodingMode.WeightGrams);
        RetailScaleBarcodeData directScale = RetailScaleBarcodeParser.Parse(scaleCode.AsSpan(), RetailScaleEncodingMode.AutoByPrefix29).Value;
        Console.WriteLine($"  - Barcodes: GTIN={gtinBarcode}({gtinBarcode.Symbology}), ValidGS1={isValidGs1}, Weighted={weightedBarcode}, ScaleParsed={parsedScale}(PLU={scaleData.ItemPlu}, Weight={directScale.EmbeddedWeight}kg)");

        Console.WriteLine("\n[5. Commercial Payment Terms & Spanish Legal Formatting]");
        var invoiceDay = new DateOnly(2026, 8, 1);
        var paymentDay = new DateOnly(2026, 8, 5);
        StandardPaymentTerm slice1 = StandardPaymentTerm.Create(dueDays: 30, discountDays: 10, discountPercentage: 2m, paymentPercentage: 50m).Value;
        DateDrivenPaymentTerm slice2 = DateDrivenPaymentTerm.Create(dueDayOfMonth: 15, cutoffDays: 5, monthsAfterInvoice: 1, discountDayOfMonth: 10, discountPercentage: 1m, isEndOfMonth: false, paymentPercentage: 50m).Value;
        Money[] installments = PaymentTermSchedule.AllocateInstallments(Money.USD(100.01m), [slice1, slice2]).Value;
        Console.WriteLine($"  - Slice1 Due={slice1.CalculateDueDate(invoiceDay)}, DiscExp={slice1.CalculateDiscountExpirationDate(invoiceDay)}, DiscAmt={slice1.CalculateDiscountAmount(100.01m, paymentDay, invoiceDay)}, Net={slice1.CalculateNetPayableAmount(100.01m, paymentDay, invoiceDay)}");
        Console.WriteLine($"  - Slice2 Due={slice2.CalculateDueDate(invoiceDay)}, DiscExp={slice2.CalculateDiscountExpirationDate(invoiceDay)}, DiscAmt={slice2.CalculateDiscountAmount(100.01m, paymentDay, invoiceDay)}");
        Console.WriteLine($"  - Penny-Exact Installments: {installments[0]} + {installments[1]}");

        CurrencyLiteralProfile dopProfile = CurrencyLiteralProfile.ResolveOrDefault("DOP");
        string wordsMoney = SpanishMoneyInWords.Format(Money.DOP(1250.50m), includeSonPrefix: true).Value;
        string wordsDecimal = SpanishMoneyInWords.Format(1250.50m, dopProfile, includeSonPrefix: false).Value;
        Console.WriteLine($"  - Legal Check Literal (Money)   : {wordsMoney}");
        Console.WriteLine($"  - Legal Check Literal (Decimal) : {wordsDecimal}");

        Console.WriteLine("\n[6. Supply Chain, Identity, Banking & Security Value Objects]");
        SKU sku = SKU.Create("PROD-WORKSTATION-PRO").Value;
        WarehouseCode warehouse = WarehouseCode.Create("WH-CENTRAL-01").Value;
        BatchNumber batch = BatchNumber.Create("LOT-202608-A").Value;
        SerialNumber serial = SerialNumber.Create("SN-A1B2C3D4E5").Value;
        SupplierCode supplier = SupplierCode.Create("SUP-4410").Value;
        ReceiptNumber receipt = ReceiptNumber.Create("REC-2026-0091").Value;
        DocumentNumber docNum = DocumentNumber.Create("DOC-01-00000042").Value;
        ReferenceNumber refNum = ReferenceNumber.Create("REF-987654").Value;
        ExternalReference extRef = ExternalReference.Create("EXT-ERP-7781").Value;
        SalesChannelCode channel = SalesChannelCode.Create("ECOMMERCE_PORTAL").Value;
        EmployeeCode empCode = EmployeeCode.Create("EMP-0042").Value;
        DepartmentName dept = DepartmentName.Create("Platform Engineering").Value;
        PositionTitle position = PositionTitle.Create("Principal Architect").Value;
        DisplayName displayName = DisplayName.Create("E. Lopez").Value;
        NationalId nationalId = NationalId.Create("001-1234567-8").Value;
        PassportNumber passport = PassportNumber.Create("P98765432").Value;
        SwiftBic swift = SwiftBic.Create("DEUTDEFF500").Value;
        VehicleVin vin = VehicleVin.Create("1HGCM82633A004352").Value;

        Console.WriteLine($"  - Supply Chain : SKU={sku}, WH={warehouse}, Batch={batch}, Serial={serial}, Supplier={supplier}");
        Console.WriteLine($"  - Operations   : Doc={docNum}, Receipt={receipt}, Ref={refNum}, Ext={extRef}, Channel={channel}");
        Console.WriteLine($"  - Identity/Org : {displayName} ({empCode}, {position} in {dept}), NatId={nationalId}, Passport={passport}");
        Console.WriteLine($"  - Transport/Fin: SWIFT={swift} (Bank={swift.BankCode}), VIN={vin} (WMI={vin.Wmi}, Year={vin.ModelYear})");

        return Task.CompletedTask;
    }
}
