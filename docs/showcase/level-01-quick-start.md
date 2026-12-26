# Level 01: Quick Start

> **Source Mirror:** [`samples/EricksonLopez.ValueObjects.Samples/Levels/Level01_QuickStart.cs`](../../samples/EricksonLopez.ValueObjects.Samples/Levels/Level01_QuickStart.cs)  
> **Module:** Minimal Setup, `Result<T>` Construction & Core Value Objects

---

## 1. Instantiation via `Result<T>`

```csharp
using System;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

Result<Email> emailResult = Email.Create("   john.doe@enterprise.com   ");
if (emailResult.IsSuccess)
{
    Email email = emailResult.Value;
    Console.WriteLine(email.Value);            // "john.doe@enterprise.com"
    Console.WriteLine(email.ToMaskedString()); // "j***@enterprise.com"
    Console.WriteLine($"{email:M}");           // "j***@enterprise.com"
}

Result<Money> money = Money.Create(1500.75m, "USD");
Result<Percentage> vat = Percentage.Create(18.0m);
Result<PhoneNumber> phone = PhoneNumber.Create("+1-809-555-0199");
```

## 2. Zero-Exception Validation Failure

```csharp
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

Result<Email> invalid = Email.Create("invalid-email-without-at-sign");
// invalid.IsFailure == true, invalid.Error.Code == "Email.InvalidFormat"
```
