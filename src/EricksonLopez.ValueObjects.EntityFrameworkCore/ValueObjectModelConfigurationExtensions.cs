// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.EntityFrameworkCore;

namespace Microsoft.EntityFrameworkCore;

/// <summary>
/// Provides extension methods for configuring Value Object converters and comparers on <see cref="ModelConfigurationBuilder"/>.
/// </summary>
public static class ValueObjectModelConfigurationExtensions
{
    /// <summary>
    /// Registers reflection-free EF Core value converter and deterministic <see cref="ValueObjectValueComparer{T}"/> mappings
    /// for all Core scalar, struct, and string-backed domain Value Objects.
    /// </summary>
    /// <param name="configurationBuilder">The model configuration builder to configure.</param>
    /// <returns>The configured <see cref="ModelConfigurationBuilder"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="configurationBuilder"/> is <see langword="null"/>.</exception>
    public static ModelConfigurationBuilder ConfigureDomainValueObjects(this ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);

        // Core Scalar, Temporal, Spatial & Physical Struct Value Objects
        configurationBuilder.Properties<Email>().HaveConversion<EmailValueConverter, ValueObjectValueComparer<Email>>();
        configurationBuilder.Properties<PhoneNumber>().HaveConversion<PhoneNumberValueConverter, ValueObjectValueComparer<PhoneNumber>>();
        configurationBuilder.Properties<CurrencyCode>().HaveConversion<CurrencyCodeValueConverter, ValueObjectValueComparer<CurrencyCode>>();
        configurationBuilder.Properties<Percentage>().HaveConversion<PercentageValueConverter, ValueObjectValueComparer<Percentage>>();
        configurationBuilder.Properties<TaxRate>().HaveConversion<TaxRateValueConverter, ValueObjectValueComparer<TaxRate>>();
        configurationBuilder.Properties<DiscountRate>().HaveConversion<DiscountRateValueConverter, ValueObjectValueComparer<DiscountRate>>();
        configurationBuilder.Properties<Quantity>().HaveConversion<QuantityValueConverter, ValueObjectValueComparer<Quantity>>();
        configurationBuilder.Properties<DecimalQuantity>().HaveConversion<DecimalQuantityValueConverter, ValueObjectValueComparer<DecimalQuantity>>();
        configurationBuilder.Properties<BusinessDate>().HaveConversion<BusinessDateValueConverter, ValueObjectValueComparer<BusinessDate>>();
        configurationBuilder.Properties<CountryCode>().HaveConversion<CountryCodeValueConverter, ValueObjectValueComparer<CountryCode>>();
        configurationBuilder.Properties<MassWeight>().HaveConversion<MassWeightValueConverter, ValueObjectValueComparer<MassWeight>>();
        configurationBuilder.Properties<DateRange>().HaveConversion<DateRangeValueConverter, ValueObjectValueComparer<DateRange>>();
        configurationBuilder.Properties<TimeRange>().HaveConversion<TimeRangeValueConverter, ValueObjectValueComparer<TimeRange>>();
        configurationBuilder.Properties<GeoCoordinate>().HaveConversion<GeoCoordinateValueConverter, ValueObjectValueComparer<GeoCoordinate>>();

        // Core Reference Value Objects
        configurationBuilder.Properties<PostalCode>().HaveConversion<PostalCodeValueConverter, ValueObjectValueComparer<PostalCode>>();
        configurationBuilder.Properties<IsoCountry>().HaveConversion<IsoCountryValueConverter, ValueObjectValueComparer<IsoCountry>>();

        // All Remaining 47 Core StringValueObject<TSelf> Reference Types (resolved via pre-bound CoreValueObjectFactories without reflection)
        RegisterCoreStringValueObject<Barcode>(configurationBuilder);
        RegisterCoreStringValueObject<BatchNumber>(configurationBuilder);
        RegisterCoreStringValueObject<Code>(configurationBuilder);
        RegisterCoreStringValueObject<Comment>(configurationBuilder);
        RegisterCoreStringValueObject<CompanyName>(configurationBuilder);
        RegisterCoreStringValueObject<ContentType>(configurationBuilder);
        RegisterCoreStringValueObject<Country>(configurationBuilder);
        RegisterCoreStringValueObject<CreatedBy>(configurationBuilder);
        RegisterCoreStringValueObject<CustomerCode>(configurationBuilder);
        RegisterCoreStringValueObject<DeletedBy>(configurationBuilder);
        RegisterCoreStringValueObject<DepartmentName>(configurationBuilder);
        RegisterCoreStringValueObject<Description>(configurationBuilder);
        RegisterCoreStringValueObject<DisplayName>(configurationBuilder);
        RegisterCoreStringValueObject<DocumentNumber>(configurationBuilder);
        RegisterCoreStringValueObject<EmployeeCode>(configurationBuilder);
        RegisterCoreStringValueObject<ExternalReference>(configurationBuilder);
        RegisterCoreStringValueObject<FileName>(configurationBuilder);
        RegisterCoreStringValueObject<FirstName>(configurationBuilder);
        RegisterCoreStringValueObject<HierarchyPath>(configurationBuilder);
        RegisterCoreStringValueObject<HmacSha256Hash>(configurationBuilder);
        RegisterCoreStringValueObject<LanguageCode>(configurationBuilder);
        RegisterCoreStringValueObject<LastName>(configurationBuilder);
        RegisterCoreStringValueObject<LicenseKey>(configurationBuilder);
        RegisterCoreStringValueObject<LocaleCode>(configurationBuilder);
        RegisterCoreStringValueObject<MessageBody>(configurationBuilder);
        RegisterCoreStringValueObject<MiddleName>(configurationBuilder);
        RegisterCoreStringValueObject<ModifiedBy>(configurationBuilder);
        RegisterCoreStringValueObject<Name>(configurationBuilder);
        RegisterCoreStringValueObject<NationalId>(configurationBuilder);
        RegisterCoreStringValueObject<Note>(configurationBuilder);
        RegisterCoreStringValueObject<OrderNumber>(configurationBuilder);
        RegisterCoreStringValueObject<PassportNumber>(configurationBuilder);
        RegisterCoreStringValueObject<PasswordHash>(configurationBuilder);
        RegisterCoreStringValueObject<PositionTitle>(configurationBuilder);
        RegisterCoreStringValueObject<ReceiptNumber>(configurationBuilder);
        RegisterCoreStringValueObject<ReferenceNumber>(configurationBuilder);
        RegisterCoreStringValueObject<SalesChannelCode>(configurationBuilder);
        RegisterCoreStringValueObject<SerialNumber>(configurationBuilder);
        RegisterCoreStringValueObject<SKU>(configurationBuilder);
        RegisterCoreStringValueObject<Subject>(configurationBuilder);
        RegisterCoreStringValueObject<SupplierCode>(configurationBuilder);
        RegisterCoreStringValueObject<SwiftBic>(configurationBuilder);
        RegisterCoreStringValueObject<TenantCode>(configurationBuilder);
        RegisterCoreStringValueObject<TimeZoneCode>(configurationBuilder);
        RegisterCoreStringValueObject<VehicleVin>(configurationBuilder);
        RegisterCoreStringValueObject<WarehouseCode>(configurationBuilder);
        RegisterCoreStringValueObject<WebsiteUrl>(configurationBuilder);

        return configurationBuilder;
    }

    private static void RegisterCoreStringValueObject<[System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(
        System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.All)] TVO>(
        ModelConfigurationBuilder configurationBuilder)
        where TVO : StringValueObject<TVO>
    {
        configurationBuilder.Properties<TVO>().HaveConversion<StringValueObjectValueConverter<TVO>, ValueObjectValueComparer<TVO>>();
    }
}
