# NativeAOT & Trimming Compatibility

> **Ahead-of-Time Compilation, Serverless Optimization & Zero Reflection**

---

## 1. NativeAOT Compliance Principles

- **Full AOT Core & Fiscal Satellites**: `EricksonLopez.ValueObjects`, all 6 `Fiscal.*` satellites, and `EricksonLopez.ValueObjects.DomainPrimitives` have `<IsAotCompatible>true</IsAotCompatible>` and `<IsTrimmable>true</IsTrimmable>` with zero reflection.
- **Partial AOT Boundaries (`EX-AOT-PARTIAL`)**: `Serialization.Json` is reflection-free for built-in and explicitly pre-registered converters (`RegisterConverter`, `RegisterSingleValueConverter`, `RegisterParsableConverter`), falling back to `MakeGenericType` + reflection only for un-registered custom Value Objects; `EntityFrameworkCore` requires compiled models for full EF AOT; `Dapper` wraps `SqlMapper.AddTypeHandler` which uses `MakeGenericType`.
- **Compile-Time & Test-Only Exemptions**: `Analyzers` and `Generators` target `netstandard2.0` (`NotApplicable`), and `Testing` sets `<IsAotCompatible>false</IsAotCompatible>` (`Incompatible`, FsCheck test-only).
- **Automated Smoke Gate**: The `aot-smoke-test.yml` GitHub workflow compiles `tests/EricksonLopez.ValueObjects.AotSmokeTest` into a native Linux `x64` binary (`PublishAot=true`) and asserts zero warnings and clean execution on every build.
