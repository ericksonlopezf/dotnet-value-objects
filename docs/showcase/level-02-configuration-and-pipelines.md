# Level 02: Configuration, Normalization Pipelines, Ranges & Dates

> **Source Mirror:** [`samples/EricksonLopez.ValueObjects.Samples/Levels/Level02_ConfigurationAndPipelines.cs`](../../samples/EricksonLopez.ValueObjects.Samples/Levels/Level02_ConfigurationAndPipelines.cs)  
> **Module:** `StringPipeline`, `IsoCountry` Catalog, `Range<T>`, `BusinessDate` & `TimeRange`

---

## 1. String Pipelines & ISO 3166-1 Country Lookups

```csharp
using System;
using EricksonLopez.ValueObjects;

Country country = Country.Create("  do   ").Value;
Country normalized = Country.CreateNormalized("  ES  ".AsSpan()).Value;
CountryCode cc = country.ToCountryCode();
IsoCountry? iso = cc.ToIsoCountry();

bool found = IsoCountry.TryGetByAlpha2("DO".AsSpan(), out IsoCountry? doEntry);
bool byDgii = IsoCountry.TryGetByDgiiCode("840", out IsoCountry? usEntry);
```

## 2. `Range<T>`, `BusinessDate` & Overnight `TimeRange`

```csharp
using System;
using EricksonLopez.ValueObjects;

Range<DateOnly> q1 = Range<DateOnly>.Create(new DateOnly(2026, 1, 1), new DateOnly(2026, 3, 31)).Value;
int totalDays = q1.Days();

BusinessDate invoiceDate = BusinessDate.Create(new DateOnly(2026, 8, 24)).Value;
TimeRange nightShift = TimeRange.Create(new TimeOnly(22, 0), new TimeOnly(6, 0), allowOvernight: true).Value;
bool containsMidnight = nightShift.Contains(new TimeOnly(0, 30)); // true
```
