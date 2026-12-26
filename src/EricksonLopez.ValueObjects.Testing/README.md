# EricksonLopez.ValueObjects.Testing

FsCheck property-based `Arbitrary<T>` generators and deterministic shrinkers for `EricksonLopez.ValueObjects` (`Money`, `Percentage`) and Dominican Republic fiscal primitives (`Rnc`, `Cedula`, `DominicanTaxIdArbitrary`), targeting `.NET 10 LTS` (`net10.0`, test-only package with `IsAotCompatible=false` due to `FsCheck`).

> **Full Ecosystem Documentation:** [Repository README](https://github.com/ericksonlopezf/dotnet-value-objects#readme) | [Official Docs](https://github.com/ericksonlopezf/dotnet-value-objects/tree/main/docs) | [Web Portal](https://ericksonlopez.dev/value-objects)

## Installation

```bash
dotnet add package EricksonLopez.ValueObjects.Testing
```

## Quick Start

```csharp
using System;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Testing.Arbitraries;
using FsCheck;
using FsCheck.Fluent;

// Property-based invariant check for Fowler's proportional Money allocation
Prop.ForAll(MoneyArbitrary.Generate(CurrencyCode.USD), money =>
{
    Money[] allocated = money.Allocate(50, 30, 20);
    return (allocated[0] + allocated[1] + allocated[2]) == money;
}).QuickCheckThrowOnFailure();

// Property-based check against valid DGII Modulo-11 RNC strings
Prop.ForAll(RncArbitrary.GenerateValid(), rawRnc =>
    EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.Rnc.Create(rawRnc).IsSuccess)
    .QuickCheckThrowOnFailure();
```

## Key Types & Capabilities

| Type / Extension | Responsibility | Native AOT |
|---|---|:---:|
| `MoneyArbitrary` | Generates and shrinks valid `Money` values (`Generate`, `GenerateMultiCurrency`) across 0–6 decimal scales and ISO 4217 currencies | ❌ Test-only (`FsCheck`) |
| `PercentageArbitrary` | Generates and shrinks boundary-weighted `Percentage` values (`0%`–`100%`) up to 6 decimal places | ❌ Test-only (`FsCheck`) |
| `RncArbitrary` | Generates and shrinks valid and checksum-corrupted 9-digit Dominican DGII Modulo-11 RNC strings (`GenerateValid`, `GenerateInvalid`) | ❌ Test-only (`FsCheck`) |
| `CedulaArbitrary` | Generates and shrinks valid and checksum-corrupted 11-digit Dominican JCE Modulo-10 Luhn Cedula strings (`GenerateValid`, `GenerateInvalid`) | ❌ Test-only (`FsCheck`) |
| `DominicanTaxIdArbitrary` | Generates and shrinks weighted unions (60% RNC / 40% Cedula) of valid and invalid Dominican tax IDs (`GenerateValid`, `GenerateInvalid`) | ❌ Test-only (`FsCheck`) |
| `TaxIdArbitrary` | Convenience alias delegating `GenerateValid()` and `GenerateInvalid()` to `DominicanTaxIdArbitrary` | ❌ Test-only (`FsCheck`) |
