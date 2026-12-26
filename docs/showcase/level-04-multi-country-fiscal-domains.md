# Level 04: Multi-Country Fiscal Domains & Compile-Time Tooling

> **Source Mirror:** [`samples/EricksonLopez.ValueObjects.Samples/Levels/Level04_MultiCountryFiscalDomains.cs`](../../samples/EricksonLopez.ValueObjects.Samples/Levels/Level04_MultiCountryFiscalDomains.cs)  
> **Module:** 6 LATAM Fiscal Satellites + `[ValueObject]` Source Generator & Roslyn Analyzers (`ELVO001`–`ELVO004`)

---

## 1. Six Latin American Fiscal Satellites

```csharp
using System;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Fiscal.Argentina;
using EricksonLopez.ValueObjects.Fiscal.Chile;
using EricksonLopez.ValueObjects.Fiscal.Colombia;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;
using EricksonLopez.ValueObjects.Fiscal.Mexico;
using EricksonLopez.ValueObjects.Fiscal.Peru;

Rnc doRnc = Rnc.Create("1-31-88073-8").Value;
Rfc mxRfc = Rfc.Create("ABC680524P76").Value;
Nit coNit = Nit.Create("800197268-4").Value;
Cuit arCuit = Cuit.Create("20-12345678-6").Value;
Rut clRut = Rut.Create("76.192.083-9").Value;
Ruc peRuc = Ruc.Parse("10456789019"u8, null);
```

## 2. Compile-Time Source Generation & Analyzer Enforcement

Decorating `partial` types with `[ValueObject(GenerateConversionOperators = true, GeneratePersistenceHooks = true)]` synthesizes `IParsable<T>`, `ISpanParsable<T>`, `<T>JsonConverter`, `<T>DapperTypeHandler`, `<T>ValueConverter`, and explicit conversion operators while `ELVO001`–`ELVO004` enforce private constructors, static `Create`, immutability, and no `default(T)`.
