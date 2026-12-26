// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Samples.Levels;

/// <summary>
/// Level 06: Error Handling, Invariant Enforcement, Multi-Field Validation, and Domain Contracts.
/// </summary>
public sealed class Level06_ErrorHandlingAndValidation : ILevel
{
    /// <inheritdoc />
    public int LevelNumber => 6;

    /// <inheritdoc />
    public string Title => "Fault Models, Error Handling & Domain Contracts";

    /// <inheritdoc />
    public Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n===============================================================================");
        Console.WriteLine(" [LEVEL 06] FUNCTIONAL ERROR HANDLING, INVARIANTS, AND DOMAIN CONTRACTS");
        Console.WriteLine("===============================================================================");
        Console.ResetColor();

        Console.WriteLine("[1. Composite Customer Registration DTO Validation]");
        List<Error> validationErrors = [];

        Result<Email> emailRes = Email.Create("invalid-email");
        if (emailRes.IsFailure) validationErrors.Add(emailRes.Error);

        Result<PhoneNumber> phoneRes = PhoneNumber.Create("123");
        if (phoneRes.IsFailure) validationErrors.Add(phoneRes.Error);

        Result<Percentage> pctRes = Percentage.Create(150.0m);
        if (pctRes.IsFailure) validationErrors.Add(pctRes.Error);

        Result<Country> countryRes = Country.Create("");
        if (countryRes.IsFailure) validationErrors.Add(countryRes.Error);

        Console.WriteLine($"  - Total captured validation errors: {validationErrors.Count}");
        foreach (Error err in validationErrors)
        {
            Console.WriteLine($"    [ERR] [{err.Code}] {err.Description}");
        }

        Console.WriteLine("\n[2. Safe Fallback Recovery with Result.Match]");
        Percentage discount = pctRes.Match(
            onSuccess: validPct => validPct,
            onFailure: _ => Percentage.Zero);
        Console.WriteLine($"  - Applied discount (Fallback): {discount.Value}%");

        Console.WriteLine("\n[3. Percentage — Full API]");
        Console.WriteLine($"  - Constants: Zero={Percentage.Zero}, Hundred={Percentage.Hundred}, Full={Percentage.Full}");

        Percentage pct18 = Percentage.Create(18.0m).Value;
        Percentage fromFrac = Percentage.FromFraction(0.25m).Value;
        EricksonLopez.Result.Result valResult = Percentage.ValidatePercentage(101.0m, "TestField");
        decimal applied = pct18.ApplyTo(1000.00m);

        Console.WriteLine($"  - 18%: IsZero={pct18.IsZero}, Fraction={pct18.Fraction}, AsFraction={pct18.AsFraction}, FromFraction(0.25)={fromFrac}");
        Console.WriteLine($"  - ValidatePercentage(101): IsFailure={valResult.IsFailure} [{valResult.Error.Code}], ApplyTo(1000)={applied}");

        Percentage pct25 = Percentage.Create(25.0m).Value;
        Percentage pct18Copy = Percentage.Create(18.0m).Value;
        Console.WriteLine($"  - Operators: 18<25={pct18 < pct25}, 25>18={pct25 > pct18}, 18<=18={pct18 <= pct18Copy}, 25>=18={pct25 >= pct18}");
        Console.WriteLine($"  - Parse('33.33%')={Percentage.Parse("33.33%")}, TryParse('67.5')={Percentage.TryParse("67.5", null, out Percentage tryParsedPct)} ({tryParsedPct})");

        Console.WriteLine("\n[4. Comparison Operators on Struct VOs]");
        TaxRate taxA = TaxRate.Create(18.0m).Value;
        TaxRate taxACopy = TaxRate.Create(18.0m).Value;
        TaxRate taxB = TaxRate.Create(21.0m).Value;
        Quantity qty5 = Quantity.Create(5).Value;
        Quantity qty5Copy = Quantity.Create(5).Value;
        Quantity qty10 = Quantity.Create(10).Value;
        Console.WriteLine($"  - TaxRate: 18<21={taxA < taxB}, 21>18={taxB > taxA}, 18<=18={taxA <= taxACopy}, 21>=18={taxB >= taxA}");
        Console.WriteLine($"  - Quantity: 5<10={qty5 < qty10}, 10>5={qty10 > qty5}, 5<=5={qty5 <= qty5Copy}, 10>=5={qty10 >= qty5}");

        Console.WriteLine("\n[5. Explicit Cast Operator — (TValue)valueObject]");
        TenantCode tenantCode = TenantCode.Create("my-tenant").Value;
        string rawTenantStr = (string)tenantCode;
        CompanyName companyName = CompanyName.Create("Acme Corp").Value;
        string rawCompany = (string)companyName;
        Console.WriteLine($"  - Explicit casts: TenantCode='{rawTenantStr}', CompanyName='{rawCompany}'");

        Console.WriteLine("\n[6. DomainException — ThrowIf & Constructors]");
        try
        {
            int parts = 0;
            DomainException.ThrowIf(parts <= 0, $"Cannot distribute Money into {parts} parts.");
        }
        catch (DomainException ex)
        {
            var wrapped = new DomainException("Wrapped domain invariant violation.", ex);
            Console.WriteLine($"  - DomainException caught & wrapped: {wrapped.Message} (Inner: {wrapped.InnerException?.Message})");
        }

        DomainException.ThrowIf(false, "This should not throw.");
        Console.WriteLine("  - DomainException.ThrowIf(false) -> no exception");
        return Task.CompletedTask;
    }
}
