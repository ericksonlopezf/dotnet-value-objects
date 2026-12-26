// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using AwesomeAssertions;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Colombia.UnitTests;

public sealed class ColombiaStrykerBoundaryTests
{
    [Fact]
    public void AllColombiaStructs_ComparisonOperatorsCompareToMessagesAndDefaults_KillsMutants()
    {
        // TaxTypeCode
        default(TaxTypeCode).Code.Should().BeEmpty();
        default(TaxTypeCode).Description.Should().BeEmpty();
        default(TaxTypeCode).GetHashCode().Should().Be(0);
        TaxTypeCode.Iva.GetHashCode().Should().NotBe(0);
        TaxTypeCode.Create(" - desc").IsFailure.Should().BeTrue();
        TaxTypeCode.Create("01 - Desc\u0001").IsFailure.Should().BeTrue();
        TaxTypeCode.Create(TaxTypeCode.Iva.ToString()).IsSuccess.Should().BeTrue();
        AssertOrderOps(TaxTypeCode.Iva, TaxTypeCode.Zz, TaxTypeCode.Iva, static (a, b) => a < b, static (a, b) => a <= b, static (a, b) => a > b, static (a, b) => a >= b, TaxTypeCode.Parse);

        // AuthorizationRange
        default(AuthorizationRange).TotalCount.Should().Be(0L);
        var arLow = AuthorizationRange.Create(1, 10).Value;
        var arHigh = AuthorizationRange.Create(1, 20).Value;
        var arBracket = AuthorizationRange.Create("[1..10]").Value;
        arBracket.TotalCount.Should().Be(10L);
        AuthorizationRange.Create("[1..10").IsFailure.Should().BeTrue();
        AuthorizationRange.Create("1..10]").IsFailure.Should().BeTrue();
        AssertOrderOps(arLow, arHigh, arBracket, static (a, b) => a < b, static (a, b) => a <= b, static (a, b) => a > b, static (a, b) => a >= b, AuthorizationRange.Parse);

        // RejectionReasonCode
        default(RejectionReasonCode).Code.Should().BeEmpty();
        default(RejectionReasonCode).Description.Should().BeEmpty();
        default(RejectionReasonCode).GetHashCode().Should().Be(0);
        RejectionReasonCode.Create(" - reason").IsFailure.Should().BeTrue();
        var r1 = RejectionReasonCode.Create("01").Value;
        var r2 = RejectionReasonCode.Create("04").Value;
        AssertOrderOps(r1, r2, r1, static (a, b) => a < b, static (a, b) => a <= b, static (a, b) => a > b, static (a, b) => a >= b, RejectionReasonCode.Parse);

        // DaneMunicipalityCode
        default(DaneMunicipalityCode).Code.Should().BeEmpty();
        default(DaneMunicipalityCode).DepartmentCode.Should().BeEmpty();
        default(DaneMunicipalityCode).MunicipalityCode.Should().BeEmpty();
        var d1 = DaneMunicipalityCode.Create("05001").Value;
        var d2 = DaneMunicipalityCode.Create("11001").Value;
        AssertOrderOps(d1, d2, d1, static (a, b) => a < b, static (a, b) => a <= b, static (a, b) => a > b, static (a, b) => a >= b, DaneMunicipalityCode.Parse);

        // CiiuCode
        var c1 = CiiuCode.Create("0111").Value;
        var c2 = CiiuCode.Create("6201").Value;
        AssertOrderOps(c1, c2, c1, static (a, b) => a < b, static (a, b) => a <= b, static (a, b) => a > b, static (a, b) => a >= b, CiiuCode.Parse);

        // Cufe, Cude, Cune
        string hexA = new('a', 96);
        string hexB = new('b', 96);

        var cu1 = Cufe.Create(hexA).Value;
        var cu2 = Cufe.Create(hexB).Value;
        AssertOrderOps(cu1, cu2, cu1, static (a, b) => a < b, static (a, b) => a <= b, static (a, b) => a > b, static (a, b) => a >= b, Cufe.Parse);

        var cd1 = Cude.Create(hexA).Value;
        var cd2 = Cude.Create(hexB).Value;
        AssertOrderOps(cd1, cd2, cd1, static (a, b) => a < b, static (a, b) => a <= b, static (a, b) => a > b, static (a, b) => a >= b, Cude.Parse);

        var cn1 = Cune.Create(hexA).Value;
        var cn2 = Cune.Create(hexB).Value;
        AssertOrderOps(cn1, cn2, cn1, static (a, b) => a < b, static (a, b) => a <= b, static (a, b) => a > b, static (a, b) => a >= b, Cune.Parse);

        // Nit
        Nit.Create(99_999L).Error.Description.Should().Contain("6 and 15");
        Action nitCalcLow = () => _ = Nit.CalculateVerificationDigit(99_999L);
        nitCalcLow.Should().Throw<ArgumentOutOfRangeException>().Which.Message.Should().Contain("100,000");
        Nit.Create(100_000L).IsSuccess.Should().BeTrue();
        Nit.Create("800.197.268").IsFailure.Should().BeTrue();
        Nit.Create(new string('1', 32)).IsFailure.Should().BeTrue();
        Nit.Create(new string('1', 33)).IsFailure.Should().BeTrue();
        Nit.TryParse(new byte[64], null, out _).Should().BeFalse();
        Nit.TryParse(new byte[65], null, out _).Should().BeFalse();

        var nit = Nit.Create(800197268L).Value;
        nit.ToMaskedString().Should().Be($"*******68-{nit.VerificationDigit}");
        Action nitCmp = () => _ = ((IComparable)nit).CompareTo("bad");
        nitCmp.Should().Throw<ArgumentException>().Which.Message.Should().Contain("Object must be of type Nit.");
        Action nitNull = () => _ = Nit.Parse((string)null!, CultureInfo.InvariantCulture);
        nitNull.Should().Throw<ArgumentNullException>();

        static void AssertOrderOps<T>(
            T low,
            T high,
            T lowEq,
            Func<T, T, bool> lt,
            Func<T, T, bool> lte,
            Func<T, T, bool> gt,
            Func<T, T, bool> gte,
            Func<string, IFormatProvider?, T> parseStr)
            where T : struct, IComparable
        {
            lt(low, high).Should().BeTrue();
            lt(low, lowEq).Should().BeFalse();
            lte(low, high).Should().BeTrue();
            lte(low, lowEq).Should().BeTrue();
            lte(high, low).Should().BeFalse();
            gt(high, low).Should().BeTrue();
            gt(low, lowEq).Should().BeFalse();
            gte(high, low).Should().BeTrue();
            gte(low, lowEq).Should().BeTrue();
            gte(low, high).Should().BeFalse();

            Action cmpBad = () => _ = low.CompareTo("bad");
            cmpBad.Should().Throw<ArgumentException>().Which.Message.Should().Contain($"Object must be of type {typeof(T).Name}.");

            Action pNull = () => _ = parseStr((string)null!, CultureInfo.InvariantCulture);
            pNull.Should().Throw<ArgumentNullException>();
        }
    }
}
