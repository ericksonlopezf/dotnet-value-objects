# Functional Domain Map

> **Canonical Invariant & Transition Reference:** See [`docs/showcase/functional-map.md`](showcase/functional-map.md) for the complete Archetype I transition pipeline, the 5 formal invariant axes, and per-transition contracts.

---

## 1. End-to-End Archetype I Domain Flow

```mermaid
flowchart LR
    Input["Raw Input (string / Span / decimal)"] --> Guard["Factory Gate (Create / StringPipeline)"]
    Guard -->|"Valid"| VO["Immutable Value Object (struct / record)"]
    Guard -->|"Invalid"| Err["Result.Failure (Error.Validation)"]
    VO --> Compose["Composition (Money.Allocate / Range / Rates)"]
    Compose --> Boundary["AOT Adapters (STJ / EF Core 10 / Dapper / DomainPrimitives)"]
```

## 2. Package Responsibility Hierarchy

```text
EricksonLopez.ValueObjects (Archetype I — Domain Primitives & Metaprogramming)
├── Core Abstractions (IValueObject, IValueObject<TSelf>, ValueObject, SingleValueObject, StringValueObject)
├── Financial & Commercial Domain
│   ├── Money, TripleMoney, CurrencyCode, ExchangeRate
│   ├── Percentage, TaxRate, DiscountRate
│   └── PaymentTermSchedule, StandardPaymentTerm, DateDrivenPaymentTerm, SpanishMoneyInWords
├── Contact, Geographic & Logistics Domain
│   ├── Email, PhoneNumber, ContactInfo, WebsiteUrl, FullName
│   ├── Country, CountryCode, IsoCountry (249 entries), PostalCode, Address, GeoCoordinate
│   └── MassWeight, PhysicalDimensions, ProductDimensions, Barcode, RetailScaleBarcodeParser
├── Temporal & Hierarchical Domain
│   ├── Range<T>, BusinessDate, DateRange, TimeRange
│   └── HierarchyPath, UnitConversionFactor, DecimalQuantity, Quantity
├── Multi-Country Fiscal Satellites (Argentina, Chile, Colombia, DominicanRepublic, Mexico, Peru)
├── Compile-Time Roslyn Tooling
│   ├── Analyzers (ELVO001, ELVO002, ELVO003, ELVO004)
│   └── Generators (ValueObjectIncrementalGenerator for [ValueObject])
└── Boundary & Verification Satellites
    ├── EntityFrameworkCore, Dapper, Serialization.Json (Native AOT)
    ├── DomainPrimitives (IDomainPrimitive / IStrongId / Error bridge)
    └── Testing (FsCheck Arbitraries)
```
