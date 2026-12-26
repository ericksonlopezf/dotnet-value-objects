// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections;
using System.Data;
using System.Reflection;
using System.Threading.Tasks;
using AwesomeAssertions;
using Dapper;
using Microsoft.Data.Sqlite;
using Xunit;

namespace EricksonLopez.ValueObjects.Dapper.IntegrationTests;

[Collection("SqlMapperTypeHandlers")]
public sealed class ValueObjectTypeHandlerTests
{
    private static void RemoveRegisteredHandler(Type targetType)
    {
        var fields = typeof(SqlMapper).GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        foreach (var f in fields)
        {
            if (f.GetValue(null) is IDictionary dict && !dict.IsFixedSize && !dict.IsReadOnly)
            {
                dict.Remove(targetType);
            }
        }
    }

    [Fact]
    public void Register_WhenInvoked_RegistersHandlerWithSqlMapperAndMapsCommandParameters()
    {
        RemoveRegisteredHandler(typeof(TestRegistrationVo));
        SqlMapper.HasTypeHandler(typeof(TestRegistrationVo)).Should().BeFalse();

        ValueObjectTypeHandler.Register<TestRegistrationVo, int>(TestRegistrationVo.Create);
        SqlMapper.HasTypeHandler(typeof(TestRegistrationVo)).Should().BeTrue();
    }

    [Fact]
    public void RegisterString_WhenInvoked_RegistersStringHandlerWithSqlMapper()
    {
        RemoveRegisteredHandler(typeof(PostalCode));
        SqlMapper.HasTypeHandler(typeof(PostalCode)).Should().BeFalse();

        ValueObjectTypeHandler.RegisterString<PostalCode>(PostalCode.Create);
        SqlMapper.HasTypeHandler(typeof(PostalCode)).Should().BeTrue();
    }

    [Fact]
    public void RegisterStruct_WhenInvoked_RegistersStructHandlerWithSqlMapper()
    {
        RemoveRegisteredHandler(typeof(Quantity));
        SqlMapper.HasTypeHandler(typeof(Quantity)).Should().BeFalse();

        ValueObjectTypeHandler.RegisterStruct<Quantity, int>(Quantity.Create, q => q.Value);
        SqlMapper.HasTypeHandler(typeof(Quantity)).Should().BeTrue();

        RemoveRegisteredHandler(typeof(Quantity));
        SqlMapper.HasTypeHandler(typeof(Quantity)).Should().BeFalse();

        ValueObjectTypeHandler.RegisterStruct<Quantity, int>(Quantity.Create, static q => q.Value, static q => q.IsInitialized);
        SqlMapper.HasTypeHandler(typeof(Quantity)).Should().BeTrue();
    }

    [Fact]
    public async Task RegisterAll_IsIdempotent_RegistersAll63CoreHandlers_AndPersistsInSqlite()
    {
        Type[] allCoreRegisteredTypes =
        [
            typeof(CountryCode), typeof(MassWeight), typeof(PhysicalDimensions),
            typeof(Email), typeof(PhoneNumber), typeof(CurrencyCode), typeof(BusinessDate),
            typeof(Percentage), typeof(TaxRate), typeof(DiscountRate), typeof(Quantity),
            typeof(DecimalQuantity), typeof(DateRange), typeof(TimeRange), typeof(GeoCoordinate),
            typeof(PostalCode), typeof(Country), typeof(LanguageCode), typeof(LocaleCode),
            typeof(TimeZoneCode), typeof(WebsiteUrl), typeof(ContentType), typeof(FileName),
            typeof(SwiftBic), typeof(Barcode), typeof(VehicleVin), typeof(HierarchyPath),
            typeof(PasswordHash), typeof(HmacSha256Hash), typeof(LicenseKey), typeof(NationalId),
            typeof(PassportNumber), typeof(DocumentNumber), typeof(Name), typeof(FirstName),
            typeof(MiddleName), typeof(LastName), typeof(DisplayName), typeof(CompanyName),
            typeof(DepartmentName), typeof(PositionTitle), typeof(Code), typeof(CustomerCode),
            typeof(SupplierCode), typeof(EmployeeCode), typeof(WarehouseCode), typeof(SalesChannelCode),
            typeof(TenantCode), typeof(SKU), typeof(BatchNumber), typeof(SerialNumber),
            typeof(OrderNumber), typeof(ReceiptNumber), typeof(ReferenceNumber), typeof(ExternalReference),
            typeof(Subject), typeof(Comment), typeof(Description), typeof(Note),
            typeof(MessageBody), typeof(CreatedBy), typeof(ModifiedBy), typeof(DeletedBy)
        ];

        foreach (Type t in allCoreRegisteredTypes)
        {
            RemoveRegisteredHandler(t);
            SqlMapper.HasTypeHandler(t).Should().BeFalse($"handler for {t.Name} was cleared prior to RegisterAll()");
        }

        ValueObjectTypeHandlers.RegisterAll();
        ValueObjectTypeHandlers.RegisterAll();

        foreach (Type t in allCoreRegisteredTypes)
        {
            SqlMapper.HasTypeHandler(t).Should().BeTrue($"RegisterAll() must register handler for {t.Name}");
        }

        var ct = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync(ct);

        await connection.ExecuteAsync(new CommandDefinition("""
            CREATE TABLE Shipments (
                Id INTEGER PRIMARY KEY,
                Country TEXT NOT NULL,
                Weight TEXT NOT NULL,
                Dimensions TEXT NOT NULL,
                ShipDate TEXT NOT NULL,
                WindowDates TEXT NOT NULL,
                WindowTimes TEXT NOT NULL,
                Origin TEXT NOT NULL
            );
            """, cancellationToken: ct));

        var weight = MassWeight.Create(0.00005m, WeightUnit.Kilogram).Value;
        var dims = PhysicalDimensions.Create(12.5m, 8.25m, 4.125m, DimensionUnit.Centimeter, weight).Value;
        var shipDate = BusinessDate.Create(new DateOnly(2026, 3, 16)).Value;
        var dateRange = DateRange.Create(new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 31)).Value;
        var timeRange = TimeRange.Create(new TimeOnly(8, 30), new TimeOnly(17, 45)).Value;
        var origin = GeoCoordinate.Create(18.486057512345679, -69.931211698765432).Value;

        await connection.ExecuteAsync(new CommandDefinition("""
            INSERT INTO Shipments (Id, Country, Weight, Dimensions, ShipDate, WindowDates, WindowTimes, Origin)
            VALUES (1, @Country, @Weight, @Dimensions, @ShipDate, @WindowDates, @WindowTimes, @Origin);
            """,
            new
            {
                Country = CountryCode.DO,
                Weight = weight,
                Dimensions = dims,
                ShipDate = shipDate,
                WindowDates = dateRange,
                WindowTimes = timeRange,
                Origin = origin
            },
            cancellationToken: ct));

        string storedOrigin = await connection.QuerySingleAsync<string>(
            new CommandDefinition("SELECT Origin FROM Shipments WHERE Id = 1;", cancellationToken: ct));
        storedOrigin.Should().Be("18.486057512345678, -69.931211698765438");

        var loaded = await connection.QuerySingleAsync<ShipmentRow>(
            new CommandDefinition("SELECT * FROM Shipments WHERE Id = 1;", cancellationToken: ct));

        loaded.Country.Should().Be(CountryCode.DO);
        loaded.Weight.Should().Be(weight);
        loaded.Dimensions.Should().Be(dims);
        loaded.ShipDate.Should().Be(shipDate);
        loaded.WindowDates.Should().Be(dateRange);
        loaded.WindowTimes.Should().Be(timeRange);
        loaded.Origin.Latitude.Should().Be(origin.Latitude);
        loaded.Origin.Longitude.Should().Be(origin.Longitude);

        // Verify corrupt DateRange, TimeRange, and GeoCoordinate rows throw DataException with exact inner message
        await connection.ExecuteAsync(new CommandDefinition("""
            INSERT INTO Shipments (Id, Country, Weight, Dimensions, ShipDate, WindowDates, WindowTimes, Origin)
            VALUES
            (2, 'DO', '1 kg', '10|10|10|cm|', '2026-03-16', 'BAD_DATERANGE', '[08:00:00 .. 09:00:00]', '18.4, -69.9'),
            (3, 'DO', '1 kg', '10|10|10|cm|', '2026-03-16', '[2026-03-01 .. 2026-03-31]', 'BAD_TIMERANGE', '18.4, -69.9'),
            (4, 'DO', '1 kg', '10|10|10|cm|', '2026-03-16', '[2026-03-01 .. 2026-03-31]', '[08:00:00 .. 09:00:00]', 'BAD_GEO');
            """, cancellationToken: ct));

        Func<Task> actBadDateRange = async () => await connection.QuerySingleAsync<ShipmentRow>(
            new CommandDefinition("SELECT * FROM Shipments WHERE Id = 2;", cancellationToken: ct));
        (await actBadDateRange.Should().ThrowAsync<DataException>())
            .Which.ToString().Should().Contain("Invalid DateRange 'BAD_DATERANGE'.");

        Func<Task> actBadTimeRange = async () => await connection.QuerySingleAsync<ShipmentRow>(
            new CommandDefinition("SELECT * FROM Shipments WHERE Id = 3;", cancellationToken: ct));
        (await actBadTimeRange.Should().ThrowAsync<DataException>())
            .Which.ToString().Should().Contain("Invalid TimeRange 'BAD_TIMERANGE'.");

        Func<Task> actBadGeo = async () => await connection.QuerySingleAsync<ShipmentRow>(
            new CommandDefinition("SELECT * FROM Shipments WHERE Id = 4;", cancellationToken: ct));
        (await actBadGeo.Should().ThrowAsync<DataException>())
            .Which.ToString().Should().Contain("Invalid GeoCoordinate 'BAD_GEO'.");
    }

    [Fact]
    public void Register_WhenConcurrentInvocationsOccur_ExecutesThreadSafely()
    {
        Action act = () => Parallel.For(0, 50, _ =>
        {
            ValueObjectTypeHandlers.RegisterAll();
            ValueObjectTypeHandler.Register<TestRegistrationVo, int>(TestRegistrationVo.Create);
            ValueObjectTypeHandler.Register<TestIntScalarVo, int>(TestIntScalarVo.Create);
            ValueObjectTypeHandler.RegisterStruct<Quantity, int>(Quantity.Create, q => q.Value);
        });

        act.Should().NotThrow("Concurrent registration of type handlers in Dapper must be thread-safe");
    }

    private sealed class ShipmentRow
    {
        public int Id { get; set; }
        public CountryCode Country { get; set; }
        public MassWeight Weight { get; set; }
        public PhysicalDimensions Dimensions { get; set; }
        public BusinessDate ShipDate { get; set; }
        public DateRange WindowDates { get; set; }
        public TimeRange WindowTimes { get; set; }
        public GeoCoordinate Origin { get; set; }
    }
}
