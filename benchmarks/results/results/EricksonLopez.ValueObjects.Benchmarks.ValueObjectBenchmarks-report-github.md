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
| Create_Class                  | .NET 10.0 | .NET 10.0 |   6.7233 ns | 0.1675 ns | 0.1566 ns |   6.7140 ns |  0.80 |    0.02 | 0.0003 |      24 B |        1.00 |
| Create_Class                  | .NET 8.0  | .NET 8.0  |   8.3951 ns | 0.0516 ns | 0.0482 ns |   8.3990 ns |  1.00 |    0.01 | 0.0003 |      24 B |        1.00 |
| Create_Class                  | .NET 9.0  | .NET 9.0  |   8.6500 ns | 0.0961 ns | 0.0899 ns |   8.6729 ns |  1.03 |    0.01 | 0.0003 |      24 B |        1.00 |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Create_RecordClass            | .NET 10.0 | .NET 10.0 |   6.5914 ns | 0.1420 ns | 0.1328 ns |   6.5576 ns |  0.92 |    0.03 | 0.0003 |      24 B |        1.00 |
| Create_RecordClass            | .NET 8.0  | .NET 8.0  |   7.1481 ns | 0.1907 ns | 0.1784 ns |   7.1178 ns |  1.00 |    0.03 | 0.0003 |      24 B |        1.00 |
| Create_RecordClass            | .NET 9.0  | .NET 9.0  |   8.6167 ns | 0.1451 ns | 0.1357 ns |   8.6355 ns |  1.21 |    0.03 | 0.0003 |      24 B |        1.00 |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Create_Struct                 | .NET 10.0 | .NET 10.0 |   0.0035 ns | 0.0048 ns | 0.0044 ns |   0.0007 ns |     ? |       ? |      - |         - |           ? |
| Create_Struct                 | .NET 8.0  | .NET 8.0  |   0.0028 ns | 0.0037 ns | 0.0035 ns |   0.0017 ns |     ? |       ? |      - |         - |           ? |
| Create_Struct                 | .NET 9.0  | .NET 9.0  |   0.0023 ns | 0.0027 ns | 0.0025 ns |   0.0010 ns |     ? |       ? |      - |         - |           ? |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Create_RecordStruct           | .NET 10.0 | .NET 10.0 |   0.0082 ns | 0.0045 ns | 0.0042 ns |   0.0090 ns |     ? |       ? |      - |         - |           ? |
| Create_RecordStruct           | .NET 8.0  | .NET 8.0  |   0.0003 ns | 0.0013 ns | 0.0011 ns |   0.0000 ns |     ? |       ? |      - |         - |           ? |
| Create_RecordStruct           | .NET 9.0  | .NET 9.0  |   0.0000 ns | 0.0000 ns | 0.0000 ns |   0.0000 ns |     ? |       ? |      - |         - |           ? |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Create_Email           | .NET 10.0 | .NET 10.0 | 167.4537 ns | 1.0746 ns | 0.8973 ns | 167.3207 ns |  0.72 |    0.00 | 0.0036 |     312 B |        1.00 |
| Domain_Create_Email           | .NET 8.0  | .NET 8.0  | 231.1781 ns | 0.9659 ns | 0.9035 ns | 231.4069 ns |  1.00 |    0.01 | 0.0036 |     312 B |        1.00 |
| Domain_Create_Email           | .NET 9.0  | .NET 9.0  | 217.5417 ns | 0.8736 ns | 0.8172 ns | 217.6688 ns |  0.94 |    0.00 | 0.0036 |     312 B |        1.00 |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Create_Money           | .NET 10.0 | .NET 10.0 |  10.7210 ns | 0.0531 ns | 0.0497 ns |  10.7246 ns |  0.70 |    0.00 |      - |         - |          NA |
| Domain_Create_Money           | .NET 8.0  | .NET 8.0  |  15.3496 ns | 0.0493 ns | 0.0437 ns |  15.3529 ns |  1.00 |    0.00 |      - |         - |          NA |
| Domain_Create_Money           | .NET 9.0  | .NET 9.0  |  15.4433 ns | 0.1078 ns | 0.0955 ns |  15.4686 ns |  1.01 |    0.01 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Create_Percentage      | .NET 10.0 | .NET 10.0 |   6.0055 ns | 0.0263 ns | 0.0246 ns |   6.0024 ns |  0.41 |    0.00 |      - |         - |          NA |
| Domain_Create_Percentage      | .NET 8.0  | .NET 8.0  |  14.7053 ns | 0.0298 ns | 0.0233 ns |  14.7062 ns |  1.00 |    0.00 |      - |         - |          NA |
| Domain_Create_Percentage      | .NET 9.0  | .NET 9.0  |  13.8612 ns | 0.0620 ns | 0.0580 ns |  13.8702 ns |  0.94 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Equals_Class                  | .NET 10.0 | .NET 10.0 |   0.3508 ns | 0.0059 ns | 0.0055 ns |   0.3525 ns |  0.55 |    0.01 |      - |         - |          NA |
| Equals_Class                  | .NET 8.0  | .NET 8.0  |   0.6426 ns | 0.0054 ns | 0.0048 ns |   0.6432 ns |  1.00 |    0.01 |      - |         - |          NA |
| Equals_Class                  | .NET 9.0  | .NET 9.0  |   0.6506 ns | 0.0070 ns | 0.0066 ns |   0.6516 ns |  1.01 |    0.01 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Equals_RecordClass            | .NET 10.0 | .NET 10.0 |   0.3103 ns | 0.0072 ns | 0.0064 ns |   0.3107 ns |  0.86 |    0.02 |      - |         - |          NA |
| Equals_RecordClass            | .NET 8.0  | .NET 8.0  |   0.3590 ns | 0.0062 ns | 0.0058 ns |   0.3597 ns |  1.00 |    0.02 |      - |         - |          NA |
| Equals_RecordClass            | .NET 9.0  | .NET 9.0  |   0.3338 ns | 0.0090 ns | 0.0084 ns |   0.3338 ns |  0.93 |    0.03 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Equals_Struct                 | .NET 10.0 | .NET 10.0 |   0.6949 ns | 0.0092 ns | 0.0077 ns |   0.6951 ns |  2.25 |    0.04 |      - |         - |          NA |
| Equals_Struct                 | .NET 8.0  | .NET 8.0  |   0.3095 ns | 0.0048 ns | 0.0040 ns |   0.3095 ns |  1.00 |    0.02 |      - |         - |          NA |
| Equals_Struct                 | .NET 9.0  | .NET 9.0  |   0.3317 ns | 0.0082 ns | 0.0077 ns |   0.3283 ns |  1.07 |    0.03 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Equals_RecordStruct           | .NET 10.0 | .NET 10.0 |   0.3523 ns | 0.0106 ns | 0.0099 ns |   0.3507 ns |  1.14 |    0.04 |      - |         - |          NA |
| Equals_RecordStruct           | .NET 8.0  | .NET 8.0  |   0.3105 ns | 0.0089 ns | 0.0084 ns |   0.3080 ns |  1.00 |    0.04 |      - |         - |          NA |
| Equals_RecordStruct           | .NET 9.0  | .NET 9.0  |   0.6679 ns | 0.0070 ns | 0.0066 ns |   0.6673 ns |  2.15 |    0.06 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Equals_Money           | .NET 10.0 | .NET 10.0 |   2.6633 ns | 0.0199 ns | 0.0176 ns |   2.6665 ns |  1.13 |    0.01 |      - |         - |          NA |
| Domain_Equals_Money           | .NET 8.0  | .NET 8.0  |   2.3510 ns | 0.0220 ns | 0.0195 ns |   2.3522 ns |  1.00 |    0.01 |      - |         - |          NA |
| Domain_Equals_Money           | .NET 9.0  | .NET 9.0  |   2.6798 ns | 0.0130 ns | 0.0115 ns |   2.6783 ns |  1.14 |    0.01 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| HashCode_Class                | .NET 10.0 | .NET 10.0 |  18.4533 ns | 0.0473 ns | 0.0395 ns |  18.4580 ns |  1.00 |    0.00 |      - |         - |          NA |
| HashCode_Class                | .NET 8.0  | .NET 8.0  |  18.4523 ns | 0.0481 ns | 0.0450 ns |  18.4461 ns |  1.00 |    0.00 |      - |         - |          NA |
| HashCode_Class                | .NET 9.0  | .NET 9.0  |  18.3589 ns | 0.0562 ns | 0.0525 ns |  18.3522 ns |  0.99 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| HashCode_RecordClass          | .NET 10.0 | .NET 10.0 |  19.4788 ns | 0.0748 ns | 0.0663 ns |  19.4834 ns |  1.00 |    0.01 |      - |         - |          NA |
| HashCode_RecordClass          | .NET 8.0  | .NET 8.0  |  19.5135 ns | 0.1045 ns | 0.0978 ns |  19.5137 ns |  1.00 |    0.01 |      - |         - |          NA |
| HashCode_RecordClass          | .NET 9.0  | .NET 9.0  |  19.4725 ns | 0.0696 ns | 0.0651 ns |  19.4536 ns |  1.00 |    0.01 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| HashCode_Struct               | .NET 10.0 | .NET 10.0 |  18.0371 ns | 0.0423 ns | 0.0396 ns |  18.0323 ns |  1.01 |    0.00 |      - |         - |          NA |
| HashCode_Struct               | .NET 8.0  | .NET 8.0  |  17.8347 ns | 0.0604 ns | 0.0565 ns |  17.8359 ns |  1.00 |    0.00 |      - |         - |          NA |
| HashCode_Struct               | .NET 9.0  | .NET 9.0  |  17.7281 ns | 0.0527 ns | 0.0493 ns |  17.7388 ns |  0.99 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| HashCode_RecordStruct         | .NET 10.0 | .NET 10.0 |  17.9693 ns | 0.0663 ns | 0.0588 ns |  17.9677 ns |  1.01 |    0.00 |      - |         - |          NA |
| HashCode_RecordStruct         | .NET 8.0  | .NET 8.0  |  17.7387 ns | 0.0446 ns | 0.0396 ns |  17.7409 ns |  1.00 |    0.00 |      - |         - |          NA |
| HashCode_RecordStruct         | .NET 9.0  | .NET 9.0  |  17.6324 ns | 0.0533 ns | 0.0498 ns |  17.6329 ns |  0.99 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| DictionaryLookup_RecordClass  | .NET 10.0 | .NET 10.0 |  23.5480 ns | 0.0569 ns | 0.0532 ns |  23.5466 ns |  0.87 |    0.00 |      - |         - |          NA |
| DictionaryLookup_RecordClass  | .NET 8.0  | .NET 8.0  |  27.0714 ns | 0.0723 ns | 0.0604 ns |  27.0830 ns |  1.00 |    0.00 |      - |         - |          NA |
| DictionaryLookup_RecordClass  | .NET 9.0  | .NET 9.0  |  27.1731 ns | 0.1995 ns | 0.1866 ns |  27.1932 ns |  1.00 |    0.01 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| DictionaryLookup_RecordStruct | .NET 10.0 | .NET 10.0 |  21.9100 ns | 0.0453 ns | 0.0424 ns |  21.9093 ns |  0.98 |    0.00 |      - |         - |          NA |
| DictionaryLookup_RecordStruct | .NET 8.0  | .NET 8.0  |  22.4496 ns | 0.0709 ns | 0.0663 ns |  22.4540 ns |  1.00 |    0.00 |      - |         - |          NA |
| DictionaryLookup_RecordStruct | .NET 9.0  | .NET 9.0  |  22.0946 ns | 0.0556 ns | 0.0520 ns |  22.0883 ns |  0.98 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Money_Add              | .NET 10.0 | .NET 10.0 |  11.2968 ns | 0.0393 ns | 0.0367 ns |  11.2966 ns |  0.76 |    0.00 |      - |         - |          NA |
| Domain_Money_Add              | .NET 8.0  | .NET 8.0  |  14.7982 ns | 0.0555 ns | 0.0519 ns |  14.7922 ns |  1.00 |    0.00 |      - |         - |          NA |
| Domain_Money_Add              | .NET 9.0  | .NET 9.0  |  12.5458 ns | 0.0443 ns | 0.0393 ns |  12.5471 ns |  0.85 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Money_Allocate         | .NET 10.0 | .NET 10.0 | 361.1574 ns | 0.6948 ns | 0.6499 ns | 361.1210 ns |  1.04 |    0.00 | 0.0010 |      96 B |        1.00 |
| Domain_Money_Allocate         | .NET 8.0  | .NET 8.0  | 347.8474 ns | 0.6121 ns | 0.5426 ns | 347.9189 ns |  1.00 |    0.00 | 0.0010 |      96 B |        1.00 |
| Domain_Money_Allocate         | .NET 9.0  | .NET 9.0  | 347.1290 ns | 1.3127 ns | 1.2279 ns | 347.1182 ns |  1.00 |    0.00 | 0.0010 |      96 B |        1.00 |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Money_ApplyTax         | .NET 10.0 | .NET 10.0 |  69.8342 ns | 0.1377 ns | 0.1221 ns |  69.8551 ns |  0.96 |    0.00 |      - |         - |          NA |
| Domain_Money_ApplyTax         | .NET 8.0  | .NET 8.0  |  72.9574 ns | 0.1048 ns | 0.0818 ns |  72.9573 ns |  1.00 |    0.00 |      - |         - |          NA |
| Domain_Money_ApplyTax         | .NET 9.0  | .NET 9.0  |  68.9360 ns | 0.2226 ns | 0.2083 ns |  68.8925 ns |  0.94 |    0.00 |      - |         - |          NA |
|                               |           |           |             |           |           |             |       |         |        |           |             |
| Domain_Parse_BusinessDate     | .NET 10.0 | .NET 10.0 |  88.5772 ns | 0.3475 ns | 0.3250 ns |  88.6328 ns |  0.91 |    0.01 |      - |         - |          NA |
| Domain_Parse_BusinessDate     | .NET 8.0  | .NET 8.0  |  96.8702 ns | 0.4684 ns | 0.4381 ns |  96.7486 ns |  1.00 |    0.01 |      - |         - |          NA |
| Domain_Parse_BusinessDate     | .NET 9.0  | .NET 9.0  |  95.0946 ns | 0.3956 ns | 0.3507 ns |  94.9548 ns |  0.98 |    0.01 |      - |         - |          NA |
