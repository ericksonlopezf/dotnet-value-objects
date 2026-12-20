```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 11.0.101
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 8.0  : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v4
  .NET 9.0  : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v4


```
| Method                      | Job       | Runtime   | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |---------- |---------- |----------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| Parse_Percentage_String     | .NET 10.0 | .NET 10.0 |  42.88 ns | 0.103 ns | 0.092 ns |  0.74 |    0.00 |      - |         - |          NA |
| Parse_Percentage_String     | .NET 8.0  | .NET 8.0  |  57.93 ns | 0.255 ns | 0.226 ns |  1.00 |    0.01 |      - |         - |          NA |
| Parse_Percentage_String     | .NET 9.0  | .NET 9.0  |  53.97 ns | 0.242 ns | 0.227 ns |  0.93 |    0.01 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| Parse_Percentage_Span       | .NET 10.0 | .NET 10.0 |  42.92 ns | 0.273 ns | 0.256 ns |  0.56 |    0.00 |      - |         - |          NA |
| Parse_Percentage_Span       | .NET 8.0  | .NET 8.0  |  77.06 ns | 0.373 ns | 0.330 ns |  1.00 |    0.01 |      - |         - |          NA |
| Parse_Percentage_Span       | .NET 9.0  | .NET 9.0  |  70.11 ns | 0.135 ns | 0.127 ns |  0.91 |    0.00 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| TryParse_Percentage_Span    | .NET 10.0 | .NET 10.0 |  40.00 ns | 0.089 ns | 0.075 ns |  0.63 |    0.00 |      - |         - |          NA |
| TryParse_Percentage_Span    | .NET 8.0  | .NET 8.0  |  63.80 ns | 0.333 ns | 0.295 ns |  1.00 |    0.01 |      - |         - |          NA |
| TryParse_Percentage_Span    | .NET 9.0  | .NET 9.0  |  52.76 ns | 0.238 ns | 0.211 ns |  0.83 |    0.00 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| Parse_Cuit_String           | .NET 10.0 | .NET 10.0 |  41.81 ns | 0.125 ns | 0.110 ns |  0.81 |    0.00 | 0.0005 |      48 B |        1.00 |
| Parse_Cuit_String           | .NET 8.0  | .NET 8.0  |  51.58 ns | 0.137 ns | 0.122 ns |  1.00 |    0.00 | 0.0005 |      48 B |        1.00 |
| Parse_Cuit_String           | .NET 9.0  | .NET 9.0  |  42.98 ns | 0.064 ns | 0.057 ns |  0.83 |    0.00 | 0.0005 |      48 B |        1.00 |
|                             |           |           |           |          |          |       |         |        |           |             |
| Parse_Cuit_Span             | .NET 10.0 | .NET 10.0 |  46.83 ns | 0.219 ns | 0.194 ns |  0.90 |    0.01 | 0.0005 |      48 B |        1.00 |
| Parse_Cuit_Span             | .NET 8.0  | .NET 8.0  |  51.96 ns | 0.282 ns | 0.264 ns |  1.00 |    0.01 | 0.0005 |      48 B |        1.00 |
| Parse_Cuit_Span             | .NET 9.0  | .NET 9.0  |  42.87 ns | 0.075 ns | 0.070 ns |  0.83 |    0.00 | 0.0005 |      48 B |        1.00 |
|                             |           |           |           |          |          |       |         |        |           |             |
| Parse_Cuit_Utf8             | .NET 10.0 | .NET 10.0 |  50.55 ns | 0.202 ns | 0.189 ns |  0.88 |    0.01 | 0.0005 |      48 B |        1.00 |
| Parse_Cuit_Utf8             | .NET 8.0  | .NET 8.0  |  57.51 ns | 0.437 ns | 0.388 ns |  1.00 |    0.01 | 0.0005 |      48 B |        1.00 |
| Parse_Cuit_Utf8             | .NET 9.0  | .NET 9.0  |  53.91 ns | 0.088 ns | 0.078 ns |  0.94 |    0.01 | 0.0005 |      48 B |        1.00 |
|                             |           |           |           |          |          |       |         |        |           |             |
| TryParse_Cuit_Utf8          | .NET 10.0 | .NET 10.0 |  48.41 ns | 0.177 ns | 0.148 ns |  0.81 |    0.00 | 0.0005 |      48 B |        1.00 |
| TryParse_Cuit_Utf8          | .NET 8.0  | .NET 8.0  |  59.99 ns | 0.248 ns | 0.232 ns |  1.00 |    0.01 | 0.0005 |      48 B |        1.00 |
| TryParse_Cuit_Utf8          | .NET 9.0  | .NET 9.0  |  51.82 ns | 0.071 ns | 0.067 ns |  0.86 |    0.00 | 0.0005 |      48 B |        1.00 |
|                             |           |           |           |          |          |       |         |        |           |             |
| Parse_Cbu_String            | .NET 10.0 | .NET 10.0 |        NA |       NA |       NA |     ? |       ? |     NA |        NA |           ? |
| Parse_Cbu_String            | .NET 8.0  | .NET 8.0  |        NA |       NA |       NA |     ? |       ? |     NA |        NA |           ? |
| Parse_Cbu_String            | .NET 9.0  | .NET 9.0  |        NA |       NA |       NA |     ? |       ? |     NA |        NA |           ? |
|                             |           |           |           |          |          |       |         |        |           |             |
| Parse_Cbu_Span              | .NET 10.0 | .NET 10.0 |        NA |       NA |       NA |     ? |       ? |     NA |        NA |           ? |
| Parse_Cbu_Span              | .NET 8.0  | .NET 8.0  |        NA |       NA |       NA |     ? |       ? |     NA |        NA |           ? |
| Parse_Cbu_Span              | .NET 9.0  | .NET 9.0  |        NA |       NA |       NA |     ? |       ? |     NA |        NA |           ? |
|                             |           |           |           |          |          |       |         |        |           |             |
| Parse_Cbu_Utf8              | .NET 10.0 | .NET 10.0 |        NA |       NA |       NA |     ? |       ? |     NA |        NA |           ? |
| Parse_Cbu_Utf8              | .NET 8.0  | .NET 8.0  |        NA |       NA |       NA |     ? |       ? |     NA |        NA |           ? |
| Parse_Cbu_Utf8              | .NET 9.0  | .NET 9.0  |        NA |       NA |       NA |     ? |       ? |     NA |        NA |           ? |
|                             |           |           |           |          |          |       |         |        |           |             |
| Parse_Money_String          | .NET 10.0 | .NET 10.0 |  79.22 ns | 0.105 ns | 0.093 ns |  0.80 |    0.00 |      - |         - |          NA |
| Parse_Money_String          | .NET 8.0  | .NET 8.0  |  99.27 ns | 0.414 ns | 0.387 ns |  1.00 |    0.01 |      - |         - |          NA |
| Parse_Money_String          | .NET 9.0  | .NET 9.0  |  85.66 ns | 0.274 ns | 0.229 ns |  0.86 |    0.00 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| Parse_Money_Span            | .NET 10.0 | .NET 10.0 |  84.53 ns | 0.333 ns | 0.278 ns |  0.86 |    0.00 |      - |         - |          NA |
| Parse_Money_Span            | .NET 8.0  | .NET 8.0  |  98.03 ns | 0.310 ns | 0.242 ns |  1.00 |    0.00 |      - |         - |          NA |
| Parse_Money_Span            | .NET 9.0  | .NET 9.0  |  83.56 ns | 0.196 ns | 0.183 ns |  0.85 |    0.00 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| TryParse_Money_Span         | .NET 10.0 | .NET 10.0 |  70.13 ns | 0.228 ns | 0.190 ns |  0.76 |    0.00 |      - |         - |          NA |
| TryParse_Money_Span         | .NET 8.0  | .NET 8.0  |  92.11 ns | 0.293 ns | 0.274 ns |  1.00 |    0.00 |      - |         - |          NA |
| TryParse_Money_Span         | .NET 9.0  | .NET 9.0  |  78.92 ns | 0.297 ns | 0.278 ns |  0.86 |    0.00 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| TryFormat_Money_Span        | .NET 10.0 | .NET 10.0 |  51.34 ns | 0.149 ns | 0.132 ns |  1.14 |    0.01 |      - |         - |          NA |
| TryFormat_Money_Span        | .NET 8.0  | .NET 8.0  |  45.09 ns | 0.249 ns | 0.233 ns |  1.00 |    0.01 |      - |         - |          NA |
| TryFormat_Money_Span        | .NET 9.0  | .NET 9.0  |  48.82 ns | 0.392 ns | 0.367 ns |  1.08 |    0.01 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| Parse_DateRange_String      | .NET 10.0 | .NET 10.0 | 199.52 ns | 0.688 ns | 0.610 ns |  0.92 |    0.00 |      - |         - |          NA |
| Parse_DateRange_String      | .NET 8.0  | .NET 8.0  | 217.52 ns | 0.307 ns | 0.257 ns |  1.00 |    0.00 |      - |         - |          NA |
| Parse_DateRange_String      | .NET 9.0  | .NET 9.0  | 207.71 ns | 0.495 ns | 0.463 ns |  0.95 |    0.00 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| Parse_DateRange_Span        | .NET 10.0 | .NET 10.0 | 201.62 ns | 0.844 ns | 0.790 ns |  0.89 |    0.00 |      - |         - |          NA |
| Parse_DateRange_Span        | .NET 8.0  | .NET 8.0  | 226.73 ns | 1.021 ns | 0.905 ns |  1.00 |    0.01 |      - |         - |          NA |
| Parse_DateRange_Span        | .NET 9.0  | .NET 9.0  | 209.20 ns | 1.323 ns | 1.237 ns |  0.92 |    0.01 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| TryParse_DateRange_Span     | .NET 10.0 | .NET 10.0 | 200.71 ns | 1.636 ns | 1.530 ns |  0.89 |    0.01 |      - |         - |          NA |
| TryParse_DateRange_Span     | .NET 8.0  | .NET 8.0  | 226.18 ns | 1.172 ns | 1.096 ns |  1.00 |    0.01 |      - |         - |          NA |
| TryParse_DateRange_Span     | .NET 9.0  | .NET 9.0  | 205.91 ns | 0.380 ns | 0.355 ns |  0.91 |    0.00 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| Parse_TimeRange_String      | .NET 10.0 | .NET 10.0 | 266.25 ns | 0.536 ns | 0.475 ns |  1.02 |    0.00 |      - |         - |          NA |
| Parse_TimeRange_String      | .NET 8.0  | .NET 8.0  | 261.57 ns | 0.504 ns | 0.394 ns |  1.00 |    0.00 |      - |         - |          NA |
| Parse_TimeRange_String      | .NET 9.0  | .NET 9.0  | 261.22 ns | 0.316 ns | 0.296 ns |  1.00 |    0.00 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| Parse_TimeRange_Span        | .NET 10.0 | .NET 10.0 | 264.83 ns | 0.633 ns | 0.561 ns |  1.01 |    0.00 |      - |         - |          NA |
| Parse_TimeRange_Span        | .NET 8.0  | .NET 8.0  | 260.98 ns | 0.325 ns | 0.271 ns |  1.00 |    0.00 |      - |         - |          NA |
| Parse_TimeRange_Span        | .NET 9.0  | .NET 9.0  | 259.55 ns | 1.266 ns | 1.184 ns |  0.99 |    0.00 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| TryParse_TimeRange_Span     | .NET 10.0 | .NET 10.0 | 259.74 ns | 0.677 ns | 0.633 ns |  1.00 |    0.00 |      - |         - |          NA |
| TryParse_TimeRange_Span     | .NET 8.0  | .NET 8.0  | 258.61 ns | 0.613 ns | 0.479 ns |  1.00 |    0.00 |      - |         - |          NA |
| TryParse_TimeRange_Span     | .NET 9.0  | .NET 9.0  | 256.76 ns | 0.815 ns | 0.723 ns |  0.99 |    0.00 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| Parse_GeoCoordinate_String  | .NET 10.0 | .NET 10.0 | 105.73 ns | 0.642 ns | 0.600 ns |  0.79 |    0.01 |      - |         - |          NA |
| Parse_GeoCoordinate_String  | .NET 8.0  | .NET 8.0  | 134.34 ns | 0.486 ns | 0.454 ns |  1.00 |    0.00 |      - |         - |          NA |
| Parse_GeoCoordinate_String  | .NET 9.0  | .NET 9.0  | 116.28 ns | 0.579 ns | 0.541 ns |  0.87 |    0.00 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| Parse_GeoCoordinate_Span    | .NET 10.0 | .NET 10.0 | 108.11 ns | 0.440 ns | 0.412 ns |  0.73 |    0.00 |      - |         - |          NA |
| Parse_GeoCoordinate_Span    | .NET 8.0  | .NET 8.0  | 147.44 ns | 0.811 ns | 0.759 ns |  1.00 |    0.01 |      - |         - |          NA |
| Parse_GeoCoordinate_Span    | .NET 9.0  | .NET 9.0  | 124.12 ns | 0.464 ns | 0.434 ns |  0.84 |    0.01 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| TryParse_GeoCoordinate_Span | .NET 10.0 | .NET 10.0 | 100.86 ns | 0.561 ns | 0.525 ns |  0.71 |    0.01 |      - |         - |          NA |
| TryParse_GeoCoordinate_Span | .NET 8.0  | .NET 8.0  | 142.65 ns | 1.377 ns | 1.288 ns |  1.00 |    0.01 |      - |         - |          NA |
| TryParse_GeoCoordinate_Span | .NET 9.0  | .NET 9.0  | 123.35 ns | 0.510 ns | 0.452 ns |  0.86 |    0.01 |      - |         - |          NA |

Benchmarks with issues:
  ParsingBenchmarks.Parse_Cbu_String: .NET 10.0(Runtime=.NET 10.0, Toolchain=net10.0)
  ParsingBenchmarks.Parse_Cbu_String: .NET 8.0(Runtime=.NET 8.0, Toolchain=net8.0)
  ParsingBenchmarks.Parse_Cbu_String: .NET 9.0(Runtime=.NET 9.0, Toolchain=net9.0)
  ParsingBenchmarks.Parse_Cbu_Span: .NET 10.0(Runtime=.NET 10.0, Toolchain=net10.0)
  ParsingBenchmarks.Parse_Cbu_Span: .NET 8.0(Runtime=.NET 8.0, Toolchain=net8.0)
  ParsingBenchmarks.Parse_Cbu_Span: .NET 9.0(Runtime=.NET 9.0, Toolchain=net9.0)
  ParsingBenchmarks.Parse_Cbu_Utf8: .NET 10.0(Runtime=.NET 10.0, Toolchain=net10.0)
  ParsingBenchmarks.Parse_Cbu_Utf8: .NET 8.0(Runtime=.NET 8.0, Toolchain=net8.0)
  ParsingBenchmarks.Parse_Cbu_Utf8: .NET 9.0(Runtime=.NET 9.0, Toolchain=net9.0)
