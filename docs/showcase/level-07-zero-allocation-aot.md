# Level 07: Zero-Allocation & Native AOT Serialization

> **Source Mirror:** [`samples/EricksonLopez.ValueObjects.Samples/Levels/Level07_ZeroAllocationAot.cs`](../../samples/EricksonLopez.ValueObjects.Samples/Levels/Level07_ZeroAllocationAot.cs)  
> **Module:** `ReadOnlySpan<char>` Parsing, `ISpanFormattable`, Heap Measurement & `ShowcaseJsonContext`

---

## 1. Zero-Allocation Span Parsing & Formatting

```csharp
using System;
using EricksonLopez.ValueObjects;

TaxRate.TryParse("18.50".AsSpan(), null, out TaxRate tax);
Money amount = Money.Create(1234.567m, CurrencyCode.USD).Value;
Span<char> buf = stackalloc char[64];
amount.TryFormat(buf, out int written, "N2".AsSpan(), null);
```

## 2. Native AOT `JsonSerializerContext`

```csharp
using System.Text.Json;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Samples.Support;
using EricksonLopez.ValueObjects.Serialization.Json;

JsonSerializerOptions opts = new JsonSerializerOptions().AddValueObjectConverters();
opts.Converters.Add(new ShipmentTagJsonConverter());
opts.Converters.Add(new WarehouseZoneCodeJsonConverter());

var aotContext = new ShowcaseJsonContext(opts);
string json = JsonSerializer.Serialize(Money.USD(499.95m), aotContext.Money);
Money roundTripped = JsonSerializer.Deserialize(json, aotContext.Money);
```
