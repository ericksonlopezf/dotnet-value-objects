# Enterprise Cookbook: `EricksonLopez.ValueObjects`

> **Target Framework:** `.NET 10.0 LTS` (`net10.0`, C# 14, `<ImplicitUsings>disable</ImplicitUsings>`)  
> **Architecture:** Pure DDD · Result Pattern · Native AOT-First · Explicit Imports

---

## Recipe 1: Sovereign Currency Invariants, Fowler Allocation, and Payment Installments

### Problem
E-commerce and billing systems must aggregate line items, apply discounts and taxes, and split invoice totals across payment installments or revenue-sharing partners without mixing currencies (`USD` + `EUR`) or losing fractional cents through naive division.

### Solution
Compose `Money`, `CurrencyCode`, `TaxRate`, `DiscountRate`, `StandardPaymentTerm`, and `PaymentTermSchedule.AllocateInstallments` so every monetary operation enforces currency equality and penny-exact conservation.

### Complete Code
```csharp
using System;
using System.Collections.Generic;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Commercial;

namespace EricksonLopez.Cookbooks.ValueObjects;

public sealed record CartLine(string Sku, Money UnitPrice, Quantity Qty);

public static class CheckoutAllocator
{
    public static Result<Money[]> ComputeAndSplitInvoice(
        IReadOnlyList<CartLine> lines,
        TaxRate taxRate,
        DiscountRate discountRate)
    {
        if (lines.Count == 0)
        {
            return Result<Money[]>.Failure(Error.Validation("Invoice.Empty", "At least one line item is required."));
        }

        Money subtotal = Money.Zero(lines[0].UnitPrice.Currency);
        foreach (CartLine line in lines)
        {
            Money lineTotal = line.UnitPrice * line.Qty.Value;
            Result<Money> addResult = subtotal.Add(lineTotal);
            if (addResult.IsFailure)
            {
                return Result<Money[]>.Failure(addResult.Error);
            }

            subtotal = addResult.Value;
        }

        Money net = discountRate.IsZero ? subtotal : discountRate.ApplyTo(subtotal);
        Money tax = taxRate.CalculateTax(net);
        Money grandTotal = net + tax;

        Result<StandardPaymentTerm> term1 = StandardPaymentTerm.Create(dueDays: 15, discountDays: 5, discountPercentage: 2m, paymentPercentage: 50m);
        Result<StandardPaymentTerm> term2 = StandardPaymentTerm.Create(dueDays: 30, paymentPercentage: 50m);
        if (term1.IsFailure || term2.IsFailure)
        {
            return Result<Money[]>.Failure(term1.IsFailure ? term1.Error : term2.Error);
        }

        return PaymentTermSchedule.AllocateInstallments(grandTotal, [term1.Value, term2.Value]);
    }
}
```

### Explanation
1. `Money.Zero(lines[0].UnitPrice.Currency)` initializes a valid zero accumulator without triggering `ELVO004` (`default(Money)`).
2. `subtotal.Add(lineTotal)` returns `Result<Money>`, failing gracefully with `Money.CurrencyMismatch` if any line uses another currency.
3. `DiscountRate.ApplyTo(Money)` and `TaxRate.CalculateTax(Money)` keep rounding and scale invariants centralized.
4. `PaymentTermSchedule.AllocateInstallments` splits `grandTotal` across slices summing to `100%` and reconciles any remainder penny on the first installment.

### Best Practices
- Always use `subtotal.Add(other)` when aggregating external inputs from distinct sources so cross-currency mismatches return `Result<Money>` instead of throwing `DomainException`.
- Persist `Money` as separate `amount` (`decimal`) and `currency` (`char(3)`) columns in relational databases.

### Common Pitfalls
- Never initialize `Money total = default;` or `new Money()` (`ELVO004`); always use `Money.Zero(currency)` or `Money.Create(amount, currency)`.
- Never pass `0.18m` to `TaxRate.Create(...)` expecting `18%`; `TaxRate.Create` expects percentage points (`18.0m` in `[0..100]`).

---

## Recipe 2: Multi-Country Statutory Fiscal Identifier Validation & Routing

### Problem
Cross-border Latin American platforms must validate taxpayer identifiers across multiple jurisdictions (Dominican Republic, Mexico, Chile, Colombia, Peru, Argentina) using statutory Modulo-10, Modulo-11, Luhn, and format rules before submitting documents to tax authorities.

### Solution
Route normalized ISO 3166-1 alpha-2 country codes (`CountryCode`) to the corresponding `EricksonLopez.ValueObjects.Fiscal.*` value objects (`Rnc`, `Rfc`, `Rut`, `Nit`, `Ruc`, `Cuit`), returning `Result<string>` with deterministic validation error codes.

### Complete Code
```csharp
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Fiscal.Argentina;
using EricksonLopez.ValueObjects.Fiscal.Chile;
using EricksonLopez.ValueObjects.Fiscal.Colombia;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;
using EricksonLopez.ValueObjects.Fiscal.Mexico;
using EricksonLopez.ValueObjects.Fiscal.Peru;

namespace EricksonLopez.Cookbooks.ValueObjects;

public static class CrossBorderTaxIdRouter
{
    public static Result<string> ValidateCanonicalTaxId(CountryCode country, string? rawTaxId)
    {
        if (!country.IsInitialized)
        {
            return Result<string>.Failure(Error.Validation("Country.Uninitialized", "CountryCode must be initialized."));
        }

        if (string.IsNullOrWhiteSpace(rawTaxId))
        {
            return Result<string>.Failure(Error.Validation("TaxId.Required", "Tax identification number is required."));
        }

        return country.Value switch
        {
            "DO" => Rnc.Create(rawTaxId).Map(static r => r.Value),
            "MX" => Rfc.Create(rawTaxId).Map(static r => r.Value),
            "CL" => Rut.Create(rawTaxId).Map(static r => r.ToCanonicalString()),
            "CO" => Nit.Create(rawTaxId).Map(static n => n.ToCanonicalString()),
            "PE" => Ruc.Create(rawTaxId).Map(static r => r.Value),
            "AR" => Cuit.Create(rawTaxId).Map(static c => c.Value),
            _ => Result<string>.Failure(Error.Validation("Country.Unsupported", $"No fiscal satellite configured for '{country.Value}'."))
        };
    }
}
```

### Explanation
1. Each satellite enforces its statutory checksum inside `Create(...)`, stripping hyphens/dots deterministically while enforcing bounded input caps.
2. `.Map(...)` projects validated value objects into canonical persisted strings without throwing exceptions.

### Best Practices
- Use `CountryCode` (stack-allocated `readonly record struct`) and `IsoCountry` when resolving country metadata or DGII Formato 609 territory codes.
- For high-throughput Dominican Republic batch pipelines, prefer `RncStruct` and `EncfStruct` (`0 B` heap allocation) over reference records.

### Common Pitfalls
- Do not strip or pre-format inputs manually before calling `Create(...)`; factory methods handle canonicalization and reject oversized buffers (`> 32` chars).
- Do not compare `string` tax IDs directly without normalizing through their Value Object factory first.

---

## Recipe 3: Two-Tier PII Masking & Privacy-Preserving Telemetry

### Problem
Enterprise APIs and telemetry pipelines must log customer operations without leaking plaintext PII (`Email`, `PhoneNumber`, `NationalId`, `PasswordHash`, `HmacSha256Hash`) while still preserving `IParsable<T>` round-trip fidelity for domain serialization and SMTP/SMS delivery.

### Solution
Follow the two-tier `[SensitiveData]` contract: Tier-1 non-parsable secrets (`PasswordHash`, `HmacSha256Hash`, `LicenseKey`) automatically redact `ToString()`, while Tier-2 `IParsable<T>` PII structs (`Email`, `PhoneNumber`, `Cedula`, `Curp`) expose `.ToMaskedString()` and the `:M` format specifier for logs.

### Complete Code
```csharp
using System;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.Cookbooks.ValueObjects;

public static class PrivacyTelemetryFormatter
{
    public static string BuildSafeAuditLine(Email email, PhoneNumber phone, PasswordHash passwordHash)
    {
        // Tier-2 IParsable PII: call ToMaskedString() or :M for log output
        string maskedEmail = email.ToMaskedString();
        string maskedPhone = $"{phone:M}";

        // Tier-1 secret: ToString() automatically returns "***HASHED***"
        string redactedHash = passwordHash.ToString();

        return $"Email={maskedEmail} | Phone={maskedPhone} | Hash={redactedHash}";
    }
}
```

### Explanation
1. `email.ToMaskedString()` outputs `"u***@domain.com"` and `$"{phone:M}"` outputs `"+***1234"`, preventing raw PII from reaching log sinks.
2. Meanwhile, `Email.Parse(email.ToString(), null)` continues to round-trip cleanly across HTTP/JSON boundaries.
3. `passwordHash.ToString()` is permanently redacted (`"***HASHED***"`) and its equality check executes in constant time.

### Best Practices
- Always pass `.ToMaskedString()` or `:M` to structured loggers (`ILogger`) for `Email`, `PhoneNumber`, `Cedula`, `Curp`, and `ContactInfo`.
- Use `Email.CreateWithBlindIndex(...)` when you need deterministic encrypted-index lookups alongside normalized emails.

### Common Pitfalls
- Never log `email.Value` or interpolate `{email}` directly into log templates (`BC-017` restored `Email.ToString()` to unmasked canonical form for `IParsable<Email>` round-trips).

---

## Recipe 4: Compile-Time `[ValueObject]` Source Generation & Roslyn Analyzers

### Problem
Hand-writing `IParsable<T>`, `ISpanParsable<T>`, Native AOT `JsonConverter<T>`, Dapper `TypeHandler<T>`, EF Core `ValueConverter<T, P>`, and explicit conversion operators for every custom Value Object creates repetitive boilerplate and drift.

### Solution
Wire `EricksonLopez.ValueObjects.Analyzers` and `EricksonLopez.ValueObjects.Generators` as `OutputItemType="Analyzer" ReferenceOutputAssembly="false"`, declare a `partial` Value Object with `[ValueObject]`, and let Roslyn enforce `ELVO001`–`ELVO004` and synthesize the boundary hooks at compile time.

### Complete Code
```csharp
using System;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.Cookbooks.ValueObjects;

[ValueObject(GenerateConversionOperators = true, GeneratePersistenceHooks = true)]
public readonly partial record struct TrackingCode
{
    public string Value { get; }
    public bool IsInitialized { get; }

    private TrackingCode(string value)
    {
        Value = value;
        IsInitialized = true;
    }

    public static Result<TrackingCode> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Result<TrackingCode>.Failure(Error.Validation("TrackingCode.Required", "Tracking code is required."));
        }

        string normalized = value.Trim().ToUpperInvariant();
        return normalized.StartsWith("TRK-", StringComparison.Ordinal)
            ? Result<TrackingCode>.Success(new TrackingCode(normalized))
            : Result<TrackingCode>.Failure(Error.Validation("TrackingCode.InvalidPrefix", "Tracking code must start with 'TRK-'."));
    }

    public override string ToString() => Value ?? string.Empty;
}
```

### Explanation
1. `ELVO001` ensures the constructor is `private`; `ELVO002` verifies `public static Result<TrackingCode> Create(...)`; `ELVO003` verifies `readonly` immutability; `ELVO004` blocks `default(TrackingCode)` or `new TrackingCode()`.
2. `ValueObjectIncrementalGenerator` emits `TrackingCode.Parse`, `TrackingCode.TryParse` (string and `ReadOnlySpan<char>`), explicit `(string)` / `(TrackingCode)` operators, `TrackingCodeJsonConverter`, `TrackingCodeDapperTypeHandler`, and `TrackingCodeValueConverter`.

### Best Practices
- Reference both `Analyzers` and `Generators` with `OutputItemType="Analyzer" ReferenceOutputAssembly="false"` in domain and application projects.
- Prefer `Create(...)` or `TryParse(...)` at untrusted boundaries; reserve explicit `(TrackingCode)raw` casts for trusted assertions since failed casts throw `InvalidCastException`.

### Common Pitfalls
- Forgetting the `partial` modifier on `[ValueObject]` types prevents `ValueObjectIncrementalGenerator` from emitting the synthesized members.
- Initializing `var arr = new TrackingCode[4];` triggers `ELVO004` because non-empty array creation leaves elements in `default(TrackingCode)` state.

---

## Recipe 5: Native AOT `JsonSerializerContext` and EF Core 10 / Dapper Persistence

### Problem
Dynamic reflection converters (`MethodInfo.Invoke`, runtime `MakeGenericType`) fail under .NET Native AOT trimming (`IL2026`/`IL3050`), and hand-wired ORM mappings easily omit value comparers or uninitialized struct checks.

### Solution
Combine a compile-time `JsonSerializerContext` with `JsonSerializerOptionsExtensions.AddValueObjectConverters()`, EF Core's `ConfigureDomainValueObjects()`, and Dapper's `ValueObjectTypeHandlers.RegisterAll()`.

### Complete Code
```csharp
using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Dapper;
using EricksonLopez.ValueObjects.EntityFrameworkCore;
using EricksonLopez.ValueObjects.Serialization.Json;
using Microsoft.EntityFrameworkCore;

namespace EricksonLopez.Cookbooks.ValueObjects;

public sealed record BillingProfileDto(Email BillingEmail, Money CreditLimit);

[JsonSourceGenerationOptions(WriteIndented = false)]
[JsonSerializable(typeof(BillingProfileDto))]
public partial class BillingJsonContext : JsonSerializerContext
{
}

public sealed class BillingDbContext : DbContext
{
    public BillingDbContext(DbContextOptions<BillingDbContext> options) : base(options) { }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.ConfigureDomainValueObjects();
        base.ConfigureConventions(configurationBuilder);
    }

    public static string SerializeAot(BillingProfileDto dto)
    {
        JsonSerializerOptions opts = new JsonSerializerOptions().AddValueObjectConverters();
        var ctx = new BillingJsonContext(opts);
        return JsonSerializer.Serialize(dto, ctx.BillingProfileDto);
    }

    public static void RegisterDapper()
    {
        ValueObjectTypeHandlers.RegisterAll();
    }
}
```

### Explanation
1. `new BillingJsonContext(opts)` binds compile-time `JsonTypeInfo<BillingProfileDto>` metadata to the AOT-safe converters registered by `AddValueObjectConverters()`.
2. `configurationBuilder.ConfigureDomainValueObjects()` configures EF Core 10 `ValueConverter`s and `ValueObjectValueComparer<T>`s across built-in core Value Objects.
3. `ValueObjectTypeHandlers.RegisterAll()` registers thread-safe Dapper `SqlMapper.TypeHandler`s using .NET 10 `System.Threading.Lock`.

### Best Practices
- Call `ValueObjectTypeHandlers.RegisterAll()` once at application startup before executing Dapper queries.
- For custom Value Objects under Native AOT, register explicit converters via `ValueObjectJsonConverterFactory.RegisterSingleValueConverter` or `RegisterParsableConverter` instead of relying on reflection fallback.

### Common Pitfalls
- Passing `JsonSerializerContext.Default` without `.AddValueObjectConverters()` omits converters for types in `EricksonLopez.ValueObjects` that have no compile-time `System.Text.Json` dependency.

---

## Recipe 6: Zero-Allocation Logistics & `DomainPrimitives` StrongId Bridging

### Problem
Warehouse and shipping domains must convert weights (`MassWeight`), compute IATA volumetric/chargeable weights (`PhysicalDimensions`), parse GS1 retail scale barcodes (`RetailScaleBarcodeParser`), and interoperate with `EricksonLopez.DomainPrimitives.Abstractions` Strong IDs (`IStrongId<TSelf, TValue>`).

### Solution
Use `MassWeight`, `PhysicalDimensions`, `Barcode`, and `ValueObjectDomainPrimitiveExtensions` (`ToDomainPrimitive`, `ToStrongId`, `FromStrongId`) with `EricksonLopez.Result` error bridging (`ToError`, `ToPrimitiveError`).

### Complete Code
```csharp
using System;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.DomainPrimitives;

namespace EricksonLopez.Cookbooks.ValueObjects;

public static class FreightAndIdBridge
{
    public static Result<(MassWeight Chargeable, CustomerCode Customer)> PrepareShipment<TStrongId>(
        decimal lengthCm,
        decimal widthCm,
        decimal heightCm,
        decimal grossKg,
        TStrongId customerId)
        where TStrongId : struct, IStrongId<TStrongId, string>
    {
        Result<MassWeight> weightRes = MassWeight.FromKilograms(grossKg);
        if (weightRes.IsFailure)
        {
            return Result<(MassWeight, CustomerCode)>.Failure(weightRes.Error);
        }

        Result<PhysicalDimensions> dimsRes = PhysicalDimensions.Create(
            lengthCm, widthCm, heightCm, DimensionUnit.Centimeter, weightRes.Value);
        if (dimsRes.IsFailure)
        {
            return Result<(MassWeight, CustomerCode)>.Failure(dimsRes.Error);
        }

        Result<MassWeight> chargeableRes = dimsRes.Value.CalculateChargeableWeight(5000m);
        if (chargeableRes.IsFailure)
        {
            return Result<(MassWeight, CustomerCode)>.Failure(chargeableRes.Error);
        }

        Result<CustomerCode> customerRes = customerId.FromStrongId<TStrongId, string, CustomerCode>(CustomerCode.Create);
        return customerRes.IsSuccess
            ? Result<(MassWeight, CustomerCode)>.Success((chargeableRes.Value, customerRes.Value))
            : Result<(MassWeight, CustomerCode)>.Failure(customerRes.Error);
    }
}
```

### Explanation
1. `PhysicalDimensions.CalculateChargeableWeight(5000m)` returns `max(grossWeight, VolumeCm3 / 5000)` in kilograms as a stack-allocated `MassWeight`.
2. `customerId.FromStrongId(...)` converts a struct `IStrongId<TStrongId, string>` into a validated `CustomerCode` without boxing, failing cleanly if `customerId.IsDefault`.

### Best Practices
- Prefer `FromDomainPrimitive` and `FromStrongId` (generic struct constraints) over interface-typed `ToValueObject` to avoid boxing value-type Strong IDs.

### Common Pitfalls
- Passing `decimal` or reference-type primitives to `ToDomainPrimitive` / `ToStrongId` violates the `: struct` constraint aligned with `EricksonLopez.DomainPrimitives.Abstractions 4.0.0` (`BC-020`).
