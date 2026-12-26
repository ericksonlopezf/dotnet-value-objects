# Benchmark Plan & Performance Methodology

> **BenchmarkDotNet Execution Plan on .NET 10.0 LTS**

---

## 1. Objectives

1. Quantify execution latency and GC heap allocations for all core Value Objects.
2. Verify zero-allocation guarantees on mathematical and parsing hot paths.
3. Track performance regressions across pull requests and framework upgrades.

---

## 2. Benchmark Categories

- **Financial Arithmetic**: `Money.Create`, `Money.Add`, `Money.Subtract`, `Money.Allocate`, `Money.Distribute`.
- **String Primitives & Parsing**: `Email.Create`, `PhoneNumber.Create`, `Address.Create`, `Range<T>.Contains`.
- **Fiscal Tax Satellites**: `Rnc.Create` (DO), `Rut.Create` (CL), `Nit.Create` (CO), `Rfc.Create` (MX), `Ruc.Create` (PE), `Cuit.Create` (AR).
- **Serialization & Persistence**: `System.Text.Json` serialization vs EF Core / Dapper type mapping.

---

## 3. Configuration & Hardware Baseline

- **Hardware**: AMD Ryzen 7 9800X3D 4.70GHz (1 CPU, 8 logical and 8 physical cores).
- **Runtime**: .NET 10.0.14 (`net10.0`, X64 RyuJIT x86-64-v4, BenchmarkDotNet v0.15.8).
- **Diagnoser**: `[MemoryDiagnoser]` enabled on all benchmarks.
