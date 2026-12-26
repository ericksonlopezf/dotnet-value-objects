# Functional Domain Map & Invariant Transitions

> **Archetype:** Archetype I — Domain Primitives, Functional Types & Compile-Time Metaprogramming  
> **Scope:** All 14 `src/` packages in `EricksonLopez.ValueObjects` (`Core`, 6 `Fiscal.*` satellites, `EntityFrameworkCore`, `Dapper`, `Serialization.Json`, `DomainPrimitives`, `Testing`, `Analyzers`, `Generators`).

---

## 1. End-to-End Archetype I Transition Flow

```mermaid
flowchart LR
    S1["Stage 1: Construction, Parsing & Precondition Guard (Create / TryParse)"] --> S2["Stage 2: Immutable Invariant Representation (readonly record struct / sealed record)"]
    S2 --> S3["Stage 3: Monadic, Arithmetic, Interval & Rate Composition"]
    S3 --> S4["Stage 4: Compile-Time Source Generation & Analyzer Diagnostics (ELVO001-004)"]
    S4 --> S5["Stage 5: Serialization, Persistence & DomainPrimitives Boundary Mapping"]
    S5 --> S6["Stage 6: Deterministic Consumer Pattern Matching & Property Testing"]
```

---

## 2. The 5 Formal Invariant Axes

### Axis 1: Caller Preconditions
- **Factory Gatekeeping**: Callers MUST construct Value Objects via static `Create(...)`, `From*(...)`, `Parse(...)`, or `TryParse(...)` methods. Private constructors and Roslyn diagnostic `ELVO001` prevent bypassing validation.
- **Uninitialized Struct Protection**: Value-type Value Objects expose `IsInitialized` (and `IsEmpty` where applicable). Roslyn analyzer `ELVO004` rejects `default(T)` and parameterless `new T()` at compile time; runtime methods (`Money.Add`, `TripleMoney.Create`, `DgiiWithholdingRate.ComputeWithholding`, EF Core/Dapper converters) fail closed when `!IsInitialized`.
- **Buffer & Unicode Ceilings**: `StringValueObject` and `StringPipeline` reject unpaired UTF-16 surrogates, enforce Unicode `FormC` normalization (except `PasswordHash`, which preserves KDF bytes), reject invisible `Cf`/`Cn` control characters, and enforce bounded span/string caps (e.g., 32 chars / 64 UTF-8 bytes in fiscal checksum parsers; 20,000 chars in `StringValueObject`).

### Axis 2: Atomicity & Consistency Boundary
- **Single-Value Atomic Validation**: Each Value Object validates its complete internal invariant tuple atomically before instantiation (e.g., `Money` pairs `Amount` with `CurrencyCode` scale; `PhysicalDimensions` validates `Length`/`Width`/`Height`/`Unit`/`GrossWeight` together; `Range<T>` guarantees `Start <= End`).
- **Zero-Loss Financial Partitioning**: `Money.Allocate(ratios)`, `Money.Distribute(parts)`, and `PaymentTermSchedule.AllocateInstallments(...)` preserve exact penny conservation (`Sum(slices) == grossTotal`) within a single deterministic pure operation.
- **Persistence Boundary Atomicity**: EF Core `ValueConverter`s, `ValueObjectValueComparer<T>`, and Dapper `SqlMapper.TypeHandler`s convert primitives synchronously at the ORM boundary without holding ambient transactions or mutating domain instances.

### Axis 3: Failure Model (`Result<T>` / `Error` vs Contract Guard Exceptions)
- **Expected Domain & Validation Failures (`Result<T>` / `Error`)**: Invalid user input, format violations, range bounds, currency mismatches (`Money.Add`, `Money.Subtract`), and failed statutory checksums return `Result<T>.Failure(Error.Validation(...))` with deterministic codes and PII-sanitized descriptions (zero exceptions for control flow).
- **Programmer Contract & Invariant Guard Exceptions**: Synchronous arithmetic operators (`+`, `-`, `*`, `<`, `>`, `<=`, `>=`) and throwing helpers (`Money.Zero`, `Money.Allocate`, `DomainException.ThrowIf`) throw `DomainException` when invoked on uninitialized `default(T)` or mismatched currencies. `IParsable<T>.Parse` throws `FormatException` / `ArgumentNullException` per the .NET BCL contract, and `[ValueObject]` explicit casts throw `InvalidCastException`.

### Axis 4: Temporal Semantics (Dates, Ranges, TTLs & Regulatory Windows)
- **Calendar & Shift Determinism**: `BusinessDate` wraps `DateOnly` without time-of-day drift; `DateRange` enforces inclusive `[Start .. End]` intervals; `TimeRange` models intraday and explicit `allowOvernight` midnight-crossing shifts; `HolidayCalendarService` applies Dominican Ley 139-97 Monday shifts and Meeus/Jones/Butcher Easter dates.
- **TTL & Expiration Semantics**: `EcfAuthSeed` binds `IssuedAt` and `ExpiresAt` (`TimeSpan` TTL) evaluated against injected `TimeProvider` (`IsExpiredAsOf`, `IsExpiredAt`, `ValidateExpiration`); `NcfExpirationDate`, `Cae`, `Caea`, and `Cai` evaluate document expiration against explicit `DateOnly` reference dates.
- **Regulatory Effective Dates**: `SunatProductCode` and `WithholdingRate.ForYear` evaluate statutory rules against explicit calendar years or effective `DateOnly` parameters rather than mutable ambient clocks.

### Axis 5: Safety & Liveness Guarantees Under Concurrency
- **Lock-Free Structural Immutability**: Roslyn analyzer `ELVO003` guarantees all Value Objects are `readonly` structs or immutable records without mutable properties, fields, or collection types. Multiple threads can share and transform Value Objects concurrently with zero data races and zero locks.
- **Concurrent Lookups & Registration**: `IsoCountry`, `Country`, `CountryCode`, and `ProvinceMunicipality` use immutable `FrozenDictionary` / `FrozenSet` with `GetAlternateLookup<ReadOnlySpan<char>>()` for wait-free concurrent reads. `ValueObjectTypeHandler` uses .NET 10 `System.Threading.Lock` for thread-safe idempotent handler registration, and `HolidayCalendarService` uses `ConcurrentDictionary<int, ReadOnlyDictionary<DateTime, string>>`.

---

## 3. Per-Transition Contracts

| Stage | Input Type | Responsible Component | Observable Mutation / Effect | Output Type |
|---|---|---|---|---|
| **1. Construction & Guard** | `string?`, `ReadOnlySpan<char>`, `ReadOnlySpan<byte>`, `decimal`, `DateOnly` | `Create(...)` / `StringPipeline.Execute` / `Parse` | Trims, normalizes `FormC`, validates lengths, regexes, ranges, and statutory Modulo-10/11/Luhn/SHA-384 checksums; 0 B heap allocation on stack structs | `Result<TValueObject>` or `TValueObject` |
| **2. Immutable Representation** | Validated raw primitives | `readonly record struct` / `SingleValueObject<TSelf, TValue>` / `ValueObject` | Stores normalized state privately; exposes `IsInitialized`, `[SensitiveData]` masking (`ToMaskedString()` / `:M`), and structural equality | Immutable `IValueObject<TSelf>` |
| **3. Domain Composition** | `Money`, `TaxRate`, `DiscountRate`, `ExchangeRate`, `Range<T>`, `MassWeight`, `PhysicalDimensions`, `PaymentTermSchedule` | Domain methods & overloaded operators | Performs currency-checked arithmetic, Fowler penny-exact distribution, unit conversions, volumetric weight calculations, and interval intersections | `Result<T>` / `Money[]` / `PhysicalDimensions` |
| **4. Compile-Time Tooling** | `[ValueObject]` `partial` declarations | `ValueObjectIncrementalGenerator` & `ELVO001`–`ELVO004` | Emits `IParsable<T>`, `ISpanParsable<T>`, `<T>JsonConverter`, `<T>DapperTypeHandler`, `<T>ValueConverter`; fails build on public ctors, missing `Create`, mutability, or `default(T)` | Compile-time `.g.cs` + Roslyn diagnostics |
| **5. Boundary Mapping** | Domain Value Objects & `Error` | `Serialization.Json`, `EntityFrameworkCore`, `Dapper`, `DomainPrimitives` | Converts between domain types and UTF-8 JSON tokens (`JsonSerializerContext`), ADO.NET parameters, EF Core columns, and `IDomainPrimitive`/`IStrongId` structs without reflection | JSON UTF-8 / DB Columns / `Result<TStrongId>` |
| **6. Consumer & PBT Verification** | `Result<T>` & `Arbitrary<T>` | Consumer handlers (`Match`) & `EricksonLopez.ValueObjects.Testing` | Routes `IsSuccess`/`IsFailure` deterministically without exceptions; generates valid/invalid FsCheck samples and deterministic shrinkers | Domain responses & verified invariants |
