# Migration Guide — Upgrading to `v3.0.0`

> **Master Migration Hub for `EricksonLopez.ValueObjects` v3.0.0 (from v2.0.0, NodaMoney, and Raw Primitives)**

---

## 1. Migration Paths

- [**Migrating from NodaMoney**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/migration/from-nodamoney.md) — Converting monetary arithmetic, currency representations, and split operations.
- [**Migrating from Raw Primitives**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/migration/from-raw-primitives.md) — Eliminating Primitive Obsession across application layers and entity models.

---

## 2. General Upgrade Checklist

1. Replace public constructors with `Type.Create(...)` factory calls.
2. Check `Result.IsSuccess` before accessing `.Value` (never use `default(T)` for struct value objects — enforced at compile time by `ELVO004`).
3. Call `configurationBuilder.ConfigureDomainValueObjects()` inside EF Core `ConfigureConventions(ModelConfigurationBuilder)` (and map `Money` via `HasConversion` or separate `decimal` + `CurrencyCode` columns).
4. Register Dapper type handlers using `ValueObjectTypeHandlers.RegisterAll()`.

---

## 3. Breaking Changes from `v2.0.0` to `v3.0.0`

### 3.1. `Email.ToString()` & Two-Tier `[SensitiveData]` PII Protection (`BC-017`, `ADR-013`)
- `Email.ToString()` and `Email.ToString("G")` now return the canonical **unmasked** normalized email address (`Value`) for `IParsable<T>` round-trip fidelity, SMTP payloads, and persistence.
- To emit redacted PII in application logs or telemetry for parsable contact, fiscal, and banking identifiers (`Email`, `PhoneNumber`, `Cedula`, `Rnc`, `Nss`, `Cuit`, `Cuil`, `Cdi`, `Cbu`, `Cvu`, `Rut`, `Nit`, `Rfc`, `Curp`, `Ruc`, `DetractionAccount`), call `vo.ToMaskedString()` or use the `:M` format specifier (`$"{email:M}"`).
- Non-parsable secrets and identity credentials (`PasswordHash`, `HmacSha256Hash`, `LicenseKey`, `NationalId`, `PassportNumber`, `EcfAuthSeed`) always return a constant redaction mask from `ToString()`.

```csharp
using System;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

Result<Email> emailResult = Email.Create("john.doe@company.com");
if (emailResult.IsSuccess)
{
    Email email = emailResult.Value;
    string maskedForLogs = email.ToMaskedString(); // "j***@company.com"
    string formattedMask = $"{email:M}";           // "j***@company.com"
    string smtpRecipient = $"{email}";             // "john.doe@company.com"
}
```

### 3.2. `Money.Allocate` Checked Ratio Sum Validation (`BC-018`)
- `Money.Allocate(ReadOnlySpan<int> ratios)` now uses `checked` 64-bit integer accumulation (`long`), throwing `OverflowException` if the ratio sum overflows `long.MaxValue` and `ArgumentException` if any ratio is negative or all ratios are zero.
- Normalize non-negative allocation ratios before invoking `Money.Allocate`.

### 3.3. `EricksonLopez.Result` `4.0.0`, `EricksonLopez.DomainPrimitives.Abstractions` `4.0.0` & `: struct` Constraints (`BC-020`)
- All packages now depend on `EricksonLopez.Result` `4.0.0` and `EricksonLopez.DomainPrimitives.Abstractions` `4.0.0`.
- `ValueObjectDomainPrimitiveExtensions` (`ToDomainPrimitive`, `ToStrongId`, `ToValueObject`) enforces `: struct` generic constraints on `TPrimitive` and `TStrongId` to match `DomainPrimitives.Abstractions` `4.0.0`.

### 3.4. Dominican Republic DGII Updates (`BC-021`)
- `SecurityCode` is now a zero-allocation `readonly partial record struct` implementing `IParsable<SecurityCode>` and `ISpanParsable<SecurityCode>` instead of a heap-allocated `StringValueObject<SecurityCode>` class; update null checks to `.IsInitialized` / `.IsEmpty`.
- `ElectronicNcf` duplicate conversion operators against `EncfStruct` (`CS0457`) were removed; use `EncfStruct` conversion operators, `encf.ToStruct()`, or `ElectronicNcf.FromStruct(...)`.
- `DgiiClassification` members were standardized to DGII taxpayer categories (`LegalEntity`, `PhysicalPerson`, `Government`, `SpecialRegimes`, `InformalTaxpayer`).
- `TaxPenaltyCalculator` defaults to the official DGII `1.10%` monthly compensatory interest rate (`0.0110m`).
- `CedulaChecksum` supports JCE municipal series `223`–`229` in addition to `001`–`155` and `402`.

### 3.5. LATAM Regulatory Corrections (`Curp`, SAT `IdCcp`, DIAN `TaxTypeCode`, ARCA/SII/SUNAT) (`BC-019`, `BC-023`, `BC-024`, `BC-025`)
- **Mexico (`Curp`, `IdCcp`)**: `Curp.Create` (`BC-019`) enforces RENAPO gender (`H`, `M`, `X`), valid 32 state codes + `NE`, and uppercase ASCII consonants in positions 14–16. `IdCcp` (`BC-024`) validates the official 36-character SAT `CartaPorte31.xsd` format (`CCC` + 33 UUID chars) instead of 39 characters.
- **Colombia (`TaxTypeCode`)**: Aligned codes (`BC-025`) to DIAN Anexo Tecnico v1.9 Table 13.2.2 (`Inc = "04"`, `Ic = "02"`, `PlasticBags = "22"`, `CarbonTax = "23"`, `Ibua = "34"`, `Icui = "35"`, `ReteIva = "05"`, `ReteRenta = "06"`, `ReteIca = "07"`, `NotApplicable = "ZZ"`).
- **Argentina / Chile / Peru**: `Cuit`/`Cuil` reject remainder-1 prefixes; `Cbu` rejects bank code `000` and all-zeros; `PointOfSale` enforces `1..99998`; `VatRate.Rate2_5` and `VatRate.Rate10_5` were renamed to `VatRate.Rate2Point5` and `VatRate.Rate10Point5` (`BC-023`, `CA1707`); `HolidayCalendarService.ApplyLey13997Shift` complies with `CA1707`; `Rut` rejects `'\0'` check digits; `DteTypeCode` includes `43`; `SunatProductCode` accepts pre-2027 8-character alphanumeric SKUs.

### 3.6. Persistence, Cryptography & `.NET 10 LTS` Runtime Floor (`BC-022`, `BC-026`, `BC-027`)
- **EF Core (`BC-022`)**: Generic `ValueConverter` implementations no longer invoke private constructors (`BindingFlags.NonPublic`); persisted value objects must expose a public static `Create` factory returning `Result<T>` and are checked against uninitialized `default(T)` values.
- **PasswordHash (`BC-026`)**: `PasswordHash.Create` requires a recognized KDF prefix (`$argon2id$`, `$argon2i$`, `$argon2d$`, `$2a$`/`$2b$`/`$2x$`/`$2y$`, `$scrypt$`, `$pbkdf2*`, `PBKDF2*`, `AQAAAA*`, `$5$`, `$6$`, `$sha1$`).
- **Target Framework Baseline (`BC-027`, `net10.0`)**: All 12 runtime and testing packages target pure `.NET 10.0 LTS` (`net10.0`) with C# 14 and zero legacy polyfills; `.NET Standard 2.0` (`netstandard2.0`) is preserved exclusively for Roslyn `EricksonLopez.ValueObjects.Analyzers` and `EricksonLopez.ValueObjects.Generators`.
- **Roslyn `ELVO004`**: Compiler diagnostic prevents `default(T)` and parameterless `new()` initialization on struct Value Objects.
