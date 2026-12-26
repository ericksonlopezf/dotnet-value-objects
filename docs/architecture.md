# Architecture & Design Blueprint

> **Architecture Style:** Pure Domain-Driven Design (DDD) · Clean Architecture · Native AOT-First · Archetype I

---

## 1. Package Topology & Unidirectional Dependencies

The solution strictly adheres to the Dependency Inversion Principle. `EricksonLopez.ValueObjects` sits at the center depending only on `EricksonLopez.Result`, while fiscal satellites, persistence adapters, serialization converters, bridges, testing arbitraries, and Roslyn components depend inward.

```mermaid
flowchart TD
    ResultPkg["EricksonLopez.Result (L0)"]
    DomAbs["EricksonLopez.DomainPrimitives.Abstractions (L0)"]
    Core["EricksonLopez.ValueObjects (Domain Kernel)"]
    FiscalDR["Fiscal.DominicanRepublic"]
    FiscalOther["Fiscal Satellites (AR / CL / CO / MX / PE)"]
    EF["EntityFrameworkCore"]
    Dapper["Dapper"]
    Json["Serialization.Json"]
    Bridge["DomainPrimitives Bridge"]
    Testing["Testing (FsCheck Arbitraries)"]
    Roslyn["Analyzers (ELVO001-004) & Generators"]

    Core --> ResultPkg
    FiscalDR --> Core
    FiscalOther --> Core
    EF --> Core
    Dapper --> Core
    Json --> Core
    Bridge --> Core
    Bridge --> DomAbs
    Testing --> Core
    Testing --> FiscalDR
    Roslyn -.->|"Compile-Time Analysis & .g.cs"| Core
```

---

## 2. End-to-End Pipeline Flow (Archetype I)

```mermaid
flowchart LR
    Raw["Raw Input (Span / string / decimal)"] --> Factory["Static Factory (Create / TryParse)"]
    Factory -->|"Valid"| Immutable["Immutable VO (readonly record struct / record)"]
    Factory -->|"Invalid"| Failure["Result.Failure (Error.Validation)"]
    Immutable --> Ops["Domain Operations (Money.Allocate / Range / Rates)"]
    Ops --> Adapters["Boundary Adapters (JsonSerializerContext / EF Core 10 / Dapper)"]
```

---

## 3. Runtime Validation & Serialization Sequence

```mermaid
sequenceDiagram
    participant Caller as Application Handler
    participant Factory as Money.Create(...)
    participant Gen as ShowcaseJsonContext
    participant Store as EF Core / Dapper

    Caller->>Factory: Pass raw amount and CurrencyCode
    Factory->>Factory: Validate bounds, decimals, IsInitialized
    alt Valid Invariants
        Factory-->>Caller: Result.Success(Money)
        Caller->>Gen: Serialize via JsonSerializerContext
        Gen-->>Caller: UTF-8 JSON (Zero Reflection)
        Caller->>Store: Persist via ValueConverter / TypeHandler
        Store-->>Caller: Reconstituted Money
    else Invariant Violation
        Factory-->>Caller: Result.Failure(Error.Validation)
    end
```

---

## 4. Value Object Lifecycle & Initialization States

```mermaid
stateDiagram-v2
    [*] --> Uninitialized : "default(T) flagged by ELVO004"
    [*] --> Validating : "Call Create(...) or TryParse(...)"
    Validating --> Rejected : "Invariant or Checksum Failure"
    Validating --> Initialized : "IsInitialized == true"
    Initialized --> Transformed : "Pure Operation (Add / Allocate / ConvertTo)"
    Transformed --> Initialized : "New Immutable Instance"
    Initialized --> Persisted : "EF Core / Dapper / STJ AOT"
    Persisted --> Initialized : "Reconstitute / Hydrate / Read"
    Rejected --> [*]
```

---

## 5. Structural Contract Model

```mermaid
classDiagram
    class IValueObject {
        <<interface>>
    }
    class IValueObject_TSelf {
        <<interface>>
    }
    class ValueObject {
        <<abstract record>>
    }
    class SingleValueObject {
        <<abstract record>>
        +TValue Value
    }
    class StringValueObject {
        <<abstract record>>
        #bool IsSensitive
        #string Mask
    }
    class Money {
        <<readonly record struct>>
        +decimal Amount
        +CurrencyCode Currency
        +bool IsInitialized
        +Create() Result
        +Allocate() Money[]
    }

    IValueObject <|-- IValueObject_TSelf
    IValueObject_TSelf <|.. ValueObject
    ValueObject <|-- SingleValueObject
    SingleValueObject <|-- StringValueObject
    IValueObject_TSelf <|.. Money
```

---

## 6. Error & Decision Routing Tree

```mermaid
flowchart TD
    Entry["Caller Submits Raw Value"] --> IsDefault{"Struct == default(T)?"}
    IsDefault -->|"Yes (Caught at Compile-Time by ELVO004)"| FailInit["Fail Closed: Uninitialized Error / DomainException"]
    IsDefault -->|"No"| Validate{"Passes Format, Range & Checksum?"}
    Validate -->|"No"| ReturnResult["Return Result.Failure(Error.Validation) without Throwing"]
    Validate -->|"Yes"| Success["Return Result.Success(Immutable VO)"]
    Success --> Op{"Operation Type?"}
    Op -->|"Monadic (Add / TryMultiply / Convert)"| ReturnMonadic["Return Result&lt;T&gt;"]
    Op -->|"Operator (+ / - / Allocate)"| SameCurrency{"Currencies Match?"}
    SameCurrency -->|"Yes"| ReturnVal["Return New Immutable Value"]
    SameCurrency -->|"No"| ThrowDomain["Throw DomainException"]
```

---

## 7. Hybrid Memory & Allocation Layout

Numeric, monetary, temporal, interval, and integer-backed fiscal types (`Money`, `CurrencyCode`, `Percentage`, `TaxRate`, `BusinessDate`, `Range<T>`, `Rut`, `Cuit`, `RncStruct`, `EncfStruct`) are implemented as `readonly record struct` instances residing on the thread stack (`0 B` heap allocation). String-backed structs (`Email`, `PhoneNumber`, `Rfc`, `Curp`) eliminate wrapper class overhead and allocate only their canonical normalized `System.String`, while `StringValueObject<TSelf>` records (`Rnc`, `Cedula`, `PostalCode`) and multi-field composites (`Address`, `FullName`) use immutable reference-type records.
