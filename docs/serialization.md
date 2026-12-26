# Serialization & NativeAOT Design

> **High-Performance, Zero-Reflection `System.Text.Json` Converters**

---

## 1. System.Text.Json Converter Architecture

`EricksonLopez.ValueObjects.Serialization.Json` provides specialized `JsonConverter<T>` types:
- Single-value objects (`Email`, `PhoneNumber`, `Rnc`, `Rut`) serialize directly as string tokens (`"value"`).
- `Money` serializes as a composite JSON object: `{"amount": 100.50, "currency": "USD"}`.
- `Range<T>` serializes as: `{"start": ..., "end": ...}`.

---

## 2. Explicit Pre-Registration vs. Dynamic Reflection Fallback (`Partial` AOT)

`EricksonLopez.ValueObjects.Serialization.Json` operates in two distinct modes depending on how converters are registered:

- **Pre-registered & explicit converters (`Full` AOT / trim-safe)**: Built-in converters for all core Value Objects (such as `Money`, `Email`, `CountryCode`, `DateRange`, `PhysicalDimensions`, and `TimeRange`), as well as custom Value Objects explicitly registered via `RegisterConverter<T>()`, `RegisterSingleValueConverter<TSelf, TValue>(...)`, or `RegisterParsableConverter<T>()`, execute via direct property access and statically typed delegates with zero runtime reflection.
- **Dynamic fallback for un-registered custom Value Objects (`Partial` AOT — `[RequiresDynamicCode]` / `[RequiresUnreferencedCode]`)**: If `ValueObjectJsonConverterFactory` encounters an un-registered `IValueObject<TSelf>` or `ISingleValueObject<TSelf, TValue>` at runtime, `CreateConverter` falls back to `Type.MakeGenericType(...)` and reflection (`GetMethod`, `GetProperty`, `Activator.CreateInstance`), which is unsafe under `PublishAot=true` and `PublishTrimmed=true`.

> **Native AOT Guidance**: Always register custom Value Objects explicitly using `RegisterSingleValueConverter<TSelf, TValue>()`, `RegisterParsableConverter<T>()`, or `RegisterConverter<T>()` during startup—or configure source-generated `JsonSerializerContext`—before deploying with `PublishAot=true`.
