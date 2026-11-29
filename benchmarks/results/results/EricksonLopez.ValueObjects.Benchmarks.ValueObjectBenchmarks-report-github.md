```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.91GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 11.0.100
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  .NET 8.0  : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v4
  .NET 9.0  : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v4


```
| Method                        | Job       | Runtime   | Mean        | Error     | StdDev    | Median      | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------ |---------- |---------- |------------:|----------:|----------:|------------:|------:|--------:|-------:|----------:|------------:|
| Create_Class                  | .NET 10.0 | .NET 10.0 |   7.7401 ns | 0.1488 ns | 0.1392 ns |   7.7183 ns |  1.09 |    0.02 | 0.0003 |      24 B |        1.00 |
| Create_Class                  | .NET 8.0  | .NET 8.0  |   7.0727 ns | 0.1069 ns | 0.1000 ns |   7.0732 ns |  1.00 |    0.02 | 0.0003 |      24 B |        1.00 |
| Create_Class                  | .NET 9.0  | .NET 9.0  |   7.7798 ns | 0.0821 ns | 0.0768 ns |   7.7808 ns |  1.10 |    0.02 | 0.0003 |      24 B |        1.00 |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Create_RecordClass            | .NET 10.0 | .NET 10.0 |   6.7428 ns | 0.1638 ns | 0.1532 ns |   6.7249 ns |  0.80 |    0.02 | 0.0003 |      24 B |        1.00 |
| Create_RecordClass            | .NET 8.0  | .NET 8.0  |   8.3787 ns | 0.1065 ns | 0.0944 ns |   8.4032 ns |  1.00 |    0.02 | 0.0003 |      24 B |        1.00 |
| Create_RecordClass            | .NET 9.0  | .NET 9.0  |   7.8268 ns | 0.0635 ns | 0.0594 ns |   7.8464 ns |  0.93 |    0.01 | 0.0003 |      24 B |        1.00 |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Create_Struct                 | .NET 10.0 | .NET 10.0 |   0.0038 ns | 0.0044 ns | 0.0041 ns |   0.0017 ns |     ? |       ? |      - |         - |           ? |
| Create_Struct                 | .NET 8.0  | .NET 8.0  |   0.0017 ns | 0.0024 ns | 0.0022 ns |   0.0000 ns |     ? |       ? |      - |         - |           ? |
| Create_Struct                 | .NET 9.0  | .NET 9.0  |   0.0029 ns | 0.0037 ns | 0.0033 ns |   0.0017 ns |     ? |       ? |      - |         - |           ? |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Create_RecordStruct           | .NET 10.0 | .NET 10.0 |   0.0052 ns | 0.0061 ns | 0.0054 ns |   0.0039 ns |     ? |       ? |      - |         - |           ? |
| Create_RecordStruct           | .NET 8.0  | .NET 8.0  |   0.0005 ns | 0.0010 ns | 0.0009 ns |   0.0000 ns |     ? |       ? |      - |         - |           ? |
| Create_RecordStruct           | .NET 9.0  | .NET 9.0  |   0.0000 ns | 0.0000 ns | 0.0000 ns |   0.0000 ns |     ? |       ? |      - |         - |           ? |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Create_Email           | .NET 10.0 | .NET 10.0 | 169.4542 ns | 0.4810 ns | 0.4500 ns | 169.2599 ns |  0.75 |    0.00 | 0.0036 |     312 B |        1.00 |
| Domain_Create_Email           | .NET 8.0  | .NET 8.0  | 227.3047 ns | 0.5692 ns | 0.5046 ns | 227.4143 ns |  1.00 |    0.00 | 0.0036 |     312 B |        1.00 |
| Domain_Create_Email           | .NET 9.0  | .NET 9.0  | 218.9766 ns | 0.4965 ns | 0.4401 ns | 218.9852 ns |  0.96 |    0.00 | 0.0036 |     312 B |        1.00 |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Create_Money           | .NET 10.0 | .NET 10.0 |  10.5919 ns | 0.0497 ns | 0.0441 ns |  10.5989 ns |  0.69 |    0.00 |      - |         - |          NA |
| Domain_Create_Money           | .NET 8.0  | .NET 8.0  |  15.3370 ns | 0.0395 ns | 0.0350 ns |  15.3456 ns |  1.00 |    0.00 |      - |         - |          NA |
| Domain_Create_Money           | .NET 9.0  | .NET 9.0  |  15.4432 ns | 0.0542 ns | 0.0507 ns |  15.4349 ns |  1.01 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Create_Percentage      | .NET 10.0 | .NET 10.0 |   6.4507 ns | 0.0614 ns | 0.0574 ns |   6.4626 ns |  0.42 |    0.00 |      - |         - |          NA |
| Domain_Create_Percentage      | .NET 8.0  | .NET 8.0  |  15.3592 ns | 0.0442 ns | 0.0392 ns |  15.3451 ns |  1.00 |    0.00 |      - |         - |          NA |
| Domain_Create_Percentage      | .NET 9.0  | .NET 9.0  |  14.1078 ns | 0.0722 ns | 0.0675 ns |  14.1084 ns |  0.92 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Equals_Class                  | .NET 10.0 | .NET 10.0 |   0.3589 ns | 0.0072 ns | 0.0064 ns |   0.3590 ns |  0.55 |    0.01 |      - |         - |          NA |
| Equals_Class                  | .NET 8.0  | .NET 8.0  |   0.6506 ns | 0.0077 ns | 0.0072 ns |   0.6495 ns |  1.00 |    0.02 |      - |         - |          NA |
| Equals_Class                  | .NET 9.0  | .NET 9.0  |   0.6468 ns | 0.0065 ns | 0.0058 ns |   0.6473 ns |  0.99 |    0.01 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Equals_RecordClass            | .NET 10.0 | .NET 10.0 |   0.3045 ns | 0.0038 ns | 0.0036 ns |   0.3046 ns |  0.87 |    0.02 |      - |         - |          NA |
| Equals_RecordClass            | .NET 8.0  | .NET 8.0  |   0.3507 ns | 0.0059 ns | 0.0055 ns |   0.3500 ns |  1.00 |    0.02 |      - |         - |          NA |
| Equals_RecordClass            | .NET 9.0  | .NET 9.0  |   0.3091 ns | 0.0156 ns | 0.0146 ns |   0.3142 ns |  0.88 |    0.04 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Equals_Struct                 | .NET 10.0 | .NET 10.0 |   0.6835 ns | 0.0072 ns | 0.0067 ns |   0.6834 ns |  2.17 |    0.04 |      - |         - |          NA |
| Equals_Struct                 | .NET 8.0  | .NET 8.0  |   0.3154 ns | 0.0047 ns | 0.0044 ns |   0.3162 ns |  1.00 |    0.02 |      - |         - |          NA |
| Equals_Struct                 | .NET 9.0  | .NET 9.0  |   0.3303 ns | 0.0043 ns | 0.0040 ns |   0.3294 ns |  1.05 |    0.02 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Equals_RecordStruct           | .NET 10.0 | .NET 10.0 |   0.3596 ns | 0.0062 ns | 0.0058 ns |   0.3585 ns |  1.17 |    0.02 |      - |         - |          NA |
| Equals_RecordStruct           | .NET 8.0  | .NET 8.0  |   0.3062 ns | 0.0046 ns | 0.0041 ns |   0.3072 ns |  1.00 |    0.02 |      - |         - |          NA |
| Equals_RecordStruct           | .NET 9.0  | .NET 9.0  |   0.6698 ns | 0.0096 ns | 0.0085 ns |   0.6725 ns |  2.19 |    0.04 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Equals_Money           | .NET 10.0 | .NET 10.0 |   3.3977 ns | 0.0169 ns | 0.0158 ns |   3.4004 ns |  1.45 |    0.02 |      - |         - |          NA |
| Domain_Equals_Money           | .NET 8.0  | .NET 8.0  |   2.3506 ns | 0.0334 ns | 0.0313 ns |   2.3470 ns |  1.00 |    0.02 |      - |         - |          NA |
| Domain_Equals_Money           | .NET 9.0  | .NET 9.0  |   2.6641 ns | 0.0095 ns | 0.0084 ns |   2.6639 ns |  1.13 |    0.01 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| HashCode_Class                | .NET 10.0 | .NET 10.0 |  18.2554 ns | 0.0354 ns | 0.0331 ns |  18.2484 ns |  0.99 |    0.01 |      - |         - |          NA |
| HashCode_Class                | .NET 8.0  | .NET 8.0  |  18.4828 ns | 0.1037 ns | 0.0970 ns |  18.4881 ns |  1.00 |    0.01 |      - |         - |          NA |
| HashCode_Class                | .NET 9.0  | .NET 9.0  |  18.3381 ns | 0.0426 ns | 0.0398 ns |  18.3398 ns |  0.99 |    0.01 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| HashCode_RecordClass          | .NET 10.0 | .NET 10.0 |  19.2772 ns | 0.1126 ns | 0.0998 ns |  19.2709 ns |  0.98 |    0.01 |      - |         - |          NA |
| HashCode_RecordClass          | .NET 8.0  | .NET 8.0  |  19.6444 ns | 0.0277 ns | 0.0259 ns |  19.6499 ns |  1.00 |    0.00 |      - |         - |          NA |
| HashCode_RecordClass          | .NET 9.0  | .NET 9.0  |  19.3617 ns | 0.1596 ns | 0.1493 ns |  19.3885 ns |  0.99 |    0.01 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| HashCode_Struct               | .NET 10.0 | .NET 10.0 |  17.8247 ns | 0.0825 ns | 0.0772 ns |  17.8130 ns |  1.00 |    0.00 |      - |         - |          NA |
| HashCode_Struct               | .NET 8.0  | .NET 8.0  |  17.8217 ns | 0.0289 ns | 0.0270 ns |  17.8306 ns |  1.00 |    0.00 |      - |         - |          NA |
| HashCode_Struct               | .NET 9.0  | .NET 9.0  |  17.7048 ns | 0.0501 ns | 0.0444 ns |  17.7190 ns |  0.99 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| HashCode_RecordStruct         | .NET 10.0 | .NET 10.0 |  17.7660 ns | 0.0351 ns | 0.0328 ns |  17.7677 ns |  1.00 |    0.01 |      - |         - |          NA |
| HashCode_RecordStruct         | .NET 8.0  | .NET 8.0  |  17.7238 ns | 0.1103 ns | 0.1032 ns |  17.7485 ns |  1.00 |    0.01 |      - |         - |          NA |
| HashCode_RecordStruct         | .NET 9.0  | .NET 9.0  |  17.6146 ns | 0.0270 ns | 0.0253 ns |  17.6085 ns |  0.99 |    0.01 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| DictionaryLookup_RecordClass  | .NET 10.0 | .NET 10.0 |  23.4259 ns | 0.1028 ns | 0.0912 ns |  23.4165 ns |  0.87 |    0.00 |      - |         - |          NA |
| DictionaryLookup_RecordClass  | .NET 8.0  | .NET 8.0  |  27.0428 ns | 0.0646 ns | 0.0604 ns |  27.0340 ns |  1.00 |    0.00 |      - |         - |          NA |
| DictionaryLookup_RecordClass  | .NET 9.0  | .NET 9.0  |  27.2390 ns | 0.1133 ns | 0.1004 ns |  27.2171 ns |  1.01 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| DictionaryLookup_RecordStruct | .NET 10.0 | .NET 10.0 |  21.7044 ns | 0.0321 ns | 0.0300 ns |  21.6997 ns |  0.96 |    0.00 |      - |         - |          NA |
| DictionaryLookup_RecordStruct | .NET 8.0  | .NET 8.0  |  22.5176 ns | 0.0398 ns | 0.0353 ns |  22.5218 ns |  1.00 |    0.00 |      - |         - |          NA |
| DictionaryLookup_RecordStruct | .NET 9.0  | .NET 9.0  |  22.0789 ns | 0.0475 ns | 0.0444 ns |  22.0656 ns |  0.98 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Money_Add              | .NET 10.0 | .NET 10.0 |  11.1132 ns | 0.0216 ns | 0.0191 ns |  11.1139 ns |  0.76 |    0.00 |      - |         - |          NA |
| Domain_Money_Add              | .NET 8.0  | .NET 8.0  |  14.5556 ns | 0.0570 ns | 0.0534 ns |  14.5601 ns |  1.00 |    0.01 |      - |         - |          NA |
| Domain_Money_Add              | .NET 9.0  | .NET 9.0  |  12.4662 ns | 0.0887 ns | 0.0787 ns |  12.4825 ns |  0.86 |    0.01 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Money_Allocate         | .NET 10.0 | .NET 10.0 | 357.9802 ns | 0.7594 ns | 0.6732 ns | 357.9187 ns |  1.02 |    0.00 | 0.0010 |      96 B |        1.00 |
| Domain_Money_Allocate         | .NET 8.0  | .NET 8.0  | 349.5141 ns | 1.6731 ns | 1.4831 ns | 350.2166 ns |  1.00 |    0.01 | 0.0010 |      96 B |        1.00 |
| Domain_Money_Allocate         | .NET 9.0  | .NET 9.0  | 342.7070 ns | 0.9248 ns | 0.8651 ns | 342.6663 ns |  0.98 |    0.00 | 0.0010 |      96 B |        1.00 |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Money_ApplyTax         | .NET 10.0 | .NET 10.0 |  67.9730 ns | 0.1248 ns | 0.1042 ns |  67.9886 ns |  0.93 |    0.00 |      - |         - |          NA |
| Domain_Money_ApplyTax         | .NET 8.0  | .NET 8.0  |  72.8549 ns | 0.1331 ns | 0.1245 ns |  72.8585 ns |  1.00 |    0.00 |      - |         - |          NA |
| Domain_Money_ApplyTax         | .NET 9.0  | .NET 9.0  |  66.3113 ns | 0.1604 ns | 0.1500 ns |  66.2931 ns |  0.91 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Parse_BusinessDate     | .NET 10.0 | .NET 10.0 |  87.0185 ns | 0.1759 ns | 0.1469 ns |  87.0172 ns |  0.87 |    0.00 |      - |         - |          NA |
| Domain_Parse_BusinessDate     | .NET 8.0  | .NET 8.0  | 100.5735 ns | 0.6175 ns | 0.5474 ns | 100.7001 ns |  1.00 |    0.01 |      - |         - |          NA |
| Domain_Parse_BusinessDate     | .NET 9.0  | .NET 9.0  |  93.5802 ns | 0.2906 ns | 0.2576 ns |  93.5464 ns |  0.93 |    0.01 |      - |         - |          NA |
