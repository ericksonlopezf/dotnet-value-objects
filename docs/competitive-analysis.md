# Competitive Analysis

> **Engineering Comparison Across the Modern .NET Value Object, Monetary, and Fiscal Ecosystem**

---

## 1. Architectural Positioning Matrix

| Dimension | `EricksonLopez.ValueObjects` | `Vogen` / `Thinktecture.Runtime.Extensions` | `NodaMoney` | `StronglyTypedId` | `CSharpFunctionalExtensions` / `Ardalis.SharedKernel` |
|---|---|---|---|---|---|
| **Primary Focus** | **Ready-to-use enterprise catalog** (~100+ Core VOs + `Money` + 6 LATAM fiscal satellites) + `[ValueObject]` generator | **Source-generator metaprogramming** for custom scalar/complex Value Objects, SmartEnums & Unions | **Dedicated ISO 4217 monetary domain** (`Money`, `FastMoney`, `Currency`) | **Source generator for Strongly Typed IDs** (`Guid`, `int`, `string`) | **DDD base classes** (`ValueObject`, `SimpleValueObject<T>`) & functional combinators |
| **Memory & GC Model** | **Hybrid:** `0 B` on numeric/monetary/temporal/integer-fiscal structs (`Money` `+`/`-`, `Percentage`, `Rut`, `Cuit`); `string`-only allocation on `Email`/`PhoneNumber`; heap records on `StringValueObject<T>` (`Rnc`, `Cedula`) and `Money[]` on `Allocate` | **`0 B`** on generated `readonly partial struct` wrappers (or `class` when configured) | **`0 B`** on `readonly struct Money` / `FastMoney` arithmetic | **`0 B`** (`readonly partial struct`) | **Heap allocated** (`class ValueObject` inheritance) |
| **Validation Contract** | **`Result<T>`** (`EricksonLopez.Result`) + `IParsable<T>` / `ISpanParsable<T>` | `Validation` / `ValidationError` + `TryFrom` / `TryCreate` + exception factories | Exceptions (`InvalidCurrencyException`, `ArgumentException`) | Direct primitive wrapping (IDs, not domain invariants) | `Result<T, E>` (`CSharpFunctionalExtensions`) / Guard exceptions (`Ardalis`) |
| **Monetary & Fowler Allocation** | ✅ Built-in `Money.Allocate(ratios)` & `Money.Distribute(parts)` + `ExchangeRate`, `TaxRate`, `DiscountRate` | ❌ Not pre-built (consumer authors domain types) | ✅ Built-in ISO 4217 catalog + Fowler lossless `Money.Divide` | ❌ Out of scope | ❌ Not pre-built |
| **LATAM Statutory Fiscal Satellites** | ✅ **6 zero-dependency packages** (DO DGII/e-CF, CL SII, CO DIAN, MX SAT CFDI 4.0, PE SUNAT, AR ARCA/BCRA) | ❌ None | ❌ None | ❌ None | ❌ None |
| **Roslyn Invariant Analyzers** | ✅ `ELVO001`–`ELVO004` (constructors, `Result` factory, immutability, `default(T)` guard) | ✅ Comprehensive (`VOG*` / `TTRESG*` analyzer suites) | ❌ None | ⚠️ ID-focused diagnostics | ❌ None (`class` references default to `null`) |
| **Persistence & JSON Adapters** | ✅ Pre-registered NativeAOT `System.Text.Json`, EF Core 10 (`ConfigureDomainValueObjects` for 63 Core types), Dapper (`ValueObjectTypeHandlers.RegisterAll` for 62 Core types) | ✅ Per-type source-generated converters (STJ, EF Core, Dapper, OpenAPI) | ✅ Serialization add-on packages / custom EF converters | ✅ Source-generated converters (STJ, EF Core, Dapper) | ⚠️ Manual `ValueConverter` / `JsonConverter` registration |
| **NativeAOT & Trimming** | ✅ Verified via ILC `PublishAot=true` across all 11 runtime packages (`AotSmokeTest`) | ✅ 100% compile-time generated | ✅ Compatible on core structs | ✅ 100% compile-time generated | ⚠️ Domain-compatible; requires manual AOT converters |

---

## 2. When to Choose Each Tool

- **Choose `Vogen` or `Thinktecture.Runtime.Extensions`** when your primary goal is generating custom single-primitive wrappers, discriminated unions, and OpenAPI schema bindings from scratch via source generation.
- **Choose `NodaTime` or `UnitsNet`** when you need full IANA TZDB calendar/timezone arithmetic or SI dimensional physics conversions.
- **Choose `EricksonLopez.ValueObjects`** when you want an **immediately deployable, zero-boilerplate enterprise domain catalog** combining `Money` (with Fowler allocation), `Email`, `PhoneNumber`, `Address`, `Range<T>`, `BusinessDate`, `Result<T>` railway validation, Roslyn `ELVO001`–`ELVO004` enforcement, NativeAOT JSON/EF Core/Dapper adapters, and **official statutory validation across 6 Latin American tax jurisdictions** under a single cohesive contract.
