# Level 11: Comprehensive Public API Coverage Gate

> **Source Mirror:** [`samples/EricksonLopez.ValueObjects.Samples/Levels/Level11_ComprehensiveApiCoverageDemo.cs`](../../samples/EricksonLopez.ValueObjects.Samples/Levels/Level11_ComprehensiveApiCoverageDemo.cs)  
> **Module:** Exhaustive 100.00% AST & Semantic Coverage Gate Across All 14 `src/` Packages

---

## 1. Verified Gate Scope

`Level11_ComprehensiveApiCoverageDemo` exercises remaining secondary overloads, conversion operators, check-digit utilities (`Cbu`, `Cuit`, `Rut`, `CedulaChecksum`, `DgiiChecksum`, `NssChecksum`, `Nss.Formatted`), ephemeral RSA-2048 X.509 seed signing (`DgiiEcfSeedSigner`), offline format prevalidation (`DgiiPrevalidador`), statutory holiday & penalty calculators (`HolidayCalendarService`, `TaxPenaltyCalculator`), `DgiiNcfValidator`, `DominicanTaxObligationResolver`, `HierarchyPath`, `GeoCoordinate`, `HmacSha256Hash`, `PasswordHash`, `CurrencyToWordsConverter`, `SingleValueObject<TSelf, TValue>` protected hooks (`ValueEquals`, `ToStringCore`), and all 71 enum members across all 13 public `enum` types (`BarcodeSymbology`, `DimensionUnit`, `RetailScaleEncodingMode`, `WeightUnit`, `CurrencyLanguage`, `DgiiClassification`, `DgiiExpenseType`, `DgiiIncomeType`, `DgiiPaymentMethod`, `DominicanDeclarationType`, `DominicanTaxRegime`, `TaxObligationStatus`, `TaxpayerIdType`), ensuring `ShowcaseCoverageScanner --min-coverage 100` reports `190 / 190` (`100.00%`, `0` uncovered methods).
