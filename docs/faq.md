# Frequently Asked Questions (FAQ)

> **Ecosystem:** `EricksonLopez.ValueObjects` | **Architecture & Design Reference**

---

## 1. General Architecture & Design

### Q1: Why do `Create` methods return `Result<T>` instead of throwing exceptions?
Domain validation failures (such as a malformed email address, an invalid DGII RNC Modulo-11 check digit, or negative monetary amounts where disallowed) are expected outcomes of user input, not exceptional system crashes. Returning `Result<T>` from `EricksonLopez.Result` enforces explicit compile-time error handling and avoids the high stack-unwinding cost of exceptions (see [ADR-001](adr/adr-001-result-pattern-over-exceptions.md)).

### Q2: Why are there no implicit conversion operators from primitives (e.g., `string` to `Email` or `decimal` to `Money`)?
Implicit conversion operators from raw primitives (`implicit operator Email(string)`) bypass explicit `Result<T>` validation and reintroduce runtime exceptions into domain boundaries. Under Principle 1 (*Correctness over convenience*) and Principle 2 (*Explicitness over magic*), construction must always go through `Create`, `TryCreate`, or `Parse` (see [ADR-011](adr/adr-011-rejection-of-implicit-conversion-operators.md)).

### Q3: What is the difference between `EricksonLopez.DomainPrimitives`, `EricksonLopez.SharedKernel`, and `EricksonLopez.ValueObjects`?
- **`EricksonLopez.DomainPrimitives`**: Low-level structural contracts (`IDomainPrimitive<TSelf, TValue>`, `IStrongId<TSelf, TValue>`, `ValueObject` base class).
- **`EricksonLopez.SharedKernel`**: DDD tactical building blocks (`Entity<TId>`, `AggregateRoot<TId>`, `DomainEvent`, `IDomainEventDispatcher`).
- **`EricksonLopez.ValueObjects`**: Ready-to-use, standards-compliant corporate and multi-country fiscal Value Objects (`Money`, `Email`, `PhoneNumber`, `Percentage`, `Rnc`, `Rfc`, `Nit`, `Cuit`, `Rut`, `Ruc`).

---

## 2. Financial & Monetary Modeling

### Q4: How does `Money.Allocate(params int[] ratios)` prevent penny loss?
Standard division of monetary amounts (`$100.00 / 3`) produces repeating decimals (`$33.3333...`), causing rounding drift where the sum of parts (`$99.99`) no longer equals the whole (`$100.00`). `Money.Allocate` implements Martin Fowler's penny-allocation algorithm, distributing indivisible remainder cents deterministically across the leading shares so that `shares.Sum() == total` is an unbreakable invariant (see [RFC-0003](rfcs/rfc-0003-fowler-money-allocation.md)).

### Q5: What happens if I add or compare two `Money` instances with different currencies?
Operations between incompatible currencies (e.g., `USD` and `DOP`) violate monetary invariants. Synchronous operators (`+`, `-`, `<`, `>`, `<=`, `>=`) throw `DomainException`, whereas monadic methods (`.Add(...)`, `.Subtract(...)`) return a `Result<Money>` failure with error code `Money.CurrencyMismatch` (or `Money.UninitializedCurrency` on uninitialized defaults).

---

## 3. Multi-Country Fiscal Satellites

### Q6: Why is each country's fiscal domain packaged in its own NuGet satellite (`EricksonLopez.ValueObjects.Fiscal.*`)?
Tax regulations, check-digit algorithms (DGII Modulo 11/10, SAT CFDI 4.0, DIAN NIT Modulo 11, AFIP CUIT/CBU, SII RUT, SUNAT RUC), and catalog codes are strictly jurisdiction-specific. Isolating each country into its own assembly prevents domain pollution and keeps binary sizes minimal (see [ADR-005](adr/adr-005-decoupling-of-fiscal-persistence-adapters.md) and [REJ-001](adr/rej-001-rejection-global-tax-id.md)).

### Q7: When should I use `Hydrate` or `Reconstitute` instead of `Create`?
Use `Create` at application boundaries (API requests, UI forms, file imports) where input is untrusted. Use `Hydrate` (such as `Rnc.Hydrate`) when materializing pre-validated records from trusted persistence storage where stripping formatting dashes or whitespace is needed without re-running expensive checksum pipelines.

---

## 4. Security, Privacy & Native AOT

### Q8: How does `[SensitiveData]` masking work across secrets and parsable PII?
Per [ADR-013](adr/adr-013-sensitive-data-masking-in-domain-and-debugger.md), the ecosystem enforces a two-tier contract:
1. **Tier 1 — Non-Parsable Secrets (`PasswordHash`, `HmacSha256Hash`, `LicenseKey`, `NationalId`, `PassportNumber`, `ContactInfo`):** Both `ToString()` and `[DebuggerDisplay]` automatically redact the sensitive payload by default; raw data requires explicit `.Value` access.
2. **Tier 2 — Parsable PII (`Email`, `PhoneNumber`, `Cedula`, `Rfc`, `Curp`, `RncStruct`):** `ToString()` emits the canonical normalized value to preserve `IParsable<TSelf>` round-trips (`BC-017`), `[DebuggerDisplay]` redacts IDE watch windows automatically, and `.ToMaskedString()` (plus the `"M"` format specifier on `IFormattable` types such as `Email`, `PhoneNumber`, `Cedula`, `Rut`, and `RncStruct`) provides explicit redaction for structured logging.

### Q9: Is `EricksonLopez.ValueObjects` compatible with Native AOT and ILLink trimming?
Yes. Core (`EricksonLopez.ValueObjects`), all 6 `Fiscal.*` satellites, and `DomainPrimitives` provide `Full` Native AOT and trimming compatibility. `Serialization.Json`, `EntityFrameworkCore`, and `Dapper` compile with `<IsAotCompatible>true</IsAotCompatible>` under `EX-AOT-PARTIAL`: built-in and pre-registered STJ converters are reflection-free while un-registered custom Value Objects fall back to `MakeGenericType` + reflection, EF Core requires compiled models for full EF AOT, and upstream `Dapper.SqlMapper.AddTypeHandler` uses `MakeGenericType`. All 11 runtime/persistence assemblies are exercised in `tests/EricksonLopez.ValueObjects.AotSmokeTest` (`PublishAot=true`). (`Analyzers` and `Generators` are compile-time Roslyn `netstandard2.0` components, and `EricksonLopez.ValueObjects.Testing` is a test-only FsCheck library with `IsAotCompatible=false`.)
