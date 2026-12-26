# Level 05: High-Throughput Processing & Concurrency

> **Source Mirror:** [`samples/EricksonLopez.ValueObjects.Samples/Levels/Level05_HighThroughputProcessing.cs`](../../samples/EricksonLopez.ValueObjects.Samples/Levels/Level05_HighThroughputProcessing.cs)  
> **Module:** Lock-Free Parallel Immutability, Cooperative `CancellationToken` & `ReadOnlySpan<char>` Lookups

---

## 1. Lock-Free Parallel Allocation & Async Pipelines

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

Money baseMoney = Money.Create(100.00m, CurrencyCode.USD).Value;
Parallel.For(0, 100_000, _ =>
{
    Money[] split = baseMoney.Allocate(50, 30, 20);
    _ = split[0] + split[1] + split[2];
});

using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
await Parallel.ForEachAsync(["USD", "DOP", "EUR"], cts.Token, (code, ct) =>
{
    ct.ThrowIfCancellationRequested();
    Result<CurrencyCode> cc = CurrencyCode.Create(code.AsSpan());
    _ = IsoCountry.TryGetByAlpha2("US".AsSpan(), out IsoCountry? _);
    return ValueTask.CompletedTask;
});
```
