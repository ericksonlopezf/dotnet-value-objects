// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using System.Text;
using AwesomeAssertions;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Argentina.UnitTests;

public sealed class ArgentinaStrykerBoundaryTests
{
    private delegate T SpanParser<out T>(ReadOnlySpan<char> s, IFormatProvider? p);

    [Fact]
    public void CaeCaeaCai_ComparisonOperatorsBoundariesAndParseMessages_KillsRemainingMutants()
    {
        var exp1 = new DateOnly(2026, 6, 30);
        var exp2 = new DateOnly(2026, 12, 31);

        var caeLow = Cae.Create("11111111111111", exp1).Value;
        var caeHigh = Cae.Create("22222222222222", exp2).Value;
        AssertOps(caeLow, caeHigh, Cae.Parse, Cae.Parse, "CAE");
        Cae.Create((string?)null).Error.Code.Should().Be("Cae.InvalidLength");
        Cae.Create(new string(' ', 114) + "11111111111111").IsSuccess.Should().BeTrue();
        Cae.Create(new string(' ', 115) + "11111111111111").IsFailure.Should().BeTrue();
        Cae.Create("11111111111111 (Vto: 2026-06-30)").IsSuccess.Should().BeTrue();
        Cae.Create("11111111111111 (Vto: 20260630)").IsSuccess.Should().BeTrue();
        Cae.Create("11111111111111 (vto:1)").IsFailure.Should().BeTrue();
        Cae.Create("11111111111111 (Vto: 2026-06-30").IsFailure.Should().BeTrue();
        Cae.Create("11111111111111 (invalid)").IsFailure.Should().BeTrue();

        var caeaLow = Caea.Create("11111111111111", exp1).Value;
        var caeaHigh = Caea.Create("22222222222222", exp2).Value;
        AssertOps(caeaLow, caeaHigh, Caea.Parse, Caea.Parse, "CAEA");
        Caea.Create((string?)null).Error.Code.Should().Be("Caea.InvalidLength");
        Caea.Create(new string(' ', 114) + "11111111111111").IsSuccess.Should().BeTrue();
        Caea.Create(new string(' ', 115) + "11111111111111").IsFailure.Should().BeTrue();
        Caea.Create("11111111111111 (Vto: 2026-06-30)").IsSuccess.Should().BeTrue();
        Caea.Create("11111111111111 (Vto: 20260630)").IsSuccess.Should().BeTrue();
        Caea.Create("11111111111111 (2026)").IsFailure.Should().BeTrue();
        Caea.Create("11111111111111 (vto:1)").IsFailure.Should().BeTrue();
        Caea.Create("11111111111111 (202606X").IsFailure.Should().BeTrue();

        var caiLow = Cai.Create("11111111111111", exp1).Value;
        var caiHigh = Cai.Create("22222222222222", exp2).Value;
        AssertOps(caiLow, caiHigh, Cai.Parse, Cai.Parse, "CAI");
        Cai.Create((string?)null).Error.Code.Should().Be("Cai.InvalidLength");
        Cai.Create(new string(' ', 114) + "11111111111111").IsSuccess.Should().BeTrue();
        Cai.Create(new string(' ', 115) + "11111111111111").IsFailure.Should().BeTrue();
        Cai.Create("11111111111111 (Vto: 2026-06-30)").IsSuccess.Should().BeTrue();
        Cai.Create("11111111111111 (Vto: 20260630)").IsSuccess.Should().BeTrue();
        Cai.Create("11111111111111 (vto:1)").IsFailure.Should().BeTrue();
        Cai.Create("11111111111111 (Vto: 2026-06-30").IsFailure.Should().BeTrue();
        Cai.Create("11111111111111 (invalid)").IsFailure.Should().BeTrue();

        static void AssertOps<T>(
            T low,
            T high,
            Func<string, IFormatProvider?, T> parseStr,
            SpanParser<T> parseSpan,
            string label)
            where T : struct, IComparable, IComparable<T>
        {
            low.CompareTo(high).Should().BeLessThan(0);
            high.CompareTo(low).Should().BeGreaterThan(0);
            var lowCopy = low;
            low.CompareTo(lowCopy).Should().Be(0);
            low.CompareTo(null).Should().BeGreaterThan(0);

            Action cmpBad = () => _ = ((IComparable)low).CompareTo("bad");
            cmpBad.Should().Throw<ArgumentException>().Which.Message.Should().Contain($"Object must be of type {typeof(T).Name}.");

            string bad32 = new string('x', 32);
            string bad33 = new string('x', 33);
            Action p32 = () => _ = parseStr(bad32, CultureInfo.InvariantCulture);
            Action p33 = () => _ = parseStr(bad33, CultureInfo.InvariantCulture);
            Action ps32 = () => _ = parseSpan(bad32.AsSpan(), CultureInfo.InvariantCulture);
            Action ps33 = () => _ = parseSpan(bad33.AsSpan(), CultureInfo.InvariantCulture);

            p32.Should().Throw<FormatException>().Which.Message.Should().Be($"Invalid {label}: '{bad32}'.");
            p33.Should().Throw<FormatException>().Which.Message.Should().Be($"Invalid {label}.");
            ps32.Should().Throw<FormatException>().Which.Message.Should().Be($"Invalid {label}: '{bad32}'.");
            ps33.Should().Throw<FormatException>().Which.Message.Should().Be($"Invalid {label}.");
        }
    }

    [Fact]
    public void CaeaCaiCae_ExplicitOperators_KillsEqualityMutants()
    {
        var exp1 = new DateOnly(2026, 6, 30);
        var exp2 = new DateOnly(2026, 12, 31);

        var cae1 = Cae.Create("11111111111111", exp1).Value;
        var cae1Eq = cae1;
        var cae2 = Cae.Create("22222222222222", exp2).Value;
        (cae1 < cae2).Should().BeTrue();
        (cae1 < cae1Eq).Should().BeFalse();
        (cae1 <= cae2).Should().BeTrue();
        (cae1 <= cae1Eq).Should().BeTrue();
        (cae2 <= cae1).Should().BeFalse();
        (cae2 > cae1).Should().BeTrue();
        (cae1 > cae1Eq).Should().BeFalse();
        (cae2 >= cae1).Should().BeTrue();
        (cae1 >= cae1Eq).Should().BeTrue();
        (cae1 >= cae2).Should().BeFalse();

        var caea1 = Caea.Create("11111111111111", exp1).Value;
        var caea1Eq = caea1;
        var caea2 = Caea.Create("22222222222222", exp2).Value;
        (caea1 < caea2).Should().BeTrue();
        (caea1 < caea1Eq).Should().BeFalse();
        (caea1 <= caea2).Should().BeTrue();
        (caea1 <= caea1Eq).Should().BeTrue();
        (caea2 <= caea1).Should().BeFalse();
        (caea2 > caea1).Should().BeTrue();
        (caea1 > caea1Eq).Should().BeFalse();
        (caea2 >= caea1).Should().BeTrue();
        (caea1 >= caea1Eq).Should().BeTrue();
        (caea1 >= caea2).Should().BeFalse();

        var cai1 = Cai.Create("11111111111111", exp1).Value;
        var cai1Eq = cai1;
        var cai2 = Cai.Create("22222222222222", exp2).Value;
        (cai1 < cai2).Should().BeTrue();
        (cai1 < cai1Eq).Should().BeFalse();
        (cai1 <= cai2).Should().BeTrue();
        (cai1 <= cai1Eq).Should().BeTrue();
        (cai2 <= cai1).Should().BeFalse();
        (cai2 > cai1).Should().BeTrue();
        (cai1 > cai1Eq).Should().BeFalse();
        (cai2 >= cai1).Should().BeTrue();
        (cai1 >= cai1Eq).Should().BeTrue();
        (cai1 >= cai2).Should().BeFalse();
    }

    [Fact]
    public void CuitVatRateJurisdictionCbuCvuCdiVoucherTypes_ExceptionMessagesAndBoundaries_KillsMutants()
    {
        // Cuit
        var cuit = Cuit.Create("20-12345678-6").Value;
        cuit.DocumentNumber.Should().Be("12345678");
        Action bad10Len = () => _ = Cuit.CalculateVerificationDigit("12345");
        Action bad10Char = () => _ = Cuit.CalculateVerificationDigit("123456789A");
        bad10Len.Should().Throw<ArgumentException>().Which.Message.Should().Contain("10 ASCII numeric digits");
        bad10Char.Should().Throw<ArgumentException>().Which.Message.Should().Contain("only ASCII numeric digits");
        Action cuitFmt = () => _ = cuit.ToString("Z", CultureInfo.InvariantCulture);
        cuitFmt.Should().Throw<FormatException>().Which.Message.Should().Be("The 'Z' format string is not supported.");
        Action cuitCmp = () => _ = ((IComparable)cuit).CompareTo("bad");
        cuitCmp.Should().Throw<ArgumentException>().Which.Message.Should().Contain("Object must be of type Cuit.");

        // VatRate
        var ars = Money.Create(1000m, CurrencyCode.ARS).Value;
        Action defTax = () => _ = default(VatRate).CalculateTax(ars);
        Action moneyTax = () => _ = VatRate.Rate21.CalculateTax(default);
        Action defGross = () => _ = default(VatRate).WithTax(ars);
        Action moneyGross = () => _ = VatRate.Rate21.WithTax(default);
        defTax.Should().Throw<DomainException>().Which.Message.Should().Be("Cannot calculate tax using an uninitialized VatRate.");
        moneyTax.Should().Throw<DomainException>().Which.Message.Should().Be("Cannot calculate tax on an uninitialized Money value.");
        defGross.Should().Throw<DomainException>().Which.Message.Should().Be("Cannot calculate gross amount using an uninitialized VatRate.");
        moneyGross.Should().Throw<DomainException>().Which.Message.Should().Be("Cannot calculate gross amount on an uninitialized Money value.");
        AssertParseAndCompare(VatRate.Rate21, VatRate.Parse, VatRate.Parse, "VatRate");

        // JurisdictionCode
        default(JurisdictionCode).Name.Should().BeEmpty();
        JurisdictionCode.Create(" - CABA").IsFailure.Should().BeTrue();
        JurisdictionCode.Create(JurisdictionCode.Create(901).Value.ToString()).IsSuccess.Should().BeTrue();
        AssertParseAndCompare(JurisdictionCode.Create(901).Value, JurisdictionCode.Parse, JurisdictionCode.Parse, "JurisdictionCode");

        // Cbu & Cvu
        default(Cbu).BankCode.Should().BeEmpty();
        default(Cbu).BranchCode.Should().BeEmpty();
        default(Cbu).AccountNumber.Should().BeEmpty();
        var cbu = Cbu.Create("0110599520000001234569").Value;
        cbu.ToMaskedString().Should().EndWith("4569");
        Cbu.Create("0000000000000000000000").IsFailure.Should().BeTrue();
        Action cbuFmt = () => _ = cbu.ToString("Z", CultureInfo.InvariantCulture);
        cbuFmt.Should().Throw<FormatException>().Which.Message.Should().Be("The 'Z' format string is not supported.");
        Action cbuCmp = () => _ = ((IComparable)cbu).CompareTo("bad");
        cbuCmp.Should().Throw<ArgumentException>().Which.Message.Should().Contain("Object must be of type Cbu.");

        default(Cvu).PspCode.Should().BeEmpty();
        default(Cvu).AccountNumber.Should().BeEmpty();
        var cvu = Cvu.Create("0000001700000000000017").Value;
        Action cvuFmt = () => _ = cvu.ToString("Z", CultureInfo.InvariantCulture);
        cvuFmt.Should().Throw<FormatException>().Which.Message.Should().Be("The 'Z' format string is not supported.");
        Action cvuCmp = () => _ = ((IComparable)cvu).CompareTo("bad");
        cvuCmp.Should().Throw<ArgumentException>().Which.Message.Should().Contain("Object must be of type Cvu.");

        // Cuil & Cdi
        var cuil = Cuil.Create("20-12345678-6").Value;
        Action cuilFmt = () => _ = cuil.ToString("Z", CultureInfo.InvariantCulture);
        cuilFmt.Should().Throw<FormatException>().Which.Message.Should().Be("The 'Z' format string is not supported.");
        Action cuilCmp = () => _ = ((IComparable)cuil).CompareTo("bad");
        cuilCmp.Should().Throw<ArgumentException>().Which.Message.Should().Contain("Object must be of type Cuil.");

        var cdi = Cdi.Create("87-12345678-3").Value;
        Cdi.Create("-87123456783").IsFailure.Should().BeTrue();
        Cdi.Create("87-12345678-3").IsSuccess.Should().BeTrue();
        Cdi.TryParse(new byte[64], null, out _).Should().BeFalse();
        Cdi.TryParse(new byte[65], null, out _).Should().BeFalse();
        Action cdiFmt = () => _ = cdi.ToString("Z", CultureInfo.InvariantCulture);
        cdiFmt.Should().Throw<FormatException>().Which.Message.Should().Be("The 'Z' format string is not supported.");
        Action cdiCmp = () => _ = ((IComparable)cdi).CompareTo("bad");
        cdiCmp.Should().Throw<ArgumentException>().Which.Message.Should().Contain("Object must be of type Cdi.");

        // VoucherLetter, VoucherType, VoucherNumber, PointOfSale
        VoucherLetter.Create("1").Error.Description.Should().Contain("voucher letter '1' is invalid");
        VoucherLetter.Create("$").Error.Description.Should().Be("The voucher letter is invalid (allowed: A, B, C, E, M, T, R).");
        AssertParseAndCompare(VoucherLetter.A, VoucherLetter.Parse, VoucherLetter.Parse, "VoucherLetter");

        default(VoucherType).Description.Should().BeEmpty();
        AssertParseAndCompare(VoucherType.InvoiceA, VoucherType.Parse, VoucherType.Parse, "VoucherType");

        AssertParseAndCompare(VoucherNumber.Create(1).Value, VoucherNumber.Parse, VoucherNumber.Parse, "VoucherNumber");
        AssertParseAndCompare(PointOfSale.Create(1).Value, PointOfSale.Parse, PointOfSale.Parse, "PointOfSale");

        static void AssertParseAndCompare<T>(
            T sample,
            Func<string, IFormatProvider?, T> parseStr,
            SpanParser<T> parseSpan,
            string label)
            where T : struct, IComparable
        {
            Action pNull = () => _ = parseStr((string)null!, CultureInfo.InvariantCulture);
            pNull.Should().Throw<FormatException>().Which.Message.Should().Be($"Invalid {label}.");

            string bad32 = new string('x', 32);
            string bad33 = new string('x', 33);
            Action p32 = () => _ = parseStr(bad32, CultureInfo.InvariantCulture);
            Action p33 = () => _ = parseStr(bad33, CultureInfo.InvariantCulture);
            Action ps32 = () => _ = parseSpan(bad32.AsSpan(), CultureInfo.InvariantCulture);
            Action ps33 = () => _ = parseSpan(bad33.AsSpan(), CultureInfo.InvariantCulture);

            p32.Should().Throw<FormatException>().Which.Message.Should().Be($"Invalid {label}: '{bad32}'.");
            p33.Should().Throw<FormatException>().Which.Message.Should().Be($"Invalid {label}.");
            ps32.Should().Throw<FormatException>().Which.Message.Should().Be($"Invalid {label}: '{bad32}'.");
            ps33.Should().Throw<FormatException>().Which.Message.Should().Be($"Invalid {label}.");

            Action cmpBad = () => _ = sample.CompareTo("bad");
            cmpBad.Should().Throw<ArgumentException>().Which.Message.Should().Contain($"Object must be of type {typeof(T).Name}.");
        }
    }
}
