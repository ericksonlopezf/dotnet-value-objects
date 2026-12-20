```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 11.0.101
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 8.0  : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v4
  .NET 9.0  : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v4


```
| Method                        | Job       | Runtime   | Mean        | Error     | StdDev    | Median      | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------ |---------- |---------- |------------:|----------:|----------:|------------:|------:|--------:|-------:|----------:|------------:|
| Create_Class                  | .NET 10.0 | .NET 10.0 |   7.8977 ns | 0.0514 ns | 0.0456 ns |   7.9037 ns |  0.95 |    0.01 | 0.0003 |      24 B |        1.00 |
| Create_Class                  | .NET 8.0  | .NET 8.0  |   8.3407 ns | 0.0425 ns | 0.0354 ns |   8.3519 ns |  1.00 |    0.01 | 0.0003 |      24 B |        1.00 |
| Create_Class                  | .NET 9.0  | .NET 9.0  |   7.6037 ns | 0.2457 ns | 0.2298 ns |   7.6739 ns |  0.91 |    0.03 | 0.0003 |      24 B |        1.00 |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Create_RecordClass            | .NET 10.0 | .NET 10.0 |   6.9053 ns | 0.0400 ns | 0.0355 ns |   6.9098 ns |  0.96 |    0.01 | 0.0003 |      24 B |        1.00 |
| Create_RecordClass            | .NET 8.0  | .NET 8.0  |   7.1981 ns | 0.0861 ns | 0.0805 ns |   7.1698 ns |  1.00 |    0.02 | 0.0003 |      24 B |        1.00 |
| Create_RecordClass            | .NET 9.0  | .NET 9.0  |   7.5034 ns | 0.0414 ns | 0.0387 ns |   7.5240 ns |  1.04 |    0.01 | 0.0003 |      24 B |        1.00 |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Create_Struct                 | .NET 10.0 | .NET 10.0 |   0.0029 ns | 0.0038 ns | 0.0036 ns |   0.0013 ns |     ? |       ? |      - |         - |           ? |
| Create_Struct                 | .NET 8.0  | .NET 8.0  |   0.0002 ns | 0.0005 ns | 0.0004 ns |   0.0000 ns |     ? |       ? |      - |         - |           ? |
| Create_Struct                 | .NET 9.0  | .NET 9.0  |   0.0003 ns | 0.0008 ns | 0.0008 ns |   0.0000 ns |     ? |       ? |      - |         - |           ? |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Create_RecordStruct           | .NET 10.0 | .NET 10.0 |   0.0011 ns | 0.0022 ns | 0.0019 ns |   0.0000 ns |     ? |       ? |      - |         - |           ? |
| Create_RecordStruct           | .NET 8.0  | .NET 8.0  |   0.0002 ns | 0.0005 ns | 0.0005 ns |   0.0000 ns |     ? |       ? |      - |         - |           ? |
| Create_RecordStruct           | .NET 9.0  | .NET 9.0  |   0.0036 ns | 0.0029 ns | 0.0024 ns |   0.0032 ns |     ? |       ? |      - |         - |           ? |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Create_Email           | .NET 10.0 | .NET 10.0 | 167.7111 ns | 0.3669 ns | 0.3432 ns | 167.6984 ns |  0.73 |    0.00 | 0.0036 |     312 B |        1.00 |
| Domain_Create_Email           | .NET 8.0  | .NET 8.0  | 228.9178 ns | 0.3599 ns | 0.3005 ns | 228.9968 ns |  1.00 |    0.00 | 0.0036 |     312 B |        1.00 |
| Domain_Create_Email           | .NET 9.0  | .NET 9.0  | 221.2672 ns | 0.8900 ns | 0.8325 ns | 221.0825 ns |  0.97 |    0.00 | 0.0036 |     312 B |        1.00 |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Create_Money           | .NET 10.0 | .NET 10.0 |  10.2357 ns | 0.0132 ns | 0.0110 ns |  10.2354 ns |  0.65 |    0.00 |      - |         - |          NA |
| Domain_Create_Money           | .NET 8.0  | .NET 8.0  |  15.6806 ns | 0.0304 ns | 0.0284 ns |  15.6694 ns |  1.00 |    0.00 |      - |         - |          NA |
| Domain_Create_Money           | .NET 9.0  | .NET 9.0  |  15.5456 ns | 0.0326 ns | 0.0289 ns |  15.5411 ns |  0.99 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Create_Percentage      | .NET 10.0 | .NET 10.0 |   5.8700 ns | 0.0322 ns | 0.0301 ns |   5.8746 ns |  0.38 |    0.00 |      - |         - |          NA |
| Domain_Create_Percentage      | .NET 8.0  | .NET 8.0  |  15.2548 ns | 0.0416 ns | 0.0389 ns |  15.2613 ns |  1.00 |    0.00 |      - |         - |          NA |
| Domain_Create_Percentage      | .NET 9.0  | .NET 9.0  |  14.2333 ns | 0.0346 ns | 0.0324 ns |  14.2241 ns |  0.93 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Equals_Class                  | .NET 10.0 | .NET 10.0 |   0.3621 ns | 0.0067 ns | 0.0063 ns |   0.3620 ns |  0.55 |    0.01 |      - |         - |          NA |
| Equals_Class                  | .NET 8.0  | .NET 8.0  |   0.6564 ns | 0.0028 ns | 0.0025 ns |   0.6565 ns |  1.00 |    0.01 |      - |         - |          NA |
| Equals_Class                  | .NET 9.0  | .NET 9.0  |   0.6512 ns | 0.0024 ns | 0.0021 ns |   0.6516 ns |  0.99 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Equals_RecordClass            | .NET 10.0 | .NET 10.0 |   0.3229 ns | 0.0028 ns | 0.0026 ns |   0.3236 ns |  0.90 |    0.01 |      - |         - |          NA |
| Equals_RecordClass            | .NET 8.0  | .NET 8.0  |   0.3595 ns | 0.0019 ns | 0.0017 ns |   0.3590 ns |  1.00 |    0.01 |      - |         - |          NA |
| Equals_RecordClass            | .NET 9.0  | .NET 9.0  |   0.3368 ns | 0.0047 ns | 0.0042 ns |   0.3364 ns |  0.94 |    0.01 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Equals_Struct                 | .NET 10.0 | .NET 10.0 |   0.6961 ns | 0.0020 ns | 0.0019 ns |   0.6959 ns |  2.18 |    0.01 |      - |         - |          NA |
| Equals_Struct                 | .NET 8.0  | .NET 8.0  |   0.3186 ns | 0.0018 ns | 0.0017 ns |   0.3184 ns |  1.00 |    0.01 |      - |         - |          NA |
| Equals_Struct                 | .NET 9.0  | .NET 9.0  |   0.3358 ns | 0.0027 ns | 0.0025 ns |   0.3365 ns |  1.05 |    0.01 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Equals_RecordStruct           | .NET 10.0 | .NET 10.0 |   0.3582 ns | 0.0022 ns | 0.0020 ns |   0.3582 ns | 1.136 |    0.01 |      - |         - |          NA |
| Equals_RecordStruct           | .NET 8.0  | .NET 8.0  |   0.3154 ns | 0.0016 ns | 0.0015 ns |   0.3155 ns | 1.000 |    0.01 |      - |         - |          NA |
| Equals_RecordStruct           | .NET 9.0  | .NET 9.0  |   0.0026 ns | 0.0022 ns | 0.0021 ns |   0.0021 ns | 0.008 |    0.01 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Equals_Money           | .NET 10.0 | .NET 10.0 |   3.4207 ns | 0.0339 ns | 0.0318 ns |   3.4223 ns |  1.43 |    0.01 |      - |         - |          NA |
| Domain_Equals_Money           | .NET 8.0  | .NET 8.0  |   2.3911 ns | 0.0067 ns | 0.0060 ns |   2.3903 ns |  1.00 |    0.00 |      - |         - |          NA |
| Domain_Equals_Money           | .NET 9.0  | .NET 9.0  |   2.6934 ns | 0.0044 ns | 0.0041 ns |   2.6924 ns |  1.13 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| HashCode_Class                | .NET 10.0 | .NET 10.0 |  18.6101 ns | 0.0115 ns | 0.0107 ns |  18.6075 ns |  1.00 |    0.00 |      - |         - |          NA |
| HashCode_Class                | .NET 8.0  | .NET 8.0  |  18.6360 ns | 0.0220 ns | 0.0184 ns |  18.6322 ns |  1.00 |    0.00 |      - |         - |          NA |
| HashCode_Class                | .NET 9.0  | .NET 9.0  |  18.5467 ns | 0.0140 ns | 0.0124 ns |  18.5482 ns |  1.00 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| HashCode_RecordClass          | .NET 10.0 | .NET 10.0 |  19.7052 ns | 0.0120 ns | 0.0100 ns |  19.7037 ns |  1.00 |    0.00 |      - |         - |          NA |
| HashCode_RecordClass          | .NET 8.0  | .NET 8.0  |  19.7208 ns | 0.0174 ns | 0.0163 ns |  19.7178 ns |  1.00 |    0.00 |      - |         - |          NA |
| HashCode_RecordClass          | .NET 9.0  | .NET 9.0  |  19.6042 ns | 0.0263 ns | 0.0220 ns |  19.6098 ns |  0.99 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| HashCode_Struct               | .NET 10.0 | .NET 10.0 |  18.1439 ns | 0.0135 ns | 0.0119 ns |  18.1371 ns |  1.01 |    0.00 |      - |         - |          NA |
| HashCode_Struct               | .NET 8.0  | .NET 8.0  |  17.9961 ns | 0.0159 ns | 0.0141 ns |  17.9973 ns |  1.00 |    0.00 |      - |         - |          NA |
| HashCode_Struct               | .NET 9.0  | .NET 9.0  |  17.8820 ns | 0.0192 ns | 0.0170 ns |  17.8828 ns |  0.99 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| HashCode_RecordStruct         | .NET 10.0 | .NET 10.0 |  18.1342 ns | 0.0124 ns | 0.0110 ns |  18.1334 ns |  1.01 |    0.00 |      - |         - |          NA |
| HashCode_RecordStruct         | .NET 8.0  | .NET 8.0  |  17.8955 ns | 0.0258 ns | 0.0215 ns |  17.8902 ns |  1.00 |    0.00 |      - |         - |          NA |
| HashCode_RecordStruct         | .NET 9.0  | .NET 9.0  |  17.7471 ns | 0.0177 ns | 0.0157 ns |  17.7500 ns |  0.99 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| DictionaryLookup_RecordClass  | .NET 10.0 | .NET 10.0 |  23.7968 ns | 0.0173 ns | 0.0153 ns |  23.8042 ns |  0.88 |    0.00 |      - |         - |          NA |
| DictionaryLookup_RecordClass  | .NET 8.0  | .NET 8.0  |  27.1613 ns | 0.0390 ns | 0.0346 ns |  27.1657 ns |  1.00 |    0.00 |      - |         - |          NA |
| DictionaryLookup_RecordClass  | .NET 9.0  | .NET 9.0  |  27.3576 ns | 0.0504 ns | 0.0421 ns |  27.3553 ns |  1.01 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| DictionaryLookup_RecordStruct | .NET 10.0 | .NET 10.0 |  22.0775 ns | 0.0197 ns | 0.0175 ns |  22.0761 ns |  0.98 |    0.00 |      - |         - |          NA |
| DictionaryLookup_RecordStruct | .NET 8.0  | .NET 8.0  |  22.6368 ns | 0.0286 ns | 0.0254 ns |  22.6306 ns |  1.00 |    0.00 |      - |         - |          NA |
| DictionaryLookup_RecordStruct | .NET 9.0  | .NET 9.0  |  22.2496 ns | 0.0300 ns | 0.0281 ns |  22.2499 ns |  0.98 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Money_Add              | .NET 10.0 | .NET 10.0 |  10.3504 ns | 0.0275 ns | 0.0257 ns |  10.3485 ns |  0.69 |    0.00 |      - |         - |          NA |
| Domain_Money_Add              | .NET 8.0  | .NET 8.0  |  14.9334 ns | 0.0320 ns | 0.0299 ns |  14.9251 ns |  1.00 |    0.00 |      - |         - |          NA |
| Domain_Money_Add              | .NET 9.0  | .NET 9.0  |  12.6864 ns | 0.0349 ns | 0.0327 ns |  12.6896 ns |  0.85 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Money_Allocate         | .NET 10.0 | .NET 10.0 | 363.0819 ns | 0.7543 ns | 0.6687 ns | 362.7358 ns |  1.03 |    0.00 | 0.0010 |      96 B |        1.00 |
| Domain_Money_Allocate         | .NET 8.0  | .NET 8.0  | 352.0071 ns | 0.4835 ns | 0.4523 ns | 351.9195 ns |  1.00 |    0.00 | 0.0010 |      96 B |        1.00 |
| Domain_Money_Allocate         | .NET 9.0  | .NET 9.0  | 349.8777 ns | 0.4469 ns | 0.4180 ns | 349.8033 ns |  0.99 |    0.00 | 0.0010 |      96 B |        1.00 |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Money_ApplyTax         | .NET 10.0 | .NET 10.0 |  67.2714 ns | 0.0484 ns | 0.0429 ns |  67.2674 ns |  0.91 |    0.00 |      - |         - |          NA |
| Domain_Money_ApplyTax         | .NET 8.0  | .NET 8.0  |  74.1353 ns | 0.0916 ns | 0.0812 ns |  74.1077 ns |  1.00 |    0.00 |      - |         - |          NA |
| Domain_Money_ApplyTax         | .NET 9.0  | .NET 9.0  |  67.8804 ns | 0.1361 ns | 0.1206 ns |  67.9081 ns |  0.92 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Parse_BusinessDate     | .NET 10.0 | .NET 10.0 |  89.0755 ns | 0.2206 ns | 0.2063 ns |  89.0817 ns |  0.88 |    0.00 |      - |         - |          NA |
| Domain_Parse_BusinessDate     | .NET 8.0  | .NET 8.0  | 101.0119 ns | 0.2376 ns | 0.2106 ns | 101.0635 ns |  1.00 |    0.00 |      - |         - |          NA |
| Domain_Parse_BusinessDate     | .NET 9.0  | .NET 9.0  |  96.0684 ns | 0.2507 ns | 0.2222 ns |  96.0096 ns |  0.95 |    0.00 |      - |         - |          NA |
