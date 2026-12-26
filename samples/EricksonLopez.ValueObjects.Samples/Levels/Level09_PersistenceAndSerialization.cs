// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Dapper;
using EricksonLopez.ValueObjects.DomainPrimitives;
using EricksonLopez.ValueObjects.EntityFrameworkCore;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;
using EricksonLopez.ValueObjects.Samples.Support;
using EricksonLopez.ValueObjects.Serialization.Json;
using EricksonLopez.ValueObjects.Testing.Arbitraries;
using FsCheck;
using FsCheck.Fluent;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EricksonLopez.ValueObjects.Samples.Levels;

/// <summary>
/// Level 09: Persistence, Serialization, DomainPrimitives Bridge, and Property-Based Testing Arbitraries.
/// Exercises all official satellite packages in <c>src/</c>.
/// </summary>
public sealed class Level09_PersistenceAndSerialization : ILevel
{
    /// <inheritdoc />
    public int LevelNumber => 9;

    /// <inheritdoc />
    public string Title => "Official Satellite Packages & Ecosystem Adapters";

    /// <inheritdoc />
    public async Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n===============================================================================");
        Console.WriteLine(" [LEVEL 09] SATELLITE ADAPTERS: JSON, DAPPER, EF CORE 10, TESTING, PRIMITIVES");
        Console.WriteLine("===============================================================================");
        Console.ResetColor();

        Console.WriteLine("[1. Serialization.Json — Built-in Converters & Factory Registration]");
        ValueObjectJsonConverterFactory.RegisterConverter(new RangeJsonConverter<int>());
        ValueObjectJsonConverterFactory.RegisterSingleValueConverter<SKU, string>(SKU.Create);
        ValueObjectJsonConverterFactory.RegisterParsableConverter<ShipmentTag>(
            formatValue: static t => t.Value,
            isInitialized: static t => t.IsInitialized);

        JsonSerializerOptions jsonOptions = new JsonSerializerOptions { WriteIndented = false }
            .AddValueObjectConverters();
        jsonOptions.Converters.Add(new RangeJsonConverter<DateOnly>());
        jsonOptions.Converters.Add(new MoneyJsonConverter());
        jsonOptions.Converters.Add(new AddressJsonConverter());
        jsonOptions.Converters.Add(new FullNameJsonConverter());
        jsonOptions.Converters.Add(new ExchangeRateJsonConverter());
        jsonOptions.Converters.Add(new PhysicalDimensionsJsonConverter());

        Range<DateOnly> dateRange = Range<DateOnly>.Create(new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31)).Value;
        string json = JsonSerializer.Serialize(dateRange, jsonOptions);
        Range<DateOnly> deserializedRange = JsonSerializer.Deserialize<Range<DateOnly>>(json, jsonOptions);
        Console.WriteLine($"  - Range<DateOnly> round-trip : {json} -> [{deserializedRange.Start} .. {deserializedRange.End}]");

        Console.WriteLine("\n[2. Dapper — Core, Generic, and Specialized Struct TypeHandlers]");
        ValueObjectTypeHandlers.RegisterAll();
        ValueObjectTypeHandler.RegisterCoreHandlers();
        ValueObjectTypeHandler.Register<TenantCode, string>(TenantCode.Create);
        ValueObjectTypeHandler.RegisterString<PostalCode>(PostalCode.Create);
        ValueObjectTypeHandler.RegisterStruct<TaxRate, decimal>(
            factory: TaxRate.Create,
            valueSelector: static vo => vo.Value);
        ValueObjectTypeHandler.RegisterStruct<Quantity, int>(
            factory: static val => Quantity.Create(val),
            valueSelector: static vo => vo.Value,
            isInitializedPredicate: static vo => vo.IsInitialized);

        var ccHandler = new CountryCodeTypeHandler();
        var mwHandler = new MassWeightTypeHandler();
        var pdHandler = new PhysicalDimensionsTypeHandler();
        var stringHandler = new StringValueObjectTypeHandler<SKU>(SKU.Create);
        var structHandler = new StructValueObjectTypeHandler<Percentage, decimal>(
            Percentage.Create,
            static p => p.Value,
            static p => p.IsInitialized);
        var generatedDapperHandler = new ShipmentTagDapperTypeHandler();

        Console.WriteLine($"  - Registered all Dapper handlers ({ccHandler.GetType().Name}, {mwHandler.GetType().Name}, {pdHandler.GetType().Name}, {stringHandler.GetType().Name}, {structHandler.GetType().Name}, {generatedDapperHandler.GetType().Name})");

        // ─── 3. ENTITY FRAMEWORK CORE 10 — SQLite In-Memory + All Built-in Converters ─
        Console.WriteLine("\n[3. Entity Framework Core 10 — ConfigureDomainValueObjects & Converters]");
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        DbContextOptions<SampleAppDbContext> dbOptions = new DbContextOptionsBuilder<SampleAppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using (var context = new SampleAppDbContext(dbOptions))
        {
            await context.Database.EnsureCreatedAsync();

            var sampleOrg = new SampleOrganization
            {
                Id = Guid.NewGuid(),
                Name = "EricksonLopez Corp",
                BillingEmail = Email.Create("billing@ericksonlopez.dev").Value,
                SupportPhone = PhoneNumber.Create("+1-809-555-0100").Value,
                VatRate = TaxRate.Create(18.0m).Value,
                DefaultCurrency = CurrencyCode.Create("USD").Value
            };

            context.Organizations.Add(sampleOrg);
            await context.SaveChangesAsync();
        }

        await using (var readContext = new SampleAppDbContext(dbOptions))
        {
            SampleOrganization savedOrg = await readContext.Organizations.FirstAsync();
            Console.WriteLine($"  - SQLite In-Memory Read : {savedOrg.Name}, Email={savedOrg.BillingEmail.Value}, Vat={savedOrg.VatRate}, Currency={savedOrg.DefaultCurrency}");
        }

        // Instantiate built-in EF Core converters and comparers directly
        _ = new BusinessDateValueConverter();
        _ = new CountryCodeValueConverter();
        _ = new CurrencyCodeValueConverter();
        _ = new DateRangeValueConverter();
        _ = new DecimalQuantityValueConverter();
        _ = new DiscountRateValueConverter();
        _ = new EmailValueConverter();
        _ = new GeoCoordinateValueConverter();
        _ = new IsoCountryValueConverter();
        _ = new MassWeightValueConverter();
        _ = new PercentageValueConverter();
        _ = new PhoneNumberValueConverter();
        _ = new PostalCodeValueConverter();
        _ = new QuantityValueConverter();
        _ = new TaxRateValueConverter();
        _ = new TimeRangeValueConverter();
        _ = new SingleValueObjectValueConverter<PostalCode, string>(static raw => PostalCode.Create(raw).Value);
        _ = new StringValueObjectValueConverter<TenantCode>(static raw => TenantCode.Create(raw).Value);
        _ = new StructValueObjectValueConverter<ShipmentTag, string>(
            static tag => tag.Value,
            ShipmentTag.Create,
            static tag => tag.IsInitialized);
        _ = new ValueObjectValueComparer<Email>();
        _ = new ShipmentTagValueConverter();
        Console.WriteLine("  - Verified all 21 EF Core ValueConverters & ValueObjectValueComparer<T>");

        Console.WriteLine("\n[4. DomainPrimitives Bridge — Bidirectional Conversions]");
        PrimitiveError primErr = PrimitiveError.Create("Sample.Invalid", "Sample validation error.");
        Error? mappedErr = primErr.ToError();
        Error? typedErr = primErr.ToError(ErrorType.Conflict);
        PrimitiveError roundErr = mappedErr.ToPrimitiveError();

        CustomerCode customerCode = CustomerCode.Create("CUST-1001").Value;
        Result<SamplePrimitive> primFromClass = customerCode.ToDomainPrimitive<CustomerCode, string, SamplePrimitive>();
        Result<SampleStrongId> idFromClass = customerCode.ToStrongId<CustomerCode, string, SampleStrongId>();

        CurrencyCode usd = CurrencyCode.USD;
        Result<SamplePrimitive> primFromStruct = usd.ToDomainPrimitive<CurrencyCode, string, SamplePrimitive>(static c => c.Value);
        Result<SampleStrongId> idFromStruct = usd.ToStrongId<CurrencyCode, string, SampleStrongId>(static c => c.Value);

        IDomainPrimitive<SamplePrimitive, string> primInterface = primFromClass.Value;
        IStrongId<SampleStrongId, string> idInterface = idFromClass.Value;
        Result<CustomerCode> backViaIfacePrim = primInterface.ToValueObject(CustomerCode.Create);
        Result<CustomerCode> backViaIfaceId = idInterface.ToValueObject(CustomerCode.Create);
        Result<CustomerCode> backFromPrim = primFromClass.Value.FromDomainPrimitive<SamplePrimitive, string, CustomerCode>(CustomerCode.Create);
        Result<CustomerCode> backFromId = idFromClass.Value.FromStrongId<SampleStrongId, string, CustomerCode>(CustomerCode.Create);

        Console.WriteLine($"  - Errors: {mappedErr?.Code}/{typedErr?.Type}/{roundErr.Code}");
        Console.WriteLine($"  - Round-trip: Class->{primFromClass.Value.Value}/{idFromClass.Value.Value}, Struct->{primFromStruct.Value.Value}/{idFromStruct.Value.Value}, Back={backViaIfacePrim.IsSuccess && backViaIfaceId.IsSuccess && backFromPrim.IsSuccess && backFromId.IsSuccess}");

        Console.WriteLine("\n[5. EricksonLopez.ValueObjects.Testing — FsCheck Arbitraries]");
        IReadOnlyList<Money> sampledMoney = MoneyArbitrary.Generate(CurrencyCode.USD, 2).Generator.Sample(10, 3);
        IReadOnlyList<Money> sampledMulti = MoneyArbitrary.GenerateMultiCurrency().Generator.Sample(10, 3);
        IReadOnlyList<Percentage> sampledPct = PercentageArbitrary.Generate(2).Generator.Sample(10, 3);
        IReadOnlyList<string> validRncs = RncArbitrary.GenerateValid().Generator.Sample(10, 2);
        IReadOnlyList<string> invalidRncs = RncArbitrary.GenerateInvalid().Generator.Sample(10, 2);
        IReadOnlyList<string> validCedulas = CedulaArbitrary.GenerateValid().Generator.Sample(10, 2);
        IReadOnlyList<string> invalidCedulas = CedulaArbitrary.GenerateInvalid().Generator.Sample(10, 2);
        IReadOnlyList<string> validDomIds = DominicanTaxIdArbitrary.GenerateValid().Generator.Sample(10, 2);
        IReadOnlyList<string> invalidDomIds = DominicanTaxIdArbitrary.GenerateInvalid().Generator.Sample(10, 2);
        IReadOnlyList<string> validTaxIds = TaxIdArbitrary.GenerateValid().Generator.Sample(10, 2);
        IReadOnlyList<string> invalidTaxIds = TaxIdArbitrary.GenerateInvalid().Generator.Sample(10, 2);

        Console.WriteLine($"  - Sampled Money={sampledMoney[0]}, Multi={sampledMulti[0]}, Pct={sampledPct[0]}");
        Console.WriteLine($"  - Sampled Rnc(ok={Rnc.Create(validRncs[0]).IsSuccess}, bad={Rnc.Create(invalidRncs[0]).IsFailure}), Cedula(ok={Cedula.Create(validCedulas[0]).IsSuccess}, bad={Cedula.Create(invalidCedulas[0]).IsFailure})");
        Console.WriteLine($"  - Sampled DomTaxIds={validDomIds.Count}/{invalidDomIds.Count}, TaxIds={validTaxIds.Count}/{invalidTaxIds.Count}");
    }

    private sealed class SampleAppDbContext : DbContext
    {
        public DbSet<SampleOrganization> Organizations => Set<SampleOrganization>();

        public SampleAppDbContext(DbContextOptions<SampleAppDbContext> options) : base(options) { }

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.ConfigureDomainValueObjects();
            base.ConfigureConventions(configurationBuilder);
        }
    }

    private sealed class SampleOrganization
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public Email BillingEmail { get; set; }
        public PhoneNumber SupportPhone { get; set; }
        public TaxRate VatRate { get; set; }
        public CurrencyCode DefaultCurrency { get; set; }
    }

    private readonly record struct SamplePrimitive(string Value) : IDomainPrimitive<SamplePrimitive, string>
    {
        public static string PrimitiveName => nameof(SamplePrimitive);
        public bool IsDefault => string.IsNullOrEmpty(Value);
        public static SamplePrimitive Create(string value) => new(value);
        public static bool TryCreate(string value, out SamplePrimitive result, out PrimitiveError validationError)
        {
            result = new SamplePrimitive(value);
            validationError = default;
            return true;
        }
    }

    private readonly record struct SampleStrongId(string Value) : IStrongId<SampleStrongId, string>
    {
        public static string PrimitiveName => nameof(SampleStrongId);
        public bool IsDefault => string.IsNullOrEmpty(Value);
        public static SampleStrongId Empty => new(string.Empty);
        public static SampleStrongId Create() => new(Guid.NewGuid().ToString("N"));
        public static SampleStrongId Create(string value) => new(value);
        public static bool TryCreate(string value, out SampleStrongId result, out PrimitiveError validationError)
        {
            result = new SampleStrongId(value);
            validationError = default;
            return true;
        }
    }
}
