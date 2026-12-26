# Level 03: Real-World Domain Scenarios

> **Source Mirror:** [`samples/EricksonLopez.ValueObjects.Samples/Levels/Level03_RealWorldUseCases.cs`](../../samples/EricksonLopez.ValueObjects.Samples/Levels/Level03_RealWorldUseCases.cs)  
> **Module:** `Money`, `TripleMoney`, `ContactInfo`, `MassWeight`, `PhysicalDimensions`, GS1 `Barcode` & `PaymentTermSchedule`

---

## 1. Multi-Currency Accounting & Payment Installments

```csharp
using System;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Commercial;
using EricksonLopez.ValueObjects.Formatting;

ExchangeRate usdToDop = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 60.25m).Value;
ExchangeRate usdToEur = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.EUR, 0.92m).Value;
TripleMoney triplet = TripleMoney.FromTransaction(Money.USD(100.00m), usdToDop, usdToEur).Value;

StandardPaymentTerm slice1 = StandardPaymentTerm.Create(dueDays: 30, discountDays: 10, discountPercentage: 2m, paymentPercentage: 50m).Value;
DateDrivenPaymentTerm slice2 = DateDrivenPaymentTerm.Create(dueDayOfMonth: 15, cutoffDays: 5, monthsAfterInvoice: 1, paymentPercentage: 50m).Value;
Money[] installments = PaymentTermSchedule.AllocateInstallments(Money.USD(100.01m), [slice1, slice2]).Value;
string literal = SpanishMoneyInWords.Format(Money.DOP(1250.50m), includeSonPrefix: true).Value;
```

## 2. Physical Logistics & GS1 Scale Barcodes

```csharp
using System;
using EricksonLopez.ValueObjects;

MassWeight weight = MassWeight.FromKilograms(2.5m).Value;
PhysicalDimensions box = PhysicalDimensions.Create(40m, 30m, 20m, DimensionUnit.Centimeter, weight).Value;
MassWeight chargeable = box.CalculateChargeableWeight(5000m).Value;

int checkDigit = RetailScaleBarcodeParser.ComputeGs1CheckDigit("210012301500".AsSpan());
Barcode scaleBarcode = Barcode.CreateWeighted($"210012301500{checkDigit}".AsSpan()).Value;
```
