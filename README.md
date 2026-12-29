# EricksonLopez.ValueObjects

Zero-allocation, immutable Value Objects and Multi-Country Fiscal Satellites for .NET 10.

[![CI](https://img.shields.io/github/actions/workflow/status/ericksonlopezf/dotnet-value-objects/ci.yml?branch=main&style=for-the-badge&logo=githubactions&logoColor=white&label=CI)](https://github.com/ericksonlopezf/dotnet-value-objects/actions)
[![Coverage](https://img.shields.io/codecov/c/github/ericksonlopezf/dotnet-value-objects?style=for-the-badge&logo=codecov&logoColor=white)](https://codecov.io/gh/ericksonlopezf/dotnet-value-objects)
[![Quality Gate](https://img.shields.io/sonar/quality_gate/ericksonlopezf_dotnet-value-objects?server=https%3A%2F%2Fsonarcloud.io&style=for-the-badge&logo=sonarcloud&logoColor=white)](https://sonarcloud.io/summary/new_code?id=ericksonlopezf_dotnet-value-objects)
[![Mutation Testing](https://img.shields.io/badge/Stryker_Mutation-95%25_Gate-blue?style=for-the-badge&logo=stryker&logoColor=white)](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/mutation-score.md)
[![NuGet](https://img.shields.io/nuget/v/EricksonLopez.ValueObjects?style=for-the-badge&logo=nuget&logoColor=white&color=512BD4)](https://www.nuget.org/packages/EricksonLopez.ValueObjects)
[![NuGet Downloads](https://img.shields.io/nuget/dt/EricksonLopez.ValueObjects?style=for-the-badge&logo=nuget&logoColor=white&color=004880)](https://www.nuget.org/packages/EricksonLopez.ValueObjects)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg?style=for-the-badge)](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/LICENSE)
[![.NET](https://img.shields.io/badge/.NET_10_LTS-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com)
[![NativeAOT](https://img.shields.io/badge/NativeAOT-Compatible-brightgreen?style=for-the-badge)](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot)

---

**EricksonLopez.ValueObjects** is the enterprise suite for modeling **immutable, high-performance Domain-Driven Design (DDD) Value Objects and Multi-Country Fiscal Tax Satellites** in `.NET 10 LTS` (`net10.0`, with `.NET Standard 2.0` exclusively for Roslyn analyzers and source generators). Featuring high-precision `Money` (with Martin Fowler's proportional allocation algorithm), `CurrencyCode`, `Address`, `Email`, `PhoneNumber`, `Range<T>`, `BusinessDate`, and 6 official regulatory tax satellites (Dominican Republic, Chile, Colombia, Mexico, Peru, Argentina), it delivers zero heap allocations on stack-allocated numeric, monetary, temporal, and integer-backed fiscal structs, compile-time Roslyn analyzer safety (`ELVO001`–`ELVO004`), incremental source generators, and reflection-free persistence adapters for Entity Framework Core 10, Dapper, and System.Text.Json with NativeAOT trimming compatibility.

---

## Table of Contents

- [What Problem It Solves](#-what-problem-it-solves)
- [Key Features](#-key-features)
- [Ecosystem](#-ecosystem)
- [Documentation](#-documentation)
  - [Interactive Showcase (Levels 00 to 11)](#-step-by-step-interactive-showcase-levels-00-to-11)
  - [Technical Reference & Architecture Guides](#-technical-reference--architecture-guides)
- [Installation](#-installation)
- [Quick Start](#-quick-start)
  - [1. Financial Arithmetic & Currency Invariants](#1-financial-arithmetic--currency-invariants)
  - [2. Fowler's Proportional Money Allocation](#2-fowlers-proportional-money-allocation)
  - [3. Validated Contact Data & Sensitive PII Masking](#3-validated-contact-data--sensitive-pii-masking)
  - [4. Statutory Fiscal Tax ID Validation](#4-statutory-fiscal-tax-id-validation)
  - [5. Continuous Intervals & Range Queries](#5-continuous-intervals--range-queries)
- [Core Use Cases](#-core-use-cases)
  - [Use Case 1: Clean Architecture CQRS Command Handler](#use-case-1-clean-architecture-cqrs-command-handler)
  - [Use Case 2: Multi-Party Revenue Sharing Without Cent Loss](#use-case-2-multi-party-revenue-sharing-without-cent-loss)
  - [Use Case 3: Country-Specific Electronic Invoice Verification](#use-case-3-country-specific-electronic-invoice-verification)
  - [Use Case 4: Composite Address & Geographic Delivery Invariants](#use-case-4-composite-address--geographic-delivery-invariants)
  - [Use Case 5: Zero-Allocation Entity Framework Core 10 Persistence](#use-case-5-zero-allocation-entity-framework-core-10-persistence)
  - [Use Case 6: High-Throughput Micro-ORM Dapper Queries](#use-case-6-high-throughput-micro-orm-dapper-queries)
- [Configuration & Integrations](#-configuration--integrations)
  - [Entity Framework Core 10 Model Configuration](#entity-framework-core-10-model-configuration)
  - [Dapper Micro-ORM Type Handler Registration](#dapper-micro-orm-type-handler-registration)
  - [System.Text.Json NativeAOT Converters](#systemtextjson-nativeaot-converters)
  - [Roslyn Diagnostic Analyzers](#roslyn-diagnostic-analyzers)
- [Testing & Quality](#-testing--quality)
  - [Semantic Domain Assertions](#semantic-domain-assertions)
  - [Zero-Allocation Validation & Invariant Testing](#zero-allocation-validation--invariant-testing)
  - [Mutation Testing & Coverage Metrics](#mutation-testing--coverage-metrics)
- [Performance Benchmarks](#-performance-benchmarks)
  - [Primary Operations & Memory Allocation Profile](#primary-operations--memory-allocation-profile)
  - [Allocation Profiles](#allocation-profiles)
- [Compatibility & Technical Matrix](#-compatibility--technical-matrix)
  - [Target Framework & NativeAOT Support Matrix](#target-framework--nativeaot-support-matrix)
  - [Regulatory Fiscal Satellite Matrix](#regulatory-fiscal-satellite-matrix)
- [Architecture & Design Principles](#-architecture--design-principles)
  - [Domain Flow & Invariant Pipeline](#domain-flow--invariant-pipeline)
  - [Type Hierarchy & Storage Model](#type-hierarchy--storage-model)
  - [Core Invariants](#core-invariants)
- [Best Practices & Anti-Patterns](#-best-practices--anti-patterns)
- [Troubleshooting & Common Pitfalls](#-troubleshooting--common-pitfalls)
- [Part of the EricksonLopez Ecosystem](#-part-of-the-ericksonlopez-ecosystem)
- [Contributing](#-contributing)
- [License](#-license)

---

## 🎯 What Problem It Solves

Handling domain values, financial operations, and statutory fiscal identifiers in enterprise systems presents critical architectural vulnerabilities:

1. **Primitive Obsession & Accidental Currency Corruption:**
   Representing monetary values as raw `decimal` or `double` allows disastrous bugs such as adding distinct currencies without conversion (`100 USD + 100 EUR = 200 ???`). Bare strings for emails, phone numbers, or tax IDs spread validation logic across handlers and allow invalid states to persist into databases.
2. **GC Allocation Pressure & Heap Fragmentation:**
   Traditional class-based Value Object implementations allocate heap memory on every single instantiation, arithmetic step, and database read. Under high-throughput API gateways and event processors, millions of short-lived heap objects cause GC Gen0/Gen1 collection pauses and memory bloat.
3. **Multi-Country Fiscal Tax Law Fragmentation:**
   Latin American jurisdictions (Dominican Republic, Chile, Colombia, Mexico, Peru, Argentina) mandate strict statutory checksum algorithms (Modulo 11, Modulo 10, Luhn, prime-weighted factors, electronic invoice series like e-CF, CFDI 4.0, DTE, CUFE, CPE). Developers repeatedly re-implement these algorithms with subtle precision bugs and legal compliance risks.
4. **Reflection Overhead Breaking NativeAOT Compilation:**
   Standard ORM wrappers and JSON serializers rely on dynamic runtime reflection (`System.Reflection`, `MakeGenericType`, un-trimmable reflection emitters) that fail during ahead-of-time compilation for containerized serverless runtimes.

### How `EricksonLopez.ValueObjects` Solves This

- **Zero-Allocation `readonly record struct` Foundation:** Numeric, monetary, temporal, interval, and integer-backed fiscal primitives generate **0 bytes of heap allocation** during creation and arithmetic operations, while string-backed structs (`Email`, `PhoneNumber`, `Rfc`) eliminate wrapper object allocations and allocate only their normalized `System.String`.
- **Strict Currency Invariant Enforcement:** `Money` encapsulates an ISO 4217 `CurrencyCode` and guarantees that arithmetic operations across mismatched currencies fail safely at domain boundaries without silent data corruption.
- **Martin Fowler's Lossless Allocation Algorithm:** `Money.Allocate(ratios)` and `Money.Distribute(parts)` eliminate fractional cent loss by distributing remainder pennies deterministically according to statutory currency decimal precision.
- **Dedicated Pre-Packaged Fiscal Satellites:** Zero-dependency country libraries validate official government tax IDs and electronic invoice schemes with comprehensive statutory accuracy.
- **Compile-Time Roslyn Architectural Enforcement:** Analyzers `ELVO001`–`ELVO004` prevent public constructors, missing factories, mutable state, and invalid `default(T)` struct initialization at compile time.
- **NativeAOT Trimming-Safe Persistence:** Pre-built adapters for EF Core 10, Dapper, and System.Text.Json avoid runtime reflection in core value object parsing and conversion (`Serialization.Json`, `EntityFrameworkCore`, and `Dapper` declare `EX-AOT-PARTIAL`: built-in and explicitly registered JSON converters are reflection-free, whereas un-registered custom types fall back to `MakeGenericType` + reflection).

### When to Use vs. When NOT to Use & Trade-offs

- **When to Use:** You need domain Value Objects with rich behavioral invariants (`Money`, `CurrencyCode`, `ExchangeRate`, `TaxRate`, `Range<T>`, `BusinessDate`, `Email`, `Address`) or statutory Latin American fiscal validation (`Rnc`, `Cedula`, `Rut`, `Nit`, `Rfc`, `Curp`, `Ruc`, `Cuit`, `Cbu`).
- **When NOT to Use:** You only need lightweight single-property primitive wrappers or strongly typed entity IDs (`OrderId`, `CustomerId`) — use [`EricksonLopez.DomainPrimitives`](https://github.com/ericksonlopezf/dotnet-domain-primitives) instead.
- **Trade-offs & Boundaries:** Stack structs incur `0 B` heap allocation on arithmetic and parsing, whereas `Money.Allocate`/`Distribute` allocate the returned `Money[]` array (`96 B` for 3 parts on x64), and string-backed structs/records allocate their normalized `string` payload. Upstream `Dapper.SqlMapper.AddTypeHandler` and non-compiled EF Core models retain `Partial` AOT status (`EX-AOT-PARTIAL`), and `EricksonLopez.ValueObjects.Testing` (`FsCheck`) is test-only and non-AOT.

---

## ⚡ Key Features

- 🚀 **Zero-Allocation Struct Layout**: Scalar numeric, monetary, and temporal types are `readonly record struct` instances generating **0 B** GC heap allocation.
- 💰 **Enterprise Financial Arithmetic**: ISO 4217 `CurrencyCode`, `Money`, `ExchangeRate`, `Percentage`, `TaxRate`, `DiscountRate`, banker's and commercial rounding, and Martin Fowler's proportional distribution.
- 🌎 **6 Latin American Fiscal Satellites**: Official validation for Dominican Republic (`Rnc`, `Cedula`, `Ncf`, `ElectronicNcf`), Chile (`Rut`, `FiscalFolio`, `DteTypeCode`), Colombia (`Nit`, `Cufe`, `Cude`, `Cune`), Mexico (`Rfc`, `Curp`, `FiscalUuid`, `IdCcp`, `PedimentoNumber`), Peru (`Ruc`, `CpeIdentifier`, `UbigeoCode`), and Argentina (`Cuit`, `Cuil`, `Cbu`, `Cvu`, `Cae`, `VoucherType`).
- 🛡️ **Compile-Time Roslyn Analyzers**: Automated diagnostics (`ELVO001`, `ELVO002`, `ELVO003`, `ELVO004`) enforcing DDD invariants, private constructors, absolute immutability, and protection against `default(T)` struct initialization.
- ⚙️ **Incremental Source Generators**: Automatic synthesis of `IParsable<TSelf>` and `ISpanParsable<TSelf>` implementations via `[ValueObject]`.
- 🧩 **Decoupled Persistence Adapters**: Dedicated satellite packages for Entity Framework Core 10 (`ModelConfigurationBuilder`), Dapper (`ValueObjectTypeHandler`), and System.Text.Json (`JsonSerializerOptions.AddValueObjectConverters`).
- 🔒 **Sensitive Data & PII Masking**: Built-in `[SensitiveData]` protection with automatic `ToString()` redaction on non-parsable secrets/credentials and `[DebuggerDisplay]` + `ToMaskedString()` redaction on parsable PII/fiscal identifiers.

---

## 📦 Ecosystem

The repository contains **14 modular NuGet packages**:

| Package | Version | Description |
|---|---|---|
| [`EricksonLopez.ValueObjects`](https://www.nuget.org/packages/EricksonLopez.ValueObjects) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.ValueObjects?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.ValueObjects) | Core domain value objects (`Money`, `CurrencyCode`, `Address`, `Email`, `PhoneNumber`, `Range<T>`, `BusinessDate`, etc.) |
| [`EricksonLopez.ValueObjects.Fiscal.DominicanRepublic`](https://www.nuget.org/packages/EricksonLopez.ValueObjects.Fiscal.DominicanRepublic) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.ValueObjects.Fiscal.DominicanRepublic?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.ValueObjects.Fiscal.DominicanRepublic) | Dominican Republic DGII tax identifiers (`Rnc`, `Cedula`, `Ncf`, `ElectronicNcf`, `FiscalPeriod`, `SecurityCode`) |
| [`EricksonLopez.ValueObjects.Fiscal.Chile`](https://www.nuget.org/packages/EricksonLopez.ValueObjects.Fiscal.Chile) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.ValueObjects.Fiscal.Chile?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.ValueObjects.Fiscal.Chile) | Chile SII tax identifiers (`Rut`, `FiscalFolio`, `DteTypeCode`, `TaxRateVat`, `WithholdingRate`) |
| [`EricksonLopez.ValueObjects.Fiscal.Colombia`](https://www.nuget.org/packages/EricksonLopez.ValueObjects.Fiscal.Colombia) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.ValueObjects.Fiscal.Colombia?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.ValueObjects.Fiscal.Colombia) | Colombia DIAN tax identifiers (`Nit`, `Cufe`, `Cude`, `Cune`, `DaneMunicipalityCode`, `CiiuCode`) |
| [`EricksonLopez.ValueObjects.Fiscal.Mexico`](https://www.nuget.org/packages/EricksonLopez.ValueObjects.Fiscal.Mexico) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.ValueObjects.Fiscal.Mexico?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.ValueObjects.Fiscal.Mexico) | Mexico SAT CFDI 4.0 tax identifiers (`Rfc`, `Curp`, `FiscalUuid`, `IdCcp`, `PedimentoNumber`, `TaxRegimeCode`) |
| [`EricksonLopez.ValueObjects.Fiscal.Peru`](https://www.nuget.org/packages/EricksonLopez.ValueObjects.Fiscal.Peru) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.ValueObjects.Fiscal.Peru?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.ValueObjects.Fiscal.Peru) | Peru SUNAT tax identifiers (`Ruc`, `CpeIdentifier`, `CpeTypeCode`, `DetractionAccount`, `UbigeoCode`, `TaxPeriod`) |
| [`EricksonLopez.ValueObjects.Fiscal.Argentina`](https://www.nuget.org/packages/EricksonLopez.ValueObjects.Fiscal.Argentina) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.ValueObjects.Fiscal.Argentina?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.ValueObjects.Fiscal.Argentina) | Argentina ARCA/AFIP tax identifiers (`Cuit`, `Cuil`, `Cbu`, `Cvu`, `Cae`, `PointOfSale`, `VoucherType`, `VatRate`) |
| [`EricksonLopez.ValueObjects.EntityFrameworkCore`](https://www.nuget.org/packages/EricksonLopez.ValueObjects.EntityFrameworkCore) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.ValueObjects.EntityFrameworkCore?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.ValueObjects.EntityFrameworkCore) | Entity Framework Core 10 `ModelConfigurationBuilder` mappings and conventions |
| [`EricksonLopez.ValueObjects.Dapper`](https://www.nuget.org/packages/EricksonLopez.ValueObjects.Dapper) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.ValueObjects.Dapper?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.ValueObjects.Dapper) | Dapper `SqlMapper.TypeHandler` persistence adapters for struct and class value objects |
| [`EricksonLopez.ValueObjects.Serialization.Json`](https://www.nuget.org/packages/EricksonLopez.ValueObjects.Serialization.Json) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.ValueObjects.Serialization.Json?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.ValueObjects.Serialization.Json) | NativeAOT-compliant `System.Text.Json` converters for value objects and `Range<T>` intervals |
| [`EricksonLopez.ValueObjects.DomainPrimitives`](https://www.nuget.org/packages/EricksonLopez.ValueObjects.DomainPrimitives) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.ValueObjects.DomainPrimitives?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.ValueObjects.DomainPrimitives) | Bidirectional bridge to `EricksonLopez.DomainPrimitives.Abstractions` (`ToDomainPrimitive`, `ToStrongId`) |
| [`EricksonLopez.ValueObjects.Analyzers`](https://www.nuget.org/packages/EricksonLopez.ValueObjects.Analyzers) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.ValueObjects.Analyzers?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.ValueObjects.Analyzers) | Roslyn Diagnostic Analyzers enforcing DDD invariants (`ELVO001`–`ELVO004`) at compile time |
| [`EricksonLopez.ValueObjects.Generators`](https://www.nuget.org/packages/EricksonLopez.ValueObjects.Generators) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.ValueObjects.Generators?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.ValueObjects.Generators) | Roslyn Incremental Source Generator synthesizing `IParsable<TSelf>` contracts for `[ValueObject]` types |
| [`EricksonLopez.ValueObjects.Testing`](https://www.nuget.org/packages/EricksonLopez.ValueObjects.Testing) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.ValueObjects.Testing?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.ValueObjects.Testing) | FsCheck `Arbitrary<T>` generators and shrinkers for `Money`, `Percentage`, `Rnc`, `Cedula`, and `DominicanTaxId` |

---

## 📚 Documentation

> 🌐 **Official Portal & Landing:** [**Library Landing (`ericksonlopez.dev`)**](https://ericksonlopez.dev/libraries/value-objects/) · [**Conceptual Docs Hub**](https://ericksonlopez.dev/docs/value-objects/) · [**Interactive API Reference**](https://ericksonlopez.dev/api-reference/value-objects/) · [**GitHub `docs/` Hub**](https://github.com/ericksonlopezf/dotnet-value-objects/tree/main/docs)

### 🎓 Step-by-Step Interactive Showcase (Levels 00 to 11)

Run the full non-interactive showcase locally with `dotnet run --project samples/EricksonLopez.ValueObjects.Samples/EricksonLopez.ValueObjects.Samples.csproj -c Release -- --all`:

| Level | Topic | Description |
|---|---|---|
| [**Level 00**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/showcase/level-00-conceptual.md) | **Conceptual & Invariant Foundation** | Architectural philosophy, hybrid memory layout, and primitive obsession contrast |
| [**Level 01**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/showcase/level-01-quick-start.md) | **Quick Start** | Minimal setup, `Result<T>` instantiation, and core value objects |
| [**Level 02**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/showcase/level-02-configuration-and-pipelines.md) | **Configuration, Pipelines & Dates** | `StringPipeline`, `IsoCountry` 249-entry catalog, `Range<T>`, `BusinessDate`, `TimeRange` |
| [**Level 03**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/showcase/level-03-real-world-use-cases.md) | **Real-World Domain Scenarios** | `Money`, `TripleMoney`, `ContactInfo`, `MassWeight`, `PhysicalDimensions`, GS1 `Barcode`, `PaymentTermSchedule` |
| [**Level 04**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/showcase/level-04-multi-country-fiscal-domains.md) | **Fiscal Satellites & Roslyn Tooling** | 6 LATAM fiscal satellites + `[ValueObject]` Source Generator & `ELVO001`–`ELVO004` Analyzers |
| [**Level 05**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/showcase/level-05-high-throughput-processing.md) | **High-Throughput & Concurrency** | Lock-free parallel allocations, cooperative `CancellationToken`, and `Span<char>` lookups |
| [**Level 06**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/showcase/level-06-error-handling-and-validation.md) | **Fault Models & Domain Contracts** | Composite `Error` aggregation, `Result.Match`, `Percentage` API, and `DomainException` guards |
| [**Level 07**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/showcase/level-07-zero-allocation-aot.md) | **Zero-Allocation & Native AOT** | `ISpanParsable`, `ISpanFormattable`, heap audit, and `ShowcaseJsonContext` |
| [**Level 08**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/showcase/level-08-custom-value-objects.md) | **Custom Extensibility** | Custom `StringValueObject`, `SingleValueObject`, `ValueObject`, and extensible JSON converters |
| [**Level 09**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/showcase/level-09-persistence-and-serialization.md) | **Satellite Adapters** | `Serialization.Json`, `Dapper`, `EntityFrameworkCore` 10, `DomainPrimitives`, and `Testing` Arbitraries |
| [**Level 10**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/showcase/level-10-enterprise-ddd-patterns.md) | **Enterprise Reference Architecture** | Multi-tenant DDD Aggregate Roots, audit trails, `DateRange`, and commercial installments |
| [**Level 11**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/showcase/level-11-comprehensive-api-coverage.md) | **Comprehensive API Coverage Gate** | Exhaustive 100.00% AST and semantic verification gate across all 14 packages |

### 📖 Technical Reference & Architecture Guides

- [**Quickstart (5-Minute Setup)**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/quickstart.md) · [**Getting Started**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/getting-started.md) — Prerequisites, installation, and first invariants.
- [**Public API Inventory (9-Column AST)**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/showcase/api-inventory.md) — Exhaustive Roslyn AST catalog of all 14 `src/` packages ([summary](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/api-inventory.md)).
- [**Functional Domain Map**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/showcase/functional-map.md) — Archetype I transitions, 5 formal invariant axes, and contracts ([overview](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/functional-map.md)).
- [**Public API Reference**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/api-reference.md) — Microsoft Learn-style 12-section reference for core and satellite APIs.
- [**Architecture & Invariants**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/architecture.md) — Complete architectural blueprint, Mermaid 12 diagrams, and memory layouts.
- [**Cookbook & Recipes**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/cookbook.md) — Production enterprise recipes and compilable patterns.
- [**Best Practices**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/best-practices.md) · [**Performance**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/performance.md) · [**Benchmark Results**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/benchmark-results.md) · [**Troubleshooting**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/troubleshooting.md) · [**FAQ**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/faq.md)
- [**CI/CD Pipelines & Quality Gates**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/ci-cd.md) — Workflows, Supply Chain security, OIDC publishing, and Sigstore attestations.
- [**Architectural Decision Records (ADRs)**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/adr/readme.md) — Formal ADRs documenting design rationale and rejected proposals.
- [**Technical Audit**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/audit.md) · [**Competitive Audit**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/competitive-audit.md) · [**Features Matrix**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/features-matrix.md) · [**Quality Audit**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/quality-audit.md) · [**Mutation Score**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/mutation-score.md)
- [**Roslyn Diagnostic Rules (`ELVO001`–`ELVO004`)**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/rules/elvo001.md) — Static analysis rules and fixes.
- [**v3.0.0 Migration Guide**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/migration-v3.md) — Upgrading from v2.0.0, NodaMoney, and raw primitives.

---

## 📥 Installation

Install the required packages using the .NET CLI:

### 1. Core Domain Value Objects (Required)

```bash
dotnet add package EricksonLopez.ValueObjects
```

### 2. Multi-Country Fiscal Satellites (Optional by Jurisdiction)

```bash
# Dominican Republic (DGII: RNC, Cedula, e-CF)
dotnet add package EricksonLopez.ValueObjects.Fiscal.DominicanRepublic

# Chile (SII: RUT, DTE Folio)
dotnet add package EricksonLopez.ValueObjects.Fiscal.Chile

# Colombia (DIAN: NIT, CUFE, CUDE, CUNE)
dotnet add package EricksonLopez.ValueObjects.Fiscal.Colombia

# Mexico (SAT CFDI 4.0: RFC, CURP, Fiscal UUID)
dotnet add package EricksonLopez.ValueObjects.Fiscal.Mexico

# Peru (SUNAT: RUC, CPE Identifier)
dotnet add package EricksonLopez.ValueObjects.Fiscal.Peru

# Argentina (ARCA/AFIP: CUIT, CUIL, CBU, CVU, CAE)
dotnet add package EricksonLopez.ValueObjects.Fiscal.Argentina
```

### 3. Persistence, Serialization & Roslyn Tooling Packages

```bash
# Entity Framework Core 10 Model Builder Conventions
dotnet add package EricksonLopez.ValueObjects.EntityFrameworkCore

# Dapper Micro-ORM Type Handlers
dotnet add package EricksonLopez.ValueObjects.Dapper

# System.Text.Json NativeAOT Converters
dotnet add package EricksonLopez.ValueObjects.Serialization.Json

# Domain Primitives & Strong IDs Bridge
dotnet add package EricksonLopez.ValueObjects.DomainPrimitives

# Compile-time DDD Invariant Analyzers (ELVO001-ELVO004)
dotnet add package EricksonLopez.ValueObjects.Analyzers

# Incremental Source Generator for IParsable<TSelf>
dotnet add package EricksonLopez.ValueObjects.Generators

# FsCheck Arbitrary<T> Generators and Deterministic Shrinkers for Testing
dotnet add package EricksonLopez.ValueObjects.Testing
```

---

## 🚀 Quick Start

### 1. Financial Arithmetic & Currency Invariants

```csharp
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

// 1. Create type-safe Money instances
Result<Money> priceResult = Money.Create(199.99m, CurrencyCode.USD);
Result<Money> shippingResult = Money.Create(15.00m, "USD");

if (priceResult.IsSuccess && shippingResult.IsSuccess)
{
    Money price = priceResult.Value;
    Money shipping = shippingResult.Value;

    // Direct struct arithmetic (0 heap allocations)
    Money total = price + shipping; // $214.99 USD
    Console.WriteLine($"Total: {total}");
}

// 2. Cross-currency safety prevents accidental currency mismatch at runtime
Result<Money> eurPrice = Money.Create(100.00m, CurrencyCode.EUR);
Result<Money> addResult = priceResult.Value.Add(eurPrice.Value);

Console.WriteLine(addResult.IsFailure); // true: Cannot add USD and EUR without conversion
```

### 2. Fowler's Proportional Money Allocation

```csharp
using EricksonLopez.ValueObjects;

// Proportional allocation without losing remainder cents (e.g., $100.00 split 1:1:1)
Money totalRevenue = Money.Create(100.00m, CurrencyCode.USD).Value;

// Allocates: [$33.34, $33.33, $33.33] -> Sum is exactly $100.00
Money[] shares = totalRevenue.Allocate(1, 1, 1);

Console.WriteLine($"Partner 1: {shares[0]}"); // $33.34 USD (remainder penny assigned)
Console.WriteLine($"Partner 2: {shares[1]}"); // $33.33 USD
Console.WriteLine($"Partner 3: {shares[2]}"); // $33.33 USD
```

### 3. Validated Contact Data & Sensitive PII Masking

```csharp
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

// Validated E.164 Phone Number & Email
Result<PhoneNumber> phone = PhoneNumber.Create("+18095551234");
Result<Email> email = Email.Create("erickson.lopez@enterprise.com");

if (email.IsSuccess && phone.IsSuccess)
{
    // Tier-2 IParsable PII preserves canonical ToString() round-trips while providing explicit log masking (:M / ToMaskedString)
    Console.WriteLine(email.Value.ToMaskedString()); // "e***@enterprise.com"
    Console.WriteLine($"{phone.Value:M}");           // "+***1234"
    Console.WriteLine(email.Value.Value);            // "erickson.lopez@enterprise.com" (Canonical raw value)

    // Tier-1 non-parsable secrets (e.g., PasswordHash, LicenseKey) redact ToString() automatically
    PasswordHash hash = PasswordHash.Create("$2a$12$R9h/cIPz0gi.URNNX3kh2OPST9/PgBkqquzi.Ss7KIUgO2t0jWMUW").Value;
    Console.WriteLine(hash.ToString());              // "***HASHED***"
}
```

### 4. Statutory Fiscal Tax ID Validation

```csharp
using EricksonLopez.Result;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;
using EricksonLopez.ValueObjects.Fiscal.Mexico;

// Dominican Republic DGII: Statutory Modulo 11 check on RNC
Result<Rnc> rncResult = Rnc.Create("131880738");
if (rncResult.IsSuccess)
{
    Console.WriteLine($"Valid RNC: {rncResult.Value}");
}

// Mexico SAT: CFDI 4.0 RFC format and checksum validation
Result<Rfc> rfcResult = Rfc.Create("XAXX010101000");
if (rfcResult.IsSuccess)
{
    Console.WriteLine($"Valid RFC: {rfcResult.Value}");
}
```

### 5. Continuous Intervals & Range Queries

```csharp
using System;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

// Create generic, inclusive interval [Start .. End]
Result<Range<DateOnly>> fiscalQuarter = Range<DateOnly>.Create(
    new DateOnly(2026, 1, 1),
    new DateOnly(2026, 3, 31));

if (fiscalQuarter.IsSuccess)
{
    Range<DateOnly> quarter = fiscalQuarter.Value;
    bool isContained = quarter.Contains(new DateOnly(2026, 2, 15)); // true
    Console.WriteLine($"Date within Q1: {isContained}");
}
```

---

## 💡 Core Use Cases

### Use Case 1: Clean Architecture CQRS Command Handler

```csharp
using System;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

public sealed record CreateInvoiceCommand(
    string CustomerEmail,
    string CustomerPhone,
    decimal SubtotalAmount,
    string Currency);

public sealed class CreateInvoiceCommandHandler
{
    public Result<InvoiceId> Handle(CreateInvoiceCommand command)
    {
        // 1. Validate domain value objects at API boundary
        var emailResult = Email.Create(command.CustomerEmail);
        var phoneResult = PhoneNumber.Create(command.CustomerPhone);
        var subtotalResult = Money.Create(command.SubtotalAmount, command.Currency);

        if (emailResult.IsFailure) return emailResult.Error;
        if (phoneResult.IsFailure) return phoneResult.Error;
        if (subtotalResult.IsFailure) return subtotalResult.Error;

        // 2. Domain model operates exclusively with guaranteed valid types
        var subtotal = subtotalResult.Value;
        var taxRate = TaxRate.Create(18m).Value; // 18% VAT (percentage points [0..100])
        var taxAmount = taxRate.CalculateTax(subtotal);
        var total = subtotal + taxAmount;

        return Result<InvoiceId>.Success(InvoiceId.New());
    }
}

public readonly record struct InvoiceId(Guid Value)
{
    public static InvoiceId New() => new(Guid.NewGuid());
}
```

### Use Case 2: Multi-Party Revenue Sharing Without Cent Loss

```csharp
using EricksonLopez.ValueObjects;

public sealed class MarketplaceSettlementService
{
    public (Money PlatformFee, Money MerchantPayout, Money AffiliateCommission) SettleOrder(Money grossAmount)
    {
        // Split 10% platform fee, 85% merchant payout, 5% affiliate commission
        // Proportions: 10, 85, 5
        Money[] distribution = grossAmount.Allocate(10, 85, 5);

        return (
            PlatformFee: distribution[0],
            MerchantPayout: distribution[1],
            AffiliateCommission: distribution[2]
        );
    }
}
```

### Use Case 3: Country-Specific Electronic Invoice Verification

```csharp
using EricksonLopez.Result;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

public sealed class DominicanBillingValidator
{
    public Result<ElectronicNcf> ValidateFiscalDocument(string rncIssuer, string eNcfString)
    {
        var rncResult = Rnc.Create(rncIssuer);
        if (rncResult.IsFailure) return rncResult.Error;

        var eNcfResult = ElectronicNcf.Create(eNcfString);
        if (eNcfResult.IsFailure) return eNcfResult.Error;

        ElectronicNcf eNcf = eNcfResult.Value;
        if (eNcf.Type != EcfType.ElectronicCreditFiscal)
        {
            return Error.Validation("NCF.InvalidType", "Must be commercial tax credit e-CF (E31).");
        }

        return eNcf;
    }
}
```

### Use Case 4: Composite Address & Geographic Delivery Invariants

```csharp
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

public sealed class ShippingService
{
    public Result<Address> PrepareDestination(string street, string city, string state, string zip, string countryIso)
    {
        var countryResult = Country.Create(countryIso);
        if (countryResult.IsFailure) return countryResult.Error;

        var postalResult = PostalCode.Create(zip);
        if (postalResult.IsFailure) return postalResult.Error;

        return Address.Create(street, city, state, countryResult.Value, postalResult.Value);
    }
}
```

### Use Case 5: Zero-Allocation Entity Framework Core 10 Persistence

```csharp
using System;
using System.Globalization;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

public sealed class OrderEntity
{
    public Guid Id { get; set; }
    public Email CustomerEmail { get; set; }
    public Money TotalPrice { get; set; }
    public BusinessDate OrderDate { get; set; }
}

public sealed class AppDbContext : DbContext
{
    public DbSet<OrderEntity> Orders => Set<OrderEntity>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Pre-registers zero-reflection converters & comparers for all Core scalar/struct/string Value Objects
        configurationBuilder.ConfigureDomainValueObjects();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Map Money via HasConversion (Money's (decimal, CurrencyCode) constructor is internal)
        modelBuilder.Entity<OrderEntity>().Property(o => o.TotalPrice).HasConversion(
            static m => $"{m.Amount.ToString(CultureInfo.InvariantCulture)} {m.Currency.Value}",
            static s => Money.Parse(s, CultureInfo.InvariantCulture));
    }
}
```

### Use Case 6: High-Throughput Micro-ORM Dapper Queries

```csharp
using System;
using System.Data;
using System.Threading.Tasks;
using Dapper;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Dapper;

public sealed class OrderRepository
{
    static OrderRepository()
    {
        // Register all built-in Core Value Object Dapper TypeHandlers (Email, CurrencyCode, BusinessDate, etc.)
        ValueObjectTypeHandlers.RegisterAll();
    }

    public async Task<OrderRecord?> GetOrderAsync(IDbConnection db, Guid orderId)
    {
        const string sql = "SELECT CustomerEmail, Currency, OrderDate FROM Orders WHERE Id = @Id";
        return await db.QuerySingleOrDefaultAsync<OrderRecord>(sql, new { Id = orderId });
    }
}

public sealed record OrderRecord(Email CustomerEmail, CurrencyCode Currency, BusinessDate OrderDate);
```

---

## 🔌 Configuration & Integrations

### Entity Framework Core 10 Model Configuration

`EricksonLopez.ValueObjects.EntityFrameworkCore` provides transparent `ValueConverter` mappings ensuring database columns store raw primitive types (`TEXT`, `DECIMAL`, `INTEGER`) while the domain model works with strongly typed Value Objects:

```csharp
using EricksonLopez.ValueObjects.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

public class MyDbContext : DbContext
{
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Pre-registers zero-reflection ValueConverters and ValueObjectValueComparer<T> instances
        // for all Core scalar, struct, and string-backed Value Objects (Email, PhoneNumber,
        // CurrencyCode, BusinessDate, Percentage, TaxRate, DiscountRate, Quantity, DecimalQuantity,
        // CountryCode, MassWeight, DateRange, TimeRange, GeoCoordinate, PostalCode, IsoCountry, etc.)
        configurationBuilder.ConfigureDomainValueObjects();
    }
}
```

### Dapper Micro-ORM Type Handler Registration

Register custom type handlers during application startup in `Program.cs`:

```csharp
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Dapper;

// Register all built-in Core Value Object handlers at once
ValueObjectTypeHandlers.RegisterAll();

// Or register individual struct / string / class Value Objects explicitly
ValueObjectTypeHandler.RegisterStruct<Email, string>(Email.Create, e => e.Value, e => e.IsInitialized);
ValueObjectTypeHandler.RegisterStruct<CurrencyCode, string>(CurrencyCode.Create, c => c.Value, c => c.IsInitialized);
ValueObjectTypeHandler.RegisterString<PostalCode>(PostalCode.Create);
```

### System.Text.Json NativeAOT Converters

Configure JSON serialization options for ASP.NET Core or console applications:

```csharp
using System.Text.Json;
using EricksonLopez.ValueObjects.Serialization.Json;

var options = new JsonSerializerOptions();

// Registers the ValueObjectJsonConverterFactory for System.Text.Json serialization
options.AddValueObjectConverters();

// Serializes Money as {"amount": 100.50, "currency": "USD"}
// Serializes Email, PhoneNumber, RNC, RUT directly as native JSON strings
string json = JsonSerializer.Serialize(myOrder, options);
```

### Roslyn Diagnostic Analyzers

The `EricksonLopez.ValueObjects.Analyzers` package enforces DDD structural constraints and invariants at compile time:

| Diagnostic ID | Severity | Category | Description | Remediation |
|---|---|---|---|---|
| [`ELVO001`](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/rules/elvo001.md) | **Error** | `Architecture.Domain` | Value Objects must declare private or protected constructors. | Make constructor private and use a static `Create` factory. |
| [`ELVO002`](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/rules/elvo002.md) | **Error** | `Architecture.Domain` | Value Objects must provide a static `Create` factory method returning `Result`. | Declare a public static `Create` or `TryCreate` factory returning `Result<T>`. |
| [`ELVO003`](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/rules/elvo003.md) | **Error** | `Architecture.Domain` | Value Objects must be immutable (`readonly record struct` or `init`-only). | Convert mutable properties to `init;` or `get;` and fields to `readonly`. |
| [`ELVO004`](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/rules/elvo004.md) | **Error** | `Architecture.Domain` | Value Objects must not be initialized with `default(T)` or parameterless `new()`. | Replace `default` or `new T()` with explicit calls to `T.Create(...)`. |

---

## 🧪 Testing & Quality

### Semantic Domain Assertions

```csharp
using AwesomeAssertions;
using EricksonLopez.ValueObjects;
using Xunit;

public sealed class MoneyTests
{
    [Fact]
    public void Allocate_WhenSplitEvenly_ShouldConserveTotalAmount()
    {
        var money = Money.Create(100.00m, CurrencyCode.USD).Value;

        var parts = money.Allocate(1, 1, 1);

        parts.Should().HaveCount(3);
        (parts[0] + parts[1] + parts[2]).Should().Be(money);
    }
}
```

### Zero-Allocation Validation & Invariant Testing

```csharp
using System;
using AwesomeAssertions;
using EricksonLopez.ValueObjects;
using Xunit;

public sealed class AllocationTests
{
    [Fact]
    public void Money_Addition_ZeroHeapAllocation()
    {
        var m1 = Money.Create(50.00m, CurrencyCode.USD).Value;
        var m2 = Money.Create(25.00m, CurrencyCode.USD).Value;

        long before = GC.GetAllocatedBytesForCurrentThread();
        Money total = m1 + m2;
        long after = GC.GetAllocatedBytesForCurrentThread();

        (after - before).Should().Be(0); // Exactly 0 B allocated
    }
}
```

### Mutation Testing & Coverage Metrics

The codebase enforces strict mutation quality gates with **Stryker.NET** across all 14 `stryker-*-config.json` suites (`thresholds.break = 95%`, `low = 98%`, `high = 100%`):
- **Line Coverage Target**: ≥ 99% (`.codecov.yml` project target `99%`, patch target `90%`)
- **Mutation Gate**: **≥ 95%** per package (**95.98%** aggregate: `17,748` killed/timed out out of `18,492` valid mutants across all 14 packages — see [`docs/mutation-score.md`](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/mutation-score.md))

---

## ⚡ Performance Benchmarks

> **Measured Environment:** `BenchmarkDotNet v0.15.8`, `Windows 11 (10.0.26300.10251)`, `AMD Ryzen 7 9800X3D 4.70GHz (1 CPU, 8 logical and 8 physical cores)`, `.NET SDK 10.0.403`, `.NET 10.0.14 X64 RyuJIT x86-64-v4`

### Primary Operations & Memory Allocation Profile

| Operation | Backing Model | Mean Latency | Allocated Heap | Allocation Breakdown |
|---|---|---:|---:|---|
| `Domain_Create_Money` | `readonly record struct` | **14.26 ns** | **0 B** | Pure stack-allocated value type |
| `Domain_Money_Add` | `readonly record struct` | **17.80 ns** | **0 B** | Pure stack arithmetic |
| `Domain_Money_ApplyTax` | `readonly record struct` | **51.90 ns** | **0 B** | Pure stack decimal math |
| `Domain_Create_Percentage` | `readonly record struct` | **27.83 ns** | **0 B** | Pure stack decimal validation |
| `Domain_Parse_BusinessDate` | `readonly record struct` | **54.17 ns** | **0 B** | Zero-allocation `DateOnly` parse |
| `TryParse_Money_Span` | `readonly record struct` | **69.85 ns** | **0 B** | Span-based `ISpanParsable<Money>` |
| `TryFormat_Money_Span` | `readonly record struct` | **40.51 ns** | **0 B** | Span-based `ISpanFormattable` |
| `TryParse_TimeRange_Span` | `readonly record struct` | **15.65 ns** | **0 B** | Span-based interval parsing |
| `Domain_Money_Allocate` | `readonly record struct` | **231.73 ns** | **96 B** | Output `Money[3]` array only |
| `Parse_Cuit_Span` | `readonly record struct` (`string`-backed) | **17.72 ns** | **48 B** | Normalized `System.String` only (`0 B` wrapper) |
| `Parse_Cbu_Span` | `readonly record struct` (`string`-backed) | **19.70 ns** | **72 B** | Normalized `System.String` only (`0 B` wrapper) |
| `Domain_Create_Email` | `readonly record struct` (`string`-backed) | **151.07 ns** | **312 B** | Normalized `System.String` + validation (`0 B` wrapper) |
| `Parse_TenantCode_ValidObject` | `sealed record : StringValueObject<T>` + Dapper | **55.23 ns** | **24 B** | Immutable `record` instance (normalized input) |
| `Serialize_TenantCode` | `sealed record : StringValueObject<T>` + STJ | **48.95 ns** | **56 B** | NativeAOT UTF-8 JSON output string |
| `Deserialize_TenantCode` | `sealed record : StringValueObject<T>` + STJ | **102.29 ns** | **80 B** | Deserialized `StringValueObject` + UTF-8 decode |

### Allocation Profiles

- **Tier A — Zero Heap Allocation (`0 B`):** Pure numeric, monetary, temporal, spatial, interval, and integer-backed fiscal `readonly record struct` types (`Money` arithmetic, `CurrencyCode`, `Percentage`, `TaxRate`, `DiscountRate`, `Quantity`, `DecimalQuantity`, `BusinessDate`, `Range<T>`, `DateRange`, `TimeRange`, `GeoCoordinate`, `Rut`, `Cuit`, `Nit`, `RncStruct`).
- **Tier B — Zero Wrapper Overhead (`string`-Backed Structs):** `Email`, `PhoneNumber`, `Rfc`, `Curp`, `Ruc`, and `Cbu` are `readonly record struct` values that avoid wrapper class allocations and allocate only their canonical normalized `System.String` on creation.
- **Tier C — Reference-Type Records & Array Outputs:** `StringValueObject<T>` records (`Rnc`, `Cedula`, `PostalCode`, `Country`), composite aggregates (`Address`, `FullName`), and array-returning methods (`Money.Allocate`, `Money.Distribute`) perform deterministic heap allocations.

---

## 🌐 Compatibility & Technical Matrix

### Target Framework & NativeAOT Support Matrix

| Package | .NET Standard 2.0 | .NET 10.0 LTS | NativeAOT | Trimmable | Notes |
|---|:---:|:---:|:---:|:---:|---|
| `EricksonLopez.ValueObjects` | ❌ | ✅ | ✅ | ✅ | Zero heap allocations on numeric/temporal structs |
| `EricksonLopez.ValueObjects.Fiscal.DominicanRepublic` | ❌ | ✅ | ✅ | ✅ | Pure DGII statutory checksums; zero external dependencies |
| `EricksonLopez.ValueObjects.Fiscal.Chile` | ❌ | ✅ | ✅ | ✅ | Pure SII statutory checksums; zero external dependencies |
| `EricksonLopez.ValueObjects.Fiscal.Colombia` | ❌ | ✅ | ✅ | ✅ | Pure DIAN statutory checksums; zero external dependencies |
| `EricksonLopez.ValueObjects.Fiscal.Mexico` | ❌ | ✅ | ✅ | ✅ | Pure SAT CFDI 4.0 statutory checksums; zero external dependencies |
| `EricksonLopez.ValueObjects.Fiscal.Peru` | ❌ | ✅ | ✅ | ✅ | Pure SUNAT statutory checksums; zero external dependencies |
| `EricksonLopez.ValueObjects.Fiscal.Argentina` | ❌ | ✅ | ✅ | ✅ | Pure ARCA/AFIP statutory checksums; zero external dependencies |
| `EricksonLopez.ValueObjects.EntityFrameworkCore` | ❌ | ✅ | ⚠️ | ⚠️ | Pre-bound `ValueConverter`s are AOT-safe; upstream EF Core requires compiled models for full AOT (`EX-AOT-PARTIAL`) |
| `EricksonLopez.ValueObjects.Dapper` | ❌ | ✅ | ⚠️ | ⚠️ | `TypeHandler` implementations are AOT-safe; upstream `Dapper.SqlMapper.AddTypeHandler` uses `MakeGenericType` (`EX-AOT-PARTIAL`) |
| `EricksonLopez.ValueObjects.Serialization.Json` | ❌ | ⚠️ | ⚠️ | ✅ | `Partial` AOT (`EX-AOT-PARTIAL`): built-in & explicitly registered converters are reflection-free; un-registered custom types fall back to `MakeGenericType` + reflection |
| `EricksonLopez.ValueObjects.DomainPrimitives` | ❌ | ✅ | ✅ | ✅ | Interop bridge to `IDomainPrimitive` / `IStrongId` |
| `EricksonLopez.ValueObjects.Analyzers` | ✅ | ✅ (Host) | N/A | N/A | Roslyn Diagnostic Analyzers (`netstandard2.0` compile-time component) |
| `EricksonLopez.ValueObjects.Generators` | ✅ | ✅ (Host) | N/A | N/A | Incremental Source Generators (`netstandard2.0` compile-time component) |
| `EricksonLopez.ValueObjects.Testing` | ❌ | ✅ | ❌ | ❌ | FsCheck property-based testing generators (test-only, `EX-AOT-PARTIAL`) |

### Regulatory Fiscal Satellite Matrix

| Country | Statutory Agency | Identifier Types | Checksum Algorithm | Package |
|---|---|---|---|---|
| 🇩🇴 **Dominican Republic** | DGII | `Rnc`, `Cedula`, `Ncf`, `ElectronicNcf` (e-CF) | Modulo 11 / Modulo 10 (Luhn) | `EricksonLopez.ValueObjects.Fiscal.DominicanRepublic` |
| 🇨🇱 **Chile** | SII | `Rut`, `FiscalFolio`, `DteTypeCode` | Modulo 11 (Check digit 'K') | `EricksonLopez.ValueObjects.Fiscal.Chile` |
| 🇨🇴 **Colombia** | DIAN | `Nit`, `Cufe`, `Cude`, `Cune` | Modulo 11 / SHA-384 | `EricksonLopez.ValueObjects.Fiscal.Colombia` |
| 🇲🇽 **Mexico** | SAT CFDI 4.0 | `Rfc`, `Curp`, `FiscalUuid`, `IdCcp`, `Pedimento` | Modulo 11 / Modulo 10 | `EricksonLopez.ValueObjects.Fiscal.Mexico` |
| 🇵🇪 **Peru** | SUNAT | `Ruc`, `CpeIdentifier`, `UbigeoCode` | Modulo 11 / SUNAT Series | `EricksonLopez.ValueObjects.Fiscal.Peru` |
| 🇦🇷 **Argentina** | ARCA / AFIP | `Cuit`, `Cuil`, `Cbu`, `Cvu`, `Cae` | Modulo 11 / Modulo 10 | `EricksonLopez.ValueObjects.Fiscal.Argentina` |

> **Target Framework & Lifecycle Policy**: Pure `.NET 10` (`net10.0` Modern LTS) runtime floor with zero legacy polyfills and `Full` Native AOT & trimming compliance across Core, Fiscal satellites, and `DomainPrimitives` (`Serialization.Json` declares `EX-AOT-PARTIAL` because un-registered custom types fall back to `MakeGenericType` + reflection unless pre-registered via `RegisterConverter`/`RegisterSingleValueConverter`/`RegisterParsableConverter`; `EntityFrameworkCore` and `Dapper` declare `EX-AOT-PARTIAL` for upstream ORM registration; `Testing` is non-AOT test-only), alongside `.NET Standard 2.0` (`netstandard2.0`) exclusively for Roslyn analyzers and incremental source generators.

---

## 🏛️ Architecture & Design Principles

### Domain Flow & Invariant Pipeline

```mermaid
flowchart TD
    RawInput["Raw Input Primitive: string / decimal"] --> Factory["Static Factory: Create / TryCreate"]
    Factory --> InvariantCheck{"Invariant Valid?"}
    InvariantCheck -->|"No"| FailResult["Return Result.Failure with Specific Error"]
    InvariantCheck -->|"Yes"| Construct["Instantiate Immutable Value Object"]
    Construct --> StackInstance["Stack-Allocated Struct 0 B Heap"]
    StackInstance --> DomainLogic["Rich Domain Operations / Clean Architecture"]
```

### Type Hierarchy & Storage Model

```mermaid
flowchart TD
    IValueObject["IValueObject (Marker Interface)"] --> IValueObjectT["IValueObject&lt;TSelf&gt; : Equals(TSelf)"]
    IValueObjectT --> Money["Money (readonly record struct: decimal Amount, CurrencyCode Currency)"]
    IValueObjectT --> RangeT["Range&lt;T&gt; (readonly record struct: T Start, T End)"]
    IValueObjectT --> Rfc["Rfc (readonly record struct: string Value)"]
    IValueObjectT --> StringVo["StringValueObject&lt;TSelf&gt; (abstract record: string Value)"]
    StringVo --> Rnc["Rnc (sealed record : StringValueObject&lt;Rnc&gt;)"]
```

### Core Invariants

1. **Immutability by Construction**: Value Objects are deeply immutable. Once created, their internal state can never be modified.
2. **Value-Based Equality**: Two instances with identical internal properties are strictly equal (`==` and `.Equals()` return `true`).
3. **Self-Validation**: No Value Object can exist in an invalid state. Constructors are private and factory methods validate all invariants.
4. **Zero Heap Allocation**: Scalar numeric, monetary, and temporal primitives are declared as `readonly record struct` to eliminate GC allocation overhead.

---

## 🛡️ Best Practices & Anti-Patterns

| Scenario | ❌ Avoid | ✅ Recommended |
|---|---|---|
| **Instantiation** | Using `new Money(...)` or `default(Money)` | Using `Money.Create(...)` static factory returning `Result<Money>` |
| **Financial Calculations** | Dividing `.Amount` as raw decimal `amount / 3` | Using `Money.Allocate(...)` or `Money.Distribute(...)` to prevent cent loss |
| **Cross-Currency Arithmetic** | Adding or subtracting different currencies directly | Converting currency explicitly via `ExchangeRate.Convert(...)` |
| **Database Persistence** | Writing ad-hoc reflection-based converters | Using `ConfigureDomainValueObjects()` in EF Core or registered Dapper handlers |
| **Validation Handling** | Throwing `ArgumentException` on invalid user input | Returning structured `Result<T>` or `Result.Failure` at API boundaries |
| **PII & Secret Logging** | Interpolating `.Value` or logging parsable PII without masking | Using `email.ToMaskedString()` / `{Email:M}` for parsable PII; Tier-1 secrets (`PasswordHash`, `LicenseKey`) redact `ToString()` automatically |
| **Struct Initialization** | Relying on `default(Struct)` | Using official factory methods guarded by `ELVO004` |

---

## ⚠️ Troubleshooting & Common Pitfalls

> [!CAUTION]
> Bypassing domain factory methods or mutating value objects breaks DDD integrity and may cause silent data corruption or compilation errors enforced by Roslyn analyzers.

### 1. `DomainException` / `Money.CurrencyMismatch` on Cross-Currency Arithmetic

- **Symptom:** Runtime `DomainException` or failed `Result<Money>` (`Money.CurrencyMismatch`) when adding, subtracting, or comparing `Money` values of different currencies (e.g., `USD + EUR`).
- **Root Cause:** `Money` enforces strict ISO 4217 currency equality across arithmetic operators (`+`, `-`, `<`, `>`).
- **Resolution:** Use `.Add(...)` / `.Subtract(...)` for non-throwing `Result<Money>` error handling, or convert currencies explicitly via `ExchangeRate.Convert(...)` prior to operator arithmetic.

### 2. Cent Loss During Monetary Division

- **Symptom:** Rounding drift or missing remainder cents when splitting monetary amounts across multiple parties using `money.Amount / 3`.
- **Root Cause:** Raw `decimal` division truncates indivisible fractional minor units instead of preserving total value conservation.
- **Resolution:** Use `money.Allocate(1, 1, 1)` or `money.Distribute(3)` so remainder cents are deterministically distributed without loss.

### 3. Roslyn Compile Errors `ELVO001`–`ELVO003` on Custom Value Objects

- **Symptom:** Compile-time errors `ELVO001` (public constructor), `ELVO002` (missing static `Create` returning `Result`), or `ELVO003` (mutable property/non-readonly struct) in types implementing `ValueObject` or `[ValueObject]`.
- **Root Cause:** Domain Value Objects must enforce invariant construction through static factories and guarantee deep structural immutability.
- **Resolution:** Declare constructors `private` (or `protected` on abstract records), provide a `public static Result<T> Create(...)` factory, use `readonly record struct` or `init;`/`get;` properties, and avoid `set;` accessors.

### 4. `ELVO004`: Default Struct Initialization Bypassing Factories

- **Symptom:** Compile-time error `ELVO004` when using `default(Money)` or `new Email()`.
- **Root Cause:** Parameterless struct initialization bypasses static factory validation and produces uninitialized (`IsInitialized == false`) instances.
- **Resolution:** Instantiate every Value Object exclusively through its validated `Create(...)` or `TryCreate(...)` factory method.

---

## 🌐 Part of the EricksonLopez Ecosystem

Explore the modular [EricksonLopez .NET Ecosystem](https://ericksonlopez.dev) for enterprise architectures:

- ⚡ [**EricksonLopez.Result**](https://github.com/ericksonlopezf/dotnet-result) — Struct-based zero-allocation Result Pattern and Railway-Oriented Programming.
- 🧱 [**EricksonLopez.DomainPrimitives**](https://github.com/ericksonlopezf/dotnet-domain-primitives) — Zero-allocation scalar domain primitives, SmartEnums, and Roslyn generators.
- 🏛️ [**EricksonLopez.SharedKernel**](https://github.com/ericksonlopezf/dotnet-shared-kernel) — Foundational enterprise building blocks, strongly-typed IDs, and lazy domain event collection.
- 💎 **EricksonLopez.ValueObjects** — Immutable domain Value Objects, financial arithmetic, and multi-country fiscal satellites.
- 🔍 [**EricksonLopez.Specification**](https://github.com/ericksonlopezf/dotnet-specification) — Composable, NativeAOT-first Specification Pattern and multi-dialect SQL AST translation.
- 📬 [**EricksonLopez.Events**](https://github.com/ericksonlopezf/dotnet-events) — Enterprise integration event contracts, CloudEvents, and distributed messaging envelopes.
- 🔄 [**EricksonLopez.Mediator**](https://github.com/ericksonlopezf/dotnet-mediator) — Zero-allocation in-process mediator, validation, and CQRS pipeline behaviors.

---

## 🤝 Contributing

Contributions are welcome! Follow these steps to build and test locally:

### 1. Prerequisites

- [.NET SDK 10.0](https://dotnet.microsoft.com/download) (`global.json` pinned to `10.0.100`)
- Git 2.40+

### 2. Build Solution

```bash
dotnet build EricksonLopez.ValueObjects.slnx --configuration Release
```

### 3. Run Test Suite

```bash
dotnet test EricksonLopez.ValueObjects.slnx --configuration Release --no-build
```

### 4. Run Mutation Testing

```bash
dotnet tool install --global dotnet-stryker
dotnet stryker --config-file stryker-config.json
```

For guidelines on coding style, branch management, and pull request workflows, see:
- [**Contributing Guide**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/CONTRIBUTING.md)
- [**Code of Conduct**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/CODE_OF_CONDUCT.md)
- [**Security Policy**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/SECURITY.md)
- [**Support Guidelines**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/SUPPORT.md)
- [**Governance Model**](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/GOVERNANCE.md)

---

## 📄 License

Distributed under the [MIT License](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/LICENSE). Copyright © 2026 Erickson Lopez.
