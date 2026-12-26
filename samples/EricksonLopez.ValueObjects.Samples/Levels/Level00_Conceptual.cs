// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Samples.Levels;

/// <summary>
/// Level 00: Conceptual Foundation of the EricksonLopez.ValueObjects Ecosystem.
/// Explains architectural principles, invariants, trade-offs, and primitive obsession contrast.
/// </summary>
public sealed class Level00_Conceptual : ILevel
{
    /// <inheritdoc />
    public int LevelNumber => 0;

    /// <inheritdoc />
    public string Title => "Conceptual & Invariant Foundation";

    /// <inheritdoc />
    public Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n===============================================================================");
        Console.WriteLine(" [LEVEL 00] CONCEPTUAL: ARCHITECTURAL PRINCIPLES AND DESIGN PHILOSOPHY");
        Console.WriteLine("===============================================================================");
        Console.ResetColor();

        Console.WriteLine("""
            1. WHAT IS ERICKSONLOPEZ.VALUEOBJECTS?
               It is a modular enterprise Value Objects ecosystem for .NET 10 LTS (C# 14)
               designed under strict principles of Domain-Driven Design (DDD), absolute
               immutability, zero-allocation performance, and Native AOT compatibility.

            2. WHAT PROBLEM DOES IT SOLVE?
               - Eliminates the 'Primitive Obsession' anti-pattern.
               - Prevents accidental semantic type mixing (e.g., passing a TaxRate instead of DiscountRate).
               - Enforces domain invariants upon instantiation (impossible to construct an invalid VO).
               - Prevents sensitive data (PII) leaks in logs via the [SensitiveData] contract.
               - Supports multi-country fiscal regulations (Argentina, Chile, Colombia, Dominican Republic, Mexico, Peru).

            3. ARCHITECTURAL PILLARS:
               a) Absolute Immutability: readonly record struct and sealed record with private constructors.
               b) Zero-Allocation Abstractions: Result<T> on the stack without unnecessary heap allocations.
               c) Domain Purity: Core library without dependencies on web or persistence frameworks.
               d) Clean Infrastructure Adapters: EF Core 10 ValueConverters, Dapper TypeHandlers, STJ Converters.
               e) Compile-Time Safety: Roslyn analyzers (ELVO001-ELVO004) + incremental source generators.
            """);

        // Minimal executable contrast: raw primitive currency corruption vs Money invariant
        Money usd = Money.Create(100.00m, CurrencyCode.USD).Value;
        Money eur = Money.Create(50.00m, CurrencyCode.EUR).Value;
        Result<Money> invalidCrossSum = usd.Add(eur);

        Console.WriteLine("4. EXECUTABLE INVARIANT CONTRAST:");
        Console.WriteLine($"   - Adding 100 USD + 50 EUR via Money.Add -> IsFailure={invalidCrossSum.IsFailure}, Code={invalidCrossSum.Error.Code}");
        return Task.CompletedTask;
    }
}
