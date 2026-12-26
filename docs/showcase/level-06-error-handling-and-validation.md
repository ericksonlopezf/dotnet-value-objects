# Level 06: Fault Models, Error Handling & Domain Contracts

> **Source Mirror:** [`samples/EricksonLopez.ValueObjects.Samples/Levels/Level06_ErrorHandlingAndValidation.cs`](../../samples/EricksonLopez.ValueObjects.Samples/Levels/Level06_ErrorHandlingAndValidation.cs)  
> **Module:** Composite Error Aggregation, `Result.Match`, `Percentage` API & `DomainException` Guards

---

## 1. Functional Error Aggregation & Fallback Matching

```csharp
using System.Collections.Generic;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

List<Error> errors = [];
Result<Email> emailRes = Email.Create("invalid-email");
if (emailRes.IsFailure) errors.Add(emailRes.Error);

Result<Percentage> pctRes = Percentage.Create(150.0m);
Percentage effective = pctRes.Match(
    onSuccess: valid => valid,
    onFailure: _ => Percentage.Zero);
```

## 2. `DomainException.ThrowIf` Guard Clauses

```csharp
using EricksonLopez.ValueObjects;

int parts = 0;
DomainException.ThrowIf(parts <= 0, $"Cannot distribute Money into {parts} parts.");
```
