# Quality Audit & Compiler Diagnostics

> **Strict Compiler Configuration, Analyzers & Zero-Tolerance Quality Standards**

---

## 1. Compiler Configuration

- `<LangVersion>14.0</LangVersion>`: Pins C# 14 language semantics.
- `<ImplicitUsings>disable</ImplicitUsings>`: Requires explicit imports in every compilation unit.
- `<WarningLevel>5</WarningLevel>`: Enforces latest compiler warnings.
- `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`: Hard build failure on any warning (`CS1591 = 0`).
- `<AnalysisLevel>10.0-recommended</AnalysisLevel>`: Deterministic .NET 10 Roslyn analyzer inspection level.
- `<EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>`: Enforces `.editorconfig` formatting on build.
- `<Nullable>enable</Nullable>`: Complete null-safety enforcement.

---

## 2. Roslyn Custom Diagnostics
- `ELVO001`: Private/protected constructors.
- `ELVO002`: Static `Create` factory returning `Result`.
- `ELVO003`: Absolute immutability.
- `ELVO004`: Protection against `default(T)` and parameterless `new()` struct initialization.
