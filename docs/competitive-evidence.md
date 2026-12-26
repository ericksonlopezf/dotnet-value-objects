# Competitive Evidence & Benchmark Methodology

> **Reproducible Benchmark Suite (`benchmarks/EricksonLopez.ValueObjects.Benchmarks`)**

---

## 1. Reproducible Benchmark Suite

All performance and memory allocation claims in `EricksonLopez.ValueObjects` are backed by `[MemoryDiagnoser]` benchmarks in `benchmarks/EricksonLopez.ValueObjects.Benchmarks/`:

- **`ValueObjectBenchmarks`**: Compares `class`, `record class`, `readonly struct`, and `readonly record struct` layouts alongside `Domain_Create_Money`, `Domain_Create_Percentage`, `Domain_Equals_Money`, `Domain_Money_Add`, `Domain_Money_ApplyTax`, `Domain_Money_Allocate`, `Domain_Create_Email`, and `Domain_Parse_BusinessDate`.
- **`ParsingBenchmarks`**: Measures `string`, `ReadOnlySpan<char>`, and `ReadOnlySpan<byte>` (`IUtf8SpanParsable<T>`) parsing throughput across `Cuit`, `Cbu`, and Core primitives.
- **`SerializationBenchmarks`**: Measures `System.Text.Json`, Dapper `TypeHandler`, and EF Core `ValueConverter` round-trip throughput.

To reproduce measurements on your own hardware:

```bash
dotnet run --configuration Release --framework net10.0 \
  --project benchmarks/EricksonLopez.ValueObjects.Benchmarks -- --filter "*"
```

---

## 2. Verified Allocation Invariants by Benchmark Method

| Benchmark Method (`ValueObjectBenchmarks`) | Operation | Backing Layout | Verified Heap Allocation | Notes |
|---|---|---|---:|---|
| `Create_Struct` / `Create_RecordStruct` | Pre-normalized struct construction | `readonly (record) struct` | **0 B** | Stack value copy only |
| `Create_Class` / `Create_RecordClass` | Reference wrapper construction | `sealed (record) class` | **24–32 B** (x64) | Managed object header + field pointer |
| `Domain_Create_Money` | `Money.Create(100.50m, CurrencyCode.USD)` | `readonly record struct` | **0 B** | Validated stack `Result<Money>` |
| `Domain_Create_Percentage` | `Percentage.Create(18.5m)` | `readonly record struct` | **0 B** | Validated stack `Result<Percentage>` |
| `Domain_Equals_Money` | `_money1 == _money2` | `readonly record struct` | **0 B** | Direct value equality |
| `Domain_Money_Add` | `_money1.Add(_money2)` | `readonly record struct` | **0 B** | Currency-checked stack addition |
| `Domain_Money_ApplyTax` | `_money1.ApplyPercentage(_percentage)` | `readonly record struct` | **0 B** | Banker's-rounded stack multiplication |
| `Domain_Parse_BusinessDate` | `BusinessDate.Parse("2026-08-16", InvariantCulture)` | `readonly record struct` | **0 B** | Span-parsed `DateOnly` struct |
| `Domain_Money_Allocate` | `_money1.Allocate(1, 2, 3)` | `Money[]` return | **96 B** (x64) | Allocates only the 3-element `Money[]` result array |
| `Domain_Create_Email` | `Email.Create(RawEmail)` | `readonly record struct` (`string`-backed) | **> 0 B** | `0 B` struct wrapper; allocates normalized string & `MailAddress` validation state |

---

## 3. Architectural Conclusion

`EricksonLopez.ValueObjects` eliminates wrapper-object heap allocations on numeric, monetary, temporal, and integer-backed fiscal hot paths (`0 B`), while keeping string-backed and composite Value Objects completely transparent, immutable, and NativeAOT-compatible.
