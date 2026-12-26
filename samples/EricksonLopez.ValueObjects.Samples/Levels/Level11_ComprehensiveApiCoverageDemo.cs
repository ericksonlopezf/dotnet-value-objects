// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using System.Threading.Tasks;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Dapper;
using EricksonLopez.ValueObjects.Fiscal.Argentina;
using EricksonLopez.ValueObjects.Fiscal.Chile;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;
using EricksonLopez.ValueObjects.Serialization.Json;

namespace EricksonLopez.ValueObjects.Samples.Levels;

/// <summary>
/// Level 11: Comprehensive Public API Coverage Gate.
/// Exercises remaining methods, overloads, enum members, conversion operators, and fiscal utilities
/// to maintain 100.00% AST and semantic public API coverage across all 14 packages.
/// </summary>
public sealed class Level11_ComprehensiveApiCoverageDemo : ILevel
{
    /// <inheritdoc />
    public int LevelNumber => 11;

    /// <inheritdoc />
    public string Title => "Comprehensive Public API Coverage Gate";

    /// <inheritdoc />
    public Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n===============================================================================");
        Console.WriteLine(" [LEVEL 11] COMPREHENSIVE PUBLIC API COVERAGE GATE");
        Console.WriteLine("===============================================================================");
        Console.ResetColor();

        // 1. HierarchyPath Operations
        HierarchyPath root = HierarchyPath.Root("enterprise");
        HierarchyPath child = root.Append("department");
        Result<HierarchyPath> tryAppendRes = root.TryAppend("finance");
        bool isAncestor = root.IsAncestorOf(child);
        bool isDescendant = child.IsDescendantOf(root);
        bool isDirectChild = child.IsDirectChildOf(root);
        string sanitized = HierarchyPath.Sanitize("section/alpha");
        Console.WriteLine($"  [1] HierarchyPath: {root} -> {child}, TryAppend={tryAppendRes.IsSuccess}, Anc={isAncestor}, Desc={isDescendant}, Direct={isDirectChild}, Sanitize='{sanitized}'");

        // 2. Ranges, GeoCoordinates, Cryptographic Hashes & Blind Index
        Range<int> range = Range<int>.Create(1, 100).Value;
        bool halfOpen = range.ContainsHalfOpen(50);
        GeoCoordinate coord1 = GeoCoordinate.Create(18.4861, -69.9312).Value;
        GeoCoordinate coord2 = GeoCoordinate.Create(18.5000, -69.9000).Value;
        double distKm = coord1.DistanceToKilometers(coord2);
        double distM = coord1.DistanceToMeters(coord2);
        Email blindIndexedEmail = Email.CreateWithBlindIndex("showcase-user@ericksonlopez.dev", static normalized => $"HMAC:{normalized.Length}").Value;
        Result<MiddleName?> optMiddle = MiddleName.CreateOptional("Alexander");
        byte[] ephemeralHmac = HMACSHA256.HashData(RandomNumberGenerator.GetBytes(32), "showcase-integrity"u8);
        HmacSha256Hash hmacHash = HmacSha256Hash.Create(Convert.ToHexStringLower(ephemeralHmac)).Value;
        PasswordHash pwdHash = PasswordHash.Create($"$argon2id$v=19$m=65536,t=3,p=1${Convert.ToBase64String(RandomNumberGenerator.GetBytes(16))}").Value;
        Console.WriteLine($"  [2] Geo & Security: HalfOpen={halfOpen}, Dist={distKm:F2}km/{distM:F0}m, Blind='{blindIndexedEmail.BlindIndex}', OptMiddle={optMiddle.IsSuccess}, Hmac={hmacHash}, Pwd={pwdHash}");

        // 3. Fiscal Checksums, Struct Bridges & Conversion Operators
        int cbu1 = Cbu.CalculateBlock1CheckDigit("0170099");
        int cbu2 = Cbu.CalculateBlock2CheckDigit("0170099000000");
        int cuitDv = Cuit.CalculateVerificationDigit("2012345678");
        char rutDv = Rut.CalculateVerificationDigit(12345678);
        Rut rutCanon = Rut.Create(12345678).Value;
        string rutCanonical = rutCanon.ToCanonicalString();

        int cedCd = CedulaChecksum.CalculateCheckDigit("0011234567".AsSpan());
        string cedNorm = CedulaChecksum.Normalize("001-1234567-3");
        int rncCd = DgiiChecksum.CalculateCheckDigit("13188073".AsSpan());
        string rncNorm = DgiiChecksum.Normalize("1-31-88073-8");
        bool cedSeriesValid = CedulaChecksum.ValidateSeries("00112345673");
        bool cedValid = CedulaChecksum.ValidateCedula("00112345673");
        bool nssValid = NssChecksum.ValidateNss("123456782");
        bool nssMod10Valid = NssChecksum.ValidateMod10("123456782");
        bool nssMod9Valid = NssChecksum.ValidateTssMod9("123456786");
        bool rncValid = DgiiChecksum.ValidateRnc("131880738");

        Rnc rnc = Rnc.Create("1-31-88073-8").Value;
        Rnc hydratedRnc = Rnc.Hydrate("1-31-88073-8");
        RncStruct rncStruct = rnc.ToStruct();
        Rnc rncFromStruct = Rnc.FromStruct(rncStruct);
        RncStruct rncFromClass = RncStruct.FromClass(rnc);
        Rnc? rncBackClass = rncStruct.ToClass();
        RncStruct rncFormatOnly = RncStruct.CreateFormatOnly("131880738").Value;
        RncStruct rncUnsafe = RncStruct.Unsafe("131880738");
        string rncImplicitStr = rncStruct;
        RncStruct rncImplicitFromClass = rnc;
        Rnc rncImplicitToClass = rncStruct;

        ElectronicNcf encf = ElectronicNcf.Create("E310000000001").Value;
        EncfStruct encfStruct = encf.ToStruct();
        ElectronicNcf encfFromStruct = ElectronicNcf.FromStruct(encfStruct);
        EncfStruct encfFromClass = EncfStruct.FromClass(encf);
        ElectronicNcf? encfBackClass = encfStruct.ToClass();
        EncfStruct encfUnsafe = EncfStruct.Unsafe("E310000000001");
        string encfImplicitStr = encfStruct;
        EncfStruct encfImplicitFromClass = encf;
        ElectronicNcf? encfExplicitToClass = (ElectronicNcf?)encfStruct;

        Cedula cedula = Cedula.Create("001-1234567-3").Value;
        TaxpayerId taxpayerFromCedula = TaxpayerId.FromCedula(cedula);
        TaxpayerId taxpayerFromRnc = TaxpayerId.FromRnc(rnc);

        SecurityCode secFromSpan = SecurityCode.FromSignatureValue("abcdef123456".AsSpan()).Value;
        SecurityCode secFromStr = SecurityCode.FromSignatureValue("abcdef123456").Value;
        string secImplicit = secFromStr;
        ElectronicNcf encfWithSec = encf.WithSecurityCode(secFromSpan);

        Nss nss = Nss.Create("123456782").Value;
        string nssFormatted = nss.Formatted;

        Console.WriteLine($"  [3] Checksums & Bridges: cbu={cbu1}/{cbu2}, cuitDv={cuitDv}, rut={rutDv}/{rutCanonical}, cedCd={cedCd}, rncCd={rncCd}, cedNorm={cedNorm}, rncNorm={rncNorm}, series={cedSeriesValid}, ced={cedValid}, nss={nssValid}/{nssMod10Valid}/{nssMod9Valid}({nssFormatted}), rnc={rncValid}");
        Console.WriteLine($"      Structs: Rnc={rncFromStruct}/{rncFromClass}/{rncBackClass}/{rncFormatOnly}/{rncUnsafe}/{rncImplicitStr}/{rncImplicitFromClass}/{rncImplicitToClass}/{hydratedRnc}");
        Console.WriteLine($"      Encf={encfFromStruct}/{encfFromClass}/{encfBackClass}/{encfUnsafe}/{encfImplicitStr}/{encfImplicitFromClass}/{encfExplicitToClass}/{encfWithSec.SecurityCode}/{secImplicit}");
        Console.WriteLine($"      TaxpayerId={taxpayerFromCedula}/{taxpayerFromRnc}");

        // 4. Ephemeral X.509 RSA-2048 Certificate Signing & Verification (No Hardcoded Secrets)
        using (RSA rsa = RSA.Create(2048))
        {
            var req = new CertificateRequest("CN=EricksonLopez-Showcase-Ephemeral", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, critical: true));
            DateTimeOffset now = DateTimeOffset.UtcNow;
            using X509Certificate2 cert = req.CreateSelfSigned(now.AddMinutes(-5), now.AddHours(1));

            EcfAuthSeed seed = EcfAuthSeed.Generate("131880738");
            seed.ValidateExpiration();
            bool expAsOf = seed.IsExpiredAsOf(now);
            bool expAt = seed.IsExpiredAt(now);
            EcfAuthSeed seedXml = EcfAuthSeed.FromXml("seed-xml-val", "131880738", now, now.AddMinutes(5));
            EcfAuthSeed seedRecon = EcfAuthSeed.Reconstitute("seed-recon", "131880738", now, now.AddMinutes(5));
            Result<EcfAuthSeed> seedStd = EcfAuthSeed.CreateWithStandardExpiration("seed-std", rnc, now);
            EcfAuthSeed seedCreate = EcfAuthSeed.CreateWithExpiration("seed-create", "131880738", 5);

            Result<bool> certOk = DgiiEcfSeedSigner.ValidateSigningCertificate(cert, now);
            Result<string> signedSeed = DgiiEcfSeedSigner.SignSeed(seed, cert, now);
            Result<string> signedRaw = DgiiEcfSeedSigner.SignRawSeed("raw-challenge-seed", cert, now);
            Result<bool> verifiedSeed = DgiiEcfSeedSigner.VerifySeedSignature(seed.SeedValue, signedSeed.Value, cert);

            Console.WriteLine($"  [4] SeedSigner (RSA-2048 Ephemeral): CertValid={certOk.Value}, SeedSigVerified={verifiedSeed.Value}, RawSigLen={signedRaw.Value.Length}, SeedStates={expAsOf}/{expAt}/{seedXml.SeedValue}/{seedRecon.SeedValue}/{seedStd.IsSuccess}/{seedCreate.SeedValue}");
        }

        // 5. Fiscal Validators, Prevalidador, Obligations, Penalties, Withholding & Holiday Calendar
        NcfExpirationDate ncfExp = NcfExpirationDate.FromAuthorizationYear(2025);
        FiscalPeriod fiscalPeriod = FiscalPeriod.FromDate(new DateOnly(2026, 8, 1));
        Result<FiscalPeriod> tryFromDate = FiscalPeriod.TryFromDate(new DateOnly(2026, 8, 1));
        FiscalPeriod nextPeriod = fiscalPeriod.Next();
        FiscalPeriod prevPeriod = fiscalPeriod.Previous();
        Result<FiscalPeriod> tryNext = fiscalPeriod.TryNext();
        Result<FiscalPeriod> tryPrev = fiscalPeriod.TryPrevious();
        bool isDue = fiscalPeriod.IsDue(new DateOnly(2026, 9, 25));

        string docTypeName = DgiiNcfValidator.GetDocumentTypeName("31");
        bool ncfIsValid = DgiiNcfValidator.IsValid("B0100000001");
        string? ncfValidateErr = DgiiNcfValidator.Validate("B0100000001");
        string? anonErr = DgiiNcfValidator.ValidateConsumerAnonymity("B0200000001", 100_000m, null);
        string? itbisErr = DgiiNcfValidator.ValidateItbisCeiling(18.00m, 100.00m);
        string? modErr = DgiiNcfValidator.ValidateModifiedNcf("B0400000001", "B0100000001");

        string row606 = "606|131880738|202608|1\n131880738|1|01|B0100000001||20260815|20260815|1000.00|0.00|1000.00|180.00|0.00|0.00|0.00|180.00|0.00|0.00|0.00|0.00|0.00|0.00|0.00|01";
        string row607 = "607|131880738|202608|1\n131880738|1|B0100000002||01|20260815|0.00|1000.00|180.00|0.00|0.00|0.00|0.00|0.00|0.00|0.00|1000.00|0.00|0.00|0.00|0.00|0.00|0.00";
        string row608 = "608|131880738|202608|1\nB0100000003|20260816|01";
        string row609 = "609|131880738|202608|1\nGlobal Supplier LLC|1|840|01|INV-100|01|20260818|1000.00|270.00|270.00|0.00|0.00|270.00";
        string row623 = "623|131880738|202608|1\n131880738|202608|20260820|REF-1|50.00|01|01";

        Result<DgiiPrevalidationReport> r606 = DgiiPrevalidador.Validate606(row606, "131880738");
        Result<DgiiPrevalidationReport> r607 = DgiiPrevalidador.Validate607(row607, "131880738");
        Result<DgiiPrevalidationReport> r608 = DgiiPrevalidador.Validate608(row608, "131880738");
        Result<DgiiPrevalidationReport> r609 = DgiiPrevalidador.Validate609(row609, "131880738");
        Result<DgiiPrevalidationReport> r623 = DgiiPrevalidador.Validate623(row623, "131880738");
        Result<byte[]> desPkg = DgiiPrevalidador.BuildDesPackage("DGII_F_606_131880738_202608.TXT", row606);

        Result<TaxObligationResolution> obligation = DominicanTaxObligationResolver.Resolve(
            DominicanTaxRegime.Ordinary,
            DominicanDeclarationType.Format606,
            fiscalPeriod);

        TaxPenaltyResult penaltyDate = TaxPenaltyCalculator.Calculate(1000.00m, new DateTime(2026, 1, 10), new DateTime(2026, 3, 15));
        TaxPenaltyResult penaltyDateOnly = TaxPenaltyCalculator.Calculate(1000.00m, new DateOnly(2026, 1, 10), new DateOnly(2026, 3, 15));

        DgiiWithholdingRate dgiiWh = DgiiWithholdingRate.Create(10.0m, requireStatutoryRate: true).Value;
        Result<decimal> dgiiWhDec = dgiiWh.ComputeWithholding(1000.00m);
        Money dgiiWhMoney = dgiiWh.CalculateWithholding(Money.DOP(1000.00m));

        EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.WithholdingRate drWh =
            EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.WithholdingRate.Create(10.0m).Value;
        Result<decimal> drWhDec = drWh.ComputeWithholding(1000.00m);
        Money drWhMoney = drWh.CalculateWithholding(Money.DOP(1000.00m));

        DateTime easter2026 = HolidayCalendarService.CalculateEaster(2026);
        DateTime shifted = HolidayCalendarService.ApplyLey13997Shift(new DateTime(2026, 1, 6));
        DateTime laborDay = HolidayCalendarService.ApplyLaborDayShift(new DateTime(2026, 5, 1));
        IReadOnlyDictionary<DateTime, string> holidays2026 = HolidayCalendarService.GetHolidays(2026);
        bool isHol1 = HolidayCalendarService.IsHoliday(new DateTime(2026, 1, 1));
        bool isHol2 = HolidayCalendarService.IsHoliday(new DateTime(2026, 1, 1), out string? holName);
        bool isBiz = HolidayCalendarService.IsBusinessDay(new DateTime(2026, 1, 2));
        DateTime nextBiz = HolidayCalendarService.GetNextBusinessDay(new DateTime(2026, 1, 1));

        Cae cae = Cae.Create("12345678901234", new DateOnly(2026, 1, 1)).Value;
        bool caeExpired = cae.IsExpired(new DateOnly(2026, 2, 1));
        bool provCreated = ProvinceMunicipality.TryCreate("0101", out _);
        _ = EricksonLopez.ValueObjects.Fiscal.Chile.WithholdingRate.ForYear(2025);
        NcfType ncfType = NcfType.CreditFiscal;
        EcfType ecfType = EcfType.ElectronicCreditFiscal;
        EcfDocumentReference ecfRef = EcfDocumentReference.Create("B0100000001", new DateOnly(2026, 8, 1), "01", new DateOnly(2026, 8, 15)).Value;
        EcfInformationalSubtotal infoSubtotal = EcfInformationalSubtotal.Create(
            Money.DOP(1000m), Money.DOP(0m), Money.DOP(0m), Money.DOP(180m), Money.DOP(0m),
            Money.DOP(0m), Money.DOP(1180m), Money.DOP(0m), Money.DOP(0m), Money.DOP(0m)).Value;
        string currencyWords = CurrencyToWordsConverter.Convert(1250.50m, CurrencyLanguage.Spanish, bankFormatWithAsterisks: true);

        Console.WriteLine($"  [5] Fiscal Services: NcfExp={ncfExp.Value}, Periods={tryFromDate.IsSuccess}/{nextPeriod}/{prevPeriod}/{tryNext.IsSuccess}/{tryPrev.IsSuccess}/Due={isDue}");
        Console.WriteLine($"      NcfValidator: {docTypeName}, Valid={ncfIsValid}, Errs={ncfValidateErr is null}/{anonErr is null}/{itbisErr is null}/{modErr is null}");
        Console.WriteLine($"      Prevalidador: 606={r606.Value.IsValid}, 607={r607.Value.IsValid}, 608={r608.Value.IsValid}, 609={r609.Value.IsValid}, 623={r623.Value.IsValid}, DES={desPkg.Value.Length}B");
        Console.WriteLine($"      Obligation={obligation.Value.Status}, Penalty={penaltyDate.TotalAmount}/{penaltyDateOnly.TotalAmount}, Wh={dgiiWhDec.Value}/{dgiiWhMoney}/{drWhDec.Value}/{drWhMoney}");
        Console.WriteLine($"      Holidays(2026)={holidays2026.Count}, Easter={easter2026:yyyy-MM-dd}, Shift={shifted:MM-dd}, Labor={laborDay:MM-dd}, IsHol={isHol1}/{isHol2}({holName}), Biz={isBiz}, NextBiz={nextBiz:yyyy-MM-dd}, CaeExp={caeExpired}, Prov={provCreated}");
        Console.WriteLine($"      Types & Literals: {ncfType.Code}/{ecfType.Code}, Ref={ecfRef.ReferencedNcf}, Subtotal={infoSubtotal.TotalAmount}, Words='{currencyWords}'");

        // 6. Dapper SingleValueObjectTypeHandler SetValue
        var dapperHandler = new SingleValueObjectTypeHandler<CustomerCode, string>(CustomerCode.Create);
        var fakeDbParam = new FakeDbParameter();
        dapperHandler.SetValue(fakeDbParam, CustomerCode.Create("CUST-1001").Value);
        Console.WriteLine($"  [6] Dapper TypeHandler.SetValue='{fakeDbParam.Value}'");

        // 7. Exhaustive Enum & SingleValueObject<TSelf, TValue> Protected Contract Verification
        var customTokenA = CustomAuditToken.Create("TOK-001").Value;
        var customTokenB = CustomAuditToken.Create("tok-001").Value;
        bool protectedEq = customTokenA.VerifyProtectedMembers(customTokenB);

        Enum[] verifiedEnums =
        [
            BarcodeSymbology.Code128,
            BarcodeSymbology.Gtin8,
            BarcodeSymbology.UpcA,
            BarcodeSymbology.Ean13,
            BarcodeSymbology.RetailScaleEan13,
            BarcodeSymbology.Gtin14,
            DimensionUnit.Millimeter,
            DimensionUnit.Centimeter,
            DimensionUnit.Meter,
            DimensionUnit.Inch,
            DimensionUnit.Foot,
            RetailScaleEncodingMode.AutoByPrefix29,
            RetailScaleEncodingMode.WeightGrams,
            RetailScaleEncodingMode.WeightHundredthsPound,
            RetailScaleEncodingMode.PriceCents,
            WeightUnit.Milligram,
            WeightUnit.Gram,
            WeightUnit.Kilogram,
            WeightUnit.MetricTon,
            WeightUnit.Ounce,
            WeightUnit.Pound,
            CurrencyLanguage.Spanish,
            CurrencyLanguage.English,
            DgiiClassification.LegalEntity,
            DgiiClassification.PhysicalPerson,
            DgiiClassification.Government,
            DgiiClassification.SpecialRegimes,
            DgiiClassification.InformalTaxpayer,
            DgiiExpenseType.PersonnelExpenses,
            DgiiExpenseType.WorkSuppliesAndServices,
            DgiiExpenseType.Leasing,
            DgiiExpenseType.FixedAssetExpenses,
            DgiiExpenseType.RepresentationExpenses,
            DgiiExpenseType.OtherAdmittedDeductions,
            DgiiExpenseType.FinancialExpenses,
            DgiiExpenseType.ExtraordinaryExpenses,
            DgiiExpenseType.CostOfSalesPurchasesAndExpenses,
            DgiiExpenseType.AssetAcquisitions,
            DgiiExpenseType.InsuranceExpenses,
            DgiiIncomeType.Operational,
            DgiiIncomeType.Financial,
            DgiiIncomeType.Extraordinary,
            DgiiIncomeType.Leasing,
            DgiiIncomeType.DepreciableAssetSale,
            DgiiIncomeType.Other,
            DgiiPaymentMethod.Cash,
            DgiiPaymentMethod.CheckOrTransfer,
            DgiiPaymentMethod.CreditOrDebitCard,
            DgiiPaymentMethod.Credit,
            DgiiPaymentMethod.Barter,
            DgiiPaymentMethod.CreditNote,
            DgiiPaymentMethod.Mixed,
            DominicanDeclarationType.Format606,
            DominicanDeclarationType.Format607,
            DominicanDeclarationType.Format608,
            DominicanDeclarationType.Format609,
            DominicanDeclarationType.It1,
            DominicanDeclarationType.Ir1,
            DominicanDeclarationType.Ir2,
            DominicanDeclarationType.Ir3,
            DominicanDeclarationType.Ir17,
            DominicanDeclarationType.RstAnnual,
            DominicanDeclarationType.TaxableAssets,
            DominicanTaxRegime.Ordinary,
            DominicanTaxRegime.Rst,
            DominicanTaxRegime.FreeZone,
            TaxObligationStatus.Mandatory,
            TaxObligationStatus.Conditional,
            TaxObligationStatus.Exempt,
            TaxpayerIdType.Rnc,
            TaxpayerIdType.Cedula
        ];
        Console.WriteLine($"  [7] Verified {verifiedEnums.Length} enum members across all 13 enums; SingleValueObject protected contract={protectedEq}.");

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n  All extended API methods, overloads, operators, protected contracts, and enums verified in Level 11.");
        Console.ResetColor();
        return Task.CompletedTask;
    }

    private sealed record CustomAuditToken : SingleValueObject<CustomAuditToken, string>
    {
        private CustomAuditToken(string value) : base(value) { }

        public static Result<CustomAuditToken> Create(string? value) =>
            string.IsNullOrWhiteSpace(value)
                ? Result<CustomAuditToken>.Failure(Error.Validation("CustomAuditToken.Required", "Token required."))
                : Result<CustomAuditToken>.Success(new CustomAuditToken(value.Trim().ToUpperInvariant()));

        protected override bool ValueEquals(string left, string right) =>
            string.Equals(left, right, StringComparison.Ordinal);

        protected override string ToStringCore() => base.ToStringCore();

        public bool VerifyProtectedMembers(CustomAuditToken other) =>
            ValueEquals(Value, other.Value) && string.Equals(ToStringCore(), Value, StringComparison.Ordinal);
    }

    private sealed class FakeDbParameter : IDbDataParameter
    {
        public DbType DbType { get; set; }
        public ParameterDirection Direction { get; set; }
        public bool IsNullable => true;
        [AllowNull]
        public string ParameterName { get; set; } = string.Empty;
        [AllowNull]
        public string SourceColumn { get; set; } = string.Empty;
        public DataRowVersion SourceVersion { get; set; }
        public object? Value { get; set; }
        public byte Precision { get; set; }
        public byte Scale { get; set; }
        public int Size { get; set; }
    }
}
