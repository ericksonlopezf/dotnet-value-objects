// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using EricksonLopez.ValueObjects.Fiscal.Mexico;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Mexico.UnitTests;

public sealed class MexicoBranchCoverageTests
{
    private static readonly string[] All81CurpInconvenientPrefixes =
    [
        "BACA", "BAKA", "BUEI", "BUEY", "CACA", "CACO", "CAGA", "CAGO", "CAKA", "CAKO",
        "COGE", "COGI", "COJA", "COJE", "COJI", "COJO", "COLA", "CULO", "FALO", "FETO",
        "GETA", "GUEI", "GUEY", "JETA", "JOTO", "KACA", "KACO", "KAGA", "KAGO", "KAKA",
        "KAKO", "KOGE", "KOGI", "KOJA", "KOJE", "KOJI", "KOJO", "KOLA", "KULO", "LILO",
        "LOCA", "LOCO", "LOKA", "LOKO", "MAME", "MAMO", "MEAR", "MEAS", "MEON", "MIAR",
        "MION", "MOCO", "MOKO", "MULA", "MULO", "NACA", "NACO", "PEDA", "PEDO", "PENE",
        "PIPI", "PITO", "POPO", "PUTA", "PUTO", "QULO", "RATA", "ROBA", "ROBE", "ROBO",
        "RUIN", "SENO", "TETA", "VACA", "VAGA", "VAGO", "VAKA", "VUEI", "VUEY", "WUEI",
        "WUEY"
    ];

    private static readonly string[] All33CurpStateCodes =
    [
        "AS", "BC", "BS", "CC", "CL", "CM", "CS", "CH", "DF", "DG", "GT",
        "GR", "HG", "JC", "MC", "MN", "MS", "NT", "NL", "OC", "PL", "QT",
        "QR", "SP", "SL", "SR", "TC", "TS", "TL", "VZ", "YN", "ZS", "NE"
    ];

    private static readonly string[] All41RfcInconvenientPrefixes =
    [
        "BUEI", "BUEY", "CACA", "CACO", "CAGA", "CAGO", "CAKA", "CAKO",
        "COGE", "COJA", "COJE", "COJI", "COJO", "CULO", "FETO", "GUEY",
        "JOTO", "KACA", "KACO", "KAGA", "KAGO", "KOGE", "KOJO", "KAKA",
        "KULO", "MAME", "MAMO", "MEAR", "MEAS", "MEON", "MION", "MOCO",
        "MULA", "PEDA", "PEDO", "PENE", "PUTA", "PUTO", "QULO", "RATA",
        "RUIN"
    ];

    [Fact]
    public void Curp_RejectsAll81RenapoInconvenientPrefixes_AndAcceptsNearMissDecisionTreeBranches()
    {
        All81CurpInconvenientPrefixes.Should().HaveCount(81);

        foreach (string prefix in All81CurpInconvenientPrefixes)
        {
            var result = Curp.Create($"{prefix}800101HDFRRN00");
            result.IsFailure.Should().BeTrue($"Prefix '{prefix}' must be rejected by RENAPO Anexo 2.");
            result.Error.Code.Should().Be("Curp.InconvenientWord");

            // Near-miss prefixes changing positions 3, 2, 1, and 0 to traverse every false branch of Roslyn's char switch tree
            string[] nearMisses =
            [
                $"{prefix[..3]}Z",
                $"{prefix[..2]}ZZ",
                $"{prefix[0]}ZZZ",
            ];

            foreach (string candidate in nearMisses)
            {
                if (Array.IndexOf(All81CurpInconvenientPrefixes, candidate) >= 0)
                {
                    continue;
                }

                string first17 = $"{candidate}800101HDFRRN0";
                int dv = Curp.CalculateVerificationDigit(first17);
                var valid = Curp.Create($"{first17}{dv}");
                valid.IsSuccess.Should().BeTrue($"Near-miss prefix '{candidate}' should be accepted.");
            }
        }

        // Exercise remaining initial letters not present in inconvenient prefixes
        foreach (char firstChar in "ADEHIOUXYZ")
        {
            string first17 = $"{firstChar}AAA800101HDFRRN0";
            int dv = Curp.CalculateVerificationDigit(first17);
            Curp.Create($"{first17}{dv}").IsSuccess.Should().BeTrue();
        }
    }

    [Fact]
    public void Curp_ValidatesAll33StateCodes_AndRejectsAllVowelAndNonLetterInternalConsonants()
    {
        All33CurpStateCodes.Should().HaveCount(33);

        foreach (string state in All33CurpStateCodes)
        {
            string first17 = $"GODE561231H{state}RRN0";
            int dv = Curp.CalculateVerificationDigit(first17);
            Curp.Create($"{first17}{dv}").IsSuccess.Should().BeTrue($"State '{state}' must be valid.");
        }

        // Reject invalid state codes sharing first char with valid ones
        foreach (string badState in new[] { "AA", "BZ", "CZ", "DZ", "GZ", "HZ", "JZ", "MZ", "NZ", "OZ", "PZ", "QZ", "SZ", "TZ", "VZ" })
        {
            if (Array.IndexOf(All33CurpStateCodes, badState) >= 0)
            {
                continue;
            }

            var res = Curp.Create($"GODE561231H{badState}RRN00");
            res.IsFailure.Should().BeTrue();
            res.Error.Code.Should().Be("Curp.InvalidStateCode");
        }

        // Exercise every vowel and digit in IsConsonant (positions 13..15)
        foreach (char nonConsonant in new[] { 'A', 'E', 'I', 'O', 'U', '5' })
        {
            var res = Curp.Create($"GODE561231HDF{nonConsonant}RN00");
            res.IsFailure.Should().BeTrue();
            res.Error.Code.Should().Be("Curp.InvalidConsonants");
        }
    }

    [Fact]
    public void Rfc_RejectsAll41SatInconvenientPrefixes_AndAcceptsNearMissDecisionTreeBranches()
    {
        All41RfcInconvenientPrefixes.Should().HaveCount(41);

        foreach (string prefix in All41RfcInconvenientPrefixes)
        {
            var result = Rfc.Create($"{prefix}800101AB1");
            result.IsFailure.Should().BeTrue($"Prefix '{prefix}' must be rejected by SAT Anexo 20.");
            result.Error.Code.Should().Be("Rfc.InconvenientWord");

            string[] nearMisses =
            [
                $"{prefix[..3]}Z",
                $"{prefix[..2]}ZZ",
                $"{prefix[0]}ZZZ",
            ];

            foreach (string candidate in nearMisses)
            {
                if (Array.IndexOf(All41RfcInconvenientPrefixes, candidate) >= 0)
                {
                    continue;
                }

                Rfc.Create($"{candidate}800101AB1").IsSuccess.Should().BeTrue($"Near-miss RFC prefix '{candidate}' should be accepted.");
            }
        }

        foreach (char firstChar in "ADEHILNOPSTVWXYZ")
        {
            Rfc.Create($"{firstChar}AAA800101AB1").IsSuccess.Should().BeTrue();
        }
    }

    [Fact]
    public void MexicoCatalogStructs_DefaultEqualityBranches_AreCovered()
    {
        CfdiUsageCode defaultUsage = default;
        defaultUsage.Equals(CfdiUsageCode.Create("G03").Value).Should().BeFalse();
        defaultUsage.Equals(default).Should().BeTrue();

        PaymentFormCode defaultPayment = default;
        defaultPayment.Equals(PaymentFormCode.Create("01").Value).Should().BeFalse();
        defaultPayment.Equals(default).Should().BeTrue();

        TaxRegimeCode defaultRegime = default;
        defaultRegime.Equals(TaxRegimeCode.Create("601").Value).Should().BeFalse();
        defaultRegime.Equals(default).Should().BeTrue();

        // Exact 128-char MaxRawInputLength padded inputs, leading separators, Rfc default props, Curp leap-year arithmetic
        static string Pad128(string s) => s.PadLeft(64).PadRight(128);
        CfdiUsageCode.Create(Pad128("G03")).IsSuccess.Should().BeTrue();
        CfdiUsageCode.Create("-G03").Error.Description.Should().NotBeNullOrWhiteSpace();
        PaymentFormCode.Create(Pad128("01")).IsSuccess.Should().BeTrue();
        PaymentFormCode.Create("-01").Error.Description.Should().NotBeNullOrWhiteSpace();
        TaxRegimeCode.Create(Pad128("601")).IsSuccess.Should().BeTrue();
        TaxRegimeCode.Create("-601").Error.Description.Should().NotBeNullOrWhiteSpace();
        Rfc.Create(Pad128("XAXX010101000")).IsSuccess.Should().BeTrue();
        PedimentoNumber.Create(Pad128("264738291012345")).IsSuccess.Should().BeTrue();
        PedimentoNumber.Create("260138291012345").IsSuccess.Should().BeTrue();
        PedimentoNumber.Create("261038291012345").IsSuccess.Should().BeTrue();
        PedimentoNumber.Create("260038291012345").IsFailure.Should().BeTrue();
        PedimentoNumber.Create(new string('1', 32)).IsFailure.Should().BeTrue();
        PedimentoNumber.Create(new string('1', 33)).IsFailure.Should().BeTrue();
        Rfc.Create("XEXX010101000").IsSuccess.Should().BeTrue();
        Rfc.Create("XAXX010101000").IsSuccess.Should().BeTrue();
        FiscalUuid.Create(Pad128("12345678-1234-4123-8123-123456789012")).IsSuccess.Should().BeTrue();
        default(FiscalUuid).ToString().Should().BeEmpty();
        FiscalUuid.Create((string?)null!).Error.Description.Should().NotBeNullOrWhiteSpace();
        IdCcp.Create(Pad128("CCC12345-1234-4123-8123-123456789012")).IsSuccess.Should().BeTrue();
        IdCcp.Create((string?)null!).Error.Description.Should().NotBeNullOrWhiteSpace();
        default(IdCcp).ToString().Should().BeEmpty();
        default(IdCcp).Uuid.Should().Be(default(FiscalUuid));

        string leap1912Base = "GODE120229HDFRRN0";
        int leapDv = Curp.CalculateVerificationDigit(leap1912Base);
        Curp.Create(Pad128($"{leap1912Base}{leapDv}")).IsSuccess.Should().BeTrue();

        Rfc defaultRfc = default;
        defaultRfc.Value.Should().BeEmpty();
        defaultRfc.ToString().Should().BeEmpty();
        defaultRfc.ToMaskedString().Should().BeEmpty();

        Action badUuidCmp = () => _ = FiscalUuid.Create("12345678-1234-4123-8123-123456789012").Value.CompareTo("bad");
        badUuidCmp.Should().Throw<ArgumentException>().Which.Message.Should().Contain("FiscalUuid");
        Action badIdCcpCmp = () => _ = IdCcp.Create("CCC12345-1234-4123-8123-123456789012").Value.CompareTo("bad");
        badIdCcpCmp.Should().Throw<ArgumentException>().Which.Message.Should().Contain("IdCcp");
        Action badCurpCmp = () => _ = Curp.Create("GODE561231HDFRRN00").Value.CompareTo("bad");
        badCurpCmp.Should().Throw<ArgumentException>().Which.Message.Should().Contain("Curp");
        Action badRfcCmp = () => _ = Rfc.Create("XAXX010101000").Value.CompareTo("bad");
        badRfcCmp.Should().Throw<ArgumentException>().Which.Message.Should().Contain("Rfc");
        Action badPedCmp = () => _ = PedimentoNumber.Create("264738291012345").Value.CompareTo("bad");
        badPedCmp.Should().Throw<ArgumentException>().Which.Message.Should().Contain("PedimentoNumber");
        IdCcp.Create("CCC12345-1234-4123-8123-123456789012").Value.ToString().Should().Be("CCC12345-1234-4123-8123-123456789012");
    }
}
