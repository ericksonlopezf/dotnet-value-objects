```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.19GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 11.0.100
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 8.0  : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v4
  .NET 9.0  : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v4


```
| Method                        | Job       | Runtime   | Mean        | Error     | StdDev    | Median      | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------ |---------- |---------- |------------:|----------:|----------:|------------:|------:|--------:|-------:|----------:|------------:|
| Create_Class                  | .NET 10.0 | .NET 10.0 |   3.4810 ns | 0.0165 ns | 0.0146 ns |   3.4846 ns |  1.17 |    0.02 | 0.0014 |      24 B |        1.00 |
| Create_Class                  | .NET 8.0  | .NET 8.0  |   2.9843 ns | 0.0559 ns | 0.0523 ns |   2.9606 ns |  1.00 |    0.02 | 0.0014 |      24 B |        1.00 |
| Create_Class                  | .NET 9.0  | .NET 9.0  |   3.4180 ns | 0.1084 ns | 0.1371 ns |   3.4254 ns |  1.15 |    0.05 | 0.0014 |      24 B |        1.00 |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Create_RecordClass            | .NET 10.0 | .NET 10.0 |   3.3756 ns | 0.0794 ns | 0.0704 ns |   3.3802 ns |  1.16 |    0.03 | 0.0014 |      24 B |        1.00 |
| Create_RecordClass            | .NET 8.0  | .NET 8.0  |   2.8999 ns | 0.0456 ns | 0.0404 ns |   2.8975 ns |  1.00 |    0.02 | 0.0014 |      24 B |        1.00 |
| Create_RecordClass            | .NET 9.0  | .NET 9.0  |   3.3746 ns | 0.0899 ns | 0.0797 ns |   3.3695 ns |  1.16 |    0.03 | 0.0014 |      24 B |        1.00 |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Create_Struct                 | .NET 10.0 | .NET 10.0 |   0.0051 ns | 0.0058 ns | 0.0054 ns |   0.0035 ns |     ? |       ? |      - |         - |           ? |
| Create_Struct                 | .NET 8.0  | .NET 8.0  |   0.0007 ns | 0.0016 ns | 0.0015 ns |   0.0000 ns |     ? |       ? |      - |         - |           ? |
| Create_Struct                 | .NET 9.0  | .NET 9.0  |   0.0010 ns | 0.0031 ns | 0.0026 ns |   0.0000 ns |     ? |       ? |      - |         - |           ? |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Create_RecordStruct           | .NET 10.0 | .NET 10.0 |   0.0014 ns | 0.0019 ns | 0.0018 ns |   0.0000 ns |     ? |       ? |      - |         - |           ? |
| Create_RecordStruct           | .NET 8.0  | .NET 8.0  |   0.0032 ns | 0.0053 ns | 0.0047 ns |   0.0010 ns |     ? |       ? |      - |         - |           ? |
| Create_RecordStruct           | .NET 9.0  | .NET 9.0  |   0.0003 ns | 0.0011 ns | 0.0009 ns |   0.0000 ns |     ? |       ? |      - |         - |           ? |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Create_Email           | .NET 10.0 | .NET 10.0 |  85.1911 ns | 1.1164 ns | 1.0443 ns |  85.2420 ns |  0.70 |    0.01 | 0.0186 |     312 B |        1.00 |
| Domain_Create_Email           | .NET 8.0  | .NET 8.0  | 122.5076 ns | 0.8895 ns | 0.7885 ns | 122.4838 ns |  1.00 |    0.01 | 0.0186 |     312 B |        1.00 |
| Domain_Create_Email           | .NET 9.0  | .NET 9.0  | 114.7720 ns | 0.4578 ns | 0.4059 ns | 114.6397 ns |  0.94 |    0.01 | 0.0186 |     312 B |        1.00 |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Create_Money           | .NET 10.0 | .NET 10.0 |   5.6702 ns | 0.1373 ns | 0.2294 ns |   5.6024 ns |  0.58 |    0.02 |      - |         - |          NA |
| Domain_Create_Money           | .NET 8.0  | .NET 8.0  |   9.7847 ns | 0.0234 ns | 0.0195 ns |   9.7792 ns |  1.00 |    0.00 |      - |         - |          NA |
| Domain_Create_Money           | .NET 9.0  | .NET 9.0  |   9.3992 ns | 0.0634 ns | 0.0562 ns |   9.3854 ns |  0.96 |    0.01 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Create_Percentage      | .NET 10.0 | .NET 10.0 |   3.3560 ns | 0.0150 ns | 0.0133 ns |   3.3518 ns |  0.32 |    0.00 |      - |         - |          NA |
| Domain_Create_Percentage      | .NET 8.0  | .NET 8.0  |  10.4637 ns | 0.0128 ns | 0.0107 ns |  10.4611 ns |  1.00 |    0.00 |      - |         - |          NA |
| Domain_Create_Percentage      | .NET 9.0  | .NET 9.0  |   9.7555 ns | 0.0146 ns | 0.0122 ns |   9.7532 ns |  0.93 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Equals_Class                  | .NET 10.0 | .NET 10.0 |   0.0000 ns | 0.0000 ns | 0.0000 ns |   0.0000 ns | 0.000 |    0.00 |      - |         - |          NA |
| Equals_Class                  | .NET 8.0  | .NET 8.0  |   0.0150 ns | 0.0050 ns | 0.0046 ns |   0.0139 ns | 1.089 |    0.46 |      - |         - |          NA |
| Equals_Class                  | .NET 9.0  | .NET 9.0  |   0.0000 ns | 0.0000 ns | 0.0000 ns |   0.0000 ns | 0.000 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Equals_RecordClass            | .NET 10.0 | .NET 10.0 |   0.0036 ns | 0.0060 ns | 0.0056 ns |   0.0000 ns | 0.047 |    0.07 |      - |         - |          NA |
| Equals_RecordClass            | .NET 8.0  | .NET 8.0  |   0.0785 ns | 0.0161 ns | 0.0143 ns |   0.0725 ns | 1.026 |    0.24 |      - |         - |          NA |
| Equals_RecordClass            | .NET 9.0  | .NET 9.0  |   0.0000 ns | 0.0000 ns | 0.0000 ns |   0.0000 ns | 0.000 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Equals_Struct                 | .NET 10.0 | .NET 10.0 |   0.2127 ns | 0.0047 ns | 0.0044 ns |   0.2120 ns | 29.49 |   15.73 |      - |         - |          NA |
| Equals_Struct                 | .NET 8.0  | .NET 8.0  |   0.0091 ns | 0.0048 ns | 0.0043 ns |   0.0075 ns |  1.25 |    0.93 |      - |         - |          NA |
| Equals_Struct                 | .NET 9.0  | .NET 9.0  |   0.0189 ns | 0.0036 ns | 0.0032 ns |   0.0188 ns |  2.63 |    1.48 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Equals_RecordStruct           | .NET 10.0 | .NET 10.0 |   0.0004 ns | 0.0018 ns | 0.0017 ns |   0.0000 ns |  0.03 |    0.12 |      - |         - |          NA |
| Equals_RecordStruct           | .NET 8.0  | .NET 8.0  |   0.0153 ns | 0.0065 ns | 0.0055 ns |   0.0147 ns |  1.12 |    0.54 |      - |         - |          NA |
| Equals_RecordStruct           | .NET 9.0  | .NET 9.0  |   0.0303 ns | 0.0227 ns | 0.0271 ns |   0.0150 ns |  2.21 |    2.15 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Equals_Money           | .NET 10.0 | .NET 10.0 |   2.4609 ns | 0.0077 ns | 0.0065 ns |   2.4587 ns |  1.06 |    0.04 |      - |         - |          NA |
| Domain_Equals_Money           | .NET 8.0  | .NET 8.0  |   2.3191 ns | 0.0694 ns | 0.0826 ns |   2.3771 ns |  1.00 |    0.05 |      - |         - |          NA |
| Domain_Equals_Money           | .NET 9.0  | .NET 9.0  |   2.0733 ns | 0.0099 ns | 0.0093 ns |   2.0696 ns |  0.90 |    0.03 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| HashCode_Class                | .NET 10.0 | .NET 10.0 |  13.0807 ns | 0.0251 ns | 0.0235 ns |  13.0774 ns |  1.00 |    0.00 |      - |         - |          NA |
| HashCode_Class                | .NET 8.0  | .NET 8.0  |  13.0435 ns | 0.0497 ns | 0.0465 ns |  13.0206 ns |  1.00 |    0.00 |      - |         - |          NA |
| HashCode_Class                | .NET 9.0  | .NET 9.0  |  12.9842 ns | 0.0176 ns | 0.0138 ns |  12.9818 ns |  1.00 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| HashCode_RecordClass          | .NET 10.0 | .NET 10.0 |  13.7217 ns | 0.0441 ns | 0.0413 ns |  13.7068 ns |  0.99 |    0.03 |      - |         - |          NA |
| HashCode_RecordClass          | .NET 8.0  | .NET 8.0  |  13.8996 ns | 0.3019 ns | 0.4133 ns |  13.6671 ns |  1.00 |    0.04 |      - |         - |          NA |
| HashCode_RecordClass          | .NET 9.0  | .NET 9.0  |  13.5494 ns | 0.0717 ns | 0.0671 ns |  13.5428 ns |  0.98 |    0.03 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| HashCode_Struct               | .NET 10.0 | .NET 10.0 |  12.2675 ns | 0.0193 ns | 0.0151 ns |  12.2711 ns |  0.96 |    0.03 |      - |         - |          NA |
| HashCode_Struct               | .NET 8.0  | .NET 8.0  |  12.7632 ns | 0.2683 ns | 0.3489 ns |  12.8623 ns |  1.00 |    0.04 |      - |         - |          NA |
| HashCode_Struct               | .NET 9.0  | .NET 9.0  |  12.1691 ns | 0.0610 ns | 0.0570 ns |  12.1363 ns |  0.95 |    0.03 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| HashCode_RecordStruct         | .NET 10.0 | .NET 10.0 |  12.2599 ns | 0.0368 ns | 0.0326 ns |  12.2595 ns |  1.00 |    0.01 |      - |         - |          NA |
| HashCode_RecordStruct         | .NET 8.0  | .NET 8.0  |  12.2526 ns | 0.0676 ns | 0.0565 ns |  12.2285 ns |  1.00 |    0.01 |      - |         - |          NA |
| HashCode_RecordStruct         | .NET 9.0  | .NET 9.0  |  12.4338 ns | 0.0375 ns | 0.0332 ns |  12.4174 ns |  1.01 |    0.01 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| DictionaryLookup_RecordClass  | .NET 10.0 | .NET 10.0 |  16.4669 ns | 0.0776 ns | 0.0726 ns |  16.4330 ns |  0.79 |    0.00 |      - |         - |          NA |
| DictionaryLookup_RecordClass  | .NET 8.0  | .NET 8.0  |  20.9137 ns | 0.0636 ns | 0.0564 ns |  20.8941 ns |  1.00 |    0.00 |      - |         - |          NA |
| DictionaryLookup_RecordClass  | .NET 9.0  | .NET 9.0  |  20.8768 ns | 0.2612 ns | 0.2181 ns |  20.7745 ns |  1.00 |    0.01 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| DictionaryLookup_RecordStruct | .NET 10.0 | .NET 10.0 |  14.6636 ns | 0.0278 ns | 0.0217 ns |  14.6630 ns |  0.92 |    0.02 |      - |         - |          NA |
| DictionaryLookup_RecordStruct | .NET 8.0  | .NET 8.0  |  15.8669 ns | 0.3370 ns | 0.4261 ns |  15.5935 ns |  1.00 |    0.04 |      - |         - |          NA |
| DictionaryLookup_RecordStruct | .NET 9.0  | .NET 9.0  |  15.0906 ns | 0.0501 ns | 0.0418 ns |  15.0788 ns |  0.95 |    0.02 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Money_Add              | .NET 10.0 | .NET 10.0 |   7.1403 ns | 0.0176 ns | 0.0156 ns |   7.1357 ns |  0.76 |    0.02 |      - |         - |          NA |
| Domain_Money_Add              | .NET 8.0  | .NET 8.0  |   9.3523 ns | 0.2089 ns | 0.2487 ns |   9.3212 ns |  1.00 |    0.04 |      - |         - |          NA |
| Domain_Money_Add              | .NET 9.0  | .NET 9.0  |   8.4294 ns | 0.0417 ns | 0.0348 ns |   8.4149 ns |  0.90 |    0.02 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Money_Allocate         | .NET 10.0 | .NET 10.0 | 224.0148 ns | 0.9267 ns | 0.8668 ns | 223.6181 ns |  1.04 |    0.01 | 0.0057 |      96 B |        1.00 |
| Domain_Money_Allocate         | .NET 8.0  | .NET 8.0  | 214.9261 ns | 1.0562 ns | 0.9880 ns | 214.4731 ns |  1.00 |    0.01 | 0.0057 |      96 B |        1.00 |
| Domain_Money_Allocate         | .NET 9.0  | .NET 9.0  | 214.8800 ns | 0.7207 ns | 0.6742 ns | 214.4911 ns |  1.00 |    0.01 | 0.0057 |      96 B |        1.00 |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Money_ApplyTax         | .NET 10.0 | .NET 10.0 |  41.8652 ns | 0.1211 ns | 0.1011 ns |  41.8272 ns |  0.87 |    0.00 |      - |         - |          NA |
| Domain_Money_ApplyTax         | .NET 8.0  | .NET 8.0  |  47.9949 ns | 0.1475 ns | 0.1308 ns |  47.9436 ns |  1.00 |    0.00 |      - |         - |          NA |
| Domain_Money_ApplyTax         | .NET 9.0  | .NET 9.0  |  44.1800 ns | 0.1606 ns | 0.1502 ns |  44.1051 ns |  0.92 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Parse_BusinessDate     | .NET 10.0 | .NET 10.0 |  59.2823 ns | 0.1362 ns | 0.1064 ns |  59.2414 ns |  0.94 |    0.00 |      - |         - |          NA |
| Domain_Parse_BusinessDate     | .NET 8.0  | .NET 8.0  |  63.3353 ns | 0.2875 ns | 0.2549 ns |  63.2624 ns |  1.00 |    0.01 |      - |         - |          NA |
| Domain_Parse_BusinessDate     | .NET 9.0  | .NET 9.0  |  66.9353 ns | 0.2264 ns | 0.2007 ns |  66.8801 ns |  1.06 |    0.01 |      - |         - |          NA |
