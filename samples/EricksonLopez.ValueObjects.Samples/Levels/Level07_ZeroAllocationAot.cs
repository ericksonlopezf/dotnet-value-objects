// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Text.Json;
using System.Threading.Tasks;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Samples.Support;
using EricksonLopez.ValueObjects.Serialization.Json;

namespace EricksonLopez.ValueObjects.Samples.Levels;

/// <summary>
/// Level 07: Scalability, Zero-Allocation Memory Model, Span Parsing, and Native AOT <see cref="System.Text.Json.Serialization.JsonSerializerContext"/>.
/// </summary>
public sealed class Level07_ZeroAllocationAot : ILevel
{
    /// <inheritdoc />
    public int LevelNumber => 7;

    /// <inheritdoc />
    public string Title => "Zero-Allocation & Native AOT Serialization";

    /// <inheritdoc />
    public Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n===============================================================================");
        Console.WriteLine(" [LEVEL 07] SCALABILITY, ZERO-ALLOCATION MEMORY FOOTPRINT, AND NATIVE AOT");
        Console.WriteLine("===============================================================================");
        Console.ResetColor();

        Console.WriteLine("[1. Zero-Allocation Parsing with ReadOnlySpan<char>]");
        if (TaxRate.TryParse("18.50".AsSpan(), null, out TaxRate parsedTax))
        {
            Console.WriteLine($"  - TaxRate.TryParse(Span)  : {parsedTax}");
        }

        TaxRate taxFromSpan = TaxRate.Parse("21%".AsSpan(), null);
        Percentage pctFromString = Percentage.Parse("33.33%");
        Percentage.TryParse("75".AsSpan(), null, out Percentage pctFromSpan);
        Quantity qtyFromString = Quantity.Parse("1,000");
        Quantity.TryParse("250".AsSpan(), null, out Quantity qtyFromSpan);
        BusinessDate bdFromString = BusinessDate.Parse("2026-12-31");
        BusinessDate.TryParse("2026-01-15".AsSpan(), null, out BusinessDate bdFromSpan);
        DiscountRate drFromString = DiscountRate.Parse("5.5%");
        DiscountRate.TryParse("10", null, out DiscountRate drFromStr);

        Console.WriteLine($"  - TaxRate={taxFromSpan}, Pct={pctFromString}/{pctFromSpan}, Qty={qtyFromString.Value}/{qtyFromSpan.Value}");
        Console.WriteLine($"  - BusinessDate={bdFromString}/{bdFromSpan}, DiscountRate={drFromString}/{drFromStr}");

        Console.WriteLine("\n[2. Money.TryFormat — ISpanFormattable]");
        Money amount = Money.Create(1_234.567m, "USD").Value;
        Span<char> buf = stackalloc char[64];
        if (amount.TryFormat(buf, out int written, "N2".AsSpan(), null))
        {
            Console.WriteLine($"  - TryFormat N2 : {new string(buf[..written])}");
        }

        Console.WriteLine("\n[3. Native AOT JsonSerializerContext (Zero Reflection)]");
        var aotOptions = new JsonSerializerOptions().AddValueObjectConverters();
        aotOptions.Converters.Add(new ShipmentTagJsonConverter());
        aotOptions.Converters.Add(new WarehouseZoneCodeJsonConverter());
        var aotContext = new ShowcaseJsonContext(aotOptions);

        var payload = new ShowcaseAotPayload(
            Tag: ShipmentTag.Create("SHP-2026-8801").Value,
            Zone: WarehouseZoneCode.Create("ZONE-B2").Value,
            ContactEmail: Email.Create("aot@enterprise.com").Value,
            ContactPhone: PhoneNumber.Create("+1-809-555-0144").Value,
            Currency: CurrencyCode.USD,
            DiscountPct: Percentage.Create(12.5m).Value,
            ScheduledDate: BusinessDate.Create(new DateOnly(2026, 11, 15)).Value);

        string aotJson = JsonSerializer.Serialize(payload, aotContext.ShowcaseAotPayload);
        ShowcaseAotPayload? roundTripped = JsonSerializer.Deserialize(aotJson, aotContext.ShowcaseAotPayload);
        Console.WriteLine($"  - AOT Payload JSON : {aotJson}");
        Console.WriteLine($"  - Round-Tripped Tag: {roundTripped?.Tag}, Zone: {roundTripped?.Zone}, Date: {roundTripped?.ScheduledDate}");

        Money moneySample = Money.USD(499.95m);
        string moneyJson = JsonSerializer.Serialize(moneySample, aotContext.Money);
        Money moneyBack = JsonSerializer.Deserialize(moneyJson, aotContext.Money);
        Console.WriteLine($"  - AOT Money JSON   : {moneyJson} -> {moneyBack}");

        Console.WriteLine("\n[4. GC Heap Footprint — Struct VOs on Stack]");
        long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1_000; i++)
        {
            Money m1 = Money.Create(100m, CurrencyCode.USD).Value;
            Money m2 = Money.Create(50m, CurrencyCode.USD).Value;
            Money sum = m1 + m2;
            _ = sum.Amount;
        }

        long allocatedAfter = GC.GetAllocatedBytesForCurrentThread();
        Console.WriteLine($"  - Allocations across 1,000 Money ops: {allocatedAfter - allocatedBefore} bytes on Heap");

        const int iterations = 25_000;
        Money baseMoney = Money.Create(100.00m, "USD").Value;
        decimal totalAccumulator = 0m;
        object syncLock = new();
        var sw = Stopwatch.StartNew();

        Parallel.For(0, iterations, _ =>
        {
            Money[] split = baseMoney.Allocate(50, 30, 20);
            decimal itemTotal = split[0].Amount + split[1].Amount + split[2].Amount;
            lock (syncLock) { totalAccumulator += itemTotal; }
        });

        sw.Stop();
        Console.WriteLine($"  - Parallel {iterations:N0} ops in {sw.ElapsedMilliseconds} ms -> Total ${totalAccumulator:N2} USD");
        return Task.CompletedTask;
    }
}
