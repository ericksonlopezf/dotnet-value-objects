// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using AwesomeAssertions;
using EricksonLopez.ValueObjects.Fiscal.Colombia;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Colombia.UnitTests;

public sealed class ColombiaExhaustiveCoverageTests
{
    private static readonly string[] All33DaneDepartmentCodes =
    [
        "05", "08", "11", "13", "15", "17", "18", "19", "20", "23", "25",
        "27", "41", "44", "47", "50", "52", "54", "63", "66", "68", "70",
        "73", "76", "81", "85", "86", "88", "91", "94", "95", "97", "99"
    ];

    [Fact]
    public void TaxTypeCode_CoversAll19OfficialCodes_Flags_Descriptions_Comparisons_And_Errors()
    {
        TaxTypeCode[] all19 =
        [
            TaxTypeCode.Iva, TaxTypeCode.Ic, TaxTypeCode.Ica, TaxTypeCode.Inc,
            TaxTypeCode.ReteIva, TaxTypeCode.ReteRenta, TaxTypeCode.ReteIca,
            TaxTypeCode.FtoHorticultura, TaxTypeCode.Timbre, TaxTypeCode.Bolsas,
            TaxTypeCode.InCarbono, TaxTypeCode.InCombustibles, TaxTypeCode.SobretasaCombustibles,
            TaxTypeCode.Sordicom, TaxTypeCode.IncDatos, TaxTypeCode.Ibua,
            TaxTypeCode.Icui, TaxTypeCode.AdValorem, TaxTypeCode.Zz
        ];

        all19.Should().HaveCount(19);

        foreach (var tax in all19)
        {
            tax.IsInitialized.Should().BeTrue();
            TaxTypeCode.Create(tax.Code).Value.Should().Be(tax);
            TaxTypeCode.Create(tax.ToString()).Value.Should().Be(tax);
            TaxTypeCode.Parse(tax.Code).Should().Be(tax);
        }

        TaxTypeCode.Iva.IsIva.Should().BeTrue();
        TaxTypeCode.Ica.IsIca.Should().BeTrue();
        TaxTypeCode.Inc.IsInc.Should().BeTrue();
        TaxTypeCode.Ibua.IsIbua.Should().BeTrue();
        TaxTypeCode.Icui.IsIcui.Should().BeTrue();

        TaxTypeCode.Create(new string('A', 150)).IsFailure.Should().BeTrue();
        TaxTypeCode.Create("   ").IsFailure.Should().BeTrue();
        TaxTypeCode.Create("1").IsFailure.Should().BeTrue();
        TaxTypeCode.Create("00").IsFailure.Should().BeTrue();
        TaxTypeCode.Create("99").IsFailure.Should().BeTrue();
        TaxTypeCode.Create("01 - ").IsFailure.Should().BeTrue();
        TaxTypeCode.Create("01 - Bad\0Desc").IsFailure.Should().BeTrue();
        TaxTypeCode.Create("01 - Wrong Description").IsFailure.Should().BeTrue();

        AssertStructOrderingAndDefaults(TaxTypeCode.Iva, TaxTypeCode.Zz);
    }

    [Fact]
    public void DaneMunicipalityCode_CoversAll33Departments_InvalidDepartments_And_Ordering()
    {
        All33DaneDepartmentCodes.Should().HaveCount(33);

        foreach (string dept in All33DaneDepartmentCodes)
        {
            DaneMunicipalityCode.Create($"{dept}001").IsSuccess.Should().BeTrue($"Dept '{dept}' must be accepted.");
        }

        // Near-miss invalid 2-digit department codes across every first digit 0..9
        foreach (string badDept in new[] { "00", "01", "10", "21", "30", "40", "51", "60", "71", "80", "90", "98" })
        {
            var res = DaneMunicipalityCode.Create($"{badDept}001");
            res.IsFailure.Should().BeTrue();
            res.Error.Code.Should().Be("DaneMunicipalityCode.InvalidDepartment");
        }

        DaneMunicipalityCode.Create(new string('1', 80)).IsFailure.Should().BeTrue();
        DaneMunicipalityCode.Create("1100A").IsFailure.Should().BeTrue();
        DaneMunicipalityCode.Create("11000").IsFailure.Should().BeTrue();

        AssertStructOrderingAndDefaults(
            DaneMunicipalityCode.Create("05001").Value,
            DaneMunicipalityCode.Create("11001").Value);
    }

    [Fact]
    public void Nit_AuthorizationRange_CiiuCode_RejectionReasonCode_Cufe_Cude_And_Cune_CoverRemainingBranches()
    {
        // Nit
        Nit defNit = default;
        defNit.ToString().Should().BeEmpty();
        defNit.ToMaskedString().Should().BeEmpty();

        var nit1 = Nit.Create(800197268L).Value;
        var nit2 = Nit.Create(900123456L).Value;
        nit1.ToMaskedString().Should().StartWith("*");
        Nit.Parse(System.Text.Encoding.UTF8.GetBytes(nit1.ToString())).Should().Be(nit1);
        Nit.TryParse(new byte[80], null, out _).Should().BeFalse();

        Nit.Create(new string('8', 80)).IsFailure.Should().BeTrue();
        Nit.Create("800.197.268-" + nit1.VerificationDigit.ToString(CultureInfo.InvariantCulture)).Value.Should().Be(nit1);
        Action nitLow = () => Nit.CalculateVerificationDigit(99_999);
        nitLow.Should().Throw<ArgumentOutOfRangeException>();
        Action nitHigh = () => Nit.CalculateVerificationDigit(1_000_000_000_000_000L);
        nitHigh.Should().Throw<ArgumentOutOfRangeException>();
        AssertStructOrderingAndDefaults(nit1, nit2);

        // AuthorizationRange
        var ar1 = AuthorizationRange.Create(1, 500).Value;
        var ar2 = AuthorizationRange.Create("[990000000..995000000]").Value;
        default(AuthorizationRange).IsInitialized.Should().BeFalse();
        default(AuthorizationRange).ToString().Should().BeEmpty();
        AuthorizationRange.Create(new string('1', 150)).IsFailure.Should().BeTrue();
        AssertStructOrderingAndDefaults(ar1, ar2);

        // CiiuCode
        CiiuCode.Create(new string('6', 80)).IsFailure.Should().BeTrue();
        CiiuCode.Create("620A").IsFailure.Should().BeTrue();
        AssertStructOrderingAndDefaults(CiiuCode.Create("0111").Value, CiiuCode.Create("6201").Value);

        // RejectionReasonCode
        RejectionReasonCode.Create(new string('0', 150)).IsFailure.Should().BeTrue();
        RejectionReasonCode.Create("01 - Wrong").IsFailure.Should().BeTrue();
        AssertStructOrderingAndDefaults(RejectionReasonCode.Create("01").Value, RejectionReasonCode.Create("04").Value);

        // Cufe, Cude, Cune
        string hexA = new('a', 96);
        string hexB = new('b', 96);
        Cufe.Create(new string('a', 200)).IsFailure.Should().BeTrue();
        Cude.Create(new string('a', 200)).IsFailure.Should().BeTrue();
        Cune.Create(new string('a', 200)).IsFailure.Should().BeTrue();

        AssertStructOrderingAndDefaults(Cufe.Create(hexA).Value, Cufe.Create(hexB).Value);
        AssertStructOrderingAndDefaults(Cude.Create(hexA).Value, Cude.Create(hexB).Value);
        AssertStructOrderingAndDefaults(Cune.Create(hexA).Value, Cune.Create(hexB).Value);

        CiiuCode.Create("   ".AsSpan()).IsFailure.Should().BeTrue();
        DaneMunicipalityCode.Create("   ".AsSpan()).IsFailure.Should().BeTrue();
        Nit.Create("   ".AsSpan()).IsFailure.Should().BeTrue();
        Nit.Create("800-197-268-4").IsFailure.Should().BeTrue();
        Nit.Create(".800197268-4").IsFailure.Should().BeTrue();
        CiiuCode.Create(new string('6', 300).AsSpan()).IsFailure.Should().BeTrue();
        CiiuCode.Create("0000").IsFailure.Should().BeTrue();
        DaneMunicipalityCode.Create(new string('1', 300).AsSpan()).IsFailure.Should().BeTrue();
        Nit.Create(new string('8', 300).AsSpan()).IsFailure.Should().BeTrue();
        Nit.Create("12345678901234567-1").IsFailure.Should().BeTrue();
        Nit.Create("800..197.268-4").IsFailure.Should().BeTrue();

        // RS-003 regression: Nit IFormattable :M support
        var sampleNit = Nit.Create("800197268-4").Value;
        $"{sampleNit:M}".Should().Be(sampleNit.ToMaskedString());
        $"{sampleNit:G}".Should().Be(sampleNit.ToString());
        sampleNit.ToString(null, CultureInfo.InvariantCulture).Should().Be(sampleNit.ToString());
        Action badNitFmt = () => _ = sampleNit.ToString("X", CultureInfo.InvariantCulture);
        badNitFmt.Should().Throw<FormatException>().Which.Message.Should().NotBeNullOrWhiteSpace();

        // Exact Min/Max numeric NIT bounds & exact 128-char MaxRawInputLength padded inputs
        Nit.Create(100_000L).IsSuccess.Should().BeTrue();
        Nit.Create(99_999L).IsFailure.Should().BeTrue();
        Nit.Create(999_999_999_999_999L).IsSuccess.Should().BeTrue();
        Nit.Create(1_000_000_000_000_000L).IsFailure.Should().BeTrue();

        static string Pad128(string s) => s.PadLeft(64).PadRight(128);
        Nit.Create(Pad128(sampleNit.ToString())).IsSuccess.Should().BeTrue();
        AuthorizationRange.Create(Pad128("[1..100]")).IsSuccess.Should().BeTrue();
        CiiuCode.Create(Pad128("6201")).IsSuccess.Should().BeTrue();
        DaneMunicipalityCode.Create(Pad128("11001")).IsSuccess.Should().BeTrue();
        TaxTypeCode.Create(Pad128("01")).IsSuccess.Should().BeTrue();
        RejectionReasonCode.Create(Pad128("01")).IsSuccess.Should().BeTrue();

        string hex96 = new('a', 96);
        Cufe.Create(Pad128(hex96)).IsSuccess.Should().BeTrue();
        Cude.Create(Pad128(hex96)).IsSuccess.Should().BeTrue();
        Cune.Create(Pad128(hex96)).IsSuccess.Should().BeTrue();
    }

    private static void AssertStructOrderingAndDefaults<T>(T low, T high)
        where T : struct, IComparable<T>, IComparable
    {
        T uninit = default;
        uninit.ToString().Should().BeEmpty();
        uninit.GetHashCode();

        uninit.CompareTo(default).Should().Be(0);
        uninit.CompareTo(low).Should().BeNegative();
        low.CompareTo(uninit).Should().BePositive();
        low.CompareTo(low).Should().Be(0);
        low.CompareTo(high).Should().BeNegative();
        high.CompareTo(low).Should().BePositive();

        low.CompareTo(null).Should().BePositive();
        low.CompareTo((object)low).Should().Be(0);
        Action wrongObj = () => low.CompareTo("wrong-type");
        wrongObj.Should().Throw<ArgumentException>();

        var type = typeof(T);
        foreach (string op in new[] { "op_LessThan", "op_LessThanOrEqual", "op_GreaterThan", "op_GreaterThanOrEqual" })
        {
            var m = type.GetMethod(op);
            if (m is not null)
            {
                m.Invoke(null, [low, high]);
                m.Invoke(null, [high, low]);
            }
        }
    }
}
