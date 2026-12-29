# Migration Guide: From NodaMoney to EricksonLopez.ValueObjects

> **Target:** Direct migration of monetary arithmetic, currency codes, and financial distribution.  
> **Key Benefits:** Zero heap allocations on arithmetic, NativeAOT trimming safety, Roslyn analyzer enforcement, and built-in Martin Fowler lossless allocation.

---

## 1. Concept Mapping Table

| NodaMoney Concept | EricksonLopez.ValueObjects Equivalent | Architectural Advantage |
|---|---|---|
| `NodaMoney.Money` (`readonly struct`) | `EricksonLopez.ValueObjects.Money` (`readonly record struct`) | 0 B operator arithmetic, non-throwing `Result<Money>` factories & methods |
| `NodaMoney.Currency` | `EricksonLopez.ValueObjects.CurrencyCode` | Compact stack-allocated 3-char ISO 4217 struct with NativeAOT trimming safety |
| `money.Divide(...)` / `Split(parts)` | `money.Allocate(ratios)` / `money.Distribute(parts)` | Fowler's proportional & equal remainder cent distribution returning `Money[]` |
| Direct constructor `new Money(100, "USD")` | `Money.Create(100m, CurrencyCode.USD)` | Result-pattern validation preventing unhandled invalid currencies |
| `money.Amount` / `money.Currency` | `money.Amount` / `money.Currency` | 100% property naming compatibility |

---

## 2. Code Comparison & Refactoring

### Before (NodaMoney)

```csharp
using NodaMoney;

// Creation
var price = new Money(199.99m, "USD");
var discount = new Money(20.00m, "USD");

// Arithmetic
var finalPrice = price - discount;

// Allocation
var shares = finalPrice.Split(3); // Returns IEnumerable<Money>
```

### After (EricksonLopez.ValueObjects)

```csharp
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

// Creation with explicit validation
Result<Money> priceResult = Money.Create(199.99m, CurrencyCode.USD);
Result<Money> discountResult = Money.Create(20.00m, "USD");

if (priceResult.IsSuccess && discountResult.IsSuccess)
{
    // Direct struct operator arithmetic (0 B heap allocation)
    Money finalPrice = priceResult.Value - discountResult.Value;

    // Lossless remainder-preserving distribution
    Money[] shares = finalPrice.Distribute(3);
}
```

---

## 3. Database Persistence Migration

NodaMoney typically requires custom value converters. Replace them with:

```csharp
using System.Globalization;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Dapper;
using EricksonLopez.ValueObjects.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

// Entity Framework Core 10
protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
{
    // Maps CurrencyCode and all Core scalar Value Objects automatically
    configurationBuilder.ConfigureDomainValueObjects();
}

protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    // Map Money via HasConversion (or store Amount + Currency as separate properties)
    modelBuilder.Entity<InvoiceEntity>().Property(x => x.Total).HasConversion(
        static m => $"{m.Amount.ToString(CultureInfo.InvariantCulture)} {m.Currency.Value}",
        static s => Money.Parse(s, CultureInfo.InvariantCulture));
}

// Dapper (application startup)
ValueObjectTypeHandlers.RegisterAll();
```
