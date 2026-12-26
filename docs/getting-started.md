# Getting Started with EricksonLopez.ValueObjects

> **Ecosystem:** `EricksonLopez.ValueObjects` | **Target Framework:** `.NET 10.0 LTS` (`net10.0`; `netstandard2.0` for Roslyn tooling) | **Runtime:** Native AOT-First (`Full` on Core/Fiscal/Json/DomainPrimitives; `EX-AOT-PARTIAL` on EF Core/Dapper)

---

## 1. Overview

`EricksonLopez.ValueObjects` provides immutable, allocation-free corporate and multi-country fiscal Value Objects for Domain-Driven Design (DDD) in .NET. Every Value Object enforces its domain invariants at construction time via the `Result<T>` pattern (`EricksonLopez.Result`), eliminating primitive obsession and control-flow exceptions.

---

## 2. Package Ecosystem & Installation

Install the core package and optional fiscal or persistence satellites:

```bash
# Core corporate Value Objects (Money, CurrencyCode, Email, PhoneNumber, Percentage, Range<T>, GeoCoordinate, etc.)
dotnet add package EricksonLopez.ValueObjects

# Multi-country Latin American Fiscal Satellites
dotnet add package EricksonLopez.ValueObjects.Fiscal.DominicanRepublic
dotnet add package EricksonLopez.ValueObjects.Fiscal.Mexico
dotnet add package EricksonLopez.ValueObjects.Fiscal.Colombia
dotnet add package EricksonLopez.ValueObjects.Fiscal.Argentina
dotnet add package EricksonLopez.ValueObjects.Fiscal.Chile
dotnet add package EricksonLopez.ValueObjects.Fiscal.Peru

# Persistence & Serialization Adapters
dotnet add package EricksonLopez.ValueObjects.EntityFrameworkCore
dotnet add package EricksonLopez.ValueObjects.Dapper
dotnet add package EricksonLopez.ValueObjects.Serialization.Json
```

---

## 3. Core Usage Patterns

All projects follow Principle 2 (*Explicitness over magic*) with `<ImplicitUsings>disable</ImplicitUsings>`.

### 3.1 Creating and Validating Corporate Value Objects

```csharp
using System;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

// 1. Validated Email with automatic normalization and PII masking (ADR-013)
Result<Email> emailResult = Email.Create("Alice.Smith@EricksonLopez.dev");
if (emailResult.IsSuccess)
{
    Email email = emailResult.Value;
    Console.WriteLine($"Canonical: {email.Value}");        // alice.smith@ericksonlopez.dev
    Console.WriteLine($"Masked:    {email.ToMaskedString()}"); // a***@ericksonlopez.dev
}

// 2. Searchable Encryption via Deterministic Blind Index
Result<Email> indexedEmail = Email.CreateWithBlindIndex(
    "alice.smith@ericksonlopez.dev",
    normalized => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
        System.Text.Encoding.UTF8.GetBytes(normalized))));

// 3. Fowler-compliant Money Arithmetic & Penny-Exact Allocation (RFC-0003)
Money subtotal = Money.Create(100.00m, CurrencyCode.USD).Value;
Percentage taxRate = Percentage.Create(18.0m).Value;
Money tax = subtotal.ApplyPercentage(taxRate);
Money total = subtotal + tax;

Money[] installments = total.Allocate(1, 1, 1); // 3-way split without losing a single cent
```

### 3.2 Multi-Country Fiscal Compliance

```csharp
using System;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;
using EricksonLopez.ValueObjects.Fiscal.Mexico;

// Dominican Republic (DGII): RNC, Cedula, NCF, e-NCF
Result<Rnc> rnc = Rnc.Create("1-31-88073-8");
Result<ElectronicNcf> encf = ElectronicNcf.Create("E310000000001");

// Mexico (SAT CFDI 4.0): RFC, CURP, CfdiUsageCode, TaxRegimeCode
Result<Rfc> rfc = Rfc.Create("ABC680524P76");
```

---

## 4. Persistence & Serialization Integration

### 4.1 Entity Framework Core

```csharp
using EricksonLopez.ValueObjects.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

public sealed class BillingDbContext : DbContext
{
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.ConfigureDomainValueObjects();
        base.ConfigureConventions(configurationBuilder);
    }
}
```

### 4.2 Dapper TypeHandlers

```csharp
using EricksonLopez.ValueObjects.Dapper;

// Register all Core corporate Value Object Dapper TypeHandlers at startup
ValueObjectTypeHandlers.RegisterAll();
```

### 4.3 System.Text.Json (Native AOT Compatible)

```csharp
using System.Text.Json;
using EricksonLopez.ValueObjects.Serialization.Json;

var jsonOptions = new JsonSerializerOptions().AddValueObjectConverters();
```

---

## 5. Next Steps

- **[Quickstart Guide](quickstart.md)** — 5-minute setup summary.
- **[Cookbook](cookbook.md)** — Complete implementation recipes for domain modeling and persistence.
- **[FAQ](faq.md)** — Answers to common architectural and regulatory questions.
- **[Troubleshooting](troubleshooting.md)** — Diagnostic codes, validation errors, and Native AOT guidance.
