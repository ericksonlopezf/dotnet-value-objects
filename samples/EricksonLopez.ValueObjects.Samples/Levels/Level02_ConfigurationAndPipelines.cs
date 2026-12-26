// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Samples.Levels;

/// <summary>
/// Level 02: Configuration, Normalization Pipelines, ISO Country Catalogs, Range Value Objects, BusinessDate, and TimeRange.
/// </summary>
public sealed class Level02_ConfigurationAndPipelines : ILevel
{
    /// <inheritdoc />
    public int LevelNumber => 2;

    /// <inheritdoc />
    public string Title => "Configuration, Pipelines, Ranges & Dates";

    /// <inheritdoc />
    public Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n===============================================================================");
        Console.WriteLine(" [LEVEL 02] CONFIGURATION, NORMALIZATION PIPELINES, RANGES, AND DATES");
        Console.WriteLine("===============================================================================");
        Console.ResetColor();

        // 1. StringPipeline: Normalization and Trimming
        Console.WriteLine("[1. String Pipelines & Sanitization]");
        Country country = Country.Create("  do   ").Value;
        Country normalizedStrCountry = Country.CreateNormalized("  us  ").Value;
        Country normalizedSpanCountry = Country.CreateNormalized("  es  ".AsSpan()).Value;
        CountryCode ccFromCountry = country.ToCountryCode();
        IsoCountry? isoFromCountry = country.ToIsoCountry();
        IsoCountry? isoFromCode = ccFromCountry.ToIsoCountry();

        PostalCode postalCode = PostalCode.Create("   10101   ").Value;
        WebsiteUrl webUrl = WebsiteUrl.Create("https://ericksonlopez.dev/docs/value-objects").Value;
        TimeZoneCode tz = TimeZoneCode.Create("America/Santo_Domingo").Value;
        Code code = Code.Create("  prod-alpha-99  ").Value;
        LanguageCode lang = LanguageCode.Create("  es  ").Value;

        Console.WriteLine($"  - Country (ISO uppercase)          : '{country.Value}' -> CountryCode='{ccFromCountry}', Iso='{isoFromCountry?.Alpha3}'");
        Console.WriteLine($"  - Country.CreateNormalized         : '{normalizedStrCountry.Value}' (string), '{normalizedSpanCountry.Value}' (span)");
        Console.WriteLine($"  - CountryCode.ToIsoCountry         : '{isoFromCode?.EnglishName}' (DGII Code: {isoFromCode?.DgiiCode})");
        Console.WriteLine($"  - PostalCode (Sanitized)           : '{postalCode.Value}'");
        Console.WriteLine($"  - WebsiteUrl                       : '{webUrl.Value}'");
        Console.WriteLine($"  - TimeZoneCode                     : '{tz.Value}'");
        Console.WriteLine($"  - Code (Normalized uppercase)      : '{code.Value}'");
        Console.WriteLine($"  - LanguageCode (Normalized lower)  : '{lang.Value}'");

        // 1b. IsoCountry full catalog lookups
        Console.WriteLine("\n[1b. IsoCountry Catalog Lookups]");
        IsoCountry fromCode = IsoCountry.FromCode("ESP").Value;
        bool gotA2Str = IsoCountry.TryGetByAlpha2("US", out IsoCountry? usByStr);
        bool gotA2Span = IsoCountry.TryGetByAlpha2("DO".AsSpan(), out IsoCountry? doBySpan);
        bool gotA3 = IsoCountry.TryGetByAlpha3("CHL", out IsoCountry? clByA3);
        bool gotDgii = IsoCountry.TryGetByDgiiCode("840", out IsoCountry? usByDgii);
        bool gotName = IsoCountry.TryGetByName("Mexico", out IsoCountry? mxByName);
        Console.WriteLine($"  - FromCode('ESP') : {fromCode.EnglishName}, Alpha2={gotA2Str}({usByStr?.Alpha2}), Span={gotA2Span}({doBySpan?.Alpha2}), Alpha3={gotA3}({clByA3?.Alpha2}), DGII={gotDgii}({usByDgii?.Alpha2}), Name={gotName}({mxByName?.Alpha2})");

        // 2. Mathematical Range<T> & RangeExtensions
        Console.WriteLine("\n[2. Mathematical Range<T> & Interval Operations]");
        Range<DateOnly> q1 = Range<DateOnly>.Create(new DateOnly(2026, 1, 1), new DateOnly(2026, 3, 31)).Value;
        Range<DateOnly> february = Range<DateOnly>.Create(new DateOnly(2026, 2, 1), new DateOnly(2026, 2, 28)).Value;
        Range<DateOnly> april = Range<DateOnly>.Create(new DateOnly(2026, 4, 1), new DateOnly(2026, 4, 30)).Value;
        Range<DateOnly> march = Range<DateOnly>.Create(new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 31)).Value;

        Console.WriteLine($"  - Range Q1 2026         : [{q1.Start} .. {q1.End}]");
        Console.WriteLine($"  - Duration in Days      : {q1.Days()} days");
        Console.WriteLine($"  - Q1 contains Feb       : {q1.Contains(february)}");
        Console.WriteLine($"  - Q1 contains 15-Feb    : {q1.Contains(new DateOnly(2026, 2, 15))}");
        Console.WriteLine($"  - Q1 overlaps Apr       : {q1.Overlaps(april)}");
        Console.WriteLine($"  - Q1 overlaps Mar       : {q1.Overlaps(march)}");

        if (q1.Intersects(march, out Range<DateOnly> intersection))
        {
            Console.WriteLine($"  - Intersection Q1/Mar   : [{intersection.Start} .. {intersection.End}]");
        }

        // Range<DateTimeOffset> Duration extension
        Console.WriteLine("\n[3. Range<DateTimeOffset> — Duration Extension]");
        var sessionStart = new DateTimeOffset(2026, 8, 24, 9, 0, 0, TimeSpan.Zero);
        var sessionEnd = new DateTimeOffset(2026, 8, 24, 17, 30, 0, TimeSpan.Zero);
        Range<DateTimeOffset> workday = Range<DateTimeOffset>.Create(sessionStart, sessionEnd).Value;
        TimeSpan workDuration = workday.Duration();
        Console.WriteLine($"  - Workday Schedule      : [{workday.Start:HH:mm} .. {workday.End:HH:mm}]");
        Console.WriteLine($"  - Total Duration        : {workDuration.TotalHours}h {workDuration.Minutes}m");

        // 3. BusinessDate — Domain date without time component
        Console.WriteLine("\n[4. BusinessDate — Domain Date without Time Component]");
        BusinessDate invoiceDate = BusinessDate.Create(new DateOnly(2026, 8, 24)).Value;
        BusinessDate dueDate = BusinessDate.Create(new DateOnly(2026, 9, 24)).Value;
        BusinessDate fromDto = BusinessDate.FromDateTimeOffset(DateTimeOffset.UtcNow).Value;

        Console.WriteLine($"  - Issue Date            : {invoiceDate}");
        Console.WriteLine($"  - Due Date              : {dueDate}");
        Console.WriteLine($"  - From DTO (UTC)        : {fromDto}");
        Console.WriteLine($"  - Issue < Due           : {invoiceDate < dueDate}");

        BusinessDate parsed = BusinessDate.Parse("2026-12-31");
        Console.WriteLine($"  - Parsed from string    : {parsed}");

        if (BusinessDate.TryParse("2026-01-15", null, out BusinessDate tryParsed))
        {
            Console.WriteLine($"  - TryParse success      : {tryParsed}");
        }

        // 4. TimeRange with Overnight Support
        Console.WriteLine("\n[5. TimeRange & Overnight Shifts — Contains, Overlaps, Duration]");
        TimeRange dayShift = TimeRange.Create(new TimeOnly(8, 0), new TimeOnly(17, 0)).Value;
        TimeRange nightShift = TimeRange.Create(new TimeOnly(22, 0), new TimeOnly(6, 0), allowOvernight: true).Value;

        Console.WriteLine($"  - Day Shift             : {dayShift} (Overnight: {dayShift.CrossesMidnight})");
        Console.WriteLine($"  - Night Shift           : {nightShift} (Overnight: {nightShift.CrossesMidnight})");
        Console.WriteLine($"  - Day Shift Duration    : {dayShift.Duration.TotalHours}h");
        Console.WriteLine($"  - Night Shift Duration  : {nightShift.Duration.TotalHours}h");
        Console.WriteLine($"  - Day Shift contains 12:00  : {dayShift.Contains(new TimeOnly(12, 0))}");
        Console.WriteLine($"  - Night Shift contains 00:30: {nightShift.Contains(new TimeOnly(0, 30))}");

        TimeRange afternoonShift = TimeRange.Create(new TimeOnly(13, 0), new TimeOnly(21, 0)).Value;
        Console.WriteLine($"  - Day overlaps Afternoon (13-21)  : {dayShift.Overlaps(afternoonShift)}");
        Console.WriteLine($"  - Night overlaps Afternoon (13-21): {nightShift.Overlaps(afternoonShift)}");

        // 5. Specialized Financial Rates
        Console.WriteLine("\n[6. Specialized Financial Rates & Currency Factories]");
        TaxRate taxRate = TaxRate.Create(18.0m).Value;
        DiscountRate discountRate = DiscountRate.Create(5.5m).Value;
        ExchangeRate exchangeRate = ExchangeRate.Create(CurrencyCode.USD, CurrencyCode.DOP, 60.25m).Value;
        Money eurSample = Money.EUR(250.00m);

        Console.WriteLine($"  - TaxRate               : {taxRate} (Fraction: {taxRate.Fraction})");
        Console.WriteLine($"  - DiscountRate          : {discountRate} (Fraction: {discountRate.Fraction})");
        Console.WriteLine($"  - ExchangeRate          : {exchangeRate} (1 USD = {exchangeRate.Rate})");
        Console.WriteLine($"  - Money.EUR(250)        : {eurSample}");
        return Task.CompletedTask;
    }
}
