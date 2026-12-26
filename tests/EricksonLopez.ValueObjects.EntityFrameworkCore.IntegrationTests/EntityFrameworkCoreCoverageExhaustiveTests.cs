// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwesomeAssertions;
using EricksonLopez.Result;
using Xunit;

namespace EricksonLopez.ValueObjects.EntityFrameworkCore.IntegrationTests;

public sealed class EntityFrameworkCoreCoverageExhaustiveTests
{
    [Fact]
    public void AllNineNewConcreteConverters_RoundTrip_RejectCorruptData_And_RejectUninitializedStructs()
    {
        // 1. BusinessDateValueConverter
        var bdConverter = new BusinessDateValueConverter();
        var bd = BusinessDate.Create(new DateOnly(2026, 6, 15)).Value;
        var bdRaw = (DateOnly)bdConverter.ConvertToProvider(bd)!;
        bdRaw.Should().Be(new DateOnly(2026, 6, 15));
        ((BusinessDate)bdConverter.ConvertFromProvider(bdRaw)!).Should().Be(bd);
        Action bdUninit = () => bdConverter.ConvertToProvider(default(BusinessDate));
        bdUninit.Should().Throw<InvalidOperationException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        Action bdBad = () => bdConverter.ConvertFromProvider(default(DateOnly));
        bdBad.Should().Throw<InvalidOperationException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // 2. CountryCodeValueConverter
        var ccConverter = new CountryCodeValueConverter();
        var ccRaw = (string)ccConverter.ConvertToProvider(CountryCode.DO)!;
        ccRaw.Should().Be("DO");
        ((CountryCode)ccConverter.ConvertFromProvider("DO")!).Should().Be(CountryCode.DO);
        Action ccUninit = () => ccConverter.ConvertToProvider(default(CountryCode));
        ccUninit.Should().Throw<InvalidOperationException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        Action ccBad = () => ccConverter.ConvertFromProvider("ZZ");
        ccBad.Should().Throw<InvalidOperationException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // 3. DateRangeValueConverter
        var drConverter = new DateRangeValueConverter();
        var dr = DateRange.Create(new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31)).Value;
        var drRaw = (string)drConverter.ConvertToProvider(dr)!;
        drRaw.Should().Be("[2026-01-01 .. 2026-12-31]");
        ((DateRange)drConverter.ConvertFromProvider(drRaw)!).Should().Be(dr);
        Action drUninit = () => drConverter.ConvertToProvider(default(DateRange));
        drUninit.Should().Throw<InvalidOperationException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        Action drBad = () => drConverter.ConvertFromProvider("invalid-range");
        drBad.Should().Throw<InvalidOperationException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // 4. DecimalQuantityValueConverter
        var dqConverter = new DecimalQuantityValueConverter();
        var dq = DecimalQuantity.Create(3.75m).Value;
        var dqRaw = (decimal)dqConverter.ConvertToProvider(dq)!;
        dqRaw.Should().Be(3.75m);
        ((DecimalQuantity)dqConverter.ConvertFromProvider(dqRaw)!).Should().Be(dq);
        Action dqUninit = () => dqConverter.ConvertToProvider(default(DecimalQuantity));
        dqUninit.Should().Throw<InvalidOperationException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        Action dqBad = () => dqConverter.ConvertFromProvider(-1m);
        dqBad.Should().Throw<InvalidOperationException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // 5. DiscountRateValueConverter
        var discConverter = new DiscountRateValueConverter();
        var disc = DiscountRate.Create(12.5m).Value;
        var discRaw = (decimal)discConverter.ConvertToProvider(disc)!;
        discRaw.Should().Be(12.5m);
        ((DiscountRate)discConverter.ConvertFromProvider(discRaw)!).Should().Be(disc);
        Action discUninit = () => discConverter.ConvertToProvider(default(DiscountRate));
        discUninit.Should().Throw<InvalidOperationException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        Action discBad = () => discConverter.ConvertFromProvider(150m);
        discBad.Should().Throw<InvalidOperationException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // 6. GeoCoordinateValueConverter (high-precision G17 check)
        var geoConverter = new GeoCoordinateValueConverter();
        var geo = GeoCoordinate.Create(18.486057499999998, -69.931211700000004).Value;
        var geoRaw = (string)geoConverter.ConvertToProvider(geo)!;
        geoRaw.Should().Be("18.486057499999998, -69.931211700000006");
        ((GeoCoordinate)geoConverter.ConvertFromProvider(geoRaw)!).Should().Be(geo);
        Action geoUninit = () => geoConverter.ConvertToProvider(default(GeoCoordinate));
        geoUninit.Should().Throw<InvalidOperationException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        Action geoBad = () => geoConverter.ConvertFromProvider("not-a-coord");
        geoBad.Should().Throw<InvalidOperationException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // 7. IsoCountryValueConverter
        var isoConverter = new IsoCountryValueConverter();
        var isoRaw = (string)isoConverter.ConvertToProvider(IsoCountry.DominicanRepublic)!;
        isoRaw.Should().Be("DO");
        ((IsoCountry)isoConverter.ConvertFromProvider("DO")!).Should().Be(IsoCountry.DominicanRepublic);
        Action isoBad = () => isoConverter.ConvertFromProvider("ZZ");
        isoBad.Should().Throw<InvalidOperationException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // 8. MassWeightValueConverter across all 6 units with sub-decimal non-scientific formatting check
        var mwConverter = new MassWeightValueConverter();
        var tinyMw = MassWeight.Create(0.00001m, WeightUnit.Kilogram).Value;
        ((string)mwConverter.ConvertToProvider(tinyMw)!).Should().Be("0.00001 kg");
        var trailingZeroMw = MassWeight.Create(10.10m, WeightUnit.Kilogram).Value;
        ((string)mwConverter.ConvertToProvider(trailingZeroMw)!).Should().Be("10.1 kg");
        foreach (var (unit, suffix) in new[]
        {
            (WeightUnit.Milligram, "10 mg"),
            (WeightUnit.Gram, "10 g"),
            (WeightUnit.Kilogram, "10 kg"),
            (WeightUnit.MetricTon, "10 t"),
            (WeightUnit.Ounce, "10 oz"),
            (WeightUnit.Pound, "10 lb"),
        })
        {
            var mw = MassWeight.Create(10m, unit).Value;
            var mwRaw = (string)mwConverter.ConvertToProvider(mw)!;
            mwRaw.Should().Be(suffix);
            ((MassWeight)mwConverter.ConvertFromProvider(mwRaw)!).Should().Be(mw);
        }

        Action mwUninit = () => mwConverter.ConvertToProvider(default(MassWeight));
        mwUninit.Should().Throw<InvalidOperationException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        Action mwBad = () => mwConverter.ConvertFromProvider("bad-weight");
        mwBad.Should().Throw<InvalidOperationException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // 9. TimeRangeValueConverter (whole-second, sub-second start/end, overnight)
        var trConverter = new TimeRangeValueConverter();
        var tr = TimeRange.Create(new TimeOnly(22, 0), new TimeOnly(6, 0), allowOvernight: true).Value;
        var trRaw = (string)trConverter.ConvertToProvider(tr)!;
        trRaw.Should().Be("[22:00:00 .. 06:00:00]");
        ((TimeRange)trConverter.ConvertFromProvider(trRaw)!).Should().Be(tr);

        var trSub = TimeRange.Create(new TimeOnly(9, 15, 30, 125), new TimeOnly(10, 0)).Value;
        var trSubRaw = (string)trConverter.ConvertToProvider(trSub)!;
        trSubRaw.Should().Be("[09:15:30.1250000 .. 10:00:00.0000000]");
        ((TimeRange)trConverter.ConvertFromProvider(trSubRaw)!).Should().Be(trSub);

        var trSubEnd = TimeRange.Create(new TimeOnly(9, 0, 0), new TimeOnly(10, 15, 30, 250)).Value;
        var trSubEndRaw = (string)trConverter.ConvertToProvider(trSubEnd)!;
        trSubEndRaw.Should().Be("[09:00:00.0000000 .. 10:15:30.2500000]");
        ((TimeRange)trConverter.ConvertFromProvider(trSubEndRaw)!).Should().Be(trSubEnd);

        Action trUninit = () => trConverter.ConvertToProvider(default(TimeRange));
        trUninit.Should().Throw<InvalidOperationException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        Action trBad = () => trConverter.ConvertFromProvider("bad-time-range");
        trBad.Should().Throw<InvalidOperationException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void StructValueObjectValueConverter_CoversExplicitPredicate_DefaultEqualityFallback_And_NullGuards()
    {
        Action nullSelector = () => _ = new StructValueObjectValueConverter<Quantity, int>(null!, Quantity.Create);
        nullSelector.Should().Throw<ArgumentNullException>();

        Action nullFactory = () => _ = new StructValueObjectValueConverter<Quantity, int>(static q => q.Value, null!);
        nullFactory.Should().Throw<ArgumentNullException>();

        // With explicit predicate
        var withPred = new StructValueObjectValueConverter<Quantity, int>(
            static q => q.Value,
            Quantity.Create,
            static q => q.IsInitialized);
        var q5 = Quantity.Create(5).Value;
        ((int)withPred.ConvertToProvider(q5)!).Should().Be(5);
        ((Quantity)withPred.ConvertFromProvider(5)!).Should().Be(q5);
        Action uninitPred = () => withPred.ConvertToProvider(default(Quantity));
        uninitPred.Should().Throw<InvalidOperationException>().Which.Message.Should().NotBeNullOrWhiteSpace();
        Action badPred = () => withPred.ConvertFromProvider(-1);
        badPred.Should().Throw<InvalidOperationException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // With default structural equality fallback (predicate = null)
        var noPred = new StructValueObjectValueConverter<Quantity, int>(
            static q => q.Value,
            Quantity.Create,
            isInitializedPredicate: null);
        ((int)noPred.ConvertToProvider(q5)!).Should().Be(5);
        Action uninitNoPred = () => noPred.ConvertToProvider(default(Quantity));
        uninitNoPred.Should().Throw<InvalidOperationException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void SingleValueObjectValueConverter_And_ValueObjectValueComparer_CoverAllResolutionStrategies_And_SensitiveRedaction()
    {
        Action nullFactory = () => _ = new SingleValueObjectValueConverter<Code, string>(null!);
        nullFactory.Should().Throw<ArgumentNullException>();

        // 1. Prebound Core StringValueObject + [SensitiveData] hydration failure redaction
        var pwdConverter = new SingleValueObjectValueConverter<PasswordHash, string>();
        Action badSecret = () => pwdConverter.ConvertFromProvider("RAW_SECRET_NOT_BCRYPT");
        badSecret.Should().Throw<InvalidOperationException>()
            .Which.Message.Should().Contain("[REDACTED]")
            .And.NotContain("RAW_SECRET_NOT_BCRYPT");

        // 2. Exact Create returning TVO directly
        var directConv = new SingleValueObjectValueConverter<DirectReturnVo, int>();
        ((DirectReturnVo)directConv.ConvertFromProvider(9)!).Value.Should().Be(9);

        // 3. Exact Create returning Result<TVO>
        var resultConv = new SingleValueObjectValueConverter<ResultReturnVo, int>();
        ((ResultReturnVo)resultConv.ConvertFromProvider(11)!).Value.Should().Be(11);
        Action badResult = () => resultConv.ConvertFromProvider(-1);
        badResult.Should().Throw<InvalidOperationException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // 4. Optional trailing parameters Create returning Result<TVO> (with null, matching type, and convertible enum/nullable defaults)
        var optResultConv = new SingleValueObjectValueConverter<OptionalResultVo, string>();
        ((OptionalResultVo)optResultConv.ConvertFromProvider("  hello  ")!).Value.Should().Be("HELLO");

        // 5. Optional trailing parameters Create returning TVO directly
        var optDirectConv = new SingleValueObjectValueConverter<OptionalDirectVo, int>();
        ((OptionalDirectVo)optDirectConv.ConvertFromProvider(7)!).Value.Should().Be(17);

        // 6. IParsable Parse(string, IFormatProvider) fallback
        var parseConv = new SingleValueObjectValueConverter<ParseOnlyVo, string>();
        ((ParseOnlyVo)parseConv.ConvertFromProvider("PRS-1")!).Value.Should().Be("PRS-1");
        Action badParse = () => parseConv.ConvertFromProvider("BAD");
        badParse.Should().Throw<InvalidOperationException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // 7. Public constructor fallback
        var ctorConv = new SingleValueObjectValueConverter<PublicCtorVo, string>();
        ((PublicCtorVo)ctorConv.ConvertFromProvider("CTOR-1")!).Value.Should().Be("CTOR-1");

        // 8. Missing factory / constructor -> throws InvalidOperationException
        Action noFactory = () => _ = new SingleValueObjectValueConverter<NoFactoryVo, string>();
        noFactory.Should().Throw<InvalidOperationException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // 9. ValueObjectValueComparer null and non-null branches
        var comparer = new ValueObjectValueComparer<Code?>();
        Code c1 = Code.Create("A1").Value ?? throw new InvalidOperationException();
        Code c2 = Code.Create("A1").Value ?? throw new InvalidOperationException();
        int expectedHash = c1.GetHashCode();
        comparer.GetHashCode(c1).Should().Be(expectedHash);
        comparer.GetHashCode(null).Should().Be(0);
        comparer.Snapshot(c1).Should().BeSameAs(c1);
        comparer.Equals(c1, c2).Should().BeTrue();
        comparer.Equals(null, null).Should().BeTrue();
        comparer.Equals(c1, null).Should().BeFalse();

        // 10. Optional overload resolution: mismatched 1st param, ref-like param, non-optional param, and shortest-match tie
        var multiOptConv = new SingleValueObjectValueConverter<MultiOptionalOverloadVo, int>();
        ((MultiOptionalOverloadVo)multiOptConv.ConvertFromProvider(4)!).Value.Should().Be(14);
        var revOptConv = new SingleValueObjectValueConverter<ReverseOptionalOrderVo, int>();
        ((ReverseOptionalOrderVo)revOptConv.ConvertFromProvider(4)!).Value.Should().Be(14);

        // 11. Inherited [SensitiveData] + custom Struct predicate + uninitialized comparison
        var inhSensConv = new SingleValueObjectValueConverter<DerivedSensitiveVo, string>();
        Action inhFail = () => inhSensConv.ConvertFromProvider("SECRET_IN_LOG");
        inhFail.Should().Throw<InvalidOperationException>()
            .Which.Message.Should().Contain("[REDACTED]").And.NotContain("SECRET_IN_LOG");

        var flagStructConv = new StructValueObjectValueConverter<FlagStructVo, int>(
            static v => v.Code,
            static i => i > 0 ? Result<FlagStructVo>.Success(new FlagStructVo(i, true)) : Result<FlagStructVo>.Failure(Error.Validation("Flag.Invalid", "Invalid")),
            static v => v.IsValid);
        Action invalidFlag = () => flagStructConv.ConvertToProvider(new FlagStructVo(99, false));
        invalidFlag.Should().Throw<InvalidOperationException>().Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    [SensitiveData]
    private abstract record class SensitiveBaseVo : SingleValueObject<DerivedSensitiveVo, string>
    {
        protected SensitiveBaseVo(string value) : base(value) { }
    }

    private sealed record class DerivedSensitiveVo : SensitiveBaseVo
    {
        private DerivedSensitiveVo(string value) : base(value) { }
        public static Result<DerivedSensitiveVo> Create(string value) =>
            value.StartsWith("OK-", StringComparison.Ordinal)
                ? Result<DerivedSensitiveVo>.Success(new DerivedSensitiveVo(value))
                : Result<DerivedSensitiveVo>.Failure(Error.Validation("Derived.Invalid", "Bad prefix."));
    }

    private readonly record struct FlagStructVo(int Code, bool IsValid) : IValueObject;

    private sealed record class MultiOptionalOverloadVo : SingleValueObject<MultiOptionalOverloadVo, int>
    {
        private MultiOptionalOverloadVo(int value) : base(value) { }
        public static Result<MultiOptionalOverloadVo> From(int value, int offset = 99) =>
            Result<MultiOptionalOverloadVo>.Success(new MultiOptionalOverloadVo(value + offset));
        public static Result<MultiOptionalOverloadVo> Create() =>
            Result<MultiOptionalOverloadVo>.Success(new MultiOptionalOverloadVo(0));
        public static Result<MultiOptionalOverloadVo> Create(string wrongType, int opt = 1) =>
            Result<MultiOptionalOverloadVo>.Success(new MultiOptionalOverloadVo(wrongType.Length + opt));
        public static Result<MultiOptionalOverloadVo> Create(int value, ReadOnlySpan<char> byRefLike, int opt = 1) =>
            Result<MultiOptionalOverloadVo>.Success(new MultiOptionalOverloadVo(value + byRefLike.Length + opt));
        public static Result<MultiOptionalOverloadVo> Create(int value, int requiredExtra, int opt = 1) =>
            Result<MultiOptionalOverloadVo>.Success(new MultiOptionalOverloadVo(value + requiredExtra + opt));
        public static Result<MultiOptionalOverloadVo> Create(int value, int a = 1, int b = 2, int c = 3) =>
            Result<MultiOptionalOverloadVo>.Success(new MultiOptionalOverloadVo(value + a + b + c));
        public static Result<MultiOptionalOverloadVo> Create(int value, int offset = 10) =>
            Result<MultiOptionalOverloadVo>.Success(new MultiOptionalOverloadVo(value + offset));
        public static Result<MultiOptionalOverloadVo> Create(int value, string tieBreaker = "x") =>
            Result<MultiOptionalOverloadVo>.Success(new MultiOptionalOverloadVo(value + tieBreaker.Length + 50));
    }

    private sealed record class ReverseOptionalOrderVo : SingleValueObject<ReverseOptionalOrderVo, int>
    {
        private ReverseOptionalOrderVo(int value) : base(value) { }
        public static Result<ReverseOptionalOrderVo> Create(int value, int offset = 10) =>
            Result<ReverseOptionalOrderVo>.Success(new ReverseOptionalOrderVo(value + offset));
        public static Result<ReverseOptionalOrderVo> Create(int value, int a = 1, int b = 2) =>
            Result<ReverseOptionalOrderVo>.Success(new ReverseOptionalOrderVo(value + a + b));
    }

    private sealed record class DirectReturnVo : SingleValueObject<DirectReturnVo, int>
    {
        private DirectReturnVo(int value) : base(value) { }

        public static DirectReturnVo Create(int value) => new(value);
    }

    private sealed record class ResultReturnVo : SingleValueObject<ResultReturnVo, int>
    {
        private ResultReturnVo(int value) : base(value) { }

        public static Result<ResultReturnVo> Create(int value) =>
            value > 0
                ? Result<ResultReturnVo>.Success(new ResultReturnVo(value))
                : Result<ResultReturnVo>.Failure(Error.Validation("ResultReturnVo.Invalid", "Must be > 0."));
    }

    private sealed record class OptionalResultVo : SingleValueObject<OptionalResultVo, string>
    {
        private OptionalResultVo(string value) : base(value) { }

        public static Result<OptionalResultVo> Create(string value, bool trimAndUpper = true, string? prefix = null, int? maxLen = 32)
        {
            string normalized = trimAndUpper ? value.Trim().ToUpperInvariant() : value;
            if (prefix is not null)
            {
                normalized = prefix + normalized;
            }

            if (maxLen.HasValue && normalized.Length > maxLen.Value)
            {
                return Result<OptionalResultVo>.Failure(Error.Validation("OptionalResultVo.TooLong", "Too long."));
            }

            return Result<OptionalResultVo>.Success(new OptionalResultVo(normalized));
        }
    }

    private sealed record class OptionalDirectVo : SingleValueObject<OptionalDirectVo, int>
    {
        private OptionalDirectVo(int value) : base(value) { }

        public static OptionalDirectVo Create(int value, int offset = 10) => new(value + offset);
    }

    private sealed record class ParseOnlyVo : SingleValueObject<ParseOnlyVo, string>
    {
        private ParseOnlyVo(string value) : base(value) { }

        public static ParseOnlyVo Parse(string s, IFormatProvider? provider) =>
            s.StartsWith("PRS-", StringComparison.Ordinal)
                ? new ParseOnlyVo(s)
                : throw new FormatException("Invalid ParseOnlyVo.");
    }

    private sealed record class PublicCtorVo : SingleValueObject<PublicCtorVo, string>
    {
        public PublicCtorVo(string value) : base(value) { }
    }

    private sealed record class NoFactoryVo : SingleValueObject<NoFactoryVo, string>
    {
        private NoFactoryVo(string value) : base(value) { }
    }
}
