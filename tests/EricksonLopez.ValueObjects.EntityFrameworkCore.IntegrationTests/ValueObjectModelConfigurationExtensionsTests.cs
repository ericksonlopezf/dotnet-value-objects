// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EricksonLopez.ValueObjects.EntityFrameworkCore.IntegrationTests;

using AwesomeAssertions;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;
using Microsoft.EntityFrameworkCore;
using Xunit;

public sealed class ValueObjectModelConfigurationExtensionsTests
{
    private sealed class TestDomainEntity
    {
        public int Id { get; set; }
        public Email Email { get; set; }
        public PhoneNumber Phone { get; set; }
        public PostalCode PostalCode { get; set; } = default!;
        public CurrencyCode Currency { get; set; }
        public Percentage Percentage { get; set; }
        public TaxRate TaxRate { get; set; }
        public Quantity Quantity { get; set; }
    }

    private sealed class TestFiscalEntity
    {
        public int Id { get; set; }
        public Cedula Cedula { get; set; } = default!;
    }

    private sealed class TestAllCoreValueObjectsEntity
    {
        public int Id { get; set; }
        public Email Email { get; set; }
        public PhoneNumber Phone { get; set; }
        public CurrencyCode Currency { get; set; }
        public Percentage Percentage { get; set; }
        public TaxRate TaxRate { get; set; }
        public DiscountRate DiscountRate { get; set; }
        public Quantity Quantity { get; set; }
        public DecimalQuantity DecimalQuantity { get; set; }
        public BusinessDate BusinessDate { get; set; }
        public CountryCode CountryCode { get; set; }
        public MassWeight MassWeight { get; set; }
        public DateRange DateRange { get; set; }
        public TimeRange TimeRange { get; set; }
        public GeoCoordinate GeoCoordinate { get; set; }
        public PostalCode PostalCode { get; set; } = default!;
        public IsoCountry IsoCountry { get; set; } = default!;
        public Barcode Barcode { get; set; } = default!;
        public BatchNumber BatchNumber { get; set; } = default!;
        public Code Code { get; set; } = default!;
        public Comment Comment { get; set; } = default!;
        public CompanyName CompanyName { get; set; } = default!;
        public ContentType ContentType { get; set; } = default!;
        public Country Country { get; set; } = default!;
        public CreatedBy CreatedBy { get; set; } = default!;
        public CustomerCode CustomerCode { get; set; } = default!;
        public DeletedBy DeletedBy { get; set; } = default!;
        public DepartmentName DepartmentName { get; set; } = default!;
        public Description Description { get; set; } = default!;
        public DisplayName DisplayName { get; set; } = default!;
        public DocumentNumber DocumentNumber { get; set; } = default!;
        public EmployeeCode EmployeeCode { get; set; } = default!;
        public ExternalReference ExternalReference { get; set; } = default!;
        public FileName FileName { get; set; } = default!;
        public FirstName FirstName { get; set; } = default!;
        public HierarchyPath HierarchyPath { get; set; } = default!;
        public HmacSha256Hash HmacSha256Hash { get; set; } = default!;
        public LanguageCode LanguageCode { get; set; } = default!;
        public LastName LastName { get; set; } = default!;
        public LicenseKey LicenseKey { get; set; } = default!;
        public LocaleCode LocaleCode { get; set; } = default!;
        public MessageBody MessageBody { get; set; } = default!;
        public MiddleName MiddleName { get; set; } = default!;
        public ModifiedBy ModifiedBy { get; set; } = default!;
        public Name Name { get; set; } = default!;
        public NationalId NationalId { get; set; } = default!;
        public Note Note { get; set; } = default!;
        public OrderNumber OrderNumber { get; set; } = default!;
        public PassportNumber PassportNumber { get; set; } = default!;
        public PasswordHash PasswordHash { get; set; } = default!;
        public PositionTitle PositionTitle { get; set; } = default!;
        public ReceiptNumber ReceiptNumber { get; set; } = default!;
        public ReferenceNumber ReferenceNumber { get; set; } = default!;
        public SalesChannelCode SalesChannelCode { get; set; } = default!;
        public SerialNumber SerialNumber { get; set; } = default!;
        public SKU SKU { get; set; } = default!;
        public Subject Subject { get; set; } = default!;
        public SupplierCode SupplierCode { get; set; } = default!;
        public SwiftBic SwiftBic { get; set; } = default!;
        public TenantCode TenantCode { get; set; } = default!;
        public TimeZoneCode TimeZoneCode { get; set; } = default!;
        public VehicleVin VehicleVin { get; set; } = default!;
        public WarehouseCode WarehouseCode { get; set; } = default!;
        public WebsiteUrl WebsiteUrl { get; set; } = default!;
    }

    private sealed class TestModelDbContext : DbContext
    {
        public DbSet<TestDomainEntity> DomainEntities => Set<TestDomainEntity>();
        public DbSet<TestFiscalEntity> FiscalEntities => Set<TestFiscalEntity>();
        public DbSet<TestAllCoreValueObjectsEntity> AllCoreEntities => Set<TestAllCoreValueObjectsEntity>();

        public TestModelDbContext(DbContextOptions<TestModelDbContext> options)
            : base(options)
        {
        }

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.ConfigureDomainValueObjects();
            configurationBuilder.Properties<Cedula>().HaveConversion<StringValueObjectValueConverter<Cedula>>();
        }
    }

    private static TestModelDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<TestModelDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .EnableServiceProviderCaching(false)
            .Options;
        return new TestModelDbContext(options);
    }

    [Fact]
    public void ConfigureDomainValueObjects_NullConfigurationBuilder_ThrowsArgumentNullException()
    {
        ModelConfigurationBuilder builder = null!;
        Action act = () => builder.ConfigureDomainValueObjects();
        act.Should().Throw<ArgumentNullException>().WithParameterName("configurationBuilder");
    }

    [Fact]
    public void ConfigureDomainValueObjects_Email_ConfiguresConverter()
    {
        using var context = CreateContext();
        var prop = context.Model.FindEntityType(typeof(TestDomainEntity))?.FindProperty(nameof(TestDomainEntity.Email));
        prop.Should().NotBeNull();
        prop!.GetValueConverter().Should().NotBeNull().And.BeOfType<EmailValueConverter>();
    }

    [Fact]
    public void ConfigureDomainValueObjects_Phone_ConfiguresConverter()
    {
        using var context = CreateContext();
        var prop = context.Model.FindEntityType(typeof(TestDomainEntity))?.FindProperty(nameof(TestDomainEntity.Phone));
        prop.Should().NotBeNull();
        prop!.GetValueConverter().Should().NotBeNull().And.BeOfType<PhoneNumberValueConverter>();
    }

    [Fact]
    public void ConfigureDomainValueObjects_PostalCode_ConfiguresConverter()
    {
        using var context = CreateContext();
        var prop = context.Model.FindEntityType(typeof(TestDomainEntity))?.FindProperty(nameof(TestDomainEntity.PostalCode));
        prop.Should().NotBeNull();
        prop!.GetValueConverter().Should().NotBeNull().And.BeOfType<PostalCodeValueConverter>();
    }

    [Fact]
    public void ConfigureDomainValueObjects_Currency_ConfiguresConverter()
    {
        using var context = CreateContext();
        var prop = context.Model.FindEntityType(typeof(TestDomainEntity))?.FindProperty(nameof(TestDomainEntity.Currency));
        prop.Should().NotBeNull();
        prop!.GetValueConverter().Should().NotBeNull().And.BeOfType<CurrencyCodeValueConverter>();
    }

    [Fact]
    public void ConfigureDomainValueObjects_Percentage_ConfiguresConverter()
    {
        using var context = CreateContext();
        var prop = context.Model.FindEntityType(typeof(TestDomainEntity))?.FindProperty(nameof(TestDomainEntity.Percentage));
        prop.Should().NotBeNull();
        prop!.GetValueConverter().Should().NotBeNull().And.BeOfType<PercentageValueConverter>();
    }

    [Fact]
    public void ConfigureDomainValueObjects_TaxRate_ConfiguresConverter()
    {
        using var context = CreateContext();
        var prop = context.Model.FindEntityType(typeof(TestDomainEntity))?.FindProperty(nameof(TestDomainEntity.TaxRate));
        prop.Should().NotBeNull();
        prop!.GetValueConverter().Should().NotBeNull().And.BeOfType<TaxRateValueConverter>();
    }

    [Fact]
    public void ConfigureDomainValueObjects_Quantity_ConfiguresConverter()
    {
        using var context = CreateContext();
        var prop = context.Model.FindEntityType(typeof(TestDomainEntity))?.FindProperty(nameof(TestDomainEntity.Quantity));
        prop.Should().NotBeNull();
        prop!.GetValueConverter().Should().NotBeNull().And.BeOfType<QuantityValueConverter>();
    }

    [Fact]
    public void GenericStringValueObjectValueConverter_DefaultState_ConfiguresConverterForFiscalVO()
    {
        using var context = CreateContext();
        var prop = context.Model.FindEntityType(typeof(TestFiscalEntity))?.FindProperty(nameof(TestFiscalEntity.Cedula));
        prop.Should().NotBeNull();
        prop!.GetValueConverter().Should().NotBeNull().And.BeOfType<StringValueObjectValueConverter<Cedula>>();
    }

    [Fact]
    public void ConfigureDomainValueObjects_All63CoreTypes_HaveConvertersAndComparers()
    {
        using var context = CreateContext();
        var entityType = context.Model.FindEntityType(typeof(TestAllCoreValueObjectsEntity));
        entityType.Should().NotBeNull();

        foreach (var property in entityType!.GetProperties())
        {
            if (property.Name == nameof(TestAllCoreValueObjectsEntity.Id))
            {
                continue;
            }

            property.GetValueConverter().Should().NotBeNull($"Property '{property.Name}' must have a configured ValueConverter.");
            property.GetValueComparer().Should().NotBeNull($"Property '{property.Name}' must have a configured ValueObjectValueComparer.");
        }
    }
}




