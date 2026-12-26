# Changelog

All notable changes to the `EricksonLopez.ValueObjects` ecosystem will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).


## [Unreleased]

## [3.0.0] - 2026-12-27
### Breaking Changes

- **BC-017 (Behavioral & Formatting Breaking - VO-SEC-001): `Email.ToString()` Restored to Unmasked Value; Masking Moved to `ToString("M")` and `ToMaskedString()`**
  - **Component**: `src/EricksonLopez.ValueObjects/Email.cs:160-220`
  - **Previous State**: `Email.ToString()` returned the masked email representation (e.g. `"j***@example.com"`), corrupting data when string interpolation was used for SMTP, SQL, or HTTP payloads.
  - **Current State**: `Email.ToString()` and `ToString("G")` return the canonical unmasked email address (`Value`). Explicit PII masking is provided via `email.ToString("M")` and `email.ToMaskedString()`.
  - **Impact**: Logging pipelines or UI views relying on `email.ToString()` to automatically redact emails will now emit unmasked email addresses.
  - **Migration**: Replace `email.ToString()` in logging contexts with `email.ToMaskedString()` or string interpolation format `$"{email:M}"`.
    ```csharp
    // Before (2.0.0 Email.ToString() emitted masked representation)
    using EricksonLopez.ValueObjects;

    Email email = Email.Create("john.doe@company.com").Value;
    string masked = email.ToString(); // "j***@company.com"

    // After (3.0.0 ToString() returns canonical value; use ToMaskedString() or ":M" for PII masking)
    using EricksonLopez.ValueObjects;

    Email email = Email.Create("john.doe@company.com").Value;
    string masked = email.ToMaskedString(); // "j***@company.com"
    string formatted = $"{email:M}";        // "j***@company.com"
    string recipient = $"To: {email}";      // "To: john.doe@company.com"
    ```

- **BC-018 (Runtime Breaking - VO-DOM-002): `Money.Allocate` Checked Ratio Sum Validation Throwing `OverflowException`**
  - **Component**: `src/EricksonLopez.ValueObjects/Money.cs:310-375`
  - **Previous State**: `Money.Allocate(ReadOnlySpan<int> ratios)` accumulated ratio totals using unchecked 32-bit integer arithmetic, silently overflowing on large ratio weights.
  - **Current State**: Accumulates ratio totals using `checked` 64-bit arithmetic (`long`) and validates individual ratios, throwing `OverflowException` if the ratio sum overflows and `ArgumentException` if any ratio is negative or all are zero.
  - **Impact**: Passing extreme ratio arrays whose sum overflows `long.MaxValue` now throws `OverflowException` instead of silent wrap-around data corruption.
  - **Migration**: Normalize allocation ratio weights to non-negative values prior to invoking `Money.Allocate`.
    ```csharp
    // Before (2.0.0 unchecked 32-bit accumulation silently wrapped on large ratio sums)
    using System.Collections.Generic;
    using EricksonLopez.ValueObjects;

    Money pot = Money.Create(100.00m, CurrencyCode.USD).Value;
    int[] overflowingRatios = [int.MaxValue, int.MaxValue]; // Silently overflowed int32 sum

    // After (3.0.0 checked 64-bit accumulation throws OverflowException; pass normalized ratios)
    using System.Collections.Generic;
    using EricksonLopez.ValueObjects;

    Money pot = Money.Create(100.00m, CurrencyCode.USD).Value;
    int[] normalizedRatios = [70, 30];
    IReadOnlyList<Money> shares = pot.Allocate(normalizedRatios); // 70.00 USD and 30.00 USD
    ```

- **BC-019: `Curp` Enforces Official RENAPO Gender, State Code, and Internal Consonant Validation (`VO-DOM-005`)**
  - **Component**: `Curp.Create` (`src/EricksonLopez.ValueObjects.Fiscal.Mexico/Curp.cs:55-150`)
  - **Previous State**: `Curp.Create` validated length and check digits, but accepted invalid gender characters, non-existent state codes, or vowels in consonant positions 14–16.
  - **Current State**: Enforces strict RENAPO catalog rules: position 11 must be `'H'`, `'M'`, or `'X'`; positions 12–13 must match one of the 32 Mexican state codes or `'NE'`; and positions 14–16 must be uppercase ASCII consonants (`B-DF-HJ-NP-TV-Z`).
  - **Impact**: Previously accepted synthetic or malformed 18-character strings with invalid state codes, invalid gender letters, or vowels in positions 14–16 return `Result<Curp>.Failure(...)`.
  - **Migration**: Ensure test fixtures and upstream data sources provide RENAPO-compliant 18-character CURP strings with valid gender (`H`/`M`/`X`), state code, and internal consonants.
    ```csharp
    // Before (2.0.0 allowed synthetic non-RENAPO state/consonant codes)
    using EricksonLopez.Result;
    using EricksonLopez.ValueObjects.Fiscal.Mexico;

    Result<Curp> legacy = Curp.Create("AAAA800101HZZAAA00"); // Invalid state 'ZZ' & vowel 'A' at pos 14

    // After (3.0.0 enforces RENAPO state codes, H/M/X gender, and internal consonants)
    using EricksonLopez.Result;
    using EricksonLopez.ValueObjects.Fiscal.Mexico;

    Result<Curp> valid = Curp.Create("GODE561231HDFRRL01"); // Valid state 'DF' and consonants 'RRL'
    ```

- **BC-020: Ecosystem Dependency Alignment (`EricksonLopez.Result 4.0.0`, `EricksonLopez.DomainPrimitives.Abstractions 4.0.0`) & `: struct` Generic Constraints**
  - **Component**: `ValueObjectDomainPrimitiveExtensions` (`src/EricksonLopez.ValueObjects.DomainPrimitives/ValueObjectDomainPrimitiveExtensions.cs:24-185`), `Directory.Packages.props:19-20`
  - **Previous State**: `EricksonLopez.ValueObjects.DomainPrimitives` bridged unconstrained generic type parameters (`IDomainPrimitive<,>`, `IStrongId<,>`) against `DomainPrimitives.Abstractions 2.0.0` / `3.0.0` and `EricksonLopez.Result 3.0.0`.
  - **Current State**: `ToDomainPrimitive`, `ToStrongId`, `ToValueObject`, `FromDomainPrimitive`, and `FromStrongId` enforce `: struct` constraints aligned with `EricksonLopez.DomainPrimitives.Abstractions 4.0.0`, and all packages require `EricksonLopez.Result 4.0.0` and `EricksonLopez.DomainPrimitives.Abstractions 4.0.0`.
  - **Impact**: Callers passing reference-type primitives to `ValueObjectDomainPrimitiveExtensions` (`CS0453` / `CP0021`) or pinning `Result < 4.0.0` fail compilation (`NU1605`) until upgraded.
  - **Migration**: Upgrade `EricksonLopez.Result` and `EricksonLopez.DomainPrimitives.Abstractions` to `4.0.0` and model bridged domain primitives and strong IDs as `readonly record struct`.
    ```csharp
    // Before (class-based IStrongId permitted prior to 4.0.0 abstractions)
    using System;
    using EricksonLopez.DomainPrimitives;
    using EricksonLopez.ValueObjects;
    using EricksonLopez.ValueObjects.DomainPrimitives;

    public sealed record CustomerId(Guid Value) : IStrongId<CustomerId, Guid> { /* ... */ }
    // email.ToStrongId<Email, string, CustomerId>() fails CS0453 in v3.0.0

    // After (readonly record struct required for struct constraint)
    using System;
    using EricksonLopez.DomainPrimitives;
    using EricksonLopez.Result;
    using EricksonLopez.ValueObjects;
    using EricksonLopez.ValueObjects.DomainPrimitives;

    public readonly record struct CustomerCodeId(string Value) : IStrongId<CustomerCodeId, string> { /* ... */ }
    Result<CustomerCodeId> id = Code.Create("CUST-01").Value.ToStrongId<Code, string, CustomerCodeId>();
    ```

- **BC-021: `SecurityCode` Converted to `readonly partial record struct` and `DgiiClassification` Aligned**
  - **Component**: `SecurityCode`, `ElectronicNcf`, `DgiiClassification` (`src/EricksonLopez.ValueObjects.Fiscal.DominicanRepublic/SecurityCode.cs:14`, `ElectronicNcf.cs`, `DgiiClassification.cs:10-26`)
  - **Previous State**: `SecurityCode` was a heap-allocated `sealed record : StringValueObject<SecurityCode>`, `ElectronicNcf` exposed duplicated conversion operators against `EncfStruct` (`CS0457`), and `DgiiClassification` used non-DGII enum names.
  - **Current State**: `SecurityCode` is a zero-allocation `readonly partial record struct` implementing `IParsable<SecurityCode>` / `ISpanParsable<SecurityCode>` (`ElectronicNcf.SecurityCode` and `Create(...)` updated accordingly), canonical operators live on `EncfStruct`, and `DgiiClassification` models DGII taxpayer categories (`LegalEntity`, `PhysicalPerson`, `Government`, `SpecialRegimes`, `InformalTaxpayer`).
  - **Impact**: Callers performing reference null checks on `SecurityCode`, invoking duplicate conversion operators on `ElectronicNcf`, or referencing legacy `DgiiClassification` enum members fail compilation (`CS0019` / `CS0117`) or throw `TypeLoadException` against un-recompiled binaries.
  - **Migration**: Replace `SecurityCode` null checks with `.IsInitialized` / `.IsEmpty`, use `EncfStruct` conversion operators (`ToStruct()` / `FromStruct()`), and adopt canonical `DgiiClassification` values.
    ```csharp
    // Before (2.0.0 heap-allocated SecurityCode class)
    using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

    SecurityCode? code = null;
    if (code is null) { /* ... */ }

    // After (3.0.0 readonly partial record struct SecurityCode)
    using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

    SecurityCode code = SecurityCode.Create("Ab12Cd").Value;
    if (code.IsInitialized)
    {
        DgiiClassification taxpayer = DgiiClassification.LegalEntity;
    }
    ```

- **BC-022: EF Core Reflection Bypass Removed (`Create` Required & Fail-Closed `default(T)` Struct Guard)**
  - **Component**: `SingleValueObjectValueConverter<TVO, TValue>`, `StructValueObjectValueConverter<TVO, TValue>` (`src/EricksonLopez.ValueObjects.EntityFrameworkCore/SingleValueObjectValueConverter.cs:29-60`)
  - **Previous State**: EF Core generic converters invoked private constructors via `BindingFlags.NonPublic` as a fallback when no public factory existed, and tolerated uninitialized `default(T)` structs during conversion.
  - **Current State**: EF Core generic converters require a public static `Create` factory returning `Result<T>` (or `Parse` / public constructor) for Native AOT compatibility and fail closed on uninitialized `default(T)` structs.
  - **Impact**: Custom Value Objects relying on `BindingFlags.NonPublic` constructor fallback or `default(T)` struct hydration throw `InvalidOperationException` during EF Core model initialization or materialization.
  - **Migration**: Expose a public static `Create(...)` factory returning `Result<T>` on all persisted Value Objects and initialize struct instances through factories rather than `default(T)`.
    ```csharp
    // Before (2.0.0 relied on private constructor reflection fallback)
    using EricksonLopez.ValueObjects;

    public sealed record CustomTag : StringValueObject<CustomTag>
    {
        private CustomTag(string value) : base(value) { }
        // Missing public static Result<CustomTag> Create(string? value)
    }

    // After (3.0.0 requires public static Create factory returning Result<T>)
    using EricksonLopez.Result;
    using EricksonLopez.ValueObjects;

    public sealed record CustomTag : StringValueObject<CustomTag>
    {
        private CustomTag(string value) : base(value) { }

        public static Result<CustomTag> Create(string? value) =>
            StringPipeline.RequiredString(value, nameof(CustomTag), 1, 64)
                .Map(static v => new CustomTag(v));
    }
    ```

- **BC-023: `VatRate.Rate2_5` and `VatRate.Rate10_5` Renamed for `CA1707` Compliance**
  - **Component**: `VatRate` (`src/EricksonLopez.ValueObjects.Fiscal.Argentina/VatRate.cs:33-39`)
  - **Previous State**: Exposed static properties `VatRate.Rate2_5` and `VatRate.Rate10_5` with `[SuppressMessage("Naming", "CA1707", ...)]`.
  - **Current State**: Renamed to `VatRate.Rate2Point5` and `VatRate.Rate10Point5` without underscore identifiers.
  - **Impact**: Code referencing `VatRate.Rate2_5` or `VatRate.Rate10_5` fails compilation (`CS0117`) and pre-compiled assemblies throw `MissingMethodException`.
  - **Migration**: Replace `VatRate.Rate2_5` with `VatRate.Rate2Point5` and `VatRate.Rate10_5` with `VatRate.Rate10Point5`.
    ```csharp
    // Before (2.0.0 underscore property names)
    using EricksonLopez.ValueObjects.Fiscal.Argentina;

    VatRate diff = VatRate.Rate2_5;
    VatRate reduced = VatRate.Rate10_5;

    // After (3.0.0 CA1707-compliant property names)
    using EricksonLopez.ValueObjects.Fiscal.Argentina;

    VatRate diff = VatRate.Rate2Point5;
    VatRate reduced = VatRate.Rate10Point5;
    ```

- **BC-024: `IdCcp` Format Standardized from 39 Characters to Official 36-Character SAT `CartaPorte31.xsd` Format**
  - **Component**: `IdCcp.Create` (`src/EricksonLopez.ValueObjects.Fiscal.Mexico/IdCcp.cs:84-125`)
  - **Previous State**: `IdCcp` required 39 characters (`"CCC"` prefix + full 36-character UUID).
  - **Current State**: `IdCcp` validates the official 36-character SAT `CartaPorte31.xsd` pattern (`"CCC"` + 33 UUID characters: `CCCXXXXX-XXXX-XXXX-XXXX-XXXXXXXXXXXX`).
  - **Impact**: 39-character `IdCcp` strings that succeeded in `2.0.0` now fail validation (`IdCcp.InvalidLength`) and throw `FormatException` in `Parse`.
  - **Migration**: Supply 36-character SAT Carta Porte `IdCCP` identifiers (`CCC` replacing the first 3 hex chars of the RFC 4122 UUID) or pass `FiscalUuid` to `IdCcp.Create(FiscalUuid)`.
    ```csharp
    // Before (2.0.0 expected 39 characters: CCC + 36-char UUID)
    using EricksonLopez.Result;
    using EricksonLopez.ValueObjects.Fiscal.Mexico;

    Result<IdCcp> legacy = IdCcp.Create("CCC550E8400-E29B-41D4-A716-446655440000");

    // After (3.0.0 enforces official 36-character SAT CartaPorte31.xsd format)
    using EricksonLopez.Result;
    using EricksonLopez.ValueObjects.Fiscal.Mexico;

    Result<IdCcp> valid = IdCcp.Create("CCC50E84-E29B-41D4-A716-446655440000");
    ```

- **BC-025: Colombia DIAN `TaxTypeCode` Catalog Remapping (`Inc`, `Ic`, `Ibua`, `Icui`)**
  - **Component**: `TaxTypeCode` (`src/EricksonLopez.ValueObjects.Fiscal.Colombia/TaxTypeCode.cs:23-70`)
  - **Previous State**: Mapped `Inc` to `"02"`, `Ibua` to `"22"`, and `Icui` to `"23"`.
  - **Current State**: Aligned with DIAN Anexo Tecnico v1.9 Table 13.2.2: `Ic` is `"02"`, `Inc` is `"04"`, `PlasticBags` is `"22"`, `CarbonTax` is `"23"`, `Ibua` is `"34"`, `Icui` is `"35"`, and added `ReteIva` (`"05"`), `ReteRenta` (`"06"`), `ReteIca` (`"07"`), `NotApplicable` (`"ZZ"`).
  - **Impact**: Persisted or serialized DIAN tax codes `"02"`, `"22"`, and `"23"` resolve to `Ic`, `PlasticBags`, and `CarbonTax` instead of `Inc`, `Ibua`, and `Icui`.
  - **Migration**: Update persisted Colombia fiscal code mappings (`"02"` -> `"04"` for `Inc`, `"22"` -> `"34"` for `Ibua`, `"23"` -> `"35"` for `Icui`) and use canonical `TaxTypeCode` properties.
    ```csharp
    // Before (2.0.0 DIAN code mapping)
    // "02" -> TaxTypeCode.Inc, "22" -> TaxTypeCode.Ibua, "23" -> TaxTypeCode.Icui

    // After (3.0.0 DIAN Anexo 1.9 Table 13.2.2)
    using EricksonLopez.ValueObjects.Fiscal.Colombia;

    TaxTypeCode inc = TaxTypeCode.Inc;   // Code "04"
    TaxTypeCode ic = TaxTypeCode.Ic;     // Code "02"
    TaxTypeCode ibua = TaxTypeCode.Ibua; // Code "34"
    TaxTypeCode icui = TaxTypeCode.Icui; // Code "35"
    ```

- **BC-026: `PasswordHash.Create` Enforces Recognized KDF Hash Prefix**
  - **Component**: `PasswordHash.Create` (`src/EricksonLopez.ValueObjects/PasswordHash.cs:34-128`)
  - **Previous State**: Accepted any printable non-whitespace string between 20 and 512 characters regardless of KDF structure.
  - **Current State**: Enforces printable ASCII characters and requires a recognized KDF prefix (`$argon2id$`, `$argon2i$`, `$argon2d$`, `$2a$`, `$2b$`, `$2x$`, `$2y$`, `$scrypt$`, `$pbkdf2`, `PBKDF2`, `AQAAAA`, `$5$`, `$6$`, `$sha1$`), returning `PasswordHash.InvalidFormat` otherwise.
  - **Impact**: Arbitrary 20+ character strings or raw hex digests passed to `PasswordHash.Create` in tests or legacy password stores return `Result<PasswordHash>.Failure(...)`.
  - **Migration**: Pass standard KDF-formatted password hashes (such as Argon2id, BCrypt, scrypt, PBKDF2, or ASP.NET Core Identity `AQAAAA*`) to `PasswordHash.Create`.
    ```csharp
    // Before (2.0.0 accepted raw non-KDF strings >= 20 chars)
    using EricksonLopez.Result;
    using EricksonLopez.ValueObjects;

    Result<PasswordHash> legacy = PasswordHash.Create("0123456789abcdef0123456789abcdef");

    // After (3.0.0 requires recognized KDF prefix)
    using EricksonLopez.Result;
    using EricksonLopez.ValueObjects;

    Result<PasswordHash> valid = PasswordHash.Create("$argon2id$v=19$m=65536,t=3,p=1$c2FsdHNhbHRzYWx0$hashvalue");
    ```

- **BC-027: Pure `.NET 10 LTS` (`net10.0`) Target Framework Baseline**
  - **Component**: `Directory.Build.props:7` and all 12 runtime/testing `.csproj` files under `src/` (`Analyzers` and `Generators` remain `netstandard2.0` for Roslyn host compatibility).
  - **Previous State**: Runtime packages multi-targeted `net8.0;net9.0;net10.0` with conditional polyfills.
  - **Current State**: Standardized exclusively on `net10.0` (C# 14, `AnalysisLevel=10.0-recommended`, `Microsoft.EntityFrameworkCore 10.0.12`), removing legacy multi-TFM polyfills.
  - **Impact**: Projects targeting `net8.0` or `net9.0` cannot restore or reference `EricksonLopez.ValueObjects 3.0.0` packages (`NU1202`).
  - **Migration**: Upgrade consuming projects to `net10.0` before adopting `v3.0.0`.
    ```xml
    <!-- Before (.csproj targeting legacy TFMs) -->
    <TargetFrameworks>net8.0;net9.0</TargetFrameworks>

    <!-- After (.csproj targeting .NET 10 LTS) -->
    <TargetFramework>net10.0</TargetFramework>
    ```

### Security
- **Supply Chain & NuGetAudit Enforcement**: Eliminated transitive vulnerabilities (`SQLitePCLRaw.*` `2.1.12`, `System.Text.Json` `10.0.16` resolving `NU1903`), unsuppressed `NU1901`–`NU1904` across all projects, pinned `EricksonLopez.Result` (`4.0.0`) and `EricksonLopez.DomainPrimitives.Abstractions` (`4.0.0`), pinned all GitHub Actions to 40-char commit SHAs, and enforced `EricksonLopez.snk` strong-name signing (`PublicKeyToken=f3a287785b2818a1`) across all 14 packages including `EricksonLopez.ValueObjects.Testing`.
- **Constant-Time Secret Comparison & KDF Hardening**: Added constant-time `Equals` and `CompareTo` on `PasswordHash`, `HmacSha256Hash`, and `LicenseKey`, removed Unicode `FormC` normalization from `PasswordHash.Create`, enforced lowercase normalization in `HmacSha256Hash.Hydrate`, and added RSA `>= 2048` + validity/key-usage verification in `DgiiEcfSeedSigner`.
- **Two-Tier `[SensitiveData]` PII Protection**: Applied `[SensitiveData]`, `[DebuggerDisplay("{ToMaskedString(),nq}")]`, `ToMaskedString()`, and `IFormattable` (`"M"`) across all contact, fiscal, and banking identifiers while preserving canonical `IParsable<T>` round-trip `ToString()`, and sanitized validation error descriptions to prevent raw PII/check-digit leakage.
- **Unicode, LOH & Regex Hardening**: Added pre-allocation span length ceilings, unpaired UTF-16 surrogate rejection prior to `FormC`, post-`FormC` length verification, `WebsiteUrl` credential (`UserInfo`) rejection, Win32 reserved filename guards on `FileName`, and explicit `250 ms` regex timeouts across all patterns.

### Added
- **New Package `EricksonLopez.ValueObjects.Testing`**: Added FsCheck `Arbitrary<T>` property-based generators and deterministic shrinkers (`MoneyArbitrary`, `PercentageArbitrary`, `CedulaArbitrary`, `RncArbitrary`, `DominicanTaxIdArbitrary`, `TaxIdArbitrary`) strong-name signed with `EricksonLopez.snk`.
- **Pure `.NET 10 LTS` Runtime Exploitation**: Migrated all runtime packages to pure `net10.0` (C# 14), removed legacy `#if` conditional branches and polyfills, adopted `System.Threading.Lock` in Dapper handler registration, and adopted `FrozenDictionary.GetAlternateLookup<ReadOnlySpan<char>>()` zero-allocation span lookups in `IsoCountry`, `Country`, `CountryCode`, and `ProvinceMunicipality`.
- **Roslyn Analyzer `ELVO004` & Caching**: Added `ELVO004` to prevent `default(T)` and parameterless `new()` struct initialization, and improved `ValueObjectIncrementalGenerator` pipeline caching (`IncrementalStepRunReason.Cached`).
- **Format, Logistics & Catalog Enhancements**: Added `"G"` and `"M"` format specifiers to `Email` (`IFormattable` / `ISpanFormattable`), semicolon delimiter support in `GeoCoordinate.TryParse`, `IsoCountry` (249-entry ISO 3166-1 + DGII-609 catalog) and `CountryCode` conversion bridges, `MassWeight` & `PhysicalDimensions` (with EF Core, Dapper, and STJ adapters), and additional LATAM fiscal value objects (`CurrencyLiteralProfile`, `SpanishMoneyInWords`, `PaymentTermSchedule`, `RetailScaleBarcodeParser`).

### Fixed
- **Strict Nullable, Boxing & JSON AOT Alignment**: Unsuppressed `CS8602`/`CS8604`, eliminated boxing in `SingleValueObject.CompareTo`, unified `Serialization.Json` wire representations, and aligned Roslyn generated converters on direct `Utf8JsonReader`/`Utf8JsonWriter` without `IL2026`/`IL3050` warnings.
- **Financial & LATAM Regulatory Compliance**: Complete ISO 4217 currency catalog (`MGA`/`MRU` scale `2`), ISO 3166-1 249-territory `IsoCountry` catalog, custom scale preservation in `Money.Allocate`, `ExchangeRate.Convert` banker's rounding (`MidpointRounding.ToEven`), ARCA `Cuit`/`Cuil` remainder-1 rejection, SII `Rut` null-terminator check-digit fix, SUNAT `SunatProductCode` 8-char SKU fix, and DGII `CedulaChecksum` JCE series / `TaxPenaltyCalculator` `1.10%` statutory alignment.
- **Persistence, Roslyn Tooling & Governance**: Attached `ValueComparer<T>` in EF Core conventions, enforced strict single-top-level-type files (`Count == 1`) across Dapper handlers and all `src/` projects, removed `<Using Include=...>` global implicit usings, pinned `<LangVersion>14.0</LangVersion>` and `<AnalysisLevel>10.0-recommended</AnalysisLevel>`, renamed `HolidayCalendarService.ApplyLey139_97Shift` to `ApplyLey13997Shift` for strict `CA1707` compliance, and eliminated all Spanish XML doc comments.
- **Uninitialized Struct Property Guards (`VO-COR-001`)**: Enforced `IsInitialized` validation across all value-type Value Objects and added explicit `null` handling in `SingleValueObjectJsonConverter.Write`.

## [2.0.0] - 2026-09-21

### Breaking Changes

- **BC-001 (Compile-time & Binary Breaking): Converted `TimeRange` from record class to `readonly record struct`.**
  - **Component**: `TimeRange`
  - **Previous State**: `TimeRange` was a reference type (`public sealed record TimeRange : ValueObject`), nullable by default reference semantics, allocating on the managed heap.
  - **Current State**: `TimeRange` is a zero-allocation value type (`public readonly record struct TimeRange : IValueObject<TimeRange>, IComparable<TimeRange>, IComparable, IParsable<TimeRange>, ISpanParsable<TimeRange>`).
  - **Impact**: Callers checking `timeRange == null`, storing `TimeRange?` expecting reference nullability, or relying on `ValueObject` polymorphism. Binaries compiled against v1.0.0 will throw `TypeLoadException` without recompilation.
  - **Migration**: Replace null checks (`timeRange == null`) with `!timeRange.IsInitialized` or `timeRange.IsEmpty`. Recompile consuming assemblies against v2.0.0. Update polymorphic signatures accepting `ValueObject` to accept generic `IValueObject<TimeRange>` or explicit `TimeRange`.

- **BC-002 (Runtime Breaking): Enforced hard 20,000 character limit on `StringValueObject` base constructor.**
  - **Component**: `StringValueObject`
  - **Previous State**: `StringValueObject` accepted strings of arbitrary length, relying exclusively on derived factory methods to enforce length limits.
  - **Current State**: `StringValueObject` protected constructor immediately throws `ArgumentException` if the input string exceeds 20,000 characters to prevent Large Object Heap (LOH) exhaustion and memory exhaustion DoS.
  - **Impact**: Custom value objects or test harnesses initializing `StringValueObject` with payloads exceeding 20,000 characters.
  - **Migration**: Validate string lengths before constructor invocation using domain-specific `Create(...)` factory methods, which return `Result<T>` instead of throwing.

- **BC-003 (Behavioral & Data Breaking): Enforced mandatory Unicode Normalization FormC across all `StringValueObject` and `StringPipeline` instances.**
  - **Component**: `StringValueObject`
  - **Previous State**: Input strings preserved their original Unicode normalization form (e.g. FormD decomposed combining characters or ligatures).
  - **Current State**: `StringValueObject` and `StringPipeline.Execute` automatically convert strings to canonical Unicode Normalization FormC (`.Normalize(NormalizationForm.FormC)`).
  - **Impact**: Consumers performing raw byte comparisons, hash computations, or database lookups against external systems using decomposed Unicode (FormD) representations.
  - **Migration**: Ensure external systems, databases, and checksum verifiers normalize input text to Unicode FormC before computing signatures or comparing raw string representations.

- **BC-004 (Behavioral & Validation Breaking): Classified Unicode Format (`Cf`) and Unassigned (`Cn`) characters as invalid control characters in `StringPipeline`.**
  - **Component**: `Cf`
  - **Previous State**: `StringPipeline.ContainsControlCharacters` only checked `char.IsControl()`, permitting invisible formatting characters (e.g. Zero-Width Spaces U+200B, Soft Hyphens U+00AD, RTL marks U+200E/U+200F).
  - **Current State**: Characters in `UnicodeCategory.Format` or `UnicodeCategory.OtherNotAssigned` are identified as control characters, causing `StringPipeline.Execute` to return validation failure (`{fieldName}.ControlCharacters`).
  - **Impact**: Workflows ingesting rich text or copy containing zero-width spaces, soft hyphens, or bidirectional formatting marks into string value objects.
  - **Migration**: Call `StringPipeline.StripFormatCharacters(rawText)` prior to passing text into value object factories, or sanitize input data upstream to remove invisible format markers.

- **BC-005 (Runtime Breaking): `Money.Zero(CurrencyCode)` throws `DomainException` on uninitialized currency.**
  - **Component**: `Money.Zero(CurrencyCode)`
  - **Previous State**: `Money.Zero(default(CurrencyCode))` permitted creating a zero monetary amount with an empty/uninitialized currency.
  - **Current State**: Throws `DomainException("Cannot create Money with uninitialized currency.")` if `!currency.IsInitialized`.
  - **Impact**: Callers passing default structs or uninitialized `CurrencyCode` instances into `Money.Zero(...)`.
  - **Migration**: Ensure `CurrencyCode` is created through `CurrencyCode.Create("USD")` or valid constants (e.g. `CurrencyCode.USD`) before passing to `Money.Zero()`. Use `Money.ZeroUsd` for default zero amounts.

- **BC-006 (Runtime Breaking): `Money` arithmetic and comparison operators throw `DomainException` on uninitialized currency.**
  - **Component**: `Money`
  - **Previous State**: Operating on two `default(Money)` instances evaluated `Currency != other.Currency` as false (both were empty strings) and allowed addition, subtraction, or comparisons to proceed.
  - **Current State**: `EnsureSameCurrency` throws `DomainException("Cannot operate on Money with uninitialized currency.")` if either operand has an uninitialized currency.
  - **Impact**: Code relying on default struct state for accumulator initialization (e.g. `Money total = default; total += item;`).
  - **Migration**: Initialize accumulators explicitly using `Money.Zero(currency)` rather than relying on `default(Money)`. Check `money.IsInitialized` before executing arithmetic operations.

- **BC-007 (Behavioral & Formatting Breaking): `Money.ToString()` adopts currency-aware decimal place formatting.**
  - **Component**: `Money.ToString()`
  - **Previous State**: Default formatting string was hardcoded to `"N2"`, formatting all currencies with 2 decimal places (e.g. `"100.00 JPY"`).
  - **Current State**: Formats amounts using `Currency.DecimalPlaces` (e.g. `"100 JPY"` for Japanese Yen, `"100.500 KWD"` for Kuwaiti Dinar).
  - **Impact**: Consumers parsing or asserting on the exact string representation of `Money.ToString()`.
  - **Migration**: Pass explicit format strings (e.g. `money.ToString("N2", CultureInfo.InvariantCulture)`) if fixed 2-decimal formatting is required regardless of currency specification.

- **BC-008 (Behavioral Breaking): `Money.Create` and `Money.Add` reject uninitialized currency.**
  - **Component**: `Money.Create`
  - **Previous State**: `Money.Create(amount, default)` created a `Money` instance without error. `Money.Add` permitted additions without verifying currency initialization.
  - **Current State**: `Money.Create` returns `Result.Failure("Money.InvalidCurrency")`. `Money.Add` returns `Result.Failure("Money.UninitializedCurrency")`.
  - **Impact**: Calling code passing uninitialized `CurrencyCode` or `Money` structs to factories or domain arithmetic.
  - **Migration**: Verify `currency.IsInitialized` prior to creating `Money`, and check the returned `Result<Money>` for success.

- **BC-009 (Behavioral & Validation Breaking): Stricter email validation in `Email.Create`.**
  - **Component**: `Email.Create`
  - **Previous State**: Permitted display-name formats (e.g. `"User <user@example.com>"`) and single-label domains (e.g. `"user@localhost"`) via standard `MailAddress.TryCreate`.
  - **Current State**: Rejects carriage returns, newlines, angle brackets (`<`, `>`), local parts > 64 chars, domain parts > 255 chars, and domains without at least one period (`.`).
  - **Impact**: Systems using intranet or local test email addresses without top-level domains, or passing formatted name-and-address strings.
  - **Migration**: Extract pure RFC 5321 mailbox addresses (e.g. `user@example.com`) without display names. Ensure test environments use fully qualified domain names (e.g. `user@localhost.localdomain`).

- **BC-010 (Behavioral Breaking): Restricting `PhoneNumber` digits to ASCII digits (`char.IsAsciiDigit`).**
  - **Component**: `PhoneNumber`
  - **Previous State**: Evaluated `char.IsDigit`, accepting international Unicode decimal digits (such as Arabic-Indic or full-width digits).
  - **Current State**: Requires strict ASCII digits (`'0'` through `'9'`) following the leading `+` prefix.
  - **Impact**: Applications ingesting internationalized phone numbers represented with non-ASCII Unicode numerals.
  - **Migration**: Canonicalize non-ASCII numerals to standard ASCII digits `0-9` before creating `PhoneNumber` instances.

- **BC-011 (Runtime Breaking): `ValueObjectIncrementalGenerator` explicit cast operator throws `InvalidCastException` instead of `InvalidOperationException`.**
  - **Component**: `ValueObjectIncrementalGenerator`
  - **Previous State**: Casting an invalid primitive to a generated Value Object executed `Create(value).Value`, which threw `InvalidOperationException` when accessing `.Value` on a failed `Result<T>`.
  - **Current State**: Generator emits an explicit check throwing `InvalidCastException($"Cannot cast '{value}' to {typeName}: {result.Error.Description}")`.
  - **Impact**: Callers catching `InvalidOperationException` when executing explicit casts (e.g. `(Email)rawString`).
  - **Migration**: Update catch blocks to catch `InvalidCastException`, or preferably replace explicit casting with safe `Create(...)` or `TryParse(...)` methods.

- **BC-012 (Compile-time Breaking): `RegulatoryRuleAttribute` primary namespace relocated to `EricksonLopez.ValueObjects`.**
  - **Component**: `RegulatoryRuleAttribute`
  - **Previous State**: Declared solely in `namespace EricksonLopez.ValueObjects.Attributes`.
  - **Current State**: Primary definition moved to `namespace EricksonLopez.ValueObjects`. A compatibility forwarder alias remains in `EricksonLopez.ValueObjects.Attributes`.
  - **Impact**: Code files containing both `using EricksonLopez.ValueObjects;` and `using EricksonLopez.ValueObjects.Attributes;` encounter compiler error `CS0104: 'RegulatoryRuleAttribute' is an ambiguous reference`.
  - **Migration**: Remove `using EricksonLopez.ValueObjects.Attributes;` from consumer files, as `RegulatoryRuleAttribute` is now directly accessible from the root domain namespace.

- **BC-013 (Configuration & Compile-time Breaking): `<ImplicitUsings>` disabled in `Directory.Build.props`.**
  - **Component**: `<ImplicitUsings>`
  - **Previous State**: `<ImplicitUsings>enable</ImplicitUsings>` automatically imported common BCL namespaces (`System`, `System.Collections.Generic`, `System.Linq`, etc.).
  - **Current State**: `<ImplicitUsings>disable</ImplicitUsings>` requires explicit namespace declarations.
  - **Impact**: Consumers building projects that inherit repo-level `Directory.Build.props` without explicitly specifying required `using` directives.
  - **Migration**: Add explicit `using` statements to files, or configure `<ImplicitUsings>enable</ImplicitUsings>` at the individual project level if desired.

- **BC-014 (Integration & Dependency Breaking): Major version bump of `EricksonLopez.DomainPrimitives.Abstractions` from `1.0.0` to `2.0.0`.**
  - **Component**: `EricksonLopez.DomainPrimitives.Abstractions`
  - **Previous State**: Referenced `EricksonLopez.DomainPrimitives.Abstractions` version `1.0.0`.
  - **Current State**: References `EricksonLopez.DomainPrimitives.Abstractions` version `2.0.0`.
  - **Impact**: Consuming applications binding to `EricksonLopez.DomainPrimitives.Abstractions` v1.0.0.
  - **Migration**: Upgrade package reference for `EricksonLopez.DomainPrimitives.Abstractions` to `>= 2.0.0`.

- **BC-015 (Compile-time Breaking with WarningsAsErrors): `ValueObjectConstructorAnalyzer` (`ELVO001`) flags implicitly declared parameterless constructors.**
  - **Component**: `ValueObjectConstructorAnalyzer`
  - **Previous State**: Implicitly generated default constructors were ignored (`if (constructor.IsImplicitlyDeclared) continue;`).
  - **Current State**: Analyzer reports diagnostic `ELVO001` on reference-type Value Objects lacking an explicit constructor.
  - **Impact**: Consuming code defining classes decorated with `[ValueObject]` or implementing `IValueObject` without an explicit private/protected constructor in projects with `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`.
  - **Migration**: Declare an explicit `private` or `protected` constructor on the Value Object class to enforce creation via static factory methods.

- **BC-016 (Behavioral Breaking): Fiscal Satellites enforce strict input buffer caps (32 chars / 64 bytes).**
  - **Component**: Behavioral Breaking
  - **Previous State**: `Cedula`, `Rnc`, and `TaxpayerId` dynamically allocated stack memory matching input length (`stackalloc char[value.Length]`). UTF-8 span parsers allocated unbounded stack buffers.
  - **Current State**: Inputs exceeding 32 characters in `Cedula`/`Rnc`/`TaxpayerId` return `Result.Failure("*.InvalidLength")`. UTF-8 span parsers reject inputs exceeding 64 bytes with `false`.
  - **Impact**: Consumers passing large, padded, or malformed strings expecting full processing or standard truncation.
  - **Migration**: Sanitize and trim fiscal inputs to valid identifier lengths before invoking validation or parsing methods.

### Added

- **New Universal Value Objects (`EricksonLopez.ValueObjects`)**:
  - `GeoCoordinate` (`readonly record struct`): WGS-84 geographic coordinate encapsulating latitude (-90° to +90°) and longitude (-180° to +180°), with Haversine distance calculations (`DistanceToKilometers`, `DistanceToMeters`), `IParsable`, and `ISpanParsable`.
  - `HierarchyPath` (`record class`): Materialized path value object for hierarchical trees and organizational charts (e.g. `/corp/finance/ap`), with `Depth`, `Parent`, `Append`, `TryAppend`, `IsAncestorOf`, `IsDescendantOf`, and `IsDirectChildOf`.
  - `HmacSha256Hash` (`record class`): Cryptographic HMAC-SHA256 hex-encoded hash (64 lowercase hexadecimal characters) with built-in zero-reflection sensitive data masking.
  - `SwiftBic` (`record class`): ISO 9362 Business Identifier Code (BIC / SWIFT) supporting 8-character (head office) and 11-character (branch) formats, decomposing into `BankCode`, `CountryCode`, `LocationCode`, and `BranchCode`.
  - `VehicleVin` (`record class`): ISO 3779 Vehicle Identification Number (17 alphanumeric characters, excluding I, O, Q) decomposing into `Wmi` (World Manufacturer Identifier), `Vds` (Vehicle Descriptor Section), `Vis` (Vehicle Identifier Section), and `ModelYear`.

- **Dominican Republic Fiscal Satellites (`EricksonLopez.ValueObjects.Fiscal.DominicanRepublic`)**:
  - `EcfAuthSeed` (`record class`): e-CF electronic invoicing authentication seed (Law 32-23 / DGII) with expiration tracking (`IsExpired`, `RemainingTime`), ambient `TimeProvider` support, and deterministic XML serialization.
  - `EcfInformationalSubtotal` (`record class`): Informative subtotal block for e-CF invoices with tolerance checking (`DgiiTolerance = 0.50m`) across taxable amounts, ITBIS, ISC, and non-billable items.
  - `Nss` (`record class`) & `NssChecksum`: Dominican Social Security Number (NSS - TSS/CNSS) validation with Modulo 10 check digit verification.
  - `ProvinceMunicipality` (`record class`): 5-digit ONE/JCE territorial division code with province and municipality resolution (`ProvinceCode`, `MunicipalityCode`, `ProvinceName`).
  - `DgiiClassification` & `DgiiExpenseType`: Official DGII electronic invoice expense type and classification enumerations.

- **JSON Serialization Extensions (`EricksonLopez.ValueObjects.Serialization.Json`)**:
  - `MoneyJsonConverter`: Dedicated Native AOT converter serializing `Money` as structured JSON (`{"amount": 100.50, "currency": "USD"}`) or string representation (`"100.50 USD"`).
  - `ValueObjectJsonConverterFactory`: Universal `JsonConverterFactory` dynamically resolving and instantiating converters for all `SingleValueObject`, `IParsable`, and `Range<T>` types.
  - `JsonSerializerOptionsExtensions.AddValueObjectConverters()`: Fluent extension method for registering Value Object converters on `JsonSerializerOptions`.

- **Roslyn Analyzers (`EricksonLopez.ValueObjects.Analyzers`)**:
  - `ELVO004` (`ValueObjectDefaultInitializationAnalyzer`): Flags uninitialized struct instantiation via `default(T)` or parameterless `new T()` for value-type Value Objects.

- **Core Extensions & Properties**:
  - `Range<T>`: Added `IsDegenerate`, `IsEmpty`, and `ContainsHalfOpen(T value)` for boundary analysis.
  - `DateRange`: Added `InclusiveDays`, `DaysDifference`, `IsInitialized`, `Parse`, and `TryParse`.
  - `TimeRange`: Added `IsEmpty`, `IsInitialized`, `CompareTo`, comparison operators (`<`, `<=`, `>`, `>=`), `Parse`, and `TryParse`.
  - `Money`: Added `IsInitialized`, `TryMultiply`, `TryApplyPercentage`, `Parse`, and `TryParse`.
  - Struct `IsInitialized` property across all fiscal and core structs: `CurrencyCode`, `BusinessDate`, `ExchangeRate`, `Percentage`, `Cuit`, `Cuil`, `Cbu`, `Cvu`, `Cdi`, `Cae`, `Caea`, `Cai`, `Rut`, `Nit`, `FiscalUuid`, `IdCcp`, `Rfc`, `Ruc`.
  - `Email`: Added `ToMaskedString()` local mailbox masking and `ReadOnlySpan<char>` factory overload.
  - `PhoneNumber`: Added `ReadOnlySpan<char>` factory overload.
  - Multi-targeting support for `net8.0`, `net9.0`, and `net10.0` across fiscal satellites and core projects.

### Changed

- **`Money.Allocate`**: Optimized with `Span<int>` and stackalloc for up to 128 parts to eliminate heap allocations.
- **`SingleValueObjectValueConverter`**: Replaced reflection-based `MethodInfo.Invoke` with compiled delegates (`Delegate.CreateDelegate`) for EF Core conversion pipelines.
- **`RangeJsonConverter`**: Added `reader.Skip()` for unrecognized JSON properties to improve deserialization resilience.
- **`LicenseKey`**: Expanded regex pattern to support 2-segment licenses (`^[A-Z0-9]{4,8}(-[A-Z0-9]{4,8}){1,8}$`), lowering minimum length to 9.
- **`DgiiChecksum`**: Extended Modulo 11 check digit verification to accept check digit `0` or `2` when remainder is `0`, accommodating DGII special tax identifiers.

---

## [1.0.0] - 2026-08-24

### Added
- **Core Domain (`EricksonLopez.ValueObjects`)**:
  - Pure domain Value Object framework targeting .NET 10 (C# 13).
  - Base abstractions: `IValueObject`, `IValueObject<T>`, `ValueObject` (record class inheriting from `EricksonLopez.DomainPrimitives.ValueObject`), `SingleValueObject<TSelf, TValue>`, and `StringValueObject<TSelf>`.
  - Zero-allocation continuous interval type `Range<T>` as `readonly record struct` with intersection, overlap, and boundary evaluation logic.
  - Multi-currency monetary arithmetic `Money` (`readonly record struct`) supporting Martin Fowler's proportional allocation algorithm and currency match validation.
  - Centralized text sanitation and normalization engine `StringPipeline` (whitespace collapsing, uppercase/lowercase, custom regex validation).
  - 60+ universal corporate value objects:
    - *Identity & Personal*: `FirstName`, `MiddleName`, `LastName`, `FullName`, `DisplayName`, `NationalId`, `PassportNumber`, `CreatedBy`, `ModifiedBy`, `DeletedBy`.
    - *Contact & Communication*: `Email`, `PhoneNumber`, `WebsiteUrl`, `Subject`, `MessageBody`, `Comment`, `Note`.
    - *Organizational & Operational*: `CompanyName`, `DepartmentName`, `PositionTitle`, `TenantCode`, `EmployeeCode`, `CustomerCode`, `SupplierCode`, `WarehouseCode`, `SalesChannelCode`.
    - *Geography & Localization*: `Country`, `PostalCode`, `Address`, `LanguageCode`, `LocaleCode`, `TimeZoneCode`, `CurrencyCode`.
    - *Document & Inventory*: `DocumentNumber`, `ReferenceNumber`, `OrderNumber`, `ReceiptNumber`, `BatchNumber`, `SerialNumber`, `Barcode`, `SKU`, `LicenseKey`, `FileName`, `ContentType`, `Description`, `Code`, `ExternalReference`.
    - *Finance, Quantitative & Temporal*: `Percentage`, `TaxRate`, `DiscountRate`, `Quantity`, `ExchangeRate`, `BusinessDate`, `DateRange`, `TimeRange`.
    - *Security & Protection*: `PasswordHash`, `[SensitiveData]` attribute, virtual `IsSensitive` / `Mask` properties for Native AOT zero-reflection masking, and `[DebuggerDisplay]` redaction.
- **Roslyn Analyzers (`EricksonLopez.ValueObjects.Analyzers`)**:
  - `ELVO001`: Enforces private or protected constructors on Value Objects to mandate static factories.
  - `ELVO002`: Enforces static `Create(...)` factory method returning `Result<T>`.
  - `ELVO003`: Enforces absolute immutability on Value Objects (disallowing mutable properties/fields).
- **Roslyn Incremental Source Generator (`EricksonLopez.ValueObjects.Generators`)**:
  - `ValueObjectIncrementalGenerator`: Generates `IParsable<TSelf>` and `ISpanParsable<TSelf>` implementations for types decorated with `[ValueObject]`.
- **Domain Primitives Bridge (`EricksonLopez.ValueObjects.DomainPrimitives`)**:
  - Extension methods `ToDomainPrimitive` and `ToStrongId` providing seamless bridging to `EricksonLopez.DomainPrimitives.Abstractions`.
- **JSON Serialization (`EricksonLopez.ValueObjects.Serialization.Json`)**:
  - Native AOT System.Text.Json converters for `SingleValueObject<TSelf, TValue>`, `StringValueObject<TSelf>`, and `Range<T>`.
- **Dapper Integration (`EricksonLopez.ValueObjects.Dapper`)**:
  - High-performance Dapper `SqlMapper.TypeHandler` implementations for scalar and struct value objects (`SingleValueObjectTypeHandler`, `StructValueObjectTypeHandler`, `ValueObjectTypeHandler`).
- **Entity Framework Core Integration (`EricksonLopez.ValueObjects.EntityFrameworkCore`)**:
  - ModelBuilder configuration extensions `ConfigureDomainValueObjects` and NativeAOT-ready `ValueConverter` implementations with full trimming metadata annotations.
- **Fiscal Satellites**:
  - **Dominican Republic (`.Fiscal.DominicanRepublic`)**: `Rnc` (Modulo 11), `Cedula` (Modulo 10), `Ncf` (Serie B), `ElectronicNcf` (e-CF Serie E / Law 32-23), `FiscalPeriod`, `SecurityCode`.
  - **Mexico (`.Fiscal.Mexico`)**: `Rfc` (SAT with homoclave checksum for person/entity), `Curp` (RENAPO), `FiscalUuid` (CFDI 4.0), `IdCcp` (Carta Porte 3.1), `PedimentoNumber` (Anexo 22), `TaxRegimeCode`, `PaymentFormCode`, `CfdiUsageCode`.
  - **Argentina (`.Fiscal.Argentina`)**: `Cuit` / `Cuil` (ARCA/AFIP Modulo 11), `Cbu` / `Cvu` (BCRA Modulo 10), `Cdi`, `Cae`, `Caea`, `Cai`, `PointOfSale`, `VoucherNumber`, `VoucherType`, `VoucherLetter`, `VatRate`, `JurisdictionCode`.
  - **Chile (`.Fiscal.Chile`)**: `Rut` (SII Modulo 11 with check digit 'K'), `FiscalFolio` (CAF), `DteTypeCode` (DTE 33, 34, 39, 41, 52, 61), `DocumentReference`, `TaxRateVat`, `WithholdingRate` (Law 21.133).
  - **Colombia (`.Fiscal.Colombia`)**: `Nit` (DIAN Modulo 11), `Cufe`, `Cude`, `Cune` (SHA-384), `DaneMunicipalityCode`, `CiiuCode`, `AuthorizationRange`, `RejectionReasonCode`, `TaxTypeCode`.
  - **Peru (`.Fiscal.Peru`)**: `Ruc` (SUNAT Modulo 11 with prefixes 10, 15, 17, 20), `CpeIdentifier` (Type-Series-Correlative), `CpeTypeCode`, `DetractionAccount` (SPOT Banco de la Nacion / National Bank), `SunatProductCode`, `TaxPeriod` (SIRE YYYYMM), `UbigeoCode` (INEI).
- **Test Suite & Tooling**:
  - 15 test projects with 1,507+ automated tests achieving 100% line, branch, and method coverage.
  - Dedicated NativeAOT smoke test suite (`EricksonLopez.ValueObjects.NativeAotTests`).
  - Stryker.NET mutation testing configuration with 100% mutation score threshold.
- **Documentation & Governance**:
  - Comprehensive English technical documentation across all modules, architecture blueprints (`docs/architecture.md`), fiscal specifications (`docs/fiscal-architecture-specification.md`), and ADR catalog (`docs/adr/`).
  - Standard OSS repository health files (`CONTRIBUTING.md`, `CODE_OF_CONDUCT.md`, `SECURITY.md`, `SUPPORT.md`, `LICENSE`, GitHub issue & pull request templates).
  - Centralized NuGet package documentation (`docs/nuget-packages.md`) and CI/CD operations guide (`docs/ci-cd.md`).

[Unreleased]: https://github.com/ericksonlopezf/dotnet-value-objects/compare/v3.0.0...HEAD
[3.0.0]: https://github.com/ericksonlopezf/dotnet-value-objects/compare/v2.0.0...v3.0.0
[2.0.0]: https://github.com/ericksonlopezf/dotnet-value-objects/compare/v1.0.0...v2.0.0
[1.0.0]: https://github.com/ericksonlopezf/dotnet-value-objects/releases/tag/v1.0.0


