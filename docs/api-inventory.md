# Public API Inventory

> **Canonical 9-Column AST Inventory:** See [`docs/showcase/api-inventory.md`](showcase/api-inventory.md) for the complete 2,222-entry Roslyn AST inventory across all 14 NuGet packages (`EricksonLopez.ValueObjects`, 6 `Fiscal.*` satellites, `EntityFrameworkCore`, `Dapper`, `Serialization.Json`, `DomainPrimitives`, `Testing`, `Analyzers`, and `Generators`).

---

## 1. Package Summary (All 14 `src/` Projects)

| Package | Target Framework | Primary Public Contracts |
|---|---|---|
| `EricksonLopez.ValueObjects` | `net10.0` | `IValueObject`, `IValueObject<TSelf>`, `ValueObject`, `SingleValueObject<TSelf, TValue>`, `StringValueObject<TSelf>`, `Money`, `CurrencyCode`, `Percentage`, `TaxRate`, `DiscountRate`, `ExchangeRate`, `TripleMoney`, `Range<T>`, `BusinessDate`, `DateRange`, `TimeRange`, `Address`, `ContactInfo`, `FullName`, `Email`, `PhoneNumber`, `Country`, `CountryCode`, `IsoCountry`, `PostalCode`, `MassWeight`, `PhysicalDimensions`, `Barcode`, `RetailScaleBarcodeParser`, `StandardPaymentTerm`, `DateDrivenPaymentTerm`, `PaymentTermSchedule`, `SpanishMoneyInWords`, `CurrencyLiteralProfile`, `SensitiveDataAttribute`, `RegulatoryRuleAttribute`, `ValueObjectAttribute` |
| `EricksonLopez.ValueObjects.Fiscal.DominicanRepublic` | `net10.0` | `Rnc`, `RncStruct`, `Cedula`, `TaxpayerId`, `Ncf`, `ElectronicNcf`, `EncfStruct`, `NcfType`, `EcfType`, `SecurityCode`, `FiscalPeriod`, `NcfExpirationDate`, `EcfAuthSeed`, `EcfInformationalSubtotal`, `EcfDocumentReference`, `DgiiEcfSeedSigner`, `DgiiNcfValidator`, `DgiiPrevalidador`, `DominicanTaxObligationResolver`, `DgiiWithholdingRate`, `WithholdingRate`, `TaxPenaltyCalculator`, `HolidayCalendarService`, `ProvinceMunicipality`, `Nss`, `CurrencyToWordsConverter` |
| `EricksonLopez.ValueObjects.Fiscal.Chile` | `net10.0` | `Rut`, `FiscalFolio`, `DteTypeCode`, `DocumentReference`, `TaxRateVat`, `WithholdingRate` |
| `EricksonLopez.ValueObjects.Fiscal.Colombia` | `net10.0` | `Nit`, `Cufe`, `Cude`, `Cune`, `DaneMunicipalityCode`, `CiiuCode`, `AuthorizationRange`, `RejectionReasonCode`, `TaxTypeCode` |
| `EricksonLopez.ValueObjects.Fiscal.Mexico` | `net10.0` | `Rfc`, `Curp`, `FiscalUuid`, `IdCcp`, `PedimentoNumber`, `TaxRegimeCode`, `PaymentFormCode`, `CfdiUsageCode` |
| `EricksonLopez.ValueObjects.Fiscal.Peru` | `net10.0` | `Ruc`, `CpeIdentifier`, `CpeTypeCode`, `AffectationTypeCode`, `DetractionAccount`, `SunatProductCode`, `TaxPeriod`, `UbigeoCode` |
| `EricksonLopez.ValueObjects.Fiscal.Argentina` | `net10.0` | `Cuit`, `Cuil`, `Cdi`, `Cbu`, `Cvu`, `Cae`, `Caea`, `Cai`, `PointOfSale`, `VoucherNumber`, `VoucherType`, `VoucherLetter`, `VatRate`, `JurisdictionCode` |
| `EricksonLopez.ValueObjects.EntityFrameworkCore` | `net10.0` | `ConfigureDomainValueObjects()`, `SingleValueObjectValueConverter<TVO, TValue>`, `StringValueObjectValueConverter<TVO>`, `StructValueObjectValueConverter<TVO, TValue>`, `ValueObjectValueComparer<T>`, and 16 built-in strongly-typed converters |
| `EricksonLopez.ValueObjects.Dapper` | `net10.0` | `ValueObjectTypeHandlers.RegisterAll()`, `ValueObjectTypeHandler`, `SingleValueObjectTypeHandler<TVO, TPrimitive>`, `StringValueObjectTypeHandler<TVO>`, `StructValueObjectTypeHandler<TVO, TPrimitive>`, `CountryCodeTypeHandler`, `MassWeightTypeHandler`, `PhysicalDimensionsTypeHandler` |
| `EricksonLopez.ValueObjects.Serialization.Json` | `net10.0` | `AddValueObjectConverters()`, `ValueObjectJsonConverterFactory`, `MoneyJsonConverter`, `AddressJsonConverter`, `FullNameJsonConverter`, `ExchangeRateJsonConverter`, `PhysicalDimensionsJsonConverter`, `RangeJsonConverter<T>`, `SingleValueObjectJsonConverter<TSelf, TValue>`, `StringValueObjectJsonConverter<TSelf>`, `StructStringValueObjectJsonConverter<TSelf>` |
| `EricksonLopez.ValueObjects.DomainPrimitives` | `net10.0` | `ValueObjectDomainPrimitiveExtensions` (`ToDomainPrimitive`, `ToStrongId`, `ToValueObject`, `FromDomainPrimitive`, `FromStrongId`), `DomainPrimitiveErrorExtensions` (`ToError`, `ToPrimitiveError`) |
| `EricksonLopez.ValueObjects.Testing` | `net10.0` | `MoneyArbitrary`, `PercentageArbitrary`, `RncArbitrary`, `CedulaArbitrary`, `DominicanTaxIdArbitrary`, `TaxIdArbitrary` |
| `EricksonLopez.ValueObjects.Analyzers` | `netstandard2.0` | `ELVO001` (`ValueObjectConstructorAnalyzer`), `ELVO002` (`ValueObjectFactoryAnalyzer`), `ELVO003` (`ValueObjectImmutabilityAnalyzer`), `ELVO004` (`ValueObjectDefaultInitializationAnalyzer`) |
| `EricksonLopez.ValueObjects.Generators` | `netstandard2.0` | `ValueObjectIncrementalGenerator` (`[ValueObject]` -> `IParsable<T>`, `ISpanParsable<T>`, `<T>JsonConverter`, `<T>DapperTypeHandler`, `<T>ValueConverter`, explicit conversion operators) |
