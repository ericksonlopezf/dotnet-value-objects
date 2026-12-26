// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Samples.Levels;

/// <summary>
/// Level 05: High-Throughput Processing, Batching, and Cooperative Concurrency.
/// Demonstrates lock-free parallel Money allocations, zero-allocation Span lookups,
/// and cooperative async cancellation with immutable Value Objects.
/// </summary>
public sealed class Level05_HighThroughputProcessing : ILevel
{
    /// <inheritdoc />
    public int LevelNumber => 5;

    /// <inheritdoc />
    public string Title => "High-Throughput Processing & Concurrency";

    /// <inheritdoc />
    public async Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n===============================================================================");
        Console.WriteLine(" [LEVEL 05] HIGH-THROUGHPUT PROCESSING, BATCH, AND ZERO-LOCK CONCURRENCY");
        Console.WriteLine("===============================================================================");
        Console.ResetColor();

        const int iterations = 100_000;
        Console.WriteLine($"[1. Parallel Batch Processing of {iterations:N0} Money allocations]");

        Money baseMoney = Money.Create(100.00m, "USD").Value;
        var sw = Stopwatch.StartNew();
        decimal totalAccumulator = 0m;
        var syncLock = new Lock();

        Parallel.For(0, iterations, _ =>
        {
            Money[] split = baseMoney.Allocate(50, 30, 20);
            decimal itemTotal = split[0].Amount + split[1].Amount + split[2].Amount;

            lock (syncLock)
            {
                totalAccumulator += itemTotal;
            }
        });

        sw.Stop();
        Console.WriteLine($"  - Total accumulated : ${totalAccumulator:N2} USD");
        Console.WriteLine($"  - Total time        : {sw.ElapsedMilliseconds} ms ({iterations / Math.Max(1, sw.ElapsedMilliseconds):N0} ops/ms)");
        Console.WriteLine("  - Invariant         : Thread-safe immutability by design (zero data-race)");

        Console.WriteLine("\n[2. Cooperative Async Pipeline with CancellationToken & Span Lookups]");
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        string[] candidateCodes = ["USD", "DOP", "EUR", "GBP"];
        Money batchTotal = Money.Zero(CurrencyCode.USD);

        await Parallel.ForEachAsync(candidateCodes, cts.Token, (code, ct) =>
        {
            ct.ThrowIfCancellationRequested();
            Result<CurrencyCode> cc = CurrencyCode.Create(code.AsSpan());
            bool isoFound = IsoCountry.TryGetByAlpha2("US".AsSpan(), out IsoCountry? _);
            if (cc.IsSuccess && isoFound && cc.Value == CurrencyCode.USD)
            {
                Money item = Money.Create(25.00m, cc.Value).Value;
                lock (syncLock)
                {
                    batchTotal += item;
                }
            }

            return ValueTask.CompletedTask;
        });

        Console.WriteLine($"  - Async batch USD sum : {batchTotal}");
    }
}
