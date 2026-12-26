# ADR-013: Two-Tier Sensitive Data & PII Protection in Domain, Logging, and Debugger

## Status
Accepted (Updated for v3.0+ `BC-017` Two-Tier `[SensitiveData]` Contract)

## Date
2026-08-16 (Amended 2026-11-09)

- **Status:** Accepted
- **Date:** 2026-08-16
- **Context:** PII Defense, Structured Logging, `IParsable<T>` Round-Trip Integrity, and Persistence Safety

## Context and Problem Statement

Domain Value Objects encapsulate two fundamentally different categories of sensitive strings:

1. **Non-parsable secrets, credentials, and personal document numbers** (`PasswordHash`, `HmacSha256Hash`, `LicenseKey`, `NationalId`, `PassportNumber`, `ContactInfo`) that should never appear in plaintext when interpolated or formatted via `ToString()`.
2. **Round-trip parsable PII and personal fiscal identifiers** (`Email`, `PhoneNumber`, `Cedula`, `TaxpayerId`, `RncStruct`, `Rfc`, `Curp`, `Cuil`, `Cbu`, `Cvu`) that implement .NET `IParsable<TSelf>` / `ISpanParsable<TSelf>`. For these types, redacting `ToString()` breaks the foundational BCL contract `T.Parse(instance.ToString(), CultureInfo.InvariantCulture) == instance` (`BC-017`) and risks corrupting downstream consumers that rely on `ToString()` formatting.

At the same time, IDE debugger watch windows (`[DebuggerDisplay]`) and production log sinks require deterministic redaction mechanisms, while JSON and database persistence adapters must always serialize the canonical underlying `.Value` rather than a `"***"` mask.

## Decision

We enforce an explicit **Two-Tier `[SensitiveData]` Contract**:

### Tier 1: Non-Parsable Secrets & Credentials (Automatic `ToString()` Redaction)

- **Applicable Types:** `PasswordHash` (`"***HASHED***"`), `HmacSha256Hash` (`"***..."`), `LicenseKey` (`"XXXX-XXXX-..."`), `NationalId` (`"***"`), `PassportNumber` (`"XXXXXXXXX"`), and `ContactInfo` (plus any custom `StringValueObject<TSelf>` overriding `protected override bool IsSensitive => true`).
- **Behavior:** Both `ToString()` and `[DebuggerDisplay]` automatically return the redacted mask by default. Accessing the raw payload requires reading `.Value` explicitly.
- **Persistence & Serialization Guarantee:** `EricksonLopez.ValueObjects.Serialization.Json`, `EntityFrameworkCore`, and `Dapper` read `.Value` directly (never `ToString()`), ensuring secrets and document numbers are persisted losslessly without writing `"***"` to storage.

### Tier 2: Parsable PII & Personal Fiscal Identifiers (`IParsable<T>` Round-Trip + Explicit Log Masking)

- **Applicable Types:** `Email`, `PhoneNumber`, `Cedula`, `TaxpayerId`, `RncStruct`, `Rfc`, `Curp`, `Cuil`, `Cbu`, and `Cvu`.
- **Canonical `ToString()`:** `ToString()` returns the canonical normalized value so `T.Parse(x.ToString(), CultureInfo.InvariantCulture) == x` always holds (`BC-017`).
- **Automatic Debugger Redaction:** Types are decorated with `[SensitiveData]` and `[DebuggerDisplay("{ToMaskedString(),nq}")]`, redacting sensitive payloads automatically in IDE watch windows and crash inspection views.
- **Explicit Structured Logging Redaction:** Call `.ToMaskedString()` (or use the `:M` `IFormattable` format specifier on `Email`, `PhoneNumber`, `Cedula`, and `RncStruct`, e.g., `$"{email:M}"` -> `"e***@enterprise.com"`, `$"{phone:M}"` -> `"+***1234"`, `$"{cedula:M}"` -> `"***-****567-3"`) whenever writing to application logs or telemetry.

> [!NOTE]
> Public corporate tax registration numbers (`Rnc`, `Cuit`, `Rut`, `Nit`, `Ruc`) are commercial entity identifiers required in cleartext on statutory electronic invoices (e-CF, CFDI 4.0, DTE, CUFE, CPE); their `ToString()` emits the canonical normalized identifier.

## Consequences

- **Positive:** Preserves 100% `IParsable<TSelf>` round-trip compliance (`BC-017`) and lossless JSON/ORM persistence while protecting secrets by default in `ToString()`, redacting all sensitive types in IDE debuggers, and providing zero-ambiguity `.ToMaskedString()` / `:M` APIs for GDPR/HIPAA-compliant logging.
- **Negative:** Application code logging Tier 2 `IParsable<TSelf>` PII types (`Email`, `PhoneNumber`, `Cedula`) must invoke `.ToMaskedString()` (or `:M`) explicitly rather than passing the unmasked instance directly to `ToString()`-based log sinks.
