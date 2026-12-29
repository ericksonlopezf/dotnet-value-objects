# Benchmark Results Baseline

> **Empirical Performance Baseline for `EricksonLopez.ValueObjects`**

---

## 1. Core Domain, Parsing, Serialization & Dapper Benchmarks

```text
BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
AMD Ryzen 7 9800X3D 4.70GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 10.0.403
  [Host]     : .NET 10.0.14 (10.0.14, 10.0.1426.52326), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 10.0.14 (10.0.14, 10.0.1426.52326), X64 RyuJIT x86-64-v4
```

| Suite | Method | Mean | Error | StdDev | Gen0 | Allocated |
|---|---|---:|---:|---:|---:|---:|
| `ValueObjectBenchmarks` | `Create_Struct` | **0.0001 ns** | 0.0005 ns | 0.0004 ns | - | **0 B** |
| `ValueObjectBenchmarks` | `Create_RecordStruct` | **0.0020 ns** | 0.0048 ns | 0.0043 ns | - | **0 B** |
| `ValueObjectBenchmarks` | `Domain_Create_Money` | **14.26 ns** | 0.15 ns | 0.14 ns | - | **0 B** |
| `ValueObjectBenchmarks` | `Domain_Money_Add` | **17.80 ns** | 0.17 ns | 0.16 ns | - | **0 B** |
| `ValueObjectBenchmarks` | `Domain_Money_ApplyTax` | **51.90 ns** | 0.40 ns | 0.37 ns | - | **0 B** |
| `ValueObjectBenchmarks` | `Domain_Create_Percentage` | **27.83 ns** | 0.18 ns | 0.16 ns | - | **0 B** |
| `ValueObjectBenchmarks` | `Domain_Parse_BusinessDate` | **54.17 ns** | 0.76 ns | 0.71 ns | - | **0 B** |
| `ValueObjectBenchmarks` | `Domain_Money_Allocate` | **231.73 ns** | 2.70 ns | 2.53 ns | 0.0019 | **96 B** |
| `ValueObjectBenchmarks` | `Domain_Create_Email` | **151.07 ns** | 2.50 ns | 2.21 ns | 0.0062 | **312 B** |
| `ParsingBenchmarks` | `TryParse_TimeRange_Span` | **15.65 ns** | 0.16 ns | 0.13 ns | - | **0 B** |
| `ParsingBenchmarks` | `TryParse_Percentage_Span` | **29.52 ns** | 0.25 ns | 0.22 ns | - | **0 B** |
| `ParsingBenchmarks` | `TryFormat_Money_Span` | **40.51 ns** | 0.37 ns | 0.34 ns | - | **0 B** |
| `ParsingBenchmarks` | `TryParse_Money_Span` | **69.85 ns** | 0.57 ns | 0.54 ns | - | **0 B** |
| `ParsingBenchmarks` | `Parse_Cuit_Span` | **17.72 ns** | 0.20 ns | 0.19 ns | 0.0010 | **48 B** |
| `ParsingBenchmarks` | `Parse_Cbu_Span` | **19.70 ns** | 0.39 ns | 0.39 ns | 0.0014 | **72 B** |
| `SerializationJsonBenchmarks` | `Serialize_TenantCode` | **48.95 ns** | 0.50 ns | 0.47 ns | 0.0011 | **56 B** |
| `SerializationJsonBenchmarks` | `Deserialize_TenantCode` | **102.29 ns** | 1.13 ns | 1.05 ns | 0.0015 | **80 B** |
| `DapperTypeHandlerBenchmarks` | `Parse_TenantCode_ValidObject` | **55.23 ns** | 0.30 ns | 0.28 ns | 0.0005 | **24 B** |
| `DapperTypeHandlerBenchmarks` | `Parse_TenantCode_Null` | **0.20 ns** | 0.02 ns | 0.02 ns | - | **0 B** |

> Regression baseline thresholds are enforced in PRs via `scripts/verify-benchmark-gate.ps1` against `benchmarks/results/baseline.json` (<= 5% latency regression and `0 B` heap allocation on hot-path struct operations). Note that the canonical `benchmarks/results/baseline.json` captures full Windows 11 / AMD Ryzen 7 9800X3D `.NET 10.0.14` runs, whereas the automated Linux CI `benchmarks/results/results/*-report-github.md` artifacts (Ubuntu 26.04.1 LTS / Intel Xeon Platinum 8573C, `.NET 10.0.16` alongside `.NET 8.0.34` and `.NET 9.0.23`) report measured rows for `ValueObjectBenchmarks` and `ParsingBenchmarks` (except `Parse_Cbu_*` `NA`) and `NA` rows for `DapperTypeHandlerBenchmarks` and `SerializationJsonBenchmarks`.
