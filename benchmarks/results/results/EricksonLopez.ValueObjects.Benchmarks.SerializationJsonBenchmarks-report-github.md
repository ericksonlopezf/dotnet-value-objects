```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.91GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 11.0.100
  [Host] : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4


```
| Method                  | Job       | Runtime   | Mean | Error | Ratio | RatioSD | Alloc Ratio |
|------------------------ |---------- |---------- |-----:|------:|------:|--------:|------------:|
| Serialize_TenantCode    | .NET 10.0 | .NET 10.0 |   NA |    NA |     ? |       ? |           ? |
| Serialize_TenantCode    | .NET 8.0  | .NET 8.0  |   NA |    NA |     ? |       ? |           ? |
| Serialize_TenantCode    | .NET 9.0  | .NET 9.0  |   NA |    NA |     ? |       ? |           ? |
|                         |           |           |      |       |       |         |             |
| Deserialize_TenantCode  | .NET 10.0 | .NET 10.0 |   NA |    NA |     ? |       ? |           ? |
| Deserialize_TenantCode  | .NET 8.0  | .NET 8.0  |   NA |    NA |     ? |       ? |           ? |
| Deserialize_TenantCode  | .NET 9.0  | .NET 9.0  |   NA |    NA |     ? |       ? |           ? |
|                         |           |           |      |       |       |         |             |
| Serialize_CompanyName   | .NET 10.0 | .NET 10.0 |   NA |    NA |     ? |       ? |           ? |
| Serialize_CompanyName   | .NET 8.0  | .NET 8.0  |   NA |    NA |     ? |       ? |           ? |
| Serialize_CompanyName   | .NET 9.0  | .NET 9.0  |   NA |    NA |     ? |       ? |           ? |
|                         |           |           |      |       |       |         |             |
| Deserialize_CompanyName | .NET 10.0 | .NET 10.0 |   NA |    NA |     ? |       ? |           ? |
| Deserialize_CompanyName | .NET 8.0  | .NET 8.0  |   NA |    NA |     ? |       ? |           ? |
| Deserialize_CompanyName | .NET 9.0  | .NET 9.0  |   NA |    NA |     ? |       ? |           ? |
|                         |           |           |      |       |       |         |             |
| Serialize_Range         | .NET 10.0 | .NET 10.0 |   NA |    NA |     ? |       ? |           ? |
| Serialize_Range         | .NET 8.0  | .NET 8.0  |   NA |    NA |     ? |       ? |           ? |
| Serialize_Range         | .NET 9.0  | .NET 9.0  |   NA |    NA |     ? |       ? |           ? |
|                         |           |           |      |       |       |         |             |
| Deserialize_Range       | .NET 10.0 | .NET 10.0 |   NA |    NA |     ? |       ? |           ? |
| Deserialize_Range       | .NET 8.0  | .NET 8.0  |   NA |    NA |     ? |       ? |           ? |
| Deserialize_Range       | .NET 9.0  | .NET 9.0  |   NA |    NA |     ? |       ? |           ? |

Benchmarks with issues:
  SerializationJsonBenchmarks.Serialize_TenantCode: .NET 10.0(Runtime=.NET 10.0, Toolchain=net10.0)
  SerializationJsonBenchmarks.Serialize_TenantCode: .NET 8.0(Runtime=.NET 8.0, Toolchain=net8.0)
  SerializationJsonBenchmarks.Serialize_TenantCode: .NET 9.0(Runtime=.NET 9.0, Toolchain=net9.0)
  SerializationJsonBenchmarks.Deserialize_TenantCode: .NET 10.0(Runtime=.NET 10.0, Toolchain=net10.0)
  SerializationJsonBenchmarks.Deserialize_TenantCode: .NET 8.0(Runtime=.NET 8.0, Toolchain=net8.0)
  SerializationJsonBenchmarks.Deserialize_TenantCode: .NET 9.0(Runtime=.NET 9.0, Toolchain=net9.0)
  SerializationJsonBenchmarks.Serialize_CompanyName: .NET 10.0(Runtime=.NET 10.0, Toolchain=net10.0)
  SerializationJsonBenchmarks.Serialize_CompanyName: .NET 8.0(Runtime=.NET 8.0, Toolchain=net8.0)
  SerializationJsonBenchmarks.Serialize_CompanyName: .NET 9.0(Runtime=.NET 9.0, Toolchain=net9.0)
  SerializationJsonBenchmarks.Deserialize_CompanyName: .NET 10.0(Runtime=.NET 10.0, Toolchain=net10.0)
  SerializationJsonBenchmarks.Deserialize_CompanyName: .NET 8.0(Runtime=.NET 8.0, Toolchain=net8.0)
  SerializationJsonBenchmarks.Deserialize_CompanyName: .NET 9.0(Runtime=.NET 9.0, Toolchain=net9.0)
  SerializationJsonBenchmarks.Serialize_Range: .NET 10.0(Runtime=.NET 10.0, Toolchain=net10.0)
  SerializationJsonBenchmarks.Serialize_Range: .NET 8.0(Runtime=.NET 8.0, Toolchain=net8.0)
  SerializationJsonBenchmarks.Serialize_Range: .NET 9.0(Runtime=.NET 9.0, Toolchain=net9.0)
  SerializationJsonBenchmarks.Deserialize_Range: .NET 10.0(Runtime=.NET 10.0, Toolchain=net10.0)
  SerializationJsonBenchmarks.Deserialize_Range: .NET 8.0(Runtime=.NET 8.0, Toolchain=net8.0)
  SerializationJsonBenchmarks.Deserialize_Range: .NET 9.0(Runtime=.NET 9.0, Toolchain=net9.0)
