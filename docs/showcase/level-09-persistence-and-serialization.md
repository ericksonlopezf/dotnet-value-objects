# Level 09: Official Satellite Packages & Ecosystem Adapters

> **Source Mirror:** [`samples/EricksonLopez.ValueObjects.Samples/Levels/Level09_PersistenceAndSerialization.cs`](../../samples/EricksonLopez.ValueObjects.Samples/Levels/Level09_PersistenceAndSerialization.cs)  
> **Module:** `Serialization.Json`, `Dapper`, `EntityFrameworkCore` 10, `DomainPrimitives` Bridge & `Testing` FsCheck Arbitraries

---

## 1. Persistence, Serialization & Property Testing Bridges

- **`EricksonLopez.ValueObjects.Serialization.Json`**: `AddValueObjectConverters()`, `ValueObjectJsonConverterFactory.RegisterConverter` / `RegisterSingleValueConverter` / `RegisterParsableConverter`, `MoneyJsonConverter`, `AddressJsonConverter`, `FullNameJsonConverter`, `ExchangeRateJsonConverter`, `PhysicalDimensionsJsonConverter`, `RangeJsonConverter<T>`.
- **`EricksonLopez.ValueObjects.Dapper`**: `ValueObjectTypeHandlers.RegisterAll()`, `ValueObjectTypeHandler.RegisterCoreHandlers()`, `Register`, `RegisterString`, `RegisterStruct`, `CountryCodeTypeHandler`, `MassWeightTypeHandler`, `PhysicalDimensionsTypeHandler`.
- **`EricksonLopez.ValueObjects.EntityFrameworkCore`**: `ConfigureDomainValueObjects()` on SQLite in-memory `DbContext`, 16 built-in strongly-typed converters, generic converters, and `ValueObjectValueComparer<T>`.
- **`EricksonLopez.ValueObjects.DomainPrimitives`**: Bidirectional `ToDomainPrimitive`, `ToStrongId`, `FromDomainPrimitive`, `FromStrongId`, `ToValueObject`, `ToError`, and `ToPrimitiveError`.
- **`EricksonLopez.ValueObjects.Testing`**: FsCheck `Arbitrary<T>` generators (`MoneyArbitrary`, `PercentageArbitrary`, `RncArbitrary`, `CedulaArbitrary`, `DominicanTaxIdArbitrary`, `TaxIdArbitrary`).
