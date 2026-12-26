# Troubleshooting Guide

> **Ecosystem:** `EricksonLopez.ValueObjects` | **Diagnostics, Common Errors & Resolution**

---

## 1. Default Struct Initialization Pitfalls (`default(T)`)

### Symptom
Accessing properties or performing arithmetic on a struct Value Object (such as `Money`, `Email`, `Percentage`, or `CurrencyCode`) throws an `InvalidOperationException` or returns `IsInitialized == false`.

### Cause
C# structs always have a parameterless zero-initialized state (`default(Money)` or `new Money()`), which bypasses factory validation.

### Solution
1. Always instantiate Value Objects through their static factory methods (`Money.Create(...)`, `Email.Create(...)`, `Percentage.Create(...)`).
2. Enable the `EricksonLopez.ValueObjects.Analyzers` package (`ELVO001`–`ELVO004`), which flags `default(T)` and `new T()` on Value Objects at compile time.
3. Check `.IsInitialized` when receiving struct Value Objects from external deserializers.

---

## 2. Currency Mismatch in `Money` Operations

### Symptom
`DomainException` during `moneyA + moneyB` or `moneyA < moneyB`, or `Result<Money>` failure with code `Money.CurrencyMismatch` when calling `.Add(...)` / `.Subtract(...)`.

### Cause
Arithmetic or comparison was attempted between two `Money` instances with different `CurrencyCode` values (e.g., `USD` vs. `EUR`), or one of the operands was `default(Money)`.

### Solution
Ensure both `Money` operands share the exact same `CurrencyCode` before performing arithmetic, or convert currencies explicitly through a domain exchange-rate service before summing.

---

## 3. Fiscal Check-Digit Validation Failures (`InvalidCheckDigit`)

### Symptom
`Rnc.Create`, `Cedula.Create`, `Nit.Create`, `Cuit.Create`, `Rut.Create`, or `Ruc.Create` returns a `Result` failure with `*.InvalidCheckDigit` or `*.InvalidSeries`.

### Cause
Fiscal Value Objects validate real cryptographic/arithmetic check digits (Modulo 11, Modulo 10 Luhn, JCE municipal series `001`–`155` or `402`, TSS SUIR Plus Modulo 9) rather than simple string length or regex checks. Synthetic test strings like `"123456789"` or `"111111111"` are rejected as invalid patterns or invalid check digits.

### Solution
Use valid check-digit sequences in unit and integration tests:
- **Dominican RNC (9 digits)**: `"1-31-88073-8"` (`131880738`)
- **Dominican Cédula (11 digits)**: `"001-1234567-3"` (`00112345673`)
- **Dominican NSS (9 digits)**: `"123456782"` (Mod-10) or `"123456786"` (TSS Mod-9)
- **Mexican RFC**: `"ABC680524P76"`
- **Colombian NIT**: `"800197268-4"`
- **Argentine CUIT**: `"20-12345678-6"`
- **Chilean RUT**: `"76.192.083-9"`
- **Peruvian RUC**: `"10456789019"`

---

## 4. `System.Text.Json` Serialization Issues

### Symptom
`JsonException` or empty `{}` objects when serializing/deserializing Value Objects in ASP.NET Core Minimal APIs or background workers.

### Cause
`JsonSerializerOptions` does not have the Value Object JSON converters registered.

### Solution
Call `.AddValueObjectConverters()` on your `JsonSerializerOptions`:

```csharp
using System.Text.Json;
using EricksonLopez.ValueObjects.Serialization.Json;

var options = new JsonSerializerOptions().AddValueObjectConverters();
```

For custom generic `Range<T>` types in Native AOT environments, register the specific closed generic converter via `ValueObjectJsonConverterFactory.RegisterConverter(new RangeJsonConverter<int>())`.

---

## 5. Dapper Mapping Exceptions (`InvalidCastException`)

### Symptom
`System.Data.DataException: Error parsing column ...` when querying Value Objects directly with Dapper.

### Cause
Dapper does not know how to convert database primitives (`string`, `decimal`, `int`) to domain Value Objects without registered `SqlMapper.TypeHandler<T>` instances.

### Solution
Invoke `ValueObjectTypeHandlers.RegisterAll()` once during application startup before executing Dapper queries (or register individual custom types with `ValueObjectTypeHandler.RegisterStruct` / `RegisterString` / `Register`).
