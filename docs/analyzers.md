# Roslyn Analyzers (`EricksonLopez.ValueObjects.Analyzers`)

`EricksonLopez.ValueObjects.Analyzers` enforces Domain-Driven Design (DDD) invariants for Value Objects at compile time across consumer assemblies. All diagnostics are configured with `DiagnosticSeverity.Error` and `isEnabledByDefault: true`.

---

## Diagnostic Rules Summary

| Rule ID | Analyzer | Default Severity | Category | Title | Rule Documentation |
|---|---|---|---|---|---|
| `ELVO001` | `ValueObjectConstructorAnalyzer` | Error | `Architecture.Domain` | Value Objects must have private or protected constructors | [rules/elvo001.md](rules/elvo001.md) |
| `ELVO002` | `ValueObjectFactoryAnalyzer` | Error | `Architecture.Domain` | Value Objects must provide a static Create factory method | [rules/elvo002.md](rules/elvo002.md) |
| `ELVO003` | `ValueObjectImmutabilityAnalyzer` | Error | `Architecture.Domain` | Value Objects must be immutable | [rules/elvo003.md](rules/elvo003.md) |
| `ELVO004` | `ValueObjectDefaultInitializationAnalyzer` | Error | `Architecture.Domain` | Value Objects should not be initialized with default | [rules/elvo004.md](rules/elvo004.md) |

---

## Rule Details

### ELVO001

**Value Objects must have private or protected constructors** (`ValueObjectConstructorAnalyzer`)

- **Severity**: `Error`
- **Category**: `Architecture.Domain`
- **Help Link**: [`docs/rules/elvo001.md`](rules/elvo001.md)
- **Summary**: Constructors on Value Objects must be `private` (or `protected` for abstract base types) so callers cannot bypass domain invariant validation inside static `Create(...)` factory methods.

### ELVO002

**Value Objects must provide a static Create factory method** (`ValueObjectFactoryAnalyzer`)

- **Severity**: `Error`
- **Category**: `Architecture.Domain`
- **Help Link**: [`docs/rules/elvo002.md`](rules/elvo002.md)
- **Summary**: Every concrete Value Object must declare at least one `public static Create(...)` factory method returning a `Result` / `Result<T>` to make validation explicit in the contract.

### ELVO003

**Value Objects must be immutable** (`ValueObjectImmutabilityAnalyzer`)

- **Severity**: `Error`
- **Category**: `Architecture.Domain`
- **Help Link**: [`docs/rules/elvo003.md`](rules/elvo003.md)
- **Summary**: Value Objects must be deeply immutable (`readonly struct`, get-only or `private init` properties, `readonly` fields, and immutable collection types).

### ELVO004

**Value Objects should not be initialized with default** (`ValueObjectDefaultInitializationAnalyzer`)

- **Severity**: `Error`
- **Category**: `Architecture.Domain`
- **Help Link**: [`docs/rules/elvo004.md`](rules/elvo004.md)
- **Summary**: Prohibits `default`, `default(T)`, and parameterless `new T()` on struct Value Objects because unvalidated zero-initialized instances violate invariants.
