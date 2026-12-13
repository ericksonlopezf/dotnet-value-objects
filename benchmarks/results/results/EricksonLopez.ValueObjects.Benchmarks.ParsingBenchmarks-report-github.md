```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.19GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 11.0.100
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 8.0  : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v4
  .NET 9.0  : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v4


```
| Method                      | Job       | Runtime   | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |---------- |---------- |----------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| Parse_Percentage_String     | .NET 10.0 | .NET 10.0 |  27.77 ns | 0.298 ns | 0.279 ns |  0.74 |    0.01 |      - |         - |          NA |
| Parse_Percentage_String     | .NET 8.0  | .NET 8.0  |  37.65 ns | 0.212 ns | 0.198 ns |  1.00 |    0.01 |      - |         - |          NA |
| Parse_Percentage_String     | .NET 9.0  | .NET 9.0  |  34.86 ns | 0.629 ns | 0.588 ns |  0.93 |    0.02 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| Parse_Percentage_Span       | .NET 10.0 | .NET 10.0 |  26.47 ns | 0.482 ns | 0.691 ns |  0.53 |    0.01 |      - |         - |          NA |
| Parse_Percentage_Span       | .NET 8.0  | .NET 8.0  |  50.24 ns | 0.416 ns | 0.369 ns |  1.00 |    0.01 |      - |         - |          NA |
| Parse_Percentage_Span       | .NET 9.0  | .NET 9.0  |  47.69 ns | 0.638 ns | 0.566 ns |  0.95 |    0.01 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| TryParse_Percentage_Span    | .NET 10.0 | .NET 10.0 |  22.51 ns | 0.144 ns | 0.128 ns |  0.61 |    0.01 |      - |         - |          NA |
| TryParse_Percentage_Span    | .NET 8.0  | .NET 8.0  |  37.20 ns | 0.348 ns | 0.326 ns |  1.00 |    0.01 |      - |         - |          NA |
| TryParse_Percentage_Span    | .NET 9.0  | .NET 9.0  |  37.17 ns | 0.097 ns | 0.081 ns |  1.00 |    0.01 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| Parse_Cuit_String           | .NET 10.0 | .NET 10.0 |  27.64 ns | 0.259 ns | 0.243 ns |  0.96 |    0.01 | 0.0029 |      48 B |        1.00 |
| Parse_Cuit_String           | .NET 8.0  | .NET 8.0  |  28.91 ns | 0.128 ns | 0.107 ns |  1.00 |    0.01 | 0.0029 |      48 B |        1.00 |
| Parse_Cuit_String           | .NET 9.0  | .NET 9.0  |  27.55 ns | 0.170 ns | 0.133 ns |  0.95 |    0.01 | 0.0029 |      48 B |        1.00 |
|                             |           |           |           |          |          |       |         |        |           |             |
| Parse_Cuit_Span             | .NET 10.0 | .NET 10.0 |  29.86 ns | 0.187 ns | 0.175 ns |  1.03 |    0.01 | 0.0029 |      48 B |        1.00 |
| Parse_Cuit_Span             | .NET 8.0  | .NET 8.0  |  28.98 ns | 0.239 ns | 0.211 ns |  1.00 |    0.01 | 0.0029 |      48 B |        1.00 |
| Parse_Cuit_Span             | .NET 9.0  | .NET 9.0  |  28.40 ns | 0.531 ns | 0.496 ns |  0.98 |    0.02 | 0.0029 |      48 B |        1.00 |
|                             |           |           |           |          |          |       |         |        |           |             |
| Parse_Cuit_Utf8             | .NET 10.0 | .NET 10.0 |  31.88 ns | 0.261 ns | 0.218 ns |  0.94 |    0.01 | 0.0029 |      48 B |        1.00 |
| Parse_Cuit_Utf8             | .NET 8.0  | .NET 8.0  |  33.82 ns | 0.159 ns | 0.149 ns |  1.00 |    0.01 | 0.0029 |      48 B |        1.00 |
| Parse_Cuit_Utf8             | .NET 9.0  | .NET 9.0  |  34.50 ns | 0.626 ns | 0.555 ns |  1.02 |    0.02 | 0.0029 |      48 B |        1.00 |
|                             |           |           |           |          |          |       |         |        |           |             |
| TryParse_Cuit_Utf8          | .NET 10.0 | .NET 10.0 |  31.29 ns | 0.232 ns | 0.217 ns |  0.94 |    0.01 | 0.0029 |      48 B |        1.00 |
| TryParse_Cuit_Utf8          | .NET 8.0  | .NET 8.0  |  33.40 ns | 0.302 ns | 0.282 ns |  1.00 |    0.01 | 0.0029 |      48 B |        1.00 |
| TryParse_Cuit_Utf8          | .NET 9.0  | .NET 9.0  |  32.35 ns | 0.431 ns | 0.360 ns |  0.97 |    0.01 | 0.0029 |      48 B |        1.00 |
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
| Parse_Money_String          | .NET 10.0 | .NET 10.0 |  45.84 ns | 0.358 ns | 0.335 ns |  0.81 |    0.01 |      - |         - |          NA |
| Parse_Money_String          | .NET 8.0  | .NET 8.0  |  56.86 ns | 0.249 ns | 0.233 ns |  1.00 |    0.01 |      - |         - |          NA |
| Parse_Money_String          | .NET 9.0  | .NET 9.0  |  53.48 ns | 0.985 ns | 1.011 ns |  0.94 |    0.02 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| Parse_Money_Span            | .NET 10.0 | .NET 10.0 |  50.33 ns | 0.341 ns | 0.302 ns |  0.90 |    0.01 |      - |         - |          NA |
| Parse_Money_Span            | .NET 8.0  | .NET 8.0  |  56.05 ns | 0.534 ns | 0.417 ns |  1.00 |    0.01 |      - |         - |          NA |
| Parse_Money_Span            | .NET 9.0  | .NET 9.0  |  52.70 ns | 0.197 ns | 0.174 ns |  0.94 |    0.01 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| TryParse_Money_Span         | .NET 10.0 | .NET 10.0 |  38.82 ns | 0.330 ns | 0.309 ns |  0.73 |    0.01 |      - |         - |          NA |
| TryParse_Money_Span         | .NET 8.0  | .NET 8.0  |  52.83 ns | 0.338 ns | 0.316 ns |  1.00 |    0.01 |      - |         - |          NA |
| TryParse_Money_Span         | .NET 9.0  | .NET 9.0  |  50.30 ns | 1.022 ns | 1.094 ns |  0.95 |    0.02 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| TryFormat_Money_Span        | .NET 10.0 | .NET 10.0 |  32.71 ns | 0.307 ns | 0.288 ns |  1.20 |    0.01 |      - |         - |          NA |
| TryFormat_Money_Span        | .NET 8.0  | .NET 8.0  |  27.21 ns | 0.121 ns | 0.113 ns |  1.00 |    0.01 |      - |         - |          NA |
| TryFormat_Money_Span        | .NET 9.0  | .NET 9.0  |  26.66 ns | 0.133 ns | 0.118 ns |  0.98 |    0.01 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| Parse_DateRange_String      | .NET 10.0 | .NET 10.0 | 136.23 ns | 0.616 ns | 0.576 ns |  0.98 |    0.02 |      - |         - |          NA |
| Parse_DateRange_String      | .NET 8.0  | .NET 8.0  | 139.49 ns | 2.667 ns | 2.365 ns |  1.00 |    0.02 |      - |         - |          NA |
| Parse_DateRange_String      | .NET 9.0  | .NET 9.0  | 153.90 ns | 1.980 ns | 1.852 ns |  1.10 |    0.02 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| Parse_DateRange_Span        | .NET 10.0 | .NET 10.0 | 137.47 ns | 0.636 ns | 0.564 ns |  1.01 |    0.01 |      - |         - |          NA |
| Parse_DateRange_Span        | .NET 8.0  | .NET 8.0  | 136.38 ns | 0.927 ns | 0.867 ns |  1.00 |    0.01 |      - |         - |          NA |
| Parse_DateRange_Span        | .NET 9.0  | .NET 9.0  | 144.16 ns | 0.380 ns | 0.297 ns |  1.06 |    0.01 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| TryParse_DateRange_Span     | .NET 10.0 | .NET 10.0 | 139.04 ns | 1.065 ns | 0.997 ns |  1.02 |    0.01 |      - |         - |          NA |
| TryParse_DateRange_Span     | .NET 8.0  | .NET 8.0  | 136.89 ns | 0.375 ns | 0.313 ns |  1.00 |    0.00 |      - |         - |          NA |
| TryParse_DateRange_Span     | .NET 9.0  | .NET 9.0  | 145.51 ns | 2.910 ns | 3.464 ns |  1.06 |    0.02 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| Parse_TimeRange_String      | .NET 10.0 | .NET 10.0 | 189.25 ns | 0.725 ns | 0.643 ns |  1.00 |    0.01 |      - |         - |          NA |
| Parse_TimeRange_String      | .NET 8.0  | .NET 8.0  | 190.05 ns | 1.151 ns | 1.077 ns |  1.00 |    0.01 |      - |         - |          NA |
| Parse_TimeRange_String      | .NET 9.0  | .NET 9.0  | 197.39 ns | 3.863 ns | 4.744 ns |  1.04 |    0.03 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| Parse_TimeRange_Span        | .NET 10.0 | .NET 10.0 | 189.20 ns | 1.289 ns | 1.205 ns |  1.00 |    0.01 |      - |         - |          NA |
| Parse_TimeRange_Span        | .NET 8.0  | .NET 8.0  | 189.06 ns | 0.478 ns | 0.447 ns |  1.00 |    0.00 |      - |         - |          NA |
| Parse_TimeRange_Span        | .NET 9.0  | .NET 9.0  | 194.98 ns | 3.057 ns | 2.860 ns |  1.03 |    0.01 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| TryParse_TimeRange_Span     | .NET 10.0 | .NET 10.0 | 184.81 ns | 0.913 ns | 0.854 ns |  0.98 |    0.01 |      - |         - |          NA |
| TryParse_TimeRange_Span     | .NET 8.0  | .NET 8.0  | 187.95 ns | 0.776 ns | 0.688 ns |  1.00 |    0.00 |      - |         - |          NA |
| TryParse_TimeRange_Span     | .NET 9.0  | .NET 9.0  | 193.85 ns | 3.833 ns | 3.585 ns |  1.03 |    0.02 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| Parse_GeoCoordinate_String  | .NET 10.0 | .NET 10.0 |  60.57 ns | 0.768 ns | 0.681 ns |  0.98 |    0.01 |      - |         - |          NA |
| Parse_GeoCoordinate_String  | .NET 8.0  | .NET 8.0  |  61.50 ns | 0.499 ns | 0.442 ns |  1.00 |    0.01 |      - |         - |          NA |
| Parse_GeoCoordinate_String  | .NET 9.0  | .NET 9.0  |  60.29 ns | 0.982 ns | 0.918 ns |  0.98 |    0.02 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| Parse_GeoCoordinate_Span    | .NET 10.0 | .NET 10.0 |  60.20 ns | 0.257 ns | 0.227 ns |  0.97 |    0.01 |      - |         - |          NA |
| Parse_GeoCoordinate_Span    | .NET 8.0  | .NET 8.0  |  62.30 ns | 0.535 ns | 0.474 ns |  1.00 |    0.01 |      - |         - |          NA |
| Parse_GeoCoordinate_Span    | .NET 9.0  | .NET 9.0  |  61.11 ns | 0.580 ns | 0.542 ns |  0.98 |    0.01 |      - |         - |          NA |
|                             |           |           |           |          |          |       |         |        |           |             |
| TryParse_GeoCoordinate_Span | .NET 10.0 | .NET 10.0 |  69.41 ns | 0.579 ns | 0.542 ns |  1.11 |    0.01 |      - |         - |          NA |
| TryParse_GeoCoordinate_Span | .NET 8.0  | .NET 8.0  |  62.36 ns | 0.472 ns | 0.441 ns |  1.00 |    0.01 |      - |         - |          NA |
| TryParse_GeoCoordinate_Span | .NET 9.0  | .NET 9.0  |  59.95 ns | 0.395 ns | 0.370 ns |  0.96 |    0.01 |      - |         - |          NA |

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
