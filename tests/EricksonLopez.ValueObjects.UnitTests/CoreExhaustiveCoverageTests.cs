// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using AwesomeAssertions;
using EricksonLopez.ValueObjects.Commercial;
using EricksonLopez.ValueObjects.Formatting;
using Xunit;

namespace EricksonLopez.ValueObjects.UnitTests;

public sealed class CoreExhaustiveCoverageTests
{
    [Fact]
    public void TripleMoney_AllFactories_Arithmetic_Reconstitution_And_DefaultGuards_Work()
    {
        TripleMoney uninit = default;
        uninit.IsInitialized.Should().BeFalse();
        uninit.IsEmpty.Should().BeTrue();
        uninit.ToString().Should().BeEmpty();

        var dop = Money.Create(5900m, CurrencyCode.DOP).Value;
        var usd = Money.Create(100m, CurrencyCode.USD).Value;
        var eur = Money.Create(92m, CurrencyCode.EUR).Value;

        TripleMoney.Create(default, usd, eur).IsFailure.Should().BeTrue();
        TripleMoney.Create(dop, default, eur).IsFailure.Should().BeTrue();
        TripleMoney.Create(dop, usd, default).IsFailure.Should().BeTrue();

        var triple = TripleMoney.Create(dop, usd, eur).Value;
        triple.IsEmpty.Should().BeFalse();
        triple.ToString().Should().Contain("LC=").And.Contain("FC=").And.Contain("SC=");

        // FromTransaction
        TripleMoney.FromTransaction(default, null, null).IsFailure.Should().BeTrue();
        var sameCurrencyTriplet = TripleMoney.FromTransaction(usd, null, null).Value;
        sameCurrencyTriplet.LocalCurrency.Should().Be(usd);
        sameCurrencyTriplet.SystemCurrency.Should().Be(usd);

        var usdToDop = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 59m).Value;
        var usdToEur = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.EUR, 0.92m).Value;
        var eurToDop = ExchangeRate.Create(CurrencyCode.EUR, CurrencyCode.DOP, 64m).Value;

        var fromTx = TripleMoney.FromTransaction(usd, usdToDop, usdToEur).Value;
        fromTx.LocalCurrency.Should().Be(dop);
        fromTx.SystemCurrency.Should().Be(eur);

        TripleMoney.FromTransaction(usd, eurToDop, usdToEur).IsFailure.Should().BeTrue();
        TripleMoney.FromTransaction(usd, usdToDop, eurToDop).IsFailure.Should().BeTrue();

        // Zero & Reconstitute
        var zero = TripleMoney.Zero(CurrencyCode.DOP, CurrencyCode.USD, CurrencyCode.EUR);
        zero.IsInitialized.Should().BeTrue();

        var recon = TripleMoney.Reconstitute(5900.1234m, "DOP", 100m, "USD", 92m, "EUR");
        recon.IsInitialized.Should().BeTrue();

        Action badCurr = () => TripleMoney.Reconstitute(10m, "ZZZ", 10m, "USD", 10m, "EUR");
        badCurr.Should().Throw<DomainException>();

        Action badScale = () => TripleMoney.Reconstitute(1.1234567m, "DOP", 10m, "USD", 10m, "EUR");
        badScale.Should().Throw<DomainException>();

        Action badRange = () => TripleMoney.Reconstitute(decimal.MaxValue, "DOP", 10m, "USD", 10m, "EUR");
        badRange.Should().Throw<DomainException>();

        // TryAdd / Add
        uninit.TryAdd(triple, out _).Should().BeFalse();
        triple.TryAdd(uninit, out _).Should().BeFalse();
        triple.TryAdd(triple, out var doubled).Should().BeTrue();
        doubled.ForeignCurrency.Amount.Should().Be(200m);
        triple.Add(triple).Should().Be(doubled);

        Action addUninit = () => uninit.Add(triple);
        addUninit.Should().Throw<DomainException>();

        var mismatchLc = TripleMoney.Create(usd, usd, eur).Value;
        var mismatchFc = TripleMoney.Create(dop, eur, eur).Value;
        var mismatchSc = TripleMoney.Create(dop, usd, dop).Value;

        triple.TryAdd(mismatchLc).IsFailure.Should().BeTrue();
        triple.TryAdd(mismatchFc).IsFailure.Should().BeTrue();
        triple.TryAdd(mismatchSc).IsFailure.Should().BeTrue();
        Action addMismatch = () => triple.Add(mismatchLc);
        addMismatch.Should().Throw<DomainException>();
    }

    [Fact]
    public void MassWeight_PhysicalDimensions_ProductDimensions_DecimalQuantity_And_UnitConversionFactor_CoverAllBranches()
    {
        // MassWeight
        MassWeight defMw = default;
        defMw.IsEmpty.Should().BeTrue();
        defMw.ToKilograms().Should().Be(0m);
        defMw.ToGrams().Should().Be(0m);
        defMw.ToPounds().Should().Be(0m);
        defMw.ToOunces().Should().Be(0m);
        defMw.ConvertTo(WeightUnit.Gram).Should().Be(default);
        defMw.Add(MassWeight.Zero).IsFailure.Should().BeTrue();
        MassWeight.Zero.Add(defMw).IsFailure.Should().BeTrue();
        defMw.Subtract(MassWeight.Zero).IsFailure.Should().BeTrue();
        defMw.HasSameMassAs(MassWeight.Zero).Should().BeFalse();
        defMw.ToString().Should().BeEmpty();

        MassWeight.Create(1m, (WeightUnit)99).IsFailure.Should().BeTrue();
        MassWeight.Create(-1m).IsFailure.Should().BeTrue();
        MassWeight.Create(decimal.MaxValue, WeightUnit.MetricTon).IsFailure.Should().BeTrue();
        MassWeight.Create(10_000_001m, WeightUnit.Kilogram).IsFailure.Should().BeTrue();

        var oneKg = MassWeight.FromKilograms(1m).Value;
        var thousandG = MassWeight.FromGrams(1000m).Value;
        MassWeight.FromPounds(2.2m).IsSuccess.Should().BeTrue();
        MassWeight.FromOunces(16m).IsSuccess.Should().BeTrue();

        oneKg.ToKilograms().Should().Be(1m);
        oneKg.ToGrams().Should().Be(1000m);
        oneKg.ToPounds().Should().BeGreaterThan(2m);
        oneKg.ToOunces().Should().BeGreaterThan(35m);
        oneKg.HasSameMassAs(thousandG).Should().BeTrue();
        oneKg.ConvertTo(WeightUnit.Kilogram).Should().Be(oneKg);

        Action badConvertUnit = () => oneKg.ConvertTo((WeightUnit)99);
        badConvertUnit.Should().Throw<ArgumentOutOfRangeException>();

        WeightUnit[] allWeightUnits = [WeightUnit.Milligram, WeightUnit.Gram, WeightUnit.Kilogram, WeightUnit.MetricTon, WeightUnit.Ounce, WeightUnit.Pound];
        foreach (var srcUnit in allWeightUnits)
        {
            var w = MassWeight.Create(10m, srcUnit).Value;
            w.ToString().Should().NotBeEmpty();
            foreach (var dstUnit in allWeightUnits)
            {
                w.ConvertTo(dstUnit).IsInitialized.Should().BeTrue();
            }
        }

        oneKg.Add(thousandG).Value.Value.Should().Be(2m);
        oneKg.Subtract(MassWeight.FromGrams(250m).Value).Value.Value.Should().Be(0.75m);
        oneKg.Subtract(MassWeight.FromKilograms(5m).Value).IsFailure.Should().BeTrue();

        defMw.CompareTo(default).Should().Be(0);
        defMw.CompareTo(oneKg).Should().BeNegative();
        oneKg.CompareTo(defMw).Should().BePositive();
        oneKg.CompareTo(thousandG).Should().NotBe(0);
        oneKg.CompareTo((object?)null).Should().BePositive();
        oneKg.CompareTo((object)oneKg).Should().Be(0);
        Action badMwCmp = () => oneKg.CompareTo("not-weight");
        badMwCmp.Should().Throw<ArgumentException>();
        var oneKgEqual = MassWeight.FromKilograms(1m).Value;
        (defMw < oneKg).Should().BeTrue();
        (defMw <= oneKg).Should().BeTrue();
        (oneKg > defMw).Should().BeTrue();
        (oneKg >= oneKgEqual).Should().BeTrue();

        foreach (string sample in new[] { "100 mg", "500 g", "2.5 kg", "2.5 kgs", "1 t", "1 ton", "16 oz", "10 lb", "10 lbs", "5" })
        {
            MassWeight.Parse(sample, CultureInfo.InvariantCulture).IsInitialized.Should().BeTrue();
            MassWeight.Parse(sample.AsSpan(), CultureInfo.InvariantCulture).IsInitialized.Should().BeTrue();
        }

        MassWeight.TryParse((string?)null, null, out _).Should().BeFalse();
        MassWeight.TryParse("   ".AsSpan(), null, out _).Should().BeFalse();
        MassWeight.TryParse("kg", null, out _).Should().BeFalse();
        MassWeight.TryParse("10 stones", null, out _).Should().BeFalse();
        MassWeight.TryParse("-5 kg", null, out _).Should().BeFalse();
        Action badMwParse1 = () => MassWeight.Parse("bad");
        badMwParse1.Should().Throw<FormatException>();
        Action badMwParse2 = () => MassWeight.Parse("bad".AsSpan());
        badMwParse2.Should().Throw<FormatException>();

        // PhysicalDimensions
        PhysicalDimensions defPd = default;
        defPd.IsEmpty.Should().BeTrue();
        defPd.Volume.Should().Be(0m);
        defPd.VolumeCm3.Should().Be(0m);
        defPd.VolumeM3.Should().Be(0m);
        defPd.ConvertTo(DimensionUnit.Meter).Should().Be(default(PhysicalDimensions));
        defPd.CalculateVolumetricWeight().IsFailure.Should().BeTrue();
        defPd.CalculateChargeableWeight().IsFailure.Should().BeTrue();
        defPd.ToString().Should().BeEmpty();

        PhysicalDimensions.Create(1m, 1m, 1m, (DimensionUnit)99).IsFailure.Should().BeTrue();
        PhysicalDimensions.Create(-1m, 1m, 1m).IsFailure.Should().BeTrue();
        PhysicalDimensions.Create(1m, -1m, 1m).IsFailure.Should().BeTrue();
        PhysicalDimensions.Create(1m, 1m, -1m).IsFailure.Should().BeTrue();
        PhysicalDimensions.Create(1m, 1m, 1m, DimensionUnit.Centimeter, default(MassWeight)).IsFailure.Should().BeTrue();
        PhysicalDimensions.Create(decimal.MaxValue, 1m, 1m, DimensionUnit.Meter).IsFailure.Should().BeTrue();
        PhysicalDimensions.Create(200_000m, 1m, 1m, DimensionUnit.Centimeter).IsFailure.Should().BeTrue();

        DimensionUnit[] allDimUnits = [DimensionUnit.Millimeter, DimensionUnit.Centimeter, DimensionUnit.Meter, DimensionUnit.Inch, DimensionUnit.Foot];
        foreach (var du in allDimUnits)
        {
            var pd = PhysicalDimensions.Create(10m, 20m, 30m, du).Value;
            pd.Volume.Should().Be(6000m);
            pd.VolumeM3.Should().BeGreaterThan(0m);
            pd.ToString().Should().NotBeEmpty();
            pd.ConvertTo(du).Should().Be(pd);
            foreach (var targetDu in allDimUnits)
            {
                pd.ConvertTo(targetDu).IsInitialized.Should().BeTrue();
            }
        }

        var pdNoWeight = PhysicalDimensions.Create(50m, 40m, 30m, DimensionUnit.Centimeter).Value;
        Action badPdUnit = () => pdNoWeight.ConvertTo((DimensionUnit)99);
        badPdUnit.Should().Throw<ArgumentOutOfRangeException>();
        pdNoWeight.CalculateVolumetricWeight(0m).IsFailure.Should().BeTrue();
        pdNoWeight.CalculateChargeableWeight().Value.ToKilograms().Should().Be(12m);

        var pdHeavy = PhysicalDimensions.Create(50m, 40m, 30m, DimensionUnit.Centimeter, MassWeight.FromKilograms(25m).Value).Value;
        pdHeavy.ToString().Should().Contain("25 kg");
        pdHeavy.CalculateChargeableWeight().Value.ToKilograms().Should().Be(25m);

        var pdLight = PhysicalDimensions.Create(50m, 40m, 30m, DimensionUnit.Centimeter, MassWeight.FromKilograms(2m).Value).Value;
        pdLight.CalculateChargeableWeight().Value.ToKilograms().Should().Be(12m);

        // ProductDimensions
        ProductDimensions defProd = default;
        defProd.IsEmpty.Should().BeTrue();
        defProd.VolumeCm3.Should().Be(0m);
        defProd.VolumeM3.Should().Be(0m);
        defProd.GrossWeightLbs.Should().Be(0m);
        defProd.CalculateVolumetricWeightKg().IsFailure.Should().BeTrue();
        defProd.ToString().Should().BeEmpty();

        ProductDimensions.Create(-1m, 1m, 1m, 1m).IsFailure.Should().BeTrue();
        ProductDimensions.Create(1m, -1m, 1m, 1m).IsFailure.Should().BeTrue();
        ProductDimensions.Create(1m, 1m, -1m, 1m).IsFailure.Should().BeTrue();
        ProductDimensions.Create(1m, 1m, 1m, -1m).IsFailure.Should().BeTrue();
        ProductDimensions.Create(100_001m, 1m, 1m, 1m).IsFailure.Should().BeTrue();
        ProductDimensions.Create(1m, 1m, 1m, 1_000_001m).IsFailure.Should().BeTrue();

        var prod = ProductDimensions.Create(50m, 40m, 30m, 10m).Value;
        prod.IsEmpty.Should().BeFalse();
        prod.VolumeM3.Should().Be(0.06m);
        prod.GrossWeightLbs.Should().BeGreaterThan(22m);
        prod.CalculateVolumetricWeightKg(0m).IsFailure.Should().BeTrue();
        prod.CalculateVolumetricWeightKg().Value.Should().Be(12m);
        prod.ToString().Should().Contain("50x40x30 cm");

        // DecimalQuantity
        DecimalQuantity defDq = default;
        defDq.IsEmpty.Should().BeTrue();
        defDq.IsPositive.Should().BeFalse();
        defDq.Add(DecimalQuantity.Zero).IsFailure.Should().BeTrue();
        defDq.Subtract(DecimalQuantity.Zero).IsFailure.Should().BeTrue();

        DecimalQuantity.Zero.IsZero.Should().BeTrue();
        DecimalQuantity.Zero.IsPositive.Should().BeFalse();
        DecimalQuantity.Create(1m, -1).IsFailure.Should().BeTrue();
        DecimalQuantity.Create(1m, 7).IsFailure.Should().BeTrue();
        DecimalQuantity.Create(-1m).IsFailure.Should().BeTrue();
        DecimalQuantity.Create(1_000_000_000_000m).IsFailure.Should().BeTrue();
        DecimalQuantity.Create(1.123m, 2).IsFailure.Should().BeTrue();
        DecimalQuantity.CreatePositive(0m).IsFailure.Should().BeTrue();

        var dq5 = DecimalQuantity.CreatePositive(5.5m).Value;
        dq5.IsPositive.Should().BeTrue();
        dq5.Add(DecimalQuantity.Create(1.5m).Value).Value.Value.Should().Be(7m);
        dq5.Subtract(DecimalQuantity.Create(2m).Value).Value.Value.Should().Be(3.5m);
        dq5.Subtract(DecimalQuantity.Create(10m).Value).IsFailure.Should().BeTrue();

        defDq.CompareTo(default).Should().Be(0);
        defDq.CompareTo(dq5).Should().BeNegative();
        dq5.CompareTo(defDq).Should().BePositive();
        dq5.CompareTo((object?)null).Should().BePositive();
        dq5.CompareTo((object)dq5).Should().Be(0);
        Action badDqCmp = () => dq5.CompareTo("bad");
        badDqCmp.Should().Throw<ArgumentException>();
        var dq5Equal = DecimalQuantity.CreatePositive(5.5m).Value;
        (defDq < dq5).Should().BeTrue();
        (defDq <= dq5).Should().BeTrue();
        (dq5 > defDq).Should().BeTrue();
        (dq5 >= dq5Equal).Should().BeTrue();

        DecimalQuantity.Parse("3.25", CultureInfo.InvariantCulture).Value.Should().Be(3.25m);
        DecimalQuantity.TryParse((string?)null, null, out _).Should().BeFalse();
        DecimalQuantity.TryParse("-1", null, out _).Should().BeFalse();
        DecimalQuantity.TryParse("abc", null, out _).Should().BeFalse();
        Action badDqParse = () => DecimalQuantity.Parse("abc", CultureInfo.InvariantCulture);
        badDqParse.Should().Throw<FormatException>();

        // UnitConversionFactor
        UnitConversionFactor defUcf = default;
        defUcf.IsEmpty.Should().BeTrue();
        defUcf.Ratio.Should().Be(0m);
        defUcf.Convert(10m).IsFailure.Should().BeTrue();
        defUcf.Invert().IsFailure.Should().BeTrue();
        defUcf.ToString().Should().BeEmpty();

        UnitConversionFactor.Identity.Ratio.Should().Be(1m);
        UnitConversionFactor.Create(0m, 1m).IsFailure.Should().BeTrue();
        UnitConversionFactor.Create(1m, 0m).IsFailure.Should().BeTrue();

        var ucf = UnitConversionFactor.Create(1000m, 3m).Value;
        ucf.IsEmpty.Should().BeFalse();
        ucf.Convert(3m, 2).Value.Should().Be(1000m);
        ucf.Convert(0m, 2).Value.Should().Be(0m);
        ucf.Convert(1m, -1).IsFailure.Should().BeTrue();
        ucf.Convert(1m, 7).IsFailure.Should().BeTrue();
        ucf.Convert(decimal.MaxValue, 2).IsFailure.Should().BeTrue();
        ucf.Invert().Value.Numerator.Should().Be(3m);
        ucf.ToString().Should().Be("1000/3");
    }

    [Fact]
    public void CommercialPaymentTerms_And_SpanishFormatting_CoverAllValidationAndCalculationBranches()
    {
        // StandardPaymentTerm
        StandardPaymentTerm.Create(-1).IsFailure.Should().BeTrue();
        StandardPaymentTerm.Create(4000).IsFailure.Should().BeTrue();
        StandardPaymentTerm.Create(30, paymentPercentage: 0m).IsFailure.Should().BeTrue();
        StandardPaymentTerm.Create(30, discountDays: -1, discountPercentage: 2m).IsFailure.Should().BeTrue();
        StandardPaymentTerm.Create(30, discountDays: 30, discountPercentage: 2m).IsFailure.Should().BeTrue();
        StandardPaymentTerm.Create(30, discountDays: 10, discountPercentage: null).IsFailure.Should().BeTrue();
        StandardPaymentTerm.Create(30, discountDays: 10, discountPercentage: 0m).IsFailure.Should().BeTrue();
        StandardPaymentTerm.Create(30, discountDays: null, discountPercentage: 2m).IsFailure.Should().BeTrue();

        var net30 = StandardPaymentTerm.Create(30).Value;
        var invDate = new DateOnly(2026, 3, 10);
        net30.CalculateDiscountExpirationDate(invDate).Should().BeNull();
        net30.CalculateDiscountAmount(1000m, invDate, invDate).Should().Be(0m);

        var twoTenNet30 = StandardPaymentTerm.Create(30, 10, 2m, 50m).Value;
        twoTenNet30.CalculateDueDate(invDate).Should().Be(new DateOnly(2026, 4, 9));
        twoTenNet30.CalculateDiscountExpirationDate(invDate).Should().Be(new DateOnly(2026, 3, 20));
        twoTenNet30.CalculateDiscountAmount(0m, invDate, invDate).Should().Be(0m);
        twoTenNet30.CalculateDiscountAmount(1000m, invDate.AddDays(-1), invDate).Should().Be(0m);
        twoTenNet30.CalculateDiscountAmount(1000m, invDate.AddDays(15), invDate).Should().Be(0m);
        twoTenNet30.CalculateDiscountAmount(1000m, invDate.AddDays(5), invDate).Should().Be(10m);
        twoTenNet30.CalculateNetPayableAmount(1000m, invDate.AddDays(5), invDate).Should().Be(490m);

        // DateDrivenPaymentTerm
        DateDrivenPaymentTerm.Create(0).IsFailure.Should().BeTrue();
        DateDrivenPaymentTerm.Create(32).IsFailure.Should().BeTrue();
        DateDrivenPaymentTerm.Create(15, cutoffDays: -1).IsFailure.Should().BeTrue();
        DateDrivenPaymentTerm.Create(15, cutoffDays: 31).IsFailure.Should().BeTrue();
        DateDrivenPaymentTerm.Create(15, monthsAfterInvoice: -1).IsFailure.Should().BeTrue();
        DateDrivenPaymentTerm.Create(15, monthsAfterInvoice: 121).IsFailure.Should().BeTrue();
        DateDrivenPaymentTerm.Create(15, paymentPercentage: 0m).IsFailure.Should().BeTrue();
        DateDrivenPaymentTerm.Create(15, discountDayOfMonth: 0, discountPercentage: 2m).IsFailure.Should().BeTrue();
        DateDrivenPaymentTerm.Create(15, discountDayOfMonth: 5, discountPercentage: 0m).IsFailure.Should().BeTrue();
        DateDrivenPaymentTerm.Create(15, discountDayOfMonth: null, discountPercentage: 2m).IsFailure.Should().BeTrue();

        // Rollover when candidateDue < invoiceDate and cutoff rollover
        var dd15 = DateDrivenPaymentTerm.Create(15, cutoffDays: 5, monthsAfterInvoice: 0, discountDayOfMonth: 25, discountPercentage: 2m).Value;
        dd15.CalculateDueDate(new DateOnly(2026, 3, 20)).Should().Be(new DateOnly(2026, 4, 15));
        dd15.CalculateDueDate(new DateOnly(2026, 3, 12)).Should().Be(new DateOnly(2026, 4, 15));
        // Discount day 25 > due day 15 -> rolls back to March 25 >= March 20
        dd15.CalculateDiscountExpirationDate(new DateOnly(2026, 3, 20)).Should().Be(new DateOnly(2026, 3, 25));
        dd15.CalculateDiscountAmount(1000m, new DateOnly(2026, 3, 22), new DateOnly(2026, 3, 20)).Should().Be(20m);
        dd15.CalculateDiscountAmount(0m, new DateOnly(2026, 3, 22), new DateOnly(2026, 3, 20)).Should().Be(0m);
        dd15.CalculateDiscountAmount(1000m, new DateOnly(2026, 3, 28), new DateOnly(2026, 3, 20)).Should().Be(0m);

        var ddNoDisc = DateDrivenPaymentTerm.Create(15).Value;
        ddNoDisc.CalculateDiscountExpirationDate(invDate).Should().BeNull();

        // PaymentTermSchedule.AllocateInstallments
        var gross = Money.Create(100m, CurrencyCode.USD).Value;
        PaymentTermSchedule.AllocateInstallments(default, [net30]).IsFailure.Should().BeTrue();
        PaymentTermSchedule.AllocateInstallments(gross, null).IsFailure.Should().BeTrue();
        PaymentTermSchedule.AllocateInstallments(gross, []).IsFailure.Should().BeTrue();
        PaymentTermSchedule.AllocateInstallments(gross, [null!]).IsFailure.Should().BeTrue();
        PaymentTermSchedule.AllocateInstallments(gross, [twoTenNet30]).IsFailure.Should().BeTrue();

        var s1 = StandardPaymentTerm.Create(30, paymentPercentage: 33.33m).Value;
        var s2 = StandardPaymentTerm.Create(60, paymentPercentage: 33.33m).Value;
        var s3 = StandardPaymentTerm.Create(90, paymentPercentage: 33.34m).Value;
        var allocated = PaymentTermSchedule.AllocateInstallments(Money.Create(10.01m, CurrencyCode.USD).Value, [s1, s2, s3]).Value;
        (allocated[0].Amount + allocated[1].Amount + allocated[2].Amount).Should().Be(10.01m);

        // CurrencyLiteralProfile & SpanishMoneyInWords
        default(CurrencyLiteralProfile).ToString().Should().BeEmpty();
        CurrencyLiteralProfile.DOP.ToString().Should().Contain("DOP");
        CurrencyLiteralProfile.USD.IsoCode.Should().Be("USD");
        CurrencyLiteralProfile.EUR.IsoCode.Should().Be("EUR");
        CurrencyLiteralProfile.MXN.IsoCode.Should().Be("MXN");
        CurrencyLiteralProfile.COP.IsoCode.Should().Be("COP");

        CurrencyLiteralProfile.Create(null, "A", "B").IsFailure.Should().BeTrue();
        CurrencyLiteralProfile.Create("AB", "A", "B").IsFailure.Should().BeTrue();
        CurrencyLiteralProfile.Create("GBP", "", "POUNDS").IsFailure.Should().BeTrue();
        CurrencyLiteralProfile.Create("GBP", "POUND", "").IsFailure.Should().BeTrue();
        CurrencyLiteralProfile.Create("gbp", "libra", "libras").Value.IsoCode.Should().Be("GBP");

        CurrencyLiteralProfile.ResolveOrDefault(null).Should().Be(CurrencyLiteralProfile.DOP);
        CurrencyLiteralProfile.ResolveOrDefault("USD").Should().Be(CurrencyLiteralProfile.USD);
        CurrencyLiteralProfile.ResolveOrDefault("EUR").Should().Be(CurrencyLiteralProfile.EUR);
        CurrencyLiteralProfile.ResolveOrDefault("MXN").Should().Be(CurrencyLiteralProfile.MXN);
        CurrencyLiteralProfile.ResolveOrDefault("COP").Should().Be(CurrencyLiteralProfile.COP);
        CurrencyLiteralProfile.ResolveOrDefault("BRL").IsoCode.Should().Be("BRL");

        SpanishMoneyInWords.Format(default(Money)).IsFailure.Should().BeTrue();
        SpanishMoneyInWords.Format(-1m).IsFailure.Should().BeTrue();
        SpanishMoneyInWords.Format(1_000_000_000_000m).IsFailure.Should().BeTrue();
        SpanishMoneyInWords.Format(0m).Value.Should().StartWith("CERO ");
        SpanishMoneyInWords.Format(1m).Value.Should().Contain("UN PESO DOMINICANO");
        SpanishMoneyInWords.Format(100m).Value.Should().StartWith("CIEN ");
        SpanishMoneyInWords.Format(40m).Value.Should().StartWith("CUARENTA ");
        SpanishMoneyInWords.Format(45m).Value.Should().StartWith("CUARENTA Y CINCO ");
        SpanishMoneyInWords.Format(200m).Value.Should().StartWith("DOSCIENTOS ");
        SpanishMoneyInWords.Format(1_000m).Value.Should().StartWith("MIL ");
        SpanishMoneyInWords.Format(1_000_000m).Value.Should().Contain("UN MILLON DE PESOS");
        SpanishMoneyInWords.Format(2_000_000m, includeSonPrefix: true).Value.Should().StartWith("SON: DOS MILLONES DE ");
        SpanishMoneyInWords.Format(2_345_678.50m).Value.Should().Contain("CON 50/100");
        SpanishMoneyInWords.Format(Money.Create(25.99m, CurrencyCode.USD).Value).Value.Should().Contain("DOLARES");
    }

    [Fact]
    public void ContactInfo_Country_ExchangeRate_FileName_HierarchyPath_Barcode_Url_And_Secrets_CoverAllBranches()
    {
        // ContactInfo
        ContactInfo.Empty.IsInitialized.Should().BeTrue();
        ContactInfo.Empty.PrimaryPhone.Should().BeNull();
        ContactInfo.Empty.ToString().Should().BeEmpty();

        ContactInfo.Create(email: "invalid").IsFailure.Should().BeTrue();
        ContactInfo.Create(phone: "abc").IsFailure.Should().BeTrue();
        ContactInfo.Create(secondaryPhone: "abc").IsFailure.Should().BeTrue();
        ContactInfo.Create(website: "https://" + new string('a', 2050) + ".com").IsFailure.Should().BeTrue();
        ContactInfo.Create(website: "https://ex\uD800.com").IsFailure.Should().BeTrue();
        ContactInfo.Create(website: "https://ex ample.com").IsFailure.Should().BeTrue();
        ContactInfo.Create(website: ":bad").IsFailure.Should().BeTrue();
        ContactInfo.Create(website: "javascript:alert(1)").IsFailure.Should().BeTrue();
        ContactInfo.Create(website: "https://user:pass@example.com").IsFailure.Should().BeTrue();
        ContactInfo.Create(website: "example.com:abc").IsFailure.Should().BeTrue();

        var cHostPort = ContactInfo.Create(secondaryPhone: "+18095550199", website: "ericksonlopez.dev:8443/api").Value;
        cHostPort.Website.Should().StartWith("https://ericksonlopez.dev:8443/");
        cHostPort.PrimaryPhone.Should().NotBeNull();
        cHostPort.ToString().Should().Contain("|");
        cHostPort.WithEmail("info@ericksonlopez.dev").IsSuccess.Should().BeTrue();
        cHostPort.WithPhone("+18095550100").IsSuccess.Should().BeTrue();
        cHostPort.WithSecondaryPhone(null).IsSuccess.Should().BeTrue();
        cHostPort.WithWebsite("https://ericksonlopez.dev").IsSuccess.Should().BeTrue();

        // CountryCode & IsoCountry
        CountryCode defCc = default;
        defCc.IsEmpty.Should().BeTrue();
        defCc.Alpha3.Should().BeEmpty();
        defCc.NumericCode.Should().BeEmpty();
        defCc.DgiiCode.Should().BeEmpty();
        defCc.ToIsoCountry().Should().BeNull();

        CountryCode[] presets =
        [
            CountryCode.DO, CountryCode.US, CountryCode.PR, CountryCode.ES, CountryCode.MX,
            CountryCode.CO, CountryCode.PA, CountryCode.CA, CountryCode.CN, CountryCode.BR,
            CountryCode.CL, CountryCode.AR, CountryCode.PE
        ];
        foreach (var cc in presets)
        {
            cc.IsEmpty.Should().BeFalse();
            cc.Alpha3.Should().HaveLength(3);
            cc.NumericCode.Should().HaveLength(3);
            cc.DgiiCode.Should().HaveLength(3);
            cc.ToIsoCountry().Should().NotBeNull();
        }

        CountryCode.Create((string?)null).IsFailure.Should().BeTrue();
        CountryCode.Create("   ".AsSpan()).IsFailure.Should().BeTrue();
        CountryCode.Create("ZZ").IsFailure.Should().BeTrue();
        CountryCode.Create("DOM").Value.Should().Be(CountryCode.DO);
        CountryCode.Create("214").Value.Should().Be(CountryCode.DO);
        CountryCode.Create("Dominican Republic").Value.Should().Be(CountryCode.DO);
        CountryCode.Create("UnknownCountryXYZ").IsFailure.Should().BeTrue();

        CountryCode.DO.CompareTo((object?)null).Should().BePositive();
        CountryCode.DO.CompareTo((object)CountryCode.DO).Should().Be(0);
        Action badCcCmp = () => CountryCode.DO.CompareTo("DO");
        badCcCmp.Should().Throw<ArgumentException>();
        (CountryCode.AR < CountryCode.DO).Should().BeTrue();
        (CountryCode.AR <= CountryCode.DO).Should().BeTrue();
        (CountryCode.US > CountryCode.DO).Should().BeTrue();
        (CountryCode.DO >= CountryCode.DO).Should().BeTrue();

        CountryCode.Parse("DO").Should().Be(CountryCode.DO);
        CountryCode.Parse("DO".AsSpan()).Should().Be(CountryCode.DO);
        CountryCode.TryParse("ZZ", null, out _).Should().BeFalse();
        CountryCode.TryParse("ZZ".AsSpan(), null, out _).Should().BeFalse();
        CountryCode.TryParse("DO".AsSpan(), null, out var parsedDo).Should().BeTrue();
        parsedDo.Should().Be(CountryCode.DO);
        Action badCcParse1 = () => CountryCode.Parse("ZZ");
        badCcParse1.Should().Throw<FormatException>();
        Action badCcParse2 = () => CountryCode.Parse("ZZ".AsSpan());
        badCcParse2.Should().Throw<FormatException>();

        IsoCountry.UnitedStates.Alpha2.Should().Be("US");
        IsoCountry.PuertoRico.Alpha2.Should().Be("PR");
        IsoCountry.Spain.Alpha2.Should().Be("ES");
        IsoCountry.Create("DO").Value.Should().Be(IsoCountry.DominicanRepublic);
        IsoCountry.FromCode(null).IsFailure.Should().BeTrue();
        IsoCountry.FromCode(new string('X', 150)).IsFailure.Should().BeTrue();
        IsoCountry.FromCode("NoSuchCountry").IsFailure.Should().BeTrue();
        IsoCountry.TryGetByAlpha2((string?)null, out _).Should().BeFalse();
        IsoCountry.TryGetByAlpha3(null, out _).Should().BeFalse();
        IsoCountry.TryGetByDgiiCode(null, out _).Should().BeFalse();
        IsoCountry.TryGetByDgiiCode("32", out var argByNum).Should().BeTrue();
        argByNum!.Alpha2.Should().Be("AR");
        IsoCountry.TryGetByName(null, out _).Should().BeFalse();
        IsoCountry.TryGetByAlpha2("ABC".AsSpan(), out _).Should().BeFalse();
        IsoCountry.TryGetByAlpha2("1!".AsSpan(), out _).Should().BeFalse();
        IsoCountry.TryGetByAlpha2("do".AsSpan(), out var doSpan).Should().BeTrue();
        doSpan.Should().Be(IsoCountry.DominicanRepublic);

        // ExchangeRate
        ExchangeRate defFx = default;
        defFx.Inverse().IsFailure.Should().BeTrue();
        defFx.ToString().Should().BeEmpty();

        var fx1 = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 59m).Value;
        var fx2 = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.EUR, 0.92m).Value;
        var fx3 = ExchangeRate.Create(CurrencyCode.EUR, CurrencyCode.DOP, 64m).Value;
        fx1.Convert(Money.Create(10m, CurrencyCode.EUR).Value).IsFailure.Should().BeTrue();
        fx1.Convert(Money.Zero(CurrencyCode.USD)).Value.Amount.Should().Be(0m);
        fx1.Inverse().IsSuccess.Should().BeTrue();

        defFx.CompareTo(default).Should().Be(0);
        defFx.CompareTo(fx1).Should().BeNegative();
        fx1.CompareTo(defFx).Should().BePositive();
        fx1.CompareTo(fx3).Should().NotBe(0);
        fx1.CompareTo(fx2).Should().NotBe(0);
        fx1.CompareTo((object?)null).Should().BePositive();
        fx1.CompareTo((object)fx1).Should().Be(0);
        Action badFxCmp = () => fx1.CompareTo("bad");
        badFxCmp.Should().Throw<ArgumentException>();
        var fx1Equal = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 59m).Value;
        (fx3 < fx1).Should().BeTrue();
        (fx3 <= fx1).Should().BeTrue();
        (fx1 > fx3).Should().BeTrue();
        (fx1 >= fx1Equal).Should().BeTrue();

        // FileName
        FileName.Create("README").Value.Extension.Should().BeEmpty();
        FileName.Create("report.pdf").Value.Extension.Should().Be(".pdf");
        FileName.Create(new string('a', 1030)).IsFailure.Should().BeTrue();
        FileName.Create("bad\0name.txt").IsFailure.Should().BeTrue();
        FileName.Create("bad?name.txt").IsFailure.Should().BeTrue();
        FileName.Create("trailing.txt ").IsFailure.Should().BeTrue();
        FileName.Create(".").IsFailure.Should().BeTrue();
        FileName.Create("..").IsFailure.Should().BeTrue();
        FileName.Create("trailing.").IsFailure.Should().BeTrue();
        foreach (string dev in new[] { "CON", "PRN.txt", "AUX", "NUL", "COM1.log", "LPT9", "COM\u00B9" })
        {
            FileName.Create(dev).IsFailure.Should().BeTrue($"Device '{dev}' must be rejected.");
        }

        FileName.Create(new string('é', 140) + ".txt").IsFailure.Should().BeTrue();

        // HierarchyPath
        var root = HierarchyPath.Root("enterprise");
        root.TryAppend(null).IsFailure.Should().BeTrue();
        root.TryAppend(new string('x', 520)).IsFailure.Should().BeTrue();
        root.TryAppend("bad\uD800").IsFailure.Should().BeTrue();
        root.TryAppend("bad\u007F").IsFailure.Should().BeTrue();
        root.TryAppend("bad\u200B").IsFailure.Should().BeTrue();
        root.TryAppend("a b").IsFailure.Should().BeTrue();
        root.TryAppend("..").IsFailure.Should().BeTrue();
        var child = root.Append("dept😀");
        root.IsAncestorOf(child).Should().BeTrue();

        // Barcode & RetailScaleBarcodeParser
        Barcode.Create("96385074", true).Value.Symbology.Should().Be(BarcodeSymbology.Gtin8);
        Barcode.Create("96385075", true).IsFailure.Should().BeTrue();
        Barcode.Create("036000291452", true).Value.Symbology.Should().Be(BarcodeSymbology.UpcA);
        Barcode.Create("4006381333931", true).Value.Symbology.Should().Be(BarcodeSymbology.Ean13);
        Barcode.Create("10012345678902", true).Value.Symbology.Should().Be(BarcodeSymbology.Gtin14);
        Barcode.Create("ABC-12345", true).Value.Symbology.Should().Be(BarcodeSymbology.Code128);
        Barcode.Create("ABC-12345").Value.TryParseRetailScale(out _).Should().BeFalse();

        Barcode.CreateGtin("").IsFailure.Should().BeTrue();
        Barcode.CreateGtin("12345").IsFailure.Should().BeTrue();
        Barcode.CreateGtin("96385075").IsFailure.Should().BeTrue();
        Barcode.CreateGtin("96385074").IsSuccess.Should().BeTrue();
        Barcode.IsValidGs1CheckDigit("96385074").Should().BeTrue();
        Barcode.IsValidGs1CheckDigit("123").Should().BeFalse();

        string scalePayload = "211234501500";
        int scaleDv = RetailScaleBarcodeParser.ComputeGs1CheckDigit(scalePayload);
        string validScale = $"{scalePayload}{scaleDv}";
        Barcode.CreateWeighted(validScale).Value.IsRetailScaleBarcode.Should().BeTrue();
        Barcode.CreateWeighted("123").IsFailure.Should().BeTrue();
        Barcode.Create(validScale).Value.TryParseRetailScale(out var scaleData).Should().BeTrue();
        scaleData.EmbeddedWeight.Should().Be(1.5m);
        scaleData.RawMeasureValue.Should().Be(1500);
        scaleData.CheckDigit.Should().Be(scaleDv);
        default(RetailScaleBarcodeData).ToString().Should().BeEmpty();
        scaleData.ToString().Should().Be(validScale);

        string pricePayload = "291234501999";
        string validPriceScale = $"{pricePayload}{RetailScaleBarcodeParser.ComputeGs1CheckDigit(pricePayload)}";
        RetailScaleBarcodeParser.Parse(validPriceScale).Value.EmbeddedPrice.Should().Be(19.99m);
        RetailScaleBarcodeParser.Parse(validScale, RetailScaleEncodingMode.WeightHundredthsPound).Value.EmbeddedWeight.Should().Be(15m);
        RetailScaleBarcodeParser.Parse(validScale, (RetailScaleEncodingMode)99).IsFailure.Should().BeTrue();
        RetailScaleBarcodeParser.Parse("").IsFailure.Should().BeTrue();
        RetailScaleBarcodeParser.Parse("123").IsFailure.Should().BeTrue();
        RetailScaleBarcodeParser.Parse("4006381333931").IsFailure.Should().BeTrue();
        RetailScaleBarcodeParser.Parse($"{scalePayload}{(scaleDv + 1) % 10}").IsFailure.Should().BeTrue();
        RetailScaleBarcodeParser.ComputeGs1CheckDigit("").Should().Be(-1);

        // WebsiteUrl
        WebsiteUrl.Create("https://ex ample.com").IsFailure.Should().BeTrue();
        WebsiteUrl.Create("ericksonlopez.dev:8443/health").Value.Host.Should().Be("ericksonlopez.dev");
        WebsiteUrl.Create("ericksonlopez.dev:abc/health").IsFailure.Should().BeTrue();
        WebsiteUrl.Create("ericksonlopez.dev/path:123").IsFailure.Should().BeTrue();
        WebsiteUrl.Create("localhost:8080/api").IsFailure.Should().BeTrue();
        WebsiteUrl.Create("https://admin:secret@ericksonlopez.dev").IsFailure.Should().BeTrue();

        // StringPipeline & Secret Value Objects
        StringPipeline.ContainsUnpairedSurrogate("😀").Should().BeFalse();
        StringPipeline.ContainsUnpairedSurrogate("\uD83D").Should().BeTrue();
        StringPipeline.ContainsUnpairedSurrogate("\uDE00").Should().BeTrue();
        StringPipeline.FixedTimeEquals(null, null).Should().BeTrue();
        StringPipeline.FixedTimeEquals("a", null).Should().BeFalse();
        StringPipeline.FixedTimeCompareTo(null, null).Should().Be(0);
        StringPipeline.FixedTimeCompareTo(null, "a").Should().BeNegative();
        StringPipeline.FixedTimeCompareTo("a", null).Should().BePositive();
        StringPipeline.FixedTimeCompareTo("ab", "abc").Should().BeNegative();
        StringPipeline.FixedTimeCompareTo("abc", "ab").Should().BePositive();

        var pwd1 = PasswordHash.Create("$2b$12$abcdefghijklmnopqrstuv1234567890").Value;
        var pwd2 = PasswordHash.Create("$2b$12$zzzzzzzzzzzzzzzzzzzzzz1234567890").Value;
        pwd1.CompareTo(null).Should().BePositive();
        pwd1.CompareTo(pwd1).Should().Be(0);
        pwd1.CompareTo(pwd2).Should().BeNegative();
        PasswordHash.Create(new string('a', 1050)).IsFailure.Should().BeTrue();
        PasswordHash.Create("$2b$12$bad\uD800hash1234567890").IsFailure.Should().BeTrue();
        PasswordHash.Create("$2b$12$bad hash12345678901234").IsFailure.Should().BeTrue();
        PasswordHash.Create("$2b$12$badéhash12345678901234").IsFailure.Should().BeTrue();
        PasswordHash.Create("plain_not_kdf_123456789012345").IsFailure.Should().BeTrue();

        var hmac1 = HmacSha256Hash.Hydrate(new string('a', 64));
        var hmac2 = HmacSha256Hash.Hydrate(new string('b', 64));
        hmac1.CompareTo(null).Should().BePositive();
        hmac1.CompareTo(hmac1).Should().Be(0);
        hmac1.CompareTo(hmac2).Should().BeNegative();
        Action badHydrate = () => HmacSha256Hash.Hydrate("not-hex");
        badHydrate.Should().Throw<ArgumentException>();

        var lk1 = LicenseKey.Create("ABCD-1234").Value;
        var lk2 = LicenseKey.Create("ABCD-EFGH-5678").Value;
        lk1.CompareTo(null).Should().BePositive();
        lk1.CompareTo(lk1).Should().Be(0);
        lk1.CompareTo(lk2).Should().NotBe(0);
        lk1.ToMaskedString().Should().Be("AB**-****");
        lk2.ToMaskedString().Should().Be("XXXX-XXXX-5678");
    }

    [Fact]
    public void Money_HierarchyPath_Sku_SwiftBic_CurrencyCode_And_StringValueObjects_CoverRemainingBranches()
    {
        // Money precision scales N0..N6, ToFormattedString symbols, Round/RoundCommercial/RoundDop, Parse prefix & suffix
        default(Money).ToFormattedString().Should().BeEmpty();
        Money.Create(100m, CurrencyCode.DOP).Value.ToFormattedString().Should().StartWith("RD$ ");
        Money.Create(100m, CurrencyCode.USD).Value.ToFormattedString().Should().StartWith("US$ ");
        Money.Create(100m, CurrencyCode.EUR).Value.ToFormattedString().Should().StartWith("€ ");
        Money.Create(100m, CurrencyCode.GBP).Value.ToFormattedString().Should().StartWith("GBP ");

        for (int scale = 0; scale <= 6; scale++)
        {
            decimal frac = scale == 0 ? 12m : 12m + (1m / (decimal)Math.Pow(10, scale));
            var scaled = Money.Create(frac, CurrencyCode.USD, scale).Value;
            scaled.ToString().Should().Contain("USD");
            scaled.ToFormattedString().Should().Contain("US$");
        }

        var usdNegTiny = Money.Create(-0.001m, CurrencyCode.USD, 4).Value;
        usdNegTiny.Round(2).Amount.Should().Be(0m);
        usdNegTiny.RoundCommercial(2).Amount.Should().Be(0m);
        usdNegTiny.RoundDop().Should().Be(usdNegTiny);

        var dopNegTiny = Money.Create(-0.001m, CurrencyCode.DOP, 4).Value;
        dopNegTiny.RoundDop().Amount.Should().Be(0m);
        var dopVal = Money.Create(10.555m, CurrencyCode.DOP, 4).Value;
        dopVal.RoundDop().Amount.Should().Be(10.56m);

        Money.Parse("USD 125.50", CultureInfo.InvariantCulture).Amount.Should().Be(125.50m);
        Money.Parse("125.50 USD".AsSpan(), CultureInfo.InvariantCulture).Amount.Should().Be(125.50m);
        Money.TryParse((string?)null, null, out _).Should().BeFalse();
        Money.TryParse("   ", null, out _).Should().BeFalse();
        Money.TryParse("100USD", null, out _).Should().BeFalse();
        Money.TryParse("ZZZ 100", null, out _).Should().BeFalse();

        var maxMoney = Money.Create(999_999_999_999_999.99m, CurrencyCode.USD).Value;
        maxMoney.Divide(0.0001m).IsFailure.Should().BeTrue();
        maxMoney.Divide(0.000000000000001m).IsFailure.Should().BeTrue();
        maxMoney.Add(maxMoney).IsFailure.Should().BeTrue();
        (-maxMoney).Subtract(maxMoney).IsFailure.Should().BeTrue();
        maxMoney.TryMultiply(100_000_000_000_000_000m).IsFailure.Should().BeTrue();
        Action ovfDisc = () => maxMoney.ApplyDiscount(-100_000_000_000_000_000m);
        ovfDisc.Should().Throw<DomainException>();
        Action ovfTax = () => maxMoney.CalculateTax(100_000_000_000_000_000m);
        ovfTax.Should().Throw<DomainException>();
        Action ovfWithTax = () => maxMoney.WithTax(100_000_000_000_000_000m);
        ovfWithTax.Should().Throw<DomainException>();
        maxMoney.Allocate(int.MaxValue / 2, int.MaxValue / 2).Should().HaveCount(2);

        // CurrencyCode Span Create & CompareTo, SwiftBic edge branches
        CurrencyCode.Create("   ".AsSpan()).IsFailure.Should().BeTrue();
        CurrencyCode.Create("USD".AsSpan()).Value.Should().Be(CurrencyCode.USD);
        CurrencyCode.Create("ZZZ".AsSpan()).IsFailure.Should().BeTrue();
        CurrencyCode.Create("   ZZZ   ").IsFailure.Should().BeTrue();
        CurrencyCode.Create("U\u0001D").IsFailure.Should().BeTrue();
        default(CurrencyCode).CompareTo(default).Should().Be(0);
        default(CurrencyCode).CompareTo(CurrencyCode.USD).Should().BeNegative();
        CurrencyCode.USD.CompareTo(default).Should().BePositive();
        CurrencyCode.USD.CompareTo((object?)null).Should().BePositive();

        SwiftBic.Create(new string(' ', 40) + "BAD").IsFailure.Should().BeTrue();
        SwiftBic.Create("BNPAZZFF").IsFailure.Should().BeTrue();
        SwiftBic.Create("BNPAUS0F").IsFailure.Should().BeTrue();
        SwiftBic.Create("BNPAUS1F").IsFailure.Should().BeTrue();
        SwiftBic.Create("BNPAUS3N$XX").IsFailure.Should().BeTrue();
        SwiftBic.Create("bnpafrpp").Value.Value.Should().Be("BNPAFRPP");

        // HierarchyPath Root, Create & ValidateRawSegment branches
        HierarchyPath.Root(null).IsRoot.Should().BeTrue();
        HierarchyPath.Root("   ").IsRoot.Should().BeTrue();
        Action rootTooLong = () => HierarchyPath.Root(new string('a', 4100));
        rootTooLong.Should().Throw<ArgumentException>();
        Action rootUnpaired = () => HierarchyPath.Root("bad\uD800");
        rootUnpaired.Should().Throw<ArgumentException>();
        Action rootCtrl = () => HierarchyPath.Root("bad\u0001");
        rootCtrl.Should().Throw<ArgumentException>();
        Action rootSpace = () => HierarchyPath.Root("bad seg");
        rootSpace.Should().Throw<ArgumentException>();
        Action rootTraversal = () => HierarchyPath.Root("..");
        rootTraversal.Should().Throw<ArgumentException>();
        Action rootNearMax = () => HierarchyPath.Root(new string('a', 4095));
        rootNearMax.Should().Throw<ArgumentException>();

        HierarchyPath.Create(new string('a', 9000)).IsFailure.Should().BeTrue();
        HierarchyPath.Create("/bad\uD800/").IsFailure.Should().BeTrue();
        HierarchyPath.Create("/" + new string('a', 4096) + "/").IsFailure.Should().BeTrue();
        HierarchyPath.Create("/bad\u0001/").IsFailure.Should().BeTrue();
        HierarchyPath.Create("/bad\u200B/").IsFailure.Should().BeTrue();
        HierarchyPath.Create("/" + string.Join("/", System.Linq.Enumerable.Repeat("s", 70)) + "/").IsFailure.Should().BeTrue();

        // SKU.Generate & IsAutoGenerated
        SKU.Create("SIMPLE").Value.IsAutoGenerated.Should().BeFalse();
        SKU.Create("trailing-").Value.IsAutoGenerated.Should().BeFalse();
        SKU.Generate((string?)null, 1).IsFailure.Should().BeTrue();
        SKU.Generate("   ".AsSpan(), 1).IsFailure.Should().BeTrue();
        SKU.Generate("ELEC", 0).IsFailure.Should().BeTrue();
        SKU.Generate("ELEC", 1, 0).IsFailure.Should().BeTrue();
        SKU.Generate("ELEC", 1, 13).IsFailure.Should().BeTrue();
        SKU.Generate("ABCDEFGHIJKLMNOPQ", 1).IsFailure.Should().BeTrue();
        SKU.Generate("EL$C", 1).IsFailure.Should().BeTrue();
        var genSku = SKU.Generate("elec_1", 42, 6).Value;
        genSku.Value.Should().Be("ELEC_1-000042");
        genSku.IsAutoGenerated.Should().BeTrue();

        // Subject & Comment / Note / MessageBody
        Subject.Create("Quarterly\r\nAudit").IsFailure.Should().BeTrue();
        Subject.Create("bad\uD800").IsFailure.Should().BeTrue();
        Comment.Create("bad\uD800").IsFailure.Should().BeTrue();
        Note.Create("bad\uD800").IsFailure.Should().BeTrue();
        MessageBody.Create("bad\uD800").IsFailure.Should().BeTrue();

        // DiscountRate, TaxRate, Percentage FromFraction, CompareTo(default), TryFormat(default), Parse(Span)
        DiscountRate.FromFraction(-0.1m).IsFailure.Should().BeTrue();
        DiscountRate.FromFraction(1.1m).IsFailure.Should().BeTrue();
        var dr10 = DiscountRate.FromFraction(0.10m).Value;
        default(DiscountRate).CompareTo(default).Should().Be(0);
        default(DiscountRate).CompareTo(dr10).Should().BeNegative();
        dr10.CompareTo(default).Should().BePositive();
        Span<char> rateBuf = stackalloc char[16];
        default(DiscountRate).TryFormat(rateBuf, out int drW, default, null).Should().BeTrue();
        drW.Should().Be(0);
        DiscountRate.Parse("15%".AsSpan(), CultureInfo.InvariantCulture).Value.Should().Be(15m);
        Action badDrSpan1 = () => DiscountRate.Parse("   ".AsSpan(), CultureInfo.InvariantCulture);
        badDrSpan1.Should().Throw<FormatException>();
        Action badDrSpan2 = () => DiscountRate.Parse("999%".AsSpan(), CultureInfo.InvariantCulture);
        badDrSpan2.Should().Throw<FormatException>();

        TaxRate.FromFraction(-0.1m).IsFailure.Should().BeTrue();
        TaxRate.FromFraction(1.1m).IsFailure.Should().BeTrue();
        var tr18 = TaxRate.FromFraction(0.18m).Value;
        default(TaxRate).CompareTo(default).Should().Be(0);
        default(TaxRate).CompareTo(tr18).Should().BeNegative();
        tr18.CompareTo(default).Should().BePositive();
        default(TaxRate).TryFormat(rateBuf, out int trW, default, null).Should().BeTrue();
        trW.Should().Be(0);
        TaxRate.Parse("18%".AsSpan(), CultureInfo.InvariantCulture).Value.Should().Be(18m);
        Action badTrSpan1 = () => TaxRate.Parse("   ".AsSpan(), CultureInfo.InvariantCulture);
        badTrSpan1.Should().Throw<FormatException>();
        Action badTrSpan2 = () => TaxRate.Parse("999%".AsSpan(), CultureInfo.InvariantCulture);
        badTrSpan2.Should().Throw<FormatException>();

        var pct25 = Percentage.FromFraction(0.25m).Value;
        default(Percentage).CompareTo(default).Should().Be(0);
        default(Percentage).CompareTo(pct25).Should().BeNegative();
        pct25.CompareTo(default).Should().BePositive();
        default(Percentage).TryFormat(rateBuf, out int pctW, default, null).Should().BeTrue();
        pctW.Should().Be(0);
        Percentage.Parse("25%".AsSpan(), CultureInfo.InvariantCulture).Value.Should().Be(25m);
        Action badPctSpan1 = () => Percentage.Parse("   ".AsSpan(), CultureInfo.InvariantCulture);
        badPctSpan1.Should().Throw<FormatException>();
        Action badPctSpan2 = () => Percentage.Parse("999%".AsSpan(), CultureInfo.InvariantCulture);
        badPctSpan2.Should().Throw<FormatException>();

        // ExchangeRate max & underflow inverse
        default(ExchangeRate).IsEmpty.Should().BeTrue();
        ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 2_000_000_000_000_000_000m).IsFailure.Should().BeTrue();
        ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 1_000_000_000_000_000_000m).Value.Inverse().IsFailure.Should().BeTrue();
        ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 0.000000000001m).Value.Inverse().IsSuccess.Should().BeTrue();

        // MassWeight all 6 WeightUnits ToString & cross-unit ConvertTo
        WeightUnit[] allWUnits = [WeightUnit.Milligram, WeightUnit.Gram, WeightUnit.Kilogram, WeightUnit.MetricTon, WeightUnit.Ounce, WeightUnit.Pound];
        foreach (var wu in allWUnits)
        {
            var mw = MassWeight.Create(10m, wu).Value;
            mw.ToString().Should().NotBeEmpty();
            foreach (var targetWu in allWUnits)
            {
                mw.ConvertTo(targetWu).IsInitialized.Should().BeTrue();
            }
        }

        // FileName all invalid characters & Win32 reserved device names
        foreach (char badCh in new[] { '\\', '/', ':', '*', '?', '"', '<', '>', '|' })
        {
            FileName.Create($"doc{badCh}1.txt").IsFailure.Should().BeTrue();
        }
        foreach (string dev in new[] { "COM0", "COM5.txt", "LPT0", "LPT4.doc", "CON  .txt" })
        {
            FileName.Create(dev).IsFailure.Should().BeTrue();
        }
        FileName.Create("DATA.txt").IsSuccess.Should().BeTrue();

        // Money validation & rounding overflow edge cases
        Money.Create(10m, CurrencyCode.USD, -1).IsFailure.Should().BeTrue();
        Money.Create(10m, CurrencyCode.USD, 7).IsFailure.Should().BeTrue();
        Money.Create(999_999_999_999_999.999m, CurrencyCode.USD, 2).IsFailure.Should().BeTrue();
        Money.Create(-10.01m, CurrencyCode.USD).Value.Allocate(1, 1, 1).Should().HaveCount(3);

        // LocaleCode 1-part, 4-letter script, numeric region & non-letter 4-char subtag
        LocaleCode.Create("es").Value.Value.Should().Be("es");
        LocaleCode.Create("zh_hans_cn").Value.Value.Should().Be("zh-Hans-CN");
        LocaleCode.Create("es-419").Value.Value.Should().Be("es-419");
        LocaleCode.Create("zh-han1-cn").IsFailure.Should().BeTrue();

        // Range<T> NaN (double, float, Half) & default CompareTo
        Range<double>.Create(double.NaN, 1.0).IsFailure.Should().BeTrue();
        Range<double>.Create(0.0, double.NaN).IsFailure.Should().BeTrue();
        Range<float>.Create(float.NaN, 1f).IsFailure.Should().BeTrue();
        Range<Half>.Create(Half.NaN, (Half)1).IsFailure.Should().BeTrue();
        var rInt = Range<int>.Create(1, 10).Value;
        default(Range<int>).CompareTo(default).Should().Be(0);
        default(Range<int>).CompareTo(rInt).Should().BeNegative();
        rInt.CompareTo(default).Should().BePositive();

        // TimeRange uninitialized & midnight-crossing branches
        var trDay = TimeRange.Create(new TimeOnly(9, 0), new TimeOnly(17, 0)).Value;
        var trNight = TimeRange.Create(new TimeOnly(22, 0), new TimeOnly(2, 0), allowOvernight: true).Value;
        default(TimeRange).Contains(new TimeOnly(12, 0)).Should().BeFalse();
        default(TimeRange).Overlaps(trDay).Should().BeFalse();
        trDay.Overlaps(default).Should().BeFalse();
        default(TimeRange).CompareTo(default).Should().Be(0);
        default(TimeRange).CompareTo(trDay).Should().BeNegative();
        trDay.CompareTo(default).Should().BePositive();
        trNight.Contains(new TimeOnly(23, 30)).Should().BeTrue();
        trNight.Overlaps(trDay).Should().BeFalse();
        trDay.Overlaps(trNight).Should().BeFalse();

        // StringValueObject FormD->FormC normalization & NFC expansion > 20,000 guard
        FirstName.Create("Jose\u0301").Value.Value.Should().Be("José");
        Action svoUnpaired = () => _ = new ProbeStringVo("bad\uD800");
        svoUnpaired.Should().Throw<ArgumentException>();
        Action svoNfcOverflow = () => _ = new ProbeStringVo(new string('\u0F43', 12_000));
        svoNfcOverflow.Should().Throw<ArgumentException>();

        // Country, Comment, Note, MessageBody, PhoneNumber, Email
        Country.CreateNormalized("   ".AsSpan()).IsFailure.Should().BeTrue();
        var doCountry = Country.Create("DO").Value;
        doCountry.ToCountryCode().Should().Be(CountryCode.DO);
        doCountry.ToIsoCountry().Should().Be(IsoCountry.DominicanRepublic);

        Comment.Create(new string('a', 45_000)).IsFailure.Should().BeTrue();
        Comment.Create("Valid comment").Value.ToString().Should().Be("Valid comment");
        Note.Create(new string('a', 45_000)).IsFailure.Should().BeTrue();
        Note.Create("Valid note").Value.ToString().Should().Be("Valid note");
        MessageBody.Create(new string('a', 45_000)).IsFailure.Should().BeTrue();
        MessageBody.Create("Valid message").Value.ToString().Should().Be("Valid message");

        Email.Create("a..b@example.com").IsFailure.Should().BeTrue();
        Email.Create("user@-example.com").IsFailure.Should().BeTrue();
        Email.Create("user@example-.com").IsFailure.Should().BeTrue();
        var em = Email.Create("audit@ericksonlopez.dev").Value;
        em.ToString("G", CultureInfo.InvariantCulture).Should().Be("audit@ericksonlopez.dev");
        em.ToString("M", CultureInfo.InvariantCulture).Should().Contain("*");
        em.ToString("X", CultureInfo.InvariantCulture).Should().Be("audit@ericksonlopez.dev");
        default(Email).ToString().Should().BeEmpty();
        default(Email).ToString("M", CultureInfo.InvariantCulture).Should().BeEmpty();
        default(Email).ToMaskedString().Should().BeEmpty();

        var phShort = PhoneNumber.Create("+18095550101").Value;
        phShort.ToString("G", CultureInfo.InvariantCulture).Should().Be("+18095550101");
        phShort.ToString("M", CultureInfo.InvariantCulture).Should().Contain("*");
        phShort.ToString("X", CultureInfo.InvariantCulture).Should().Be("+18095550101");
        default(PhoneNumber).ToString().Should().BeEmpty();
        default(PhoneNumber).ToMaskedString().Should().BeEmpty();

        // Direct IParsable<T> (without ISpanParsable<T>) overload coverage
        AssertIParsableOnly<Money>("100.50 USD", "BAD");
        AssertIParsableOnly<CurrencyCode>("USD", "ZZZ");
        AssertIParsableOnly<CountryCode>("DO", "123");
        AssertIParsableOnly<Email>("audit@ericksonlopez.dev", "bad-email");
        AssertIParsableOnly<PhoneNumber>("+18095550101", "000");
        AssertIParsableOnly<MassWeight>("10 kg", "bad");
        AssertIParsableOnly<Quantity>("10", "-5");
        AssertIParsableOnly<DecimalQuantity>("12.5", "-1");
        AssertIParsableOnly<Percentage>("25", "999");
        AssertIParsableOnly<TaxRate>("18", "999");
        AssertIParsableOnly<DiscountRate>("10", "999");
        AssertIParsableOnly<BusinessDate>("2026-03-10", "bad");
        AssertIParsableOnly<DateRange>("[2026-01-01 .. 2026-01-31]", "bad");
        AssertIParsableOnly<TimeRange>("[09:00:00 .. 17:00:00]", "bad");
        AssertIParsableOnly<GeoCoordinate>("18.4861, -69.9312", "bad");

        // Money remaining zero/scale/overflow-fallback branches
        Money.Create(10m, CurrencyCode.USD, 1).Value.ToFormattedString().Should().Contain("10.0");
        Money.Create(0m, CurrencyCode.USD).Value.Divide(5m).Value.Amount.Should().Be(0m);
        Money.Create(10m, CurrencyCode.USD).Value.ApplyDiscount(100m).Amount.Should().Be(0m);
        Money.Create(0m, CurrencyCode.USD).Value.CalculateTax(18m).Amount.Should().Be(0m);
        Money.Create(0m, CurrencyCode.USD).Value.WithTax(18m).Amount.Should().Be(0m);
        Money.Create(100m, CurrencyCode.USD).Value.Subtract(Money.Create(100m, CurrencyCode.USD).Value).Value.Amount.Should().Be(0m);
        Money.TryParse("10.1234567 USD", CultureInfo.InvariantCulture, out _).Should().BeFalse();
        Money.TryParse("USD 10.1234567", CultureInfo.InvariantCulture, out _).Should().BeFalse();
        var bigScale6 = Money.Create(999_999_999_999_999.123456m, CurrencyCode.USD, 6).Value;
        bigScale6.Allocate(1_000_000_000, 1_000_000_000).Should().HaveCount(2);

        // ContactInfo remaining branches
        var ciFull = ContactInfo.Create("a@b.com", "+18095550101", "+18095550102", "https://example.com").Value;
        ciFull.WithEmail(null).IsSuccess.Should().BeTrue();
        ciFull.WithPhone(null).IsSuccess.Should().BeTrue();
        ciFull.WithSecondaryPhone(null).IsSuccess.Should().BeTrue();
        ciFull.WithWebsite(null).IsSuccess.Should().BeTrue();
        ContactInfo.Empty.ToMaskedString().Should().BeEmpty();
        ContactInfo.Create("a@b.com", null, null, null).Value.ToMaskedString().Should().Contain("-");
        ContactInfo.Create(null, "+18095550101", null, null).Value.ToMaskedString().Should().Contain("-");
        ContactInfo.Create(null, null, null, "example.com:8080/path").IsSuccess.Should().BeTrue();
        ContactInfo.Create(null, null, null, "example.com:80a0/path").IsFailure.Should().BeTrue();
        ContactInfo.Create(null, null, null, "example.com:123456/path").IsFailure.Should().BeTrue();
        ContactInfo.Create(null, null, null, ":bad").IsFailure.Should().BeTrue();
        ContactInfo.Create(null, null, null, new string('a', 2100)).IsFailure.Should().BeTrue();
        ContactInfo.Create(null, null, null, "https://ex\uD800ample.com").IsFailure.Should().BeTrue();
        ContactInfo.Create(null, null, null, "https://ex ample.com").IsFailure.Should().BeTrue();

        // HierarchyPath remaining length, depth & Unicode category branches
        Action rootTooLong4100 = () => _ = HierarchyPath.Root(new string('a', 4100));
        rootTooLong4100.Should().Throw<ArgumentException>();
        Action rootExpandedTooLong = () => _ = HierarchyPath.Root(new string('\u0F43', 2500));
        rootExpandedTooLong.Should().Throw<ArgumentException>();
        HierarchyPath.Root(new string('a', 3800)).TryAppend(new string('b', 400)).IsFailure.Should().BeTrue();
        HierarchyPath.Create("/seg\u200Bment/").IsFailure.Should().BeTrue();
        HierarchyPath.Create("/seg\u0085ment/").IsFailure.Should().BeTrue();
        HierarchyPath.Create("/seg\tment/").IsFailure.Should().BeTrue();
        HierarchyPath.Create("/seg\U0001F600ment/").IsSuccess.Should().BeTrue();

        // Final micro-gap lines across Barcode, Comment/Note/MessageBody, CurrencyCode, Email, FileName, Formatting, Hmac, IsoCountry, Money, NumericValidation, Percentage, Quantity, SingleVo, StringVo, SwiftBic, TenantCode, VehicleVin, WebsiteUrl
        Barcode.Create("12345678", enforceGs1CheckDigitForNumeric: false).Value.Symbology.Should().Be(BarcodeSymbology.Code128);
        Barcode.Create("ABC-12345").Value.Symbology.Should().Be(BarcodeSymbology.Code128);
        Comment.Create("hi\u0085there").IsFailure.Should().BeTrue();
        MessageBody.Create("hi\u0085there").IsFailure.Should().BeTrue();
        Note.Create("hi\u0085there").IsFailure.Should().BeTrue();
        CurrencyCode.Create("  ZZZ  ").IsFailure.Should().BeTrue();
        CurrencyCode.Create("  ZZZ  ".AsSpan()).IsFailure.Should().BeTrue();
        Email.Create("@example.com").IsFailure.Should().BeTrue();
        Email.Create(".user@example.com").IsFailure.Should().BeTrue();
        Email.Create("user.@example.com").IsFailure.Should().BeTrue();
        FileName.Create("bad*file.txt").IsFailure.Should().BeTrue();
        EricksonLopez.ValueObjects.Formatting.CurrencyLiteralProfile.ResolveOrDefault("DOP").Should().Be(EricksonLopez.ValueObjects.Formatting.CurrencyLiteralProfile.DOP);
        EricksonLopez.ValueObjects.Formatting.SpanishMoneyInWords.Format(1.999m).Value.Should().Contain("DOS");
        EricksonLopez.ValueObjects.Formatting.SpanishMoneyInWords.Format(1_000_005m).Value.Should().Contain("MILLON");
        StringPipeline.ContainsControlCharacters("bad\uD800".AsSpan()).Should().BeTrue();
        HmacSha256Hash.Create(new string('g', 64)).IsFailure.Should().BeTrue();
        Action badHmacHyd = () => HmacSha256Hash.Hydrate(new string('g', 64));
        badHmacHyd.Should().Throw<ArgumentException>();
        IsoCountry.DominicanRepublic.CallingCode.Should().NotBeNullOrEmpty();
        Money.Create(10.5m, CurrencyCode.JPY, 1).Value.ToFormattedString().Should().Contain("10.5");
        NumericValidation.NormalizeZero(-0.00m).Should().Be(0m);
        NumericValidation.NormalizeZero(5m).Should().Be(5m);
        Percentage.FromFraction(-0.1m).IsFailure.Should().BeTrue();
        Percentage.FromFraction(1.5m).IsFailure.Should().BeTrue();
        default(Quantity).CompareTo(default(Quantity)).Should().Be(0);
        default(Quantity).CompareTo(Quantity.Create(5).Value).Should().BeNegative();
        Quantity.Create(5).Value.CompareTo(default(Quantity)).Should().BePositive();
        FirstName.Create("Ana").Value.CompareTo(FirstName.Create("Bob").Value).Should().BeNegative();
        new ProbeStringVo("Jose\u0301").Value.Should().Be("José");
        SwiftBic.Create(new string('A', 300)).IsFailure.Should().BeTrue();
        TenantCode.Create("acme").Value.IsValidDnsSubdomain.Should().BeTrue();
        VehicleVin.Create(new string('1', 300)).IsFailure.Should().BeTrue();
        VehicleVin.Hydrate("111111111?1111111").ModelYear.Should().Be(0);
        WebsiteUrl.Create("example.com:80a0/path").IsFailure.Should().BeTrue();

        // StringPipeline normalize surrogate & RegexMatchTimeoutException, DateDrivenPaymentTerm, GeoCoordinate, PhysicalDimensions & ProductDimensions branches
        StringPipeline.Required<string>("ok", "Field", 1, 10, static s => s, normalize: static _ => "bad\uD800").IsFailure.Should().BeTrue();
        StringPipeline.SafeIsMatch(
            new System.Text.RegularExpressions.Regex(@"^(a+)+$", System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromTicks(1)),
            new string('a', 40) + "!").Should().BeFalse();

        var eomTerm = EricksonLopez.ValueObjects.Commercial.DateDrivenPaymentTerm.Create(31, cutoffDays: 10, monthsAfterInvoice: 0, isEndOfMonth: true).Value;
        eomTerm.CalculateDueDate(new DateOnly(2026, 3, 25)).Month.Should().Be(4);
        var term15 = EricksonLopez.ValueObjects.Commercial.DateDrivenPaymentTerm.Create(dueDayOfMonth: 10, cutoffDays: 0, monthsAfterInvoice: 1, discountDayOfMonth: 25, discountPercentage: 2m).Value;
        term15.CalculateDiscountExpirationDate(new DateOnly(2026, 3, 20)).Should().NotBeNull();
        term15.CalculateDiscountExpirationDate(new DateOnly(2026, 3, 28)).Should().BeNull();
        term15.CalculateDiscountAmount(100m, new DateOnly(2026, 3, 29), new DateOnly(2026, 3, 28)).Should().Be(0m);
        term15.CalculateDiscountAmount(100m, new DateOnly(2026, 3, 19), new DateOnly(2026, 3, 20)).Should().Be(0m);

        GeoCoordinate.Create(double.PositiveInfinity, 0).IsFailure.Should().BeTrue();
        GeoCoordinate.Create(double.NegativeInfinity, 0).IsFailure.Should().BeTrue();
        GeoCoordinate.Create(0, double.PositiveInfinity).IsFailure.Should().BeTrue();
        GeoCoordinate.Create(0, double.NegativeInfinity).IsFailure.Should().BeTrue();
        GeoCoordinate.Create(0, double.NaN).IsFailure.Should().BeTrue();
        GeoCoordinate.Create(-0.0, -0.0).Value.Latitude.Should().Be(0.0);

        PhysicalDimensions.Create(10m, -1m, 10m, DimensionUnit.Centimeter).IsFailure.Should().BeTrue();
        PhysicalDimensions.Create(10m, 10m, -1m, DimensionUnit.Centimeter).IsFailure.Should().BeTrue();
        ProductDimensions.Create(10m, -1m, 10m, 5m).IsFailure.Should().BeTrue();
        ProductDimensions.Create(10m, 10m, -1m, 5m).IsFailure.Should().BeTrue();
        ProductDimensions.Create(10m, 10m, 10m, -1m).IsFailure.Should().BeTrue();
        DiscountRate.FromFraction(-0.1m).IsFailure.Should().BeTrue();
        DiscountRate.FromFraction(1.5m).IsFailure.Should().BeTrue();
        TaxRate.FromFraction(-0.1m).IsFailure.Should().BeTrue();
        TaxRate.FromFraction(1.5m).IsFailure.Should().BeTrue();

        // Hostile Second-Pass Regression Tests (RS-002, RS-006, RS-013)
        ContentType.Create("application/json; charset=utf-8").IsSuccess.Should().BeTrue();
        ContentType.Create("application/vnd.custom_v1+json").IsSuccess.Should().BeTrue();
        var tinyMg = MassWeight.Create(1e-23m, WeightUnit.Milligram).Value;
        var zeroMg = MassWeight.Create(0m, WeightUnit.Milligram).Value;
        tinyMg.Equals(zeroMg).Should().BeFalse();
        tinyMg.CompareTo(zeroMg).Should().BePositive();
        zeroMg.CompareTo(tinyMg).Should().BeNegative();

        Action nullCurrParse = () => CurrencyCode.Parse((string)null!);
        nullCurrParse.Should().Throw<FormatException>();
        Action nullEmailParse = () => Email.Parse((string)null!);
        nullEmailParse.Should().Throw<FormatException>();
        Action nullPhoneParse = () => PhoneNumber.Parse((string)null!);
        nullPhoneParse.Should().Throw<FormatException>();
    }

    private static void AssertIParsableOnly<T>(string valid, string invalid)
        where T : IParsable<T>
    {
        T.Parse(valid, CultureInfo.InvariantCulture).Should().NotBeNull();
        T.TryParse(valid, CultureInfo.InvariantCulture, out _).Should().BeTrue();
        T.TryParse(null, CultureInfo.InvariantCulture, out _).Should().BeFalse();
        T.TryParse(invalid, CultureInfo.InvariantCulture, out _).Should().BeFalse();
        Action bad = () => T.Parse(invalid, CultureInfo.InvariantCulture);
        bad.Should().Throw<FormatException>();
    }

    private sealed record ProbeStringVo : StringValueObject<ProbeStringVo>
    {
        public ProbeStringVo(string value) : base(value) { }
    }
}
