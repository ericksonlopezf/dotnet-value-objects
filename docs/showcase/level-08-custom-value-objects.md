# Level 08: Custom Extensibility & Seam Replacement

> **Source Mirror:** [`samples/EricksonLopez.ValueObjects.Samples/Levels/Level08_CustomValueObjects.cs`](../../samples/EricksonLopez.ValueObjects.Samples/Levels/Level08_CustomValueObjects.cs)  
> **Module:** Custom `StringValueObject<TSelf>`, `SingleValueObject<TSelf, TValue>`, `ValueObject`, Attributes & Extensible JSON Converters

---

## 1. Extending Base Value Objects & Converters

Custom Value Objects implement `IValueObject<TSelf>`, inherit `StringValueObject<TSelf>` / `SingleValueObject<TSelf, TValue>` / `ValueObject`, decorate sensitive fields with `[SensitiveData]` and statutory rules with `[RegulatoryRule]`, and extend `StringValueObjectJsonConverter<TSelf>`, `SingleValueObjectJsonConverter<TSelf, TValue>`, or `StructStringValueObjectJsonConverter<TSelf>`.

```csharp
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Serialization.Json;

public sealed record ProjectCode : StringValueObject<ProjectCode>
{
    private ProjectCode(string value) : base(value) { }
    public static Result<ProjectCode> Create(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? Result<ProjectCode>.Failure(Error.Validation("ProjectCode.Required", "Required."))
            : Result<ProjectCode>.Success(new ProjectCode(value.Trim().ToUpperInvariant()));
}

public sealed class ProjectCodeJsonConverter : StringValueObjectJsonConverter<ProjectCode>
{
    protected override Result<ProjectCode> CreateInstance(string value) => ProjectCode.Create(value);
}
```
