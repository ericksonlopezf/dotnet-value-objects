# Performance & Allocation Architecture

> **Memory Footprints, GC Zero-Allocation Guarantees & Low-Latency Execution**

---

## 1. Zero-Allocation Guarantees

Scalar numeric, monetary, temporal, interval, spatial, and integer-backed fiscal types (`Money`, `CurrencyCode`, `Percentage`, `TaxRate`, `DiscountRate`, `Quantity`, `DecimalQuantity`, `Range<T>`, `DateRange`, `TimeRange`, `BusinessDate`, `GeoCoordinate`, `Rut`, `Cuit`, `Nit`, `RncStruct`, `EncfStruct`) are `readonly record struct` value types. They reside on the stack or inline within containing entity layouts, producing **0 B GC heap allocation** on construction, arithmetic, and span parsing/formatting.

String-backed `readonly record struct` types (`Email`, `PhoneNumber`, `Rfc`, `Curp`, `Ruc`, `Cbu`) eliminate wrapper object allocations and allocate only their normalized `System.String` payload, while `StringValueObject<T>` reference records (`Rnc`, `Cedula`, `PostalCode`, `Country`) and array-returning methods (`Money.Allocate`) perform deterministic heap allocations.

---

## 2. Measured Execution & Benchmark Suite

Execute the BenchmarkDotNet suite locally with:

```bash
dotnet run --project benchmarks/EricksonLopez.ValueObjects.Benchmarks/EricksonLopez.ValueObjects.Benchmarks.csproj --configuration Release --framework net10.0 -- --filter "*" --runtimes net10.0
```

Empirically measured on `BenchmarkDotNet v0.15.8`, `AMD Ryzen 7 9800X3D 4.70GHz (1 CPU, 8 logical and 8 physical cores)`, `.NET 10.0.14 X64 RyuJIT x86-64-v4`:

- `Domain_Create_Money`: **14.26 ns** (`0 B` allocated)
- `Domain_Money_Add`: **17.80 ns** (`0 B` allocated)
- `Domain_Money_ApplyTax`: **51.90 ns** (`0 B` allocated)
- `TryParse_Money_Span`: **69.85 ns** (`0 B` allocated)
- `TryFormat_Money_Span`: **40.51 ns** (`0 B` allocated)
- `Domain_Money_Allocate` (3 parts): **231.73 ns** (`96 B` output `Money[3]` array)
- `Domain_Create_Email`: **151.07 ns** (`312 B` normalized string + validation)

See [Benchmark Results Baseline](benchmark-results.md) for full measured tables across `ValueObjectBenchmarks`, `ParsingBenchmarks`, `SerializationJsonBenchmarks`, and `DapperTypeHandlerBenchmarks`.

---

## 3. High-Throughput Guidelines

1. **Pass Structs by ReadOnly Reference**: When passing `Money` or `Range<T>` through deep call stacks, use `in` modifiers where beneficial.
2. **Use Span Parsing**: Leverage `ISpanParsable<T>` overloads (`TryParse(ReadOnlySpan<char>, ...)`) to parse from request buffers without creating intermediate strings.
3. **Prefer Arithmetic Over Repeated Array Splits in Tight Loops**: `Money` `+`, `-`, and `ApplyPercentage` allocate `0 B`, whereas `Money.Allocate` allocates its output `Money[]` array.
4. **Use Dapper TypeHandlers**: Invoke `ValueObjectTypeHandlers.RegisterAll()` at startup to register pre-bound `SqlMapper.TypeHandler<T>` adapters without reflection overhead during SQL reads.
