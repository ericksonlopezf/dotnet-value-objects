# Features & Target Frameworks Matrix

> **Compatibility and Target Framework Support Matrix across all 14 NuGet Packages**

---

## 1. Supported Features Matrix

| Package / Feature | `netstandard2.0` | `net10.0` | NativeAOT | Trimming Safe |
|---|:---:|:---:|:---:|:---:|
| `EricksonLopez.ValueObjects` (`readonly record struct` & Core VOs) | ❌ | ✅ Full | ✅ Full | ✅ Full |
| Martin Fowler `Money.Allocate` / `Distribute` | ❌ | ✅ Full | ✅ Full | ✅ Full |
| 6 LATAM `EricksonLopez.ValueObjects.Fiscal.*` Satellites | ❌ | ✅ Full | ✅ Full | ✅ Full |
| `EricksonLopez.ValueObjects.EntityFrameworkCore` (`ConfigureDomainValueObjects`) | ❌ | ✅ Full | ✅ Full | ✅ Full |
| `EricksonLopez.ValueObjects.Dapper` (`ValueObjectTypeHandlers`) | ❌ | ✅ Full | ✅ Full | ✅ Full |
| `EricksonLopez.ValueObjects.Serialization.Json` (`ValueObjectJsonConverterFactory`) | ❌ | ✅ Full | ✅ Full | ✅ Full |
| `EricksonLopez.ValueObjects.DomainPrimitives` (`ToDomainPrimitive` / `ToStrongId`) | ❌ | ✅ Full | ✅ Full | ✅ Full |
| `EricksonLopez.ValueObjects.Analyzers` (`ELVO001`–`ELVO004`) | ✅ Full | ✅ Host | N/A | N/A |
| `EricksonLopez.ValueObjects.Generators` (`[ValueObject]` Source Generator) | ✅ Full | ✅ Host | N/A | N/A |
| `EricksonLopez.ValueObjects.Testing` (FsCheck `Arbitrary<T>` Generators) | ❌ | ✅ Full | ❌ Test-Only | ❌ Test-Only |
