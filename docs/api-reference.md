# Public API Reference: `EricksonLopez.ValueObjects`

> **Target Framework:** `.NET 10.0 LTS` (`net10.0`; `netstandard2.0` exclusively for Roslyn Analyzers & Source Generators)  
> **Complete AST Catalog:** See [`docs/showcase/api-inventory.md`](showcase/api-inventory.md) for all 2,222 public symbols across all 14 `src/` packages.

---

## `EricksonLopez.ValueObjects.Money.Create`

### 1. Signature
```csharp
public static Result<Money> Create(decimal amount, CurrencyCode currency, int? decimals = null)
public static Result<Money> Create(decimal amount, CurrencyCode currency, int decimals)
public static Result<Money> Create(decimal amount, string currency, int? decimals = null)
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `amount` | `decimal` | Monetary magnitude in minor/major units. | Within `±999_999_999_999_999.999999m`; scale `<= 6` decimals. | Required |
| `currency` | `CurrencyCode` / `string` | Target ISO 4217 currency. | `currency.IsInitialized == true`, or valid 3-letter ISO currency code string. | Required |
| `decimals` | `int?` / `int` | Optional explicit decimal rounding precision. | Range `0..6`. | `null` (`currency.DecimalPlaces`) |

### 3. Returns
`Result<Money>` containing the stack-allocated `readonly record struct Money` on success, or a structured validation `Error` on failure.

### 4. Exceptions & Failure Contracts
- **Never throws for domain validation**: Returns `Money.UninitializedCurrency`, `Money.InvalidCurrency`, `Money.AmountOutOfRange`, `Money.InvalidDecimals`, or `Money.TooManyDecimals`.
- **Guard exceptions**: Synchronous operators (`+`, `-`, `*`, `<`, `>`, `<=`, `>=`) and `Zero`/`Allocate`/`Distribute` throw `DomainException` when currencies mismatch or operands are uninitialized.

### 5. Remarks
`Money` is an immutable `readonly record struct` enforcing ISO 4217 decimal scale and currency parity. Thread-safe and Native AOT compatible with zero runtime reflection.

### 6. Basic Example
```csharp
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

Result<Money> price = Money.Create(199.99m, CurrencyCode.USD);
```

### 7. Advanced Example
```csharp
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

Result<Money> total = Money.Create(100.00m, "USD", decimals: 2);
Money[] shares = total.Value.Allocate(1, 1, 1);
```

### 8. Best Practices
- Prefer `Money.Create(amount, CurrencyCode.USD)` over string overloads in hot paths to skip ISO string lookup.

### 9. Performance Profile
`O(1)` time complexity, `0 B` heap allocation (`readonly record struct`).

### 10. Common Errors
- Passing `default(CurrencyCode)` fails with `Money.UninitializedCurrency`.

### 11. When to Use
Any domain calculation involving currency amounts, tax, discounts, or multi-party splits.

### 12. When NOT to Use
Do not use `Money` for unitless ratios or percentages; use `Percentage`, `TaxRate`, or `DiscountRate` instead.

---

## `EricksonLopez.ValueObjects.Money.Allocate`

### 1. Signature
```csharp
public Money[] Allocate(params ReadOnlySpan<int> ratios)
public Money[] Distribute(int parts)
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `ratios` | `ReadOnlySpan<int>` | Allocation weights for proportional split (`Allocate`). | Non-empty, non-negative weights with at least one positive weight; `Int64` sum must not overflow. | Required |
| `parts` | `int` | Number of equal shares (`Distribute`). | Strictly positive integer (`parts > 0`). | Required |

### 3. Returns
`Money[]` whose element sum strictly equals `this` down to the currency's minor unit (`0` remainder cents lost).

### 4. Exceptions & Failure Contracts
- Throws `DomainException` if `!IsInitialized`.
- Throws `ArgumentException` if `ratios` is empty, any ratio is negative, or all ratios are zero (`parts <= 0` for `Distribute`).
- Throws `OverflowException` if checked 64-bit ratio summation overflows (`BC-018`).

### 5. Remarks
Implements Martin Fowler's lossless money allocation using `stackalloc` scratch spans for up to 128 parts.

### 6. Basic Example
```csharp
using EricksonLopez.ValueObjects;

Money pot = Money.USD(100.00m);
Money[] equalShares = pot.Distribute(3); // [33.34 USD, 33.33 USD, 33.33 USD]
```

### 7. Advanced Example
```csharp
using EricksonLopez.ValueObjects;

Money revenue = Money.DOP(1000.00m);
Money[] partnerShares = revenue.Allocate(50, 30, 20);
```

### 8. Best Practices
- Use `PaymentTermSchedule.AllocateInstallments` when splitting invoices across dated commercial schedules.

### 9. Performance Profile
`O(n)` time; allocates only the returned `Money[]` array (stack-allocated intermediate calculations up to 128 ratios).

### 10. Common Errors
- Passing `0` or negative weights triggers `ArgumentException`.

### 11. When to Use
Splitting invoices, commissions, royalties, or tax bases without rounding drift.

### 12. When NOT to Use
Do not use for floating-point percentage previews where exact conservation is not required; use `Multiply` or `ApplyPercentage`.

---

## `EricksonLopez.ValueObjects.Email.Create`

### 1. Signature
```csharp
public static Result<Email> Create(string? value)
public static Result<Email> Create(ReadOnlySpan<char> value)
public static Result<Email> CreateWithBlindIndex(string? value, Func<string, string> blindIndexFactory)
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `value` | `string?` / `ReadOnlySpan<char>` | Raw email address input. | Trimmed, Unicode `FormC` normalized, lowercased; `<= 254` chars total, local `<= 64`, domain `<= 255` with at least one `.`. | Required |
| `blindIndexFactory` | `Func<string, string>` | Deterministic keyed-hash callback receiving the normalized email. | Non-null pure/keyed hash delegate (e.g., HMAC-SHA256) on `CreateWithBlindIndex`. | Required |

### 3. Returns
`Result<Email>` with normalized `Value`, `LocalPart`, `Domain`, and optional `BlindIndex`.

### 4. Exceptions & Failure Contracts
- `Email.Create` returns `Result<Email>.Failure(Error.Validation(...))` (`Email.Required`, `Email.InvalidFormat`) without throwing.
- `CreateWithBlindIndex` throws `ArgumentNullException` if `blindIndexFactory` is `null`.

### 5. Remarks
Tier-2 `[SensitiveData]` PII type (`BC-017`): `ToString()` preserves canonical round-trip `IParsable<Email>`, `[DebuggerDisplay]` renders masked output, and `ToMaskedString()` / `:M` redacts logs.

### 6. Basic Example
```csharp
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

Result<Email> email = Email.Create("  User@Enterprise.com  ");
```

### 7. Advanced Example
```csharp
using System;
using EricksonLopez.ValueObjects;

Email indexed = Email.CreateWithBlindIndex(
    "audit@enterprise.com",
    static normalized => $"HMAC:{normalized.Length}").Value;
string safeLog = $"{indexed:M}";
```

### 8. Best Practices
- Always log `email.ToMaskedString()` or `$"{email:M}"` in observability sinks.

### 9. Performance Profile
Validates via span checks; allocates only the canonical lowercased `string` (plus blind index if computed).

### 10. Common Errors
- Passing display names (`"Alice <alice@example.com>"`) or single-label domains (`"user@localhost"`) fails validation (`BC-009`).

### 11. When to Use
All domain entities, notifications, and database columns storing mailbox addresses.

### 12. When NOT to Use
Do not use for multi-channel contact blocks; use `ContactInfo`.

---

## `EricksonLopez.ValueObjects.Range<T>.Create`

### 1. Signature
```csharp
public static Result<Range<T>> Create(T start, T end)
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `start` | `T` | Lower inclusive interval boundary. | `T : struct, IComparable<T>, IEquatable<T>`; `start.CompareTo(end) <= 0`. | Required |
| `end` | `T` | Upper inclusive interval boundary. | `T : struct, IComparable<T>, IEquatable<T>`; `start.CompareTo(end) <= 0`. | Required |

### 3. Returns
`Result<Range<T>>` encapsulating closed interval `[Start .. End]`.

### 4. Exceptions & Failure Contracts
- Returns `Result<Range<T>>.Failure(Error.Validation("Range.InvalidBounds", ...))` when `start > end`.

### 5. Remarks
`readonly record struct` supporting `Contains(T)`, `ContainsHalfOpen(T)`, `Contains(Range<T>)`, `Overlaps(Range<T>)`, and `Intersects(Range<T>, out Range<T>)`.

### 6. Basic Example
```csharp
using System;
using EricksonLopez.ValueObjects;

Range<DateOnly> q1 = Range<DateOnly>.Create(new DateOnly(2026, 1, 1), new DateOnly(2026, 3, 31)).Value;
```

### 7. Advanced Example
```csharp
using System;
using EricksonLopez.ValueObjects;

Range<DateTimeOffset> shift = Range<DateTimeOffset>.Create(DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(8)).Value;
TimeSpan duration = shift.Duration();
```

### 8. Best Practices
- Use `Range<DateOnly>` / `DateRange` for calendar intervals and `TimeRange` when overnight shift wrapping is required.

### 9. Performance Profile
`0 B` heap allocation (`readonly record struct`), `O(1)` interval algebra.

### 10. Common Errors
- Passing `start > end` returns failure instead of auto-swapping bounds.

### 11. When to Use
Pricing tiers, schedule windows, date intervals, and boundary overlap checks.

### 12. When NOT to Use
Do not use for overnight clock shifts (`22:00..06:00`); use `TimeRange` with `allowOvernight: true`.

---

## `EricksonLopez.ValueObjects.PhysicalDimensions.CalculateChargeableWeight`

### 1. Signature
```csharp
public Result<MassWeight> CalculateChargeableWeight(decimal dimensionalDivisor = 5000m)
public Result<MassWeight> CalculateVolumetricWeight(decimal dimensionalDivisor = 5000m)
public PhysicalDimensions ConvertTo(DimensionUnit targetUnit)
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `dimensionalDivisor` | `decimal` | Courier volumetric divisor in `cm^3/kg` (`CalculateChargeableWeight`). | Strictly positive (`> 0`). | `5000m` |
| `targetUnit` | `DimensionUnit` | Target linear unit (`ConvertTo`). | Defined `DimensionUnit` (`Millimeter`, `Centimeter`, `Meter`, `Inch`, `Foot`). | Required |

### 3. Returns
`Result<MassWeight>` containing `max(GrossWeight, VolumetricWeight)` in kilograms.

### 4. Exceptions & Failure Contracts
- Returns `PhysicalDimensions.Uninitialized` or `PhysicalDimensions.InvalidDivisor` via `Result<MassWeight>` without throwing.
- `ConvertTo` throws `ArgumentOutOfRangeException` for undefined `DimensionUnit` enum values.

### 5. Remarks
Normalizes linear dimensions across SI and Imperial units (`cm`, `mm`, `m`, `in`, `ft`) and computes `VolumeCm3` and `VolumeM3`.

### 6. Basic Example
```csharp
using EricksonLopez.ValueObjects;

MassWeight gross = MassWeight.FromKilograms(2.5m).Value;
PhysicalDimensions box = PhysicalDimensions.Create(40m, 30m, 20m, DimensionUnit.Centimeter, gross).Value;
MassWeight chargeable = box.CalculateChargeableWeight().Value;
```

### 7. Advanced Example
```csharp
using EricksonLopez.ValueObjects;

PhysicalDimensions imperialBox = PhysicalDimensions.Create(16m, 12m, 8m, DimensionUnit.Inch).Value;
PhysicalDimensions metricBox = imperialBox.ConvertTo(DimensionUnit.Centimeter);
MassWeight airFreightVol = metricBox.CalculateVolumetricWeight(6000m).Value;
```

### 8. Best Practices
- Pair `PhysicalDimensions` with `MassWeight` at order intake so warehouse and carrier pricing agree on chargeable weight.

### 9. Performance Profile
`0 B` heap allocation (`readonly record struct`), `O(1)` decimal arithmetic.

### 10. Common Errors
- Passing `dimensionalDivisor <= 0` returns `PhysicalDimensions.InvalidDivisor`.

### 11. When to Use
Logistics, parcel rating, warehouse slotting, and multi-unit inventory shipping.

### 12. When NOT to Use
Do not use for single-unit scalar quantities; use `Quantity` or `DecimalQuantity`.

---

## `EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.DgiiPrevalidador.Validate606`

### 1. Signature
```csharp
public static Result<DgiiPrevalidationReport> Validate606(string? fileContent, string? expectedIssuerTaxId = null)
public static Result<DgiiPrevalidationReport> Validate607(string? fileContent, string? expectedIssuerTaxId = null)
public static Result<DgiiPrevalidationReport> Validate608(string? fileContent, string? expectedIssuerTaxId = null)
public static Result<DgiiPrevalidationReport> Validate609(string? fileContent, string? expectedIssuerTaxId = null)
public static Result<DgiiPrevalidationReport> Validate623(string? fileContent, string? expectedIssuerTaxId = null)
public static Result<byte[]> BuildDesPackage(string? entryFileName, string? validatedTextContent)
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `fileContent` | `string?` | Pipe-delimited DGII statutory declaration text. | `606`/`607`: 23 detail cols; `608`: 3 cols; `609`: 13 cols; `623`: 7 cols. | Required |
| `expectedIssuerTaxId` | `string?` | Optional RNC or Cedula asserted against the 4-field header row. | When non-null, must match header tax ID after normalization. | `null` |
| `entryFileName` | `string?` | Inner `.TXT` filename inside the `.DES` ZIP archive (`PackageAsDes`). | Non-empty valid archive entry name. | Required |
| `validatedTextContent` | `string?` | Validated declaration text payload encoded into `.DES`. | Non-null validated DGII declaration text. | Required |

### 3. Returns
`Result<DgiiPrevalidationReport>` detailing row counts and line-level validation diagnostics, or `Result<byte[]>` containing the `.DES` archive.

### 4. Exceptions & Failure Contracts
- Returns `Result.Failure` (`DgiiPrevalidador.EmptyFile`, `DgiiPrevalidador.EmptyEntryName`, `DgiiPrevalidador.EmptyContent`) without throwing.

### 5. Remarks
Pure offline engine backed by `RncStruct`, `Cedula`, `Ncf`, `EncfStruct`, and `FiscalPeriod` across all six LATAM fiscal satellites (`Fiscal.DominicanRepublic`, `Fiscal.Chile`, `Fiscal.Colombia`, `Fiscal.Mexico`, `Fiscal.Peru`, `Fiscal.Argentina`).

### 6. Basic Example
```csharp
using EricksonLopez.Result;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

string content = "608|131880738|202608|1\nB0100000003|20260816|01";
Result<DgiiPrevalidationReport> report = DgiiPrevalidador.Validate608(content, "131880738");
```

### 7. Advanced Example
```csharp
using EricksonLopez.Result;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

string f608 = "608|131880738|202608|1\nB0100000003|20260816|01";
Result<DgiiPrevalidationReport> report = DgiiPrevalidador.Validate608(f608, "131880738");
if (report.IsSuccess && report.Value.IsValid)
{
    Result<byte[]> des = DgiiPrevalidador.BuildDesPackage("DGII_F_608_131880738_202608.TXT", f608);
}
```

### 8. Best Practices
- Validate counterparty RNC/Cedula and period dates with `DgiiPrevalidador` prior to generating `.DES` uploads.

### 9. Performance Profile
`O(lines)` single-pass parsing with stack-allocated `RncStruct` and `EncfStruct` checks.

### 10. Common Errors
- Mismatched column counts or header row counts report line-specific errors inside `DgiiPrevalidationReport.Errors`.

### 11. When to Use
Pre-validating Dominican Republic tax formats `606`, `607`, `608`, `609`, and `623` offline.

### 12. When NOT to Use
Do not use for Chile/Mexico/Colombia/Peru/Argentina declarations; use their dedicated `Fiscal.*` satellite packages.

---

## `EricksonLopez.ValueObjects.EntityFrameworkCore.ValueObjectModelConfigurationExtensions.ConfigureDomainValueObjects`

### 1. Signature
```csharp
public static ModelConfigurationBuilder ConfigureDomainValueObjects(this ModelConfigurationBuilder configurationBuilder)
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `configurationBuilder` | `ModelConfigurationBuilder` | EF Core 10 model configuration builder inside `DbContext.ConfigureConventions`. | Non-null `ModelConfigurationBuilder` instance. | Required |

### 3. Returns
The fluent `ModelConfigurationBuilder` with built-in Native AOT `ValueConverter`s and `ValueObjectValueComparer<T>`s registered.

### 4. Exceptions & Failure Contracts
- Throws `ArgumentNullException` if `configurationBuilder` is `null`.
- Generic `SingleValueObjectValueConverter<TVO, TValue>` fails closed on uninitialized `default(T)` structs (`BC-022`).

### 5. Remarks
Registers reflection-free converters for `Email`, `PhoneNumber`, `PostalCode`, `CurrencyCode`, `CountryCode`, `IsoCountry`, `Percentage`, `TaxRate`, `DiscountRate`, `Quantity`, `DecimalQuantity`, `BusinessDate`, `DateRange`, `TimeRange`, `GeoCoordinate`, and `MassWeight`.

### 6. Basic Example
```csharp
using EricksonLopez.ValueObjects.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.ConfigureDomainValueObjects();
        base.ConfigureConventions(configurationBuilder);
    }
}
```

### 7. Advanced Example
```csharp
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.EntityFrameworkCore;

var comparer = new ValueObjectValueComparer<Email>();
var customConverter = new StructValueObjectValueConverter<CurrencyCode, string>(
    static c => c.Value,
    static s => CurrencyCode.Create(s),
    static c => c.IsInitialized);
```

### 8. Best Practices
- Combine `ConfigureDomainValueObjects()` in EF Core with `ValueObjectTypeHandlers.RegisterAll()` for hybrid CQRS read/write stacks.

### 9. Performance Profile
`O(1)` startup convention registration; zero reflection at query execution time.

### 10. Common Errors
- Using parameterless `SingleValueObjectValueConverter<TVO, TValue>()` on custom types without a public `static Result<TVO> Create(TValue)` factory fails (`BC-022`).

### 11. When to Use
Any Entity Framework Core 10 `DbContext` persisting `EricksonLopez.ValueObjects` properties.

### 12. When NOT to Use
Do not use in pure micro-ORM Dapper repositories; use `EricksonLopez.ValueObjects.Dapper` instead.

---

## `EricksonLopez.ValueObjects.Dapper.ValueObjectTypeHandlers.RegisterAll`

### 1. Signature
```csharp
public static void RegisterAll()
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `None` | `—` | Parameterless idempotent startup registration. | Safe for repeated calls during application startup. | `—` |

### 3. Returns
`void` — registers core, country, mass-weight, and physical-dimensions `SqlMapper.TypeHandler` instances on Dapper.

### 4. Exceptions & Failure Contracts
- Thread-safe via .NET 10 `System.Threading.Lock`; `Parse` throws `FormatException` if persisted database values violate Value Object invariants.

### 5. Remarks
Complements `ValueObjectTypeHandler.Register<TVO, TPrimitive>`, `RegisterString<TVO>`, and `RegisterStruct<TVO, TPrimitive>`.

### 6. Basic Example
```csharp
using EricksonLopez.ValueObjects.Dapper;

ValueObjectTypeHandlers.RegisterAll();
```

### 7. Advanced Example
```csharp
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Dapper;

ValueObjectTypeHandler.RegisterCoreHandlers();
ValueObjectTypeHandler.RegisterString<PostalCode>(PostalCode.Create);
ValueObjectTypeHandler.RegisterStruct<TaxRate, decimal>(
    TaxRate.Create,
    static r => r.Value,
    static r => r.IsInitialized);
```

### 8. Best Practices
- Invoke `RegisterAll()` once during application composition root initialization.

### 9. Performance Profile
Idempotent `Lock`-guarded registration; `O(1)` parameter binding and parsing per column.

### 10. Common Errors
- Registering a struct VO without `isInitializedPredicate` can allow `default(T)` values to be written as invalid primitives.

### 11. When to Use
Dapper / raw SQL PostgreSQL or SQLite data access layers.

### 12. When NOT to Use
Do not use in EF Core-only projects; use `EntityFrameworkCore` conventions.

---

## `EricksonLopez.ValueObjects.Serialization.Json.JsonSerializerOptionsExtensions.AddValueObjectConverters`

### 1. Signature
```csharp
public static JsonSerializerOptions AddValueObjectConverters(this JsonSerializerOptions options)
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `options` | `JsonSerializerOptions` | Target JSON serializer options instance to configure with Value Object converters. | Non-null `JsonSerializerOptions`. | Required |

### 3. Returns
The mutated `JsonSerializerOptions` instance for fluent chaining.

### 4. Exceptions & Failure Contracts
- Throws `ArgumentNullException` if `options` is `null`.
- Deserialization throws `JsonException` when JSON payloads violate domain invariants.

### 5. Remarks
Works alongside compile-time `JsonSerializerContext` (`new MyJsonContext(options)`) and `ValueObjectJsonConverterFactory.RegisterSingleValueConverter` / `RegisterParsableConverter` for zero-reflection Native AOT serialization.

### 6. Basic Example
```csharp
using System.Text.Json;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Serialization.Json;

JsonSerializerOptions options = new JsonSerializerOptions().AddValueObjectConverters();
string json = JsonSerializer.Serialize(Money.USD(49.95m), options);
```

### 7. Advanced Example
```csharp
using System.Text.Json;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Serialization.Json;

ValueObjectJsonConverterFactory.RegisterSingleValueConverter<SKU, string>(SKU.Create);
JsonSerializerOptions options = new JsonSerializerOptions().AddValueObjectConverters();
```

### 8. Best Practices
- Pair `AddValueObjectConverters()` with a `[JsonSerializable]` `JsonSerializerContext` in Native AOT services.

### 9. Performance Profile
Direct `Utf8JsonReader` / `Utf8JsonWriter` token handling with zero intermediate reflection allocations.

### 10. Common Errors
- Relying on dynamic fallback for custom types in Native AOT without calling `RegisterSingleValueConverter` or `[ValueObject]`.

### 11. When to Use
Any ASP.NET Core / Minimal API / Worker JSON pipeline serializing `EricksonLopez.ValueObjects`.

### 12. When NOT to Use
Do not use when relational column persistence is needed; use `Dapper` or `EntityFrameworkCore`.

---

## `EricksonLopez.ValueObjects.DomainPrimitives.ValueObjectDomainPrimitiveExtensions.ToStrongId`

### 1. Signature
```csharp
public static Result<TStrongId> ToStrongId<TSelf, TValue, TStrongId>(this SingleValueObject<TSelf, TValue> valueObject)
    where TSelf : SingleValueObject<TSelf, TValue>
    where TValue : notnull
    where TStrongId : struct, IStrongId<TStrongId, TValue>

public static Result<TStrongId> ToStrongId<TVo, TValue, TStrongId>(this TVo valueObject, Func<TVo, TValue> valueSelector)
    where TVo : struct, IValueObject<TVo>
    where TValue : notnull
    where TStrongId : struct, IStrongId<TStrongId, TValue>
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `valueObject` | `SingleValueObject<TSelf, TValue>` / `TVo` | Initialized Value Object instance to convert. | Non-null (for class VOs) / initialized (for struct VOs). | Required |
| `valueSelector` | `Func<TVo, TValue>` | Delegate extracting the raw primitive value from a struct Value Object. | Non-null pure projection delegate. | Required |

### 3. Returns
`Result<TStrongId>` containing the validated `IStrongId<TStrongId, TValue>` struct or a mapped `Error`.

### 4. Exceptions & Failure Contracts
- Throws `ArgumentNullException` if `valueObject` (class) or `valueSelector` is `null`.
- Returns `ValueObject.Uninitialized` when a struct VO equals `default(TVo)`.

### 5. Remarks
Aligned with `EricksonLopez.DomainPrimitives.Abstractions 4.0.0` (`: struct` constraint, `BC-020`), complemented by `ToDomainPrimitive`, `FromDomainPrimitive`, `FromStrongId`, `ToValueObject`, `ToError`, and `ToPrimitiveError`.

### 6. Basic Example
```csharp
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.DomainPrimitives;

// Convert Error <-> PrimitiveError
PrimitiveError pe = Error.Validation("Order.Invalid", "Invalid order.").ToPrimitiveError();
Error? back = pe.ToError();
```

### 7. Advanced Example
```csharp
using EricksonLopez.DomainPrimitives;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.DomainPrimitives;

public static Result<TId> MapCustomerId<TId>(CustomerCode code)
    where TId : struct, IStrongId<TId, string>
    => code.ToStrongId<CustomerCode, string, TId>();
```

### 8. Best Practices
- Use `FromStrongId` / `FromDomainPrimitive` when converting structs back into Value Objects to avoid interface boxing.

### 9. Performance Profile
`0 B` overhead for struct-to-struct conversions; `O(1)` validation delegation.

### 10. Common Errors
- Passing reference-type `IStrongId` implementations violates the `: struct` constraint (`BC-020`).

### 11. When to Use
Integrating `EricksonLopez.ValueObjects` aggregates with `EricksonLopez.DomainPrimitives` Strong IDs.

### 12. When NOT to Use
Do not add this package if your solution uses only `EricksonLopez.ValueObjects` without `DomainPrimitives.Abstractions`.

---

## `EricksonLopez.ValueObjects.Testing.Arbitraries.MoneyArbitrary.Generate`

### 1. Signature
```csharp
public static Arbitrary<Money> Generate(CurrencyCode currency = default, int decimals = -1)
public static Arbitrary<Money> GenerateMultiCurrency()
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `currency` | `CurrencyCode` | Target ISO 4217 currency for generated `Money` instances. | Valid initialized `CurrencyCode` (uses `CurrencyCode.DOP` when default/uninitialized). | `default(CurrencyCode)` |
| `decimals` | `int` | Target decimal scale for generated amounts. | Range `0..6`, or `-1` to inherit `currency.DecimalPlaces`. | `-1` |

### 3. Returns
FsCheck `Arbitrary<Money>` generator with deterministic shrinking across zero, sub-unit, and large monetary values.

### 4. Exceptions & Failure Contracts
- Never throws; constructs valid `Money` instances exclusively via `Money.Create` / `Money.Zero`.

### 5. Remarks
Part of `EricksonLopez.ValueObjects.Testing` (`v3.0.0`) alongside `PercentageArbitrary`, `RncArbitrary`, `CedulaArbitrary`, `DominicanTaxIdArbitrary`, and `TaxIdArbitrary`.

### 6. Basic Example
```csharp
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Testing.Arbitraries;
using FsCheck;
using FsCheck.Fluent;

var samples = MoneyArbitrary.Generate(CurrencyCode.USD, 2).Generator.Sample(10, 5);
```

### 7. Advanced Example
```csharp
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Testing.Arbitraries;
using FsCheck;
using FsCheck.Fluent;

var multiCurrency = MoneyArbitrary.GenerateMultiCurrency().Generator.Sample(10, 5);
```

### 8. Best Practices
- Use `MoneyArbitrary.GenerateMultiCurrency()` in property-based tests to verify scale invariants across `0`, `2`, `3`, and `4` decimal ISO 4217 currencies.

### 9. Performance Profile
Non-exhausting FsCheck generator with bounded integer magnitudes and deterministic `O(1)` shrink candidates.

### 10. Common Errors
- Calling `Gen.Sample(10, 5, gen)` instead of extension `gen.Sample(10, 5)` causes `CS0411` type inference failure in FsCheck 3.4+.

### 11. When to Use
Property-based testing (`FsCheck.Xunit`) of financial arithmetic, allocation, and statutory checksum invariants.

### 12. When NOT to Use
Never reference `EricksonLopez.ValueObjects.Testing` from production runtime `src/` assemblies; restrict it to test/verification projects.

---

## `EricksonLopez.ValueObjects.ValueObjectAttribute`

### 1. Signature
```csharp
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
public sealed class ValueObjectAttribute : Attribute
{
    public bool GenerateConversionOperators { get; set; }
    public bool GeneratePersistenceHooks { get; set; } = true;
}
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `GenerateConversionOperators` | `bool` | Controls emission of explicit `(TValue)vo` and `(TVO)raw` operators. | Named attribute property on `[ValueObject]`. | `false` |
| `GeneratePersistenceHooks` | `bool` | Controls emission of `<Type>JsonConverter`, `<Type>DapperTypeHandler`, and `<Type>ValueConverter` when referenced. | Named attribute property on `[ValueObject]`. | `true` |

### 3. Returns
Compile-time Roslyn marker triggering `ValueObjectIncrementalGenerator` and `ELVO001`–`ELVO004` diagnostics.

### 4. Exceptions & Failure Contracts
- Emitted explicit casts throw `InvalidCastException` on invariant violation (`BC-011`).
- Emitted `Parse` methods throw `ArgumentNullException` or `FormatException`.
- Roslyn analyzers fail build on public constructors (`ELVO001`), missing `Create` (`ELVO002`), mutability (`ELVO003`), or `default(T)` (`ELVO004`).

### 5. Remarks
Target type must be declared `partial`. `EricksonLopez.ValueObjects.Analyzers` and `EricksonLopez.ValueObjects.Generators` must be wired with `OutputItemType="Analyzer" ReferenceOutputAssembly="false"`.

### 6. Basic Example
```csharp
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

[ValueObject]
public readonly partial record struct OrderTag
{
    public string Value { get; }
    private OrderTag(string value) => Value = value;
    public static Result<OrderTag> Create(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? Result<OrderTag>.Failure(Error.Validation("OrderTag.Required", "Required."))
            : Result<OrderTag>.Success(new OrderTag(value.Trim()));
}
```

### 7. Advanced Example
```csharp
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

[ValueObject(GenerateConversionOperators = true, GeneratePersistenceHooks = true)]
public sealed partial record BatchLabel : StringValueObject<BatchLabel>
{
    private BatchLabel(string value) : base(value) { }
    public static Result<BatchLabel> Create(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? Result<BatchLabel>.Failure(Error.Validation("BatchLabel.Required", "Required."))
            : Result<BatchLabel>.Success(new BatchLabel(value.Trim().ToUpperInvariant()));
}
```

### 8. Best Practices
- Wire both `Analyzers` and `Generators` as `Analyzer` project/package references so generated types satisfy `ELVO001`–`ELVO004`.

### 9. Performance Profile
Zero runtime reflection cost; incremental source generation caches unchanged syntax trees (`IncrementalStepRunReason.Cached`).

### 10. Common Errors
- Omitting `partial` silently skips code generation.

### 11. When to Use
Any custom domain Value Object needing `IParsable<T>`, `ISpanParsable<T>`, and AOT JSON/ORM hooks.

### 12. When NOT to Use
Do not apply `[ValueObject]` to multi-property composite Value Objects without a single underlying scalar `Value` property; inherit `ValueObject` directly instead.


---

## Core Value Objects (`EricksonLopez.ValueObjects`)

The core `EricksonLopez.ValueObjects` assembly provides strongly typed domain Value Objects, financial primitives, logistics/measurement structs, base abstractions, attributes, and domain exceptions.

### Core Abstractions, Base Types, Exceptions & Attributes

| Type | Kind | Summary |
|---|---|---|
| `IValueObject` | `interface` | Marker interface identifying a Domain-Driven Design Value Object with structural value equality. |
| `IValueObject<TSelf>` | `interface` | Strongly typed Value Object contract enforcing `IEquatable<TSelf>` value-based equality. |
| `ValueObject` | `abstract record` | Base record for multi-property composite Value Objects with structural equality semantics. |
| `SingleValueObject<TSelf, TValue>` | `abstract record` | Generic base record wrapping a single underlying primitive value with equality and conversion support. |
| `StringValueObject<TSelf>` | `abstract record` | Specialized base record for string-backed Value Objects with whitespace trimming and normalization. |
| `DomainException` | `class` | Exception thrown when synchronous operators or invariants are violated via caller programming errors. |
| `RegulatoryRuleAttribute` | `class` | Declares the statutory/regulatory rule identifier governing a Value Object's validation logic (`EricksonLopez.ValueObjects` & legacy alias in `EricksonLopez.ValueObjects.Attributes`). |
| `SensitiveDataAttribute` | `class` | Marks a Value Object, type, or property as sensitive so `ToString()` and diagnostic formatting redact raw values. |
| `ValueObjectAttribute` | `class` | Source-generator marker triggering `ValueObjectIncrementalGenerator` synthesis (`IParsable<T>`, `ISpanParsable<T>`, and persistence hooks). |

### Monetary, Financial, Quantity & Range Primitives

| Type | Kind | Summary |
|---|---|---|
| `CurrencyCode` | `readonly record struct` | Validated ISO 4217 3-letter currency code with zero-allocation catalog lookup and standard decimal precision. |
| `Money` | `readonly record struct` | Stack-allocated ISO 4217 monetary value enforcing same-currency arithmetic, rounding, and lossless allocation. |
| `TripleMoney` | `readonly record struct` | Multi-currency monetary triplet holding Local (`LC`), Foreign (`FC`), and System/Consolidation (`SC`) amounts. |
| `ExchangeRate` | `readonly record struct` | Positive high-precision FX conversion rate between two `CurrencyCode` instances. |
| `Percentage` | `readonly record struct` | Bounded percentage value (`0` to `100` inclusive) with arithmetic and formatting helpers. |
| `TaxRate` | `readonly record struct` | Validated statutory tax rate (`0` to `100` inclusive) with basis-point and multiplier helpers. |
| `DiscountRate` | `readonly record struct` | Commercial discount rate (`0` to `100` inclusive) enforcing bounded discount calculation. |
| `Quantity` | `readonly record struct` | Non-negative discrete integer quantity (`>= 0`). |
| `DecimalQuantity` | `readonly record struct` | Non-negative fractional decimal quantity for weights, volumes, and BOM calculations. |
| `BusinessDate` | `readonly record struct` | Calendar business date without time-of-day or timezone ambiguity. |
| `DateRange` | `readonly record struct` | Inclusive calendar date interval (`Start <= End`) with overlap and containment queries. |
| `TimeRange` | `readonly record struct` | Immutable time-of-day interval supporting both intra-day and overnight schedules. |
| `Range<T>` | `readonly record struct` | Generic inclusive closed interval `[Start .. End]` for `struct, IComparable<T>, IEquatable<T>`. |
| `RangeExtensions` | `static class` | Extension helpers (`Contains`, `Overlaps`, `Intersection`, `SpanDays`) for `Range<T>` instances. |

### Logistics, Geography, Measurement & Retail Barcodes

| Type | Kind | Summary |
|---|---|---|
| `GeoCoordinate` | `readonly record struct` | WGS 84 latitude (`-90..90`) and longitude (`-180..180`) coordinate pair. |
| `MassWeight` | `readonly record struct` | Non-negative physical mass/weight supporting lossless SI and imperial `WeightUnit` conversions. |
| `WeightUnit` | `enum` | Supported mass/weight units (`Milligram`, `Gram`, `Kilogram`, `MetricTon`, `Ounce`, `Pound`). |
| `PhysicalDimensions` | `readonly record struct` | Multi-unit 3D package dimensions (`Length`, `Width`, `Height`, `Unit`) with optional `GrossWeight` and IATA volumetric weight. |
| `DimensionUnit` | `enum` | Linear dimension units (`Millimeter`, `Centimeter`, `Meter`, `Inch`, `Foot`). |
| `ProductDimensions` | `readonly record struct` | Centimeter-based product dimensions and gross kilogram weight for warehouse slotting checks. |
| `UnitConversionFactor` | `readonly record struct` | Exact rational unit conversion factor (`Numerator / Denominator`) eliminating repeating-decimal drift. |
| `Barcode` | `sealed record` | GS1 Modulo-10 validated commercial barcode (`GTIN-8`, `UPC-A`, `EAN-13`, retail variable weight/price). |
| `BarcodeSymbology` | `enum` | Symbology classification for a validated `Barcode`. |
| `RetailScaleBarcodeData` | `readonly record struct` | Zero-allocation parsed payload from GS1 prefix `02` / `20-29` retail scale EAN-13 barcodes. |
| `RetailScaleBarcodeParser` | `static class` | Zero-allocation GS1 Modulo-10 parser and checksum validator for GTIN and retail scale barcodes. |
| `RetailScaleEncodingMode` | `enum` | Encoding mode for the 5-digit variable measure payload in prefix `20-29` scale barcodes. |

### Identity, Contact, Party, Audit, Content & Security Value Objects

| Type | Kind | Summary |
|---|---|---|
| `Address` | `sealed record` | Structured composite postal address (`Street`, `City`, `StateProvince`, `PostalCode`, `CountryCode`). |
| `BatchNumber` | `sealed record` | Uppercase manufacturing batch or lot traceability identifier (`1-80` chars). |
| `Code` | `sealed record` | Generic uppercase alphanumeric business code with separators. |
| `Comment` | `sealed record` | Validated collaborative comment/remark string. |
| `CompanyName` | `sealed record` | Normalized legal or commercial organization name (`2-180` chars). |
| `ContactInfo` | `readonly record struct` | Composite contact channel bundle (`Email`, primary/secondary `PhoneNumber`, `WebsiteUrl`). |
| `ContentType` | `sealed record` | Lowercase MIME `media-type/subtype` content type (`3-255` chars). |
| `Country` | `sealed record` | ISO 3166-1 alpha-2 country wrapper record. |
| `CountryCode` | `readonly record struct` | Stack-allocated uppercase ISO 3166-1 alpha-2 code mapped to alpha-3, numeric-3, and DGII 609 codes. |
| `CreatedBy` | `sealed record` | Uppercase audit actor identifier for entity creation (`1-120` chars). |
| `CustomerCode` | `sealed record` | Uppercase unique customer/client master identifier (`1-40` chars). |
| `DeletedBy` | `sealed record` | Uppercase audit actor identifier for soft deletion (`1-120` chars). |
| `DepartmentName` | `sealed record` | Whitespace-normalized organizational department name. |
| `Description` | `sealed record` | Bounded general entity description text. |
| `DisplayName` | `sealed record` | User-facing alias or presentation name. |
| `DocumentNumber` | `sealed record` | Normalized commercial/accounting document reference number. |
| `Email` | `readonly record struct` | RFC 5321 validated email address with optional keyed blind index. |
| `EmployeeCode` | `sealed record` | Uppercase unique employee/payroll identifier (`1-40` chars). |
| `ExternalReference` | `sealed record` | Third-party API, bank, or payment gateway correlation identifier. |
| `FileName` | `sealed record` | Cross-platform safe filename valid on NTFS, ext4, APFS, and object storage. |
| `FirstName` | `sealed record` | Individual given name. |
| `FullName` | `sealed record` | Composite person name (`FirstName`, optional `MiddleName`, `LastName`). |
| `HierarchyPath` | `sealed record` | Validated materialized-path tree node identifier (e.g., `/1/4/12/`). |
| `HmacSha256Hash` | `sealed record` | Cryptographic 64-character hexadecimal HMAC-SHA256 digest (`[SensitiveData]`). |
| `IsoCountry` | `sealed record` | Full 249-entry ISO 3166-1 territory descriptor enriched with DGII 609 country mapping. |
| `LanguageCode` | `sealed record` | ISO 639-1 / ISO 639-2 language code. |
| `LastName` | `sealed record` | Individual family name / surname. |
| `LicenseKey` | `sealed record` | Grouped uppercase alphanumeric software license key separated by hyphens. |
| `LocaleCode` | `sealed record` | BCP 47 locale/culture identifier (`ll`, `ll-CC`, `ll-Ssss`, `ll-Ssss-CC`). |
| `MessageBody` | `sealed record` | Multiline body text for notifications, emails, and CRM messages. |
| `MiddleName` | `sealed record` | Individual middle name. |
| `ModifiedBy` | `sealed record` | Uppercase audit actor identifier for entity modification (`1-120` chars). |
| `Name` | `sealed record` | Generic normalized entity name. |
| `NationalId` | `sealed record` | Generic normalized national civil identity document number. |
| `Note` | `sealed record` | Internal operational/audit note text. |
| `OrderNumber` | `sealed record` | Uppercase sales/purchase/service order number (`1-60` chars). |
| `PassportNumber` | `sealed record` | Uppercase international passport identifier (`5-20` alphanumeric chars). |
| `PasswordHash` | `sealed record` | Cryptographic password hash (`Argon2`, `BCrypt`, `scrypt`, `PBKDF2`, etc.; marked `[SensitiveData]`). |
| `PhoneNumber` | `readonly record struct` | ITU-T E.164 normalized international phone number. |
| `PositionTitle` | `sealed record` | Whitespace-normalized job title or organizational role (`2-120` chars). |
| `PostalCode` | `sealed record` | Normalized international postal or ZIP code. |
| `ReceiptNumber` | `sealed record` | Uppercase payment/POS receipt identifier (`1-60` chars). |
| `ReferenceNumber` | `sealed record` | Uppercase internal document correlation reference. |
| `SalesChannelCode` | `sealed record` | Uppercase commercial sales channel identifier (`1-40` chars). |
| `SerialNumber` | `sealed record` | Uppercase manufacturing/inventory item serial number (`1-80` chars). |
| `SKU` | `sealed record` | Uppercase zero-whitespace inventory Stock Keeping Unit identifier. |
| `Subject` | `sealed record` | Single-line title/subject rejecting CR/LF/NEL/LS/PS line-break injection. |
| `SupplierCode` | `sealed record` | Uppercase unique supplier/vendor code (`1-40` chars). |
| `SwiftBic` | `sealed record` | ISO 9362 8- or 11-character SWIFT/BIC financial institution code. |
| `TenantCode` | `sealed record` | DNS-safe lowercase multi-tenant slug (`3-64` ASCII chars). |
| `TimeZoneCode` | `sealed record` | Validated IANA or Windows timezone identifier. |
| `VehicleVin` | `sealed record` | ISO 3779 / ISO 3780 17-character Vehicle Identification Number with checksum verification. |
| `WarehouseCode` | `sealed record` | Uppercase warehouse/distribution-center code (`1-40` chars). |
| `WebsiteUrl` | `sealed record` | Absolute `http`/`https` URL rejecting embedded userinfo credentials. |

---

## Commercial & Formatting Extensions

### `EricksonLopez.ValueObjects.Commercial`

| Type | Kind | Summary |
|---|---|---|
| `PaymentTermSchedule` | `abstract record` | Polymorphic base Value Object modeling commercial AR/AP due dates and early-payment discount windows. |
| `StandardPaymentTerm` | `sealed record` | Elapsed-days payment schedule (for example, `Net 30`, `2/10 Net 30`). |
| `DateDrivenPaymentTerm` | `sealed record` | Calendar-date payment schedule (specific day-of-month with cutoff rollover or End-Of-Month). |

### `EricksonLopez.ValueObjects.Formatting`

| Type | Kind | Summary |
|---|---|---|
| `CurrencyLiteralProfile` | `readonly record struct` | Singular and plural Spanish legal currency descriptors for fiscal amount-in-words output. |
| `SpanishMoneyInWords` | `static class` | Deterministic formatter converting non-negative monetary values up to `999,999,999,999.99` into legal Spanish literals. |

---

## LATAM Fiscal Satellites

All 6 regional fiscal assemblies target `net10.0` with `Full` Native AOT safety and zero runtime reflection.

### Argentina (`EricksonLopez.ValueObjects.Fiscal.Argentina`)

| Type | Kind | Summary |
|---|---|---|
| `Cae` | `readonly record struct` | ARCA/AFIP 14-digit Electronic Authorization Code (RG 4291/18). |
| `Caea` | `readonly record struct` | ARCA/AFIP 14-digit Anticipated Electronic Authorization Code (RG 2926/10). |
| `Cai` | `readonly record struct` | ARCA/AFIP 14-digit Print Authorization Code for pre-printed backup vouchers (RG 100/98). |
| `Cbu` | `readonly record struct` | 22-digit Argentine BCRA bank account CBU with dual weighted Modulo-10 block check digits. |
| `Cdi` | `readonly record struct` | 11-digit ARCA Identification Key (RG 3995) with Modulo-11 verification. |
| `Cuil` | `readonly record struct` | 11-digit ANSES/ARCA individual labor/tax CUIL with Modulo-11 check digit. |
| `Cuit` | `readonly record struct` | 11-digit ARCA/AFIP taxpayer CUIT with Modulo-11 check digit and prefix rules. |
| `Cvu` | `readonly record struct` | 22-digit Argentine BCRA PSP Virtual Uniform Key (Communication "A" 6586). |
| `JurisdictionCode` | `readonly record struct` | SIFERE / Multilateral Agreement provincial tax jurisdiction code (`901`..`924`). |
| `PointOfSale` | `readonly record struct` | ARCA/AFIP Fiscal Point of Sale number (RG 1415/2003, RG 4290/2018). |
| `VatRate` | `readonly record struct` | Argentine statutory VAT rates under Law No. 23.349 (`0%`, `2.5%`, `5%`, `10.5%`, `21%`, `27%`). |
| `VoucherLetter` | `readonly record struct` | ARCA/AFIP fiscal voucher class letter (`A`, `B`, `C`, `E`, `M`, `T`, `R`). |
| `VoucherNumber` | `readonly record struct` | ARCA/AFIP sequential 8-digit voucher number. |
| `VoucherType` | `readonly record struct` | Official ARCA/AFIP voucher type catalog code. |

### Chile (`EricksonLopez.ValueObjects.Fiscal.Chile`)

| Type | Kind | Summary |
|---|---|---|
| `DocumentReference` | `readonly record struct` | Formal Chilean SII DTE document reference metadata (Law 19.983) for Credit/Debit Notes. |
| `DteTypeCode` | `readonly record struct` | SII DTE electronic document type code (`33`, `34`, `39`, `41`, `43`, `46`, `52`, `56`, `61`, etc.). |
| `FiscalFolio` | `readonly record struct` | Strictly positive SII CAF-authorized DTE folio number. |
| `Rut` | `readonly record struct` | Chilean SII / Civil Registry RUT/RUN identifier validated with Modulo-11 (`0-9` / `K`). |
| `TaxRateVat` | `readonly record struct` | Chilean statutory VAT rate under Decree-Law No. 825 (1974). |
| `WithholdingRate` | `readonly record struct` | Progressive Chilean professional fee withholding rate (`10.00%` in 2019 rising `0.75%`/yr to `17%` in 2028+). |

### Colombia (`EricksonLopez.ValueObjects.Fiscal.Colombia`)

| Type | Kind | Summary |
|---|---|---|
| `AuthorizationRange` | `readonly record struct` | DIAN numbering authorization range invariant (`From <= To`). |
| `CiiuCode` | `readonly record struct` | 4-digit Colombian CIIU Rev. 4 economic activity code. |
| `Cude` | `readonly record struct` | SHA-384 Colombian Unique Electronic Document Code (Credit/Debit Notes & Support Documents). |
| `Cufe` | `readonly record struct` | SHA-384 Colombian Unique Electronic Invoice Code (DIAN Resolution 000042). |
| `Cune` | `readonly record struct` | SHA-384 Colombian Unique Electronic Payroll Code. |
| `DaneMunicipalityCode` | `readonly record struct` | 5-digit DANE DIVIPOLA municipality code required for DIAN territorial routing. |
| `Nit` | `readonly record struct` | Colombian DIAN NIT (6–15 base digits + explicit Modulo-11 verification digit). |
| `RejectionReasonCode` | `readonly record struct` | Official DIAN RADIAN Event `031` claim rejection code. |
| `TaxTypeCode` | `readonly record struct` | Official DIAN Technical Annex 1.9 tax type identifier (`01` VAT, `04` Consumption Tax, etc.). |

### Dominican Republic (`EricksonLopez.ValueObjects.Fiscal.DominicanRepublic`)

| Type | Kind | Summary |
|---|---|---|
| `Cedula` / `CedulaChecksum` | `sealed record` / `static class` | 11-digit JCE Dominican national ID (`Cedula`) and zero-allocation Modulo-10 (Luhn variant) validator. |
| `Rnc` / `RncStruct` / `DgiiChecksum` | `sealed record` / `readonly record struct` / `static class` | 9-digit corporate RNC (DGII Mod-11) or 11-digit individual `Cedula` (JCE Mod-10) reference and stack-allocated variants. |
| `TaxpayerId` / `TaxpayerIdType` | `sealed record` / `enum` | Polymorphic Dominican Taxpayer ID discriminating `Rnc` (`Corporate`) vs `Cedula` (`Individual`). |
| `Nss` / `NssChecksum` | `sealed record` / `static class` | 9-digit TSS Social Security Number validated against official SUIR Plus Mod-9 / Mod-10 rules. |
| `Ncf` / `NcfType` / `NcfExpirationDate` | `sealed record` / `readonly record struct` | DGII Series B NCF (`B` + 2-digit type + 8-digit sequence) and statutory authorization expiration rules. |
| `ElectronicNcf` / `EncfStruct` / `EcfType` | `sealed record` / `readonly record struct` | Law 32-23 Series E e-CF (`E` + 2-digit type + 10-digit sequence) reference and stack-allocated variants. |
| `DgiiNcfValidator` | `static class` | Structural and series rules validator across Series B, Series E, and historical A/P/Q sequences. |
| `EcfAuthSeed` / `DgiiEcfSeedSigner` / `SecurityCode` | `sealed record` / `static class` / `readonly record struct` | DGII e-CF auth seed challenge token, X.509 XMLDSig signer/verifier, and 6-character e-CF `SecurityCode`. |
| `EcfDocumentReference` / `EcfInformationalSubtotal` | `readonly record struct` / `sealed record` | General Rule 06-2018 modification reference metadata and e-CF informational balance invariants. |
| `DgiiPrevalidador` / `DgiiPrevalidationReport` | `static class` / `sealed record` | Offline deterministic validation and `.DES` packaging matching DGII pre-validator v4.0.0.9 rules (`606`, `607`, `608`, `609`, `623`). |
| `DgiiClassification` / `DgiiExpenseType` / `DgiiIncomeType` / `DgiiPaymentMethod` | `enum` | Official DGII 606/607 taxpayer, cost/expense, income, and payment method catalogs (General Rule 07-2018). |
| `DgiiWithholdingRate` / `WithholdingRate` | `readonly record struct` | Statutory Dominican Tax Code Law 11-92 (Art. 305/309, Reg. 254-06) ISR & ITBIS retention rates. |
| `DominicanTaxObligationResolver` / `DominicanTaxRegime` / `DominicanDeclarationType` / `TaxObligationResolution` / `TaxObligationStatus` | `static class` / `enum` / `readonly record struct` | DGII filing obligation and exemption resolver across Ordinary, RST (Decree 265-19), and Free Zone (Law 8-90) regimes. |
| `TaxPenaltyCalculator` / `TaxPenaltyResult` | `static class` / `sealed record` | Dominican Tax Code (Law 11-92 Art. 252) late surcharge (`10%` first month + `4%`/month) and indemnifying interest calculator. |
| `FiscalPeriod` / `HolidayCalendarService` / `ProvinceMunicipality` | `readonly record struct` / `static class` / `sealed record` | `YYYY-MM` fiscal periods, Law 139-97 Dominican statutory holiday shifter, and DGII `PPMMM` province/municipality catalog. |
| `CurrencyToWordsConverter` / `CurrencyLanguage` | `static class` / `enum` | Amount-to-words decomposition in Spanish (`DOP`) and English (`USD`). |

### Mexico (`EricksonLopez.ValueObjects.Fiscal.Mexico`)

| Type | Kind | Summary |
|---|---|---|
| `CfdiUsageCode` | `readonly record struct` | SAT CFDI 4.0 usage code (`G01`, `G02`, `G03`, `P01`, `S01`, `CP01`, etc.). |
| `Curp` | `readonly record struct` | 18-character RENAPO/SAT CURP with structural and verification-digit validation. |
| `FiscalUuid` | `readonly record struct` | 36-character canonical hyphenated SAT CFDI fiscal stamp UUID. |
| `IdCcp` | `readonly record struct` | SAT `CartaPorte31.xsd` 36-character `IdCCP` identifier prefixed with `CCC`. |
| `PaymentFormCode` | `readonly record struct` | SAT payment form catalog code (`01` Cash, `02` Check, `03` Electronic transfer, etc.). |
| `PedimentoNumber` | `readonly record struct` | SAT Annex 22 customs declaration (`Pedimento`) number. |
| `Rfc` | `readonly record struct` | SAT RFC (12-char corporate entities, 13-char natural persons) with CFF Art. 27 verification digit. |
| `TaxRegimeCode` | `readonly record struct` | SAT Annex 20 CFDI 4.0 tax regime code (`601` through `626`). |

### Peru (`EricksonLopez.ValueObjects.Fiscal.Peru`)

| Type | Kind | Summary |
|---|---|---|
| `AffectationTypeCode` | `readonly record struct` | SUNAT IGV Catalog No. 07 tax affectation code (`10`-`17` Taxed, `20`-`21` Exempt, `30`-`37` Unaffected, `40` Export). |
| `CpeIdentifier` | `readonly record struct` | Unique SUNAT CPE natural key (`TypeCode-Series-Correlative`). |
| `CpeTypeCode` | `readonly record struct` | SUNAT Catalog No. 01 payment receipt type code (`01` Invoice, `03` Sales Receipt, `07` Credit Note, `08` Debit Note, `09` Dispatch Guide, etc.). |
| `DetractionAccount` | `readonly record struct` | Peruvian National Bank SPOT detraction account number (D.L. No. 940). |
| `Ruc` | `readonly record struct` | 11-digit SUNAT RUC (`10`, `15`, `17`, `20` prefixes) validated with Modulo-11 checksum. |
| `SunatProductCode` | `readonly record struct` | SUNAT Catalog No. 25 8-digit UNSPSC product/service code. |
| `TaxPeriod` | `readonly record struct` | 6-digit `YYYYMM` SIRE / PLE / SUNAT tax period. |
| `UbigeoCode` | `readonly record struct` | 6-digit INEI / SUNAT Catalog No. 13 geographic Ubigeo code. |

---

## Persistence, Serialization, Analyzers & Testing Types

### `EricksonLopez.ValueObjects.Dapper` (`Partial` AOT — `EX-AOT-PARTIAL`)

| Type | Kind | Summary |
|---|---|---|
| `ValueObjectTypeHandlers` | `static class` | Bulk idempotent startup registration via `RegisterAll()`. |
| `ValueObjectTypeHandler` | `static class` | Explicit generic registration helpers for custom `SingleValueObject`, `StringValueObject`, and struct Value Objects. |
| `CountryCodeTypeHandler` | `sealed class` | Maps `CountryCode` to/from ISO 3166-1 alpha-2 database strings. |
| `MassWeightTypeHandler` | `sealed class` | Maps `MassWeight` to/from canonical invariant string or numeric kilogram values. |
| `PhysicalDimensionsTypeHandler` | `sealed class` | Maps `PhysicalDimensions` to/from `L\|W\|H\|Unit\|GrossWeight` delimited strings. |
| `SingleValueObjectTypeHandler<TVO, TPrimitive>` | `class` | Generic Dapper `TypeHandler` for `SingleValueObject<TVO, TPrimitive>` subclasses (`[DynamicallyAccessedMembers(All)]`). |
| `StringValueObjectTypeHandler<TVO>` | `class` | Generic Dapper `TypeHandler` for `StringValueObject<TVO>` subclasses (`[DynamicallyAccessedMembers(All)]`). |
| `StructValueObjectTypeHandler<TVO, TPrimitive>` | `class` | Explicit delegate-driven Dapper `TypeHandler` for stack-allocated struct Value Objects. |

### `EricksonLopez.ValueObjects.EntityFrameworkCore` (`Partial` AOT — `EX-AOT-PARTIAL`)

| Type | Kind | Summary |
|---|---|---|
| `ValueObjectModelConfigurationExtensions` (`Microsoft.EntityFrameworkCore`) | `static class` | Bulk convention configuration via `ConfigureDomainValueObjects(ModelConfigurationBuilder)`. |
| `ValueObjectValueComparer<T>` / `ValueObjectValueComparer` | `sealed class` / `static class` | Structural equality, hash-code, and zero-allocation snapshot helper for EF Core change tracking. |
| `StructValueObjectValueConverter<TVO, TValue>` | `class` | Reflection-free base `ValueConverter<TVO, TValue>` guarding uninitialized `default(TVO)` persistence. |
| `SingleValueObjectValueConverter<TVO, TValue>` | `class` | Generic `ValueConverter` for `SingleValueObject<TVO, TValue>` (`[DynamicallyAccessedMembers(All)]`). |
| `StringValueObjectValueConverter<TVO>` | `class` | Generic `ValueConverter` for `StringValueObject<TVO>` (`[DynamicallyAccessedMembers(All)]`). |
| Built-in Core `ValueConverter`s (`BusinessDateValueConverter`, `CountryCodeValueConverter`, `CurrencyCodeValueConverter`, `DateRangeValueConverter`, `DecimalQuantityValueConverter`, `DiscountRateValueConverter`, `EmailValueConverter`, `GeoCoordinateValueConverter`, `IsoCountryValueConverter`, `MassWeightValueConverter`, `PercentageValueConverter`, `PhoneNumberValueConverter`, `PostalCodeValueConverter`, `QuantityValueConverter`, `TaxRateValueConverter`, `TimeRangeValueConverter`) | `sealed class` | Strongly typed EF Core 10 `ValueConverter` implementations for each built-in scalar/interval Value Object. |

### `EricksonLopez.ValueObjects.Serialization.Json` (`Partial` AOT — `EX-AOT-PARTIAL`)

> **AOT Boundary**: Built-in converters (`MoneyJsonConverter`, `AddressJsonConverter`, `ExchangeRateJsonConverter`, `FullNameJsonConverter`, `PhysicalDimensionsJsonConverter`) and types registered via `RegisterConverter<T>`, `RegisterSingleValueConverter<TSelf, TValue>`, or `RegisterParsableConverter<T>` execute with zero reflection. Un-registered custom Value Objects hit dynamic `MakeGenericType` + reflection fallback inside `ValueObjectJsonConverterFactory.CreateConverter` and require startup registration under `PublishAot=true`.

| Type | Kind | Summary |
|---|---|---|
| `JsonSerializerOptionsExtensions` | `static class` | Fluent `AddValueObjectConverters(this JsonSerializerOptions)` setup extension. |
| `ValueObjectJsonConverterFactory` | `sealed class` | Central converter resolver with pre-registered zero-reflection core converters and dynamic fallback for un-registered custom types. |
| `AddressJsonConverter` | `sealed class` | Reflection-free converter for `Address`. |
| `ExchangeRateJsonConverter` | `sealed class` | Reflection-free converter for `ExchangeRate`. |
| `FullNameJsonConverter` | `sealed class` | Reflection-free converter for `FullName`. |
| `MoneyJsonConverter` | `sealed class` | Reflection-free converter for `Money` (supports `{"amount", "currency"}` objects and invariant strings). |
| `PhysicalDimensionsJsonConverter` | `sealed class` | AOT-compatible converter for `PhysicalDimensions`. |
| `RangeJsonConverter<T>` | `sealed class` | Converter for `Range<T>` intervals. |
| `SingleValueObjectJsonConverter<TSelf, TValue>` | `class` | Generic converter for `SingleValueObject<TSelf, TValue>` types. |
| `StringValueObjectJsonConverter<TSelf>` | `class` | Generic converter for `StringValueObject<TSelf>` types (`[DynamicallyAccessedMembers(All)]`). |
| `StructStringValueObjectJsonConverter<TSelf>` | `abstract class` | AOT-compatible base converter for string-backed struct Value Objects. |

### `EricksonLopez.ValueObjects.DomainPrimitives`

| Type | Kind | Summary |
|---|---|---|
| `ValueObjectDomainPrimitiveExtensions` | `static class` | Bidirectional adapters (`ToDomainPrimitive`, `ToStrongId`, `ToValueObject`, `FromDomainPrimitive`, `FromStrongId`) preserving domain invariants. |
| `DomainPrimitiveErrorExtensions` | `static class` | Lossless error mapping (`ToError`, `ToPrimitiveError`) between `EricksonLopez.DomainPrimitives.Validation.PrimitiveError` and `EricksonLopez.Result.Error`. |

### `EricksonLopez.ValueObjects.Analyzers` & `EricksonLopez.ValueObjects.Generators`

| Type | Kind | Summary |
|---|---|---|
| `ValueObjectConstructorAnalyzer` (`ELVO001`) | `sealed class` | Enforces `private` or `protected` constructors on Value Objects ([rules/elvo001.md](rules/elvo001.md)). |
| `ValueObjectFactoryAnalyzer` (`ELVO002`) | `sealed class` | Enforces static `Create(...)` factory method returning `Result` ([rules/elvo002.md](rules/elvo002.md)). |
| `ValueObjectImmutabilityAnalyzer` (`ELVO003`) | `sealed class` | Enforces `readonly struct` and immutable properties/fields/collections ([rules/elvo003.md](rules/elvo003.md)). |
| `ValueObjectDefaultInitializationAnalyzer` (`ELVO004`) | `sealed class` | Forbids unvalidated `default(T)` / parameterless `new()` on struct Value Objects ([rules/elvo004.md](rules/elvo004.md)). |
| `ValueObjectIncrementalGenerator` | `sealed class` | Roslyn incremental source generator synthesizing `Create`, `IParsable<T>`, `ISpanParsable<T>`, equality, and opt-in JSON/Dapper/EF Core persistence hooks for `[ValueObject]` types. |

### `EricksonLopez.ValueObjects.Testing.Arbitraries` (Non-AOT Test-Only)

| Type | Kind | Summary |
|---|---|---|
| `MoneyArbitrary` | `static class` | FsCheck generators and shrinkers for ISO 4217 `Money` values across edge magnitudes and scales. |
| `PercentageArbitrary` | `static class` | FsCheck generators and shrinkers across `0%`–`100%` up to 6 decimal places. |
| `CedulaArbitrary` | `static class` | FsCheck generators for valid and Luhn-corrupted 11-digit Dominican `Cedula` inputs. |
| `RncArbitrary` | `static class` | FsCheck generators for valid and Mod-11-corrupted 9-digit Dominican `Rnc` inputs. |
| `DominicanTaxIdArbitrary` | `static class` | Weighted FsCheck generators (`60%` RNC / `40%` Cedula) for Dominican tax IDs. |
| `TaxIdArbitrary` | `static class` | Legacy weighted FsCheck wrapper delegating to `DominicanTaxIdArbitrary` (prefer `DominicanTaxIdArbitrary`). |
