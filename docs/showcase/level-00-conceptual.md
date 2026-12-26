# Level 00: Conceptual & Invariant Foundation

> **Source Mirror:** [`samples/EricksonLopez.ValueObjects.Samples/Levels/Level00_Conceptual.cs`](../../samples/EricksonLopez.ValueObjects.Samples/Levels/Level00_Conceptual.cs)  
> **Module:** Architectural Principles, Primitive Obsession Contrast & Hybrid Memory Layout

---

## 1. What Problem `EricksonLopez.ValueObjects` Solves

1. **Primitive Obsession**: Raw `string` and `decimal` parameters allow semantic swaps (`TaxRate` passed as `DiscountRate`, `USD` added to `EUR`).
2. **Scattered Validation**: Without factory gates, invariant checks leak across controllers, handlers, and repositories.
3. **GC Heap Pressure**: Traditional class wrappers allocate on every arithmetic operation; `readonly record struct` value objects execute on the stack with `0 B` heap allocations.
4. **PII & Secret Exposure**: Unprotected logs leak emails, phone numbers, and hashes; `[SensitiveData]` provides automatic secret redaction and explicit `:M` / `ToMaskedString()` masking.

## 2. Executable Invariant Contrast

```csharp
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

Money usd = Money.Create(100.00m, CurrencyCode.USD).Value;
Money eur = Money.Create(50.00m, CurrencyCode.EUR).Value;

// Fails safely at domain boundary without throwing exceptions
Result<Money> invalidCrossSum = usd.Add(eur);
// invalidCrossSum.IsFailure == true, Code == "Money.CurrencyMismatch"
```
