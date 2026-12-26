// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Threading;
using Dapper;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Dapper;

/// <summary>
/// Provides methods for registering Dapper type handlers for Value Objects.
/// </summary>
public static class ValueObjectTypeHandler
{
    private static readonly Lock SyncRoot = new();

    private static readonly CountryCodeTypeHandler CountryCodeHandler = new();
    private static readonly MassWeightTypeHandler MassWeightHandler = new();
    private static readonly PhysicalDimensionsTypeHandler PhysicalDimensionsHandler = new();

    private static readonly StructValueObjectTypeHandler<Email, string> EmailHandler =
        new(static s => Email.Create(s), static v => v.Value, static v => v.IsInitialized);
    private static readonly StructValueObjectTypeHandler<PhoneNumber, string> PhoneNumberHandler =
        new(static s => PhoneNumber.Create(s), static v => v.Value, static v => v.IsInitialized);
    private static readonly StructValueObjectTypeHandler<CurrencyCode, string> CurrencyCodeHandler =
        new(static s => CurrencyCode.Create(s), static v => v.Value, static v => v.IsInitialized);
    private static readonly StructValueObjectTypeHandler<BusinessDate, DateOnly> BusinessDateHandler =
        new(static d => BusinessDate.Create(d), static v => v.Value, static v => v.IsInitialized);
    private static readonly StructValueObjectTypeHandler<Percentage, decimal> PercentageHandler =
        new(static d => Percentage.Create(d), static v => v.Value, static v => v.IsInitialized);
    private static readonly StructValueObjectTypeHandler<TaxRate, decimal> TaxRateHandler =
        new(static d => TaxRate.Create(d), static v => v.Value, static v => v.IsInitialized);
    private static readonly StructValueObjectTypeHandler<DiscountRate, decimal> DiscountRateHandler =
        new(static d => DiscountRate.Create(d), static v => v.Value, static v => v.IsInitialized);
    private static readonly StructValueObjectTypeHandler<Quantity, int> QuantityHandler =
        new(static i => Quantity.Create(i), static v => v.Value, static v => v.IsInitialized);
    private static readonly StructValueObjectTypeHandler<DecimalQuantity, decimal> DecimalQuantityHandler =
        new(static d => DecimalQuantity.Create(d), static v => v.Value, static v => v.IsInitialized);
    private static readonly StructValueObjectTypeHandler<DateRange, string> DateRangeHandler =
        new(ParseDateRange, static v => v.ToString(), static v => v.IsInitialized);
    private static readonly StructValueObjectTypeHandler<TimeRange, string> TimeRangeHandler =
        new(ParseTimeRange, static v => v.ToString(), static v => v.IsInitialized);
    private static readonly StructValueObjectTypeHandler<GeoCoordinate, string> GeoCoordinateHandler =
        new(ParseGeoCoordinate, FormatGeoCoordinate, static v => v.IsInitialized);

    private static readonly StringValueObjectTypeHandler<PostalCode> PostalCodeHandler = new(PostalCode.Create);
    private static readonly StringValueObjectTypeHandler<Country> CountryHandler = new(Country.Create);
    private static readonly StringValueObjectTypeHandler<LanguageCode> LanguageCodeHandler = new(LanguageCode.Create);
    private static readonly StringValueObjectTypeHandler<LocaleCode> LocaleCodeHandler = new(LocaleCode.Create);
    private static readonly StringValueObjectTypeHandler<TimeZoneCode> TimeZoneCodeHandler = new(TimeZoneCode.Create);
    private static readonly StringValueObjectTypeHandler<WebsiteUrl> WebsiteUrlHandler = new(WebsiteUrl.Create);
    private static readonly StringValueObjectTypeHandler<ContentType> ContentTypeHandler = new(ContentType.Create);
    private static readonly StringValueObjectTypeHandler<FileName> FileNameHandler = new(FileName.Create);
    private static readonly StringValueObjectTypeHandler<SwiftBic> SwiftBicHandler = new(SwiftBic.Create);
    private static readonly StringValueObjectTypeHandler<Barcode> BarcodeHandler = new(Barcode.Create);
    private static readonly StringValueObjectTypeHandler<VehicleVin> VehicleVinHandler = new(VehicleVin.Create);
    private static readonly StringValueObjectTypeHandler<HierarchyPath> HierarchyPathHandler = new(HierarchyPath.Create);
    private static readonly StringValueObjectTypeHandler<PasswordHash> PasswordHashHandler = new(PasswordHash.Create);
    private static readonly StringValueObjectTypeHandler<HmacSha256Hash> HmacSha256HashHandler = new(HmacSha256Hash.Create);
    private static readonly StringValueObjectTypeHandler<LicenseKey> LicenseKeyHandler = new(LicenseKey.Create);
    private static readonly StringValueObjectTypeHandler<NationalId> NationalIdHandler = new(NationalId.Create);
    private static readonly StringValueObjectTypeHandler<PassportNumber> PassportNumberHandler = new(PassportNumber.Create);
    private static readonly StringValueObjectTypeHandler<DocumentNumber> DocumentNumberHandler = new(DocumentNumber.Create);
    private static readonly StringValueObjectTypeHandler<Name> NameHandler = new(Name.Create);
    private static readonly StringValueObjectTypeHandler<FirstName> FirstNameHandler = new(FirstName.Create);
    private static readonly StringValueObjectTypeHandler<MiddleName> MiddleNameHandler = new(MiddleName.Create);
    private static readonly StringValueObjectTypeHandler<LastName> LastNameHandler = new(LastName.Create);
    private static readonly StringValueObjectTypeHandler<DisplayName> DisplayNameHandler = new(DisplayName.Create);
    private static readonly StringValueObjectTypeHandler<CompanyName> CompanyNameHandler = new(CompanyName.Create);
    private static readonly StringValueObjectTypeHandler<DepartmentName> DepartmentNameHandler = new(DepartmentName.Create);
    private static readonly StringValueObjectTypeHandler<PositionTitle> PositionTitleHandler = new(PositionTitle.Create);
    private static readonly StringValueObjectTypeHandler<Code> CodeHandler = new(Code.Create);
    private static readonly StringValueObjectTypeHandler<CustomerCode> CustomerCodeHandler = new(CustomerCode.Create);
    private static readonly StringValueObjectTypeHandler<SupplierCode> SupplierCodeHandler = new(SupplierCode.Create);
    private static readonly StringValueObjectTypeHandler<EmployeeCode> EmployeeCodeHandler = new(EmployeeCode.Create);
    private static readonly StringValueObjectTypeHandler<WarehouseCode> WarehouseCodeHandler = new(WarehouseCode.Create);
    private static readonly StringValueObjectTypeHandler<SalesChannelCode> SalesChannelCodeHandler = new(SalesChannelCode.Create);
    private static readonly StringValueObjectTypeHandler<TenantCode> TenantCodeHandler = new(TenantCode.Create);
    private static readonly StringValueObjectTypeHandler<SKU> SkuHandler = new(SKU.Create);
    private static readonly StringValueObjectTypeHandler<BatchNumber> BatchNumberHandler = new(BatchNumber.Create);
    private static readonly StringValueObjectTypeHandler<SerialNumber> SerialNumberHandler = new(SerialNumber.Create);
    private static readonly StringValueObjectTypeHandler<OrderNumber> OrderNumberHandler = new(OrderNumber.Create);
    private static readonly StringValueObjectTypeHandler<ReceiptNumber> ReceiptNumberHandler = new(ReceiptNumber.Create);
    private static readonly StringValueObjectTypeHandler<ReferenceNumber> ReferenceNumberHandler = new(ReferenceNumber.Create);
    private static readonly StringValueObjectTypeHandler<ExternalReference> ExternalReferenceHandler = new(ExternalReference.Create);
    private static readonly StringValueObjectTypeHandler<Subject> SubjectHandler = new(Subject.Create);
    private static readonly StringValueObjectTypeHandler<Comment> CommentHandler = new(Comment.Create);
    private static readonly StringValueObjectTypeHandler<Description> DescriptionHandler = new(Description.Create);
    private static readonly StringValueObjectTypeHandler<Note> NoteHandler = new(Note.Create);
    private static readonly StringValueObjectTypeHandler<MessageBody> MessageBodyHandler = new(MessageBody.Create);
    private static readonly StringValueObjectTypeHandler<CreatedBy> CreatedByHandler = new(CreatedBy.Create);
    private static readonly StringValueObjectTypeHandler<ModifiedBy> ModifiedByHandler = new(ModifiedBy.Create);
    private static readonly StringValueObjectTypeHandler<DeletedBy> DeletedByHandler = new(DeletedBy.Create);

    /// <summary>
    /// Registers a Dapper type handler for a <see cref="SingleValueObject{TSelf, TValue}"/> type.
    /// </summary>
    /// <typeparam name="TVO">The Value Object type.</typeparam>
    /// <typeparam name="TPrimitive">The underlying primitive type.</typeparam>
    /// <param name="factory">The factory method to create instances of the Value Object.</param>
    /// <exception cref="ArgumentNullException"><paramref name="factory"/> is <see langword="null"/>.</exception>
    public static void Register<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TVO, TPrimitive>(Func<TPrimitive, Result<TVO>> factory)
        where TVO : SingleValueObject<TVO, TPrimitive>
        where TPrimitive : notnull
    {
        SqlMapper.AddTypeHandler(new SingleValueObjectTypeHandler<TVO, TPrimitive>(factory));
    }

    /// <summary>
    /// Registers a Dapper type handler for a <see cref="StringValueObject{TSelf}"/> type.
    /// </summary>
    /// <typeparam name="TVO">The string-backed Value Object type.</typeparam>
    /// <param name="factory">The factory method to create instances of the Value Object.</param>
    /// <exception cref="ArgumentNullException"><paramref name="factory"/> is <see langword="null"/>.</exception>
    public static void RegisterString<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TVO>(Func<string, Result<TVO>> factory)
        where TVO : StringValueObject<TVO>
    {
        SqlMapper.AddTypeHandler(new StringValueObjectTypeHandler<TVO>(factory));
    }

    /// <summary>
    /// Registers a Dapper type handler for a struct-based Value Object type.
    /// </summary>
    /// <typeparam name="TVO">The struct Value Object type.</typeparam>
    /// <typeparam name="TPrimitive">The underlying primitive type.</typeparam>
    /// <param name="factory">The factory method to create instances of the Value Object.</param>
    /// <param name="valueSelector">The delegate extracting the primitive value from the Value Object struct.</param>
    /// <exception cref="ArgumentNullException"><paramref name="factory"/> or <paramref name="valueSelector"/> is <see langword="null"/>.</exception>
    public static void RegisterStruct<TVO, TPrimitive>(Func<TPrimitive, Result<TVO>> factory, Func<TVO, TPrimitive> valueSelector)
        where TVO : struct, IValueObject
        where TPrimitive : notnull
    {
        SqlMapper.AddTypeHandler(new StructValueObjectTypeHandler<TVO, TPrimitive>(factory, valueSelector));
    }

    /// <summary>
    /// Registers a Dapper type handler for a struct-based Value Object type with an explicit initialization guard predicate.
    /// </summary>
    /// <typeparam name="TVO">The struct Value Object type.</typeparam>
    /// <typeparam name="TPrimitive">The underlying primitive type.</typeparam>
    /// <param name="factory">The factory method to create instances of the Value Object.</param>
    /// <param name="valueSelector">The delegate extracting the primitive value from the Value Object struct.</param>
    /// <param name="isInitializedPredicate">An optional predicate returning <see langword="true"/> when the struct instance is initialized.</param>
    /// <exception cref="ArgumentNullException"><paramref name="factory"/> or <paramref name="valueSelector"/> is <see langword="null"/>.</exception>
    public static void RegisterStruct<TVO, TPrimitive>(
        Func<TPrimitive, Result<TVO>> factory,
        Func<TVO, TPrimitive> valueSelector,
        Func<TVO, bool>? isInitializedPredicate)
        where TVO : struct, IValueObject
        where TPrimitive : notnull
    {
        SqlMapper.AddTypeHandler(new StructValueObjectTypeHandler<TVO, TPrimitive>(factory, valueSelector, isInitializedPredicate));
    }

    /// <summary>
    /// Registers Dapper type handlers idempotently for all Core scalar, struct, and physical Value Objects.
    /// </summary>
    public static void RegisterCoreHandlers()
    {
        lock (SyncRoot)
        {
            SqlMapper.AddTypeHandler(CountryCodeHandler);
            SqlMapper.AddTypeHandler(MassWeightHandler);
            SqlMapper.AddTypeHandler(PhysicalDimensionsHandler);

            SqlMapper.AddTypeHandler(EmailHandler);
            SqlMapper.AddTypeHandler(PhoneNumberHandler);
            SqlMapper.AddTypeHandler(CurrencyCodeHandler);
            SqlMapper.AddTypeHandler(BusinessDateHandler);
            SqlMapper.AddTypeHandler(PercentageHandler);
            SqlMapper.AddTypeHandler(TaxRateHandler);
            SqlMapper.AddTypeHandler(DiscountRateHandler);
            SqlMapper.AddTypeHandler(QuantityHandler);
            SqlMapper.AddTypeHandler(DecimalQuantityHandler);
            SqlMapper.AddTypeHandler(DateRangeHandler);
            SqlMapper.AddTypeHandler(TimeRangeHandler);
            SqlMapper.AddTypeHandler(GeoCoordinateHandler);

            SqlMapper.AddTypeHandler(PostalCodeHandler);
            SqlMapper.AddTypeHandler(CountryHandler);
            SqlMapper.AddTypeHandler(LanguageCodeHandler);
            SqlMapper.AddTypeHandler(LocaleCodeHandler);
            SqlMapper.AddTypeHandler(TimeZoneCodeHandler);
            SqlMapper.AddTypeHandler(WebsiteUrlHandler);
            SqlMapper.AddTypeHandler(ContentTypeHandler);
            SqlMapper.AddTypeHandler(FileNameHandler);
            SqlMapper.AddTypeHandler(SwiftBicHandler);
            SqlMapper.AddTypeHandler(BarcodeHandler);
            SqlMapper.AddTypeHandler(VehicleVinHandler);
            SqlMapper.AddTypeHandler(HierarchyPathHandler);
            SqlMapper.AddTypeHandler(PasswordHashHandler);
            SqlMapper.AddTypeHandler(HmacSha256HashHandler);
            SqlMapper.AddTypeHandler(LicenseKeyHandler);
            SqlMapper.AddTypeHandler(NationalIdHandler);
            SqlMapper.AddTypeHandler(PassportNumberHandler);
            SqlMapper.AddTypeHandler(DocumentNumberHandler);
            SqlMapper.AddTypeHandler(NameHandler);
            SqlMapper.AddTypeHandler(FirstNameHandler);
            SqlMapper.AddTypeHandler(MiddleNameHandler);
            SqlMapper.AddTypeHandler(LastNameHandler);
            SqlMapper.AddTypeHandler(DisplayNameHandler);
            SqlMapper.AddTypeHandler(CompanyNameHandler);
            SqlMapper.AddTypeHandler(DepartmentNameHandler);
            SqlMapper.AddTypeHandler(PositionTitleHandler);
            SqlMapper.AddTypeHandler(CodeHandler);
            SqlMapper.AddTypeHandler(CustomerCodeHandler);
            SqlMapper.AddTypeHandler(SupplierCodeHandler);
            SqlMapper.AddTypeHandler(EmployeeCodeHandler);
            SqlMapper.AddTypeHandler(WarehouseCodeHandler);
            SqlMapper.AddTypeHandler(SalesChannelCodeHandler);
            SqlMapper.AddTypeHandler(TenantCodeHandler);
            SqlMapper.AddTypeHandler(SkuHandler);
            SqlMapper.AddTypeHandler(BatchNumberHandler);
            SqlMapper.AddTypeHandler(SerialNumberHandler);
            SqlMapper.AddTypeHandler(OrderNumberHandler);
            SqlMapper.AddTypeHandler(ReceiptNumberHandler);
            SqlMapper.AddTypeHandler(ReferenceNumberHandler);
            SqlMapper.AddTypeHandler(ExternalReferenceHandler);
            SqlMapper.AddTypeHandler(SubjectHandler);
            SqlMapper.AddTypeHandler(CommentHandler);
            SqlMapper.AddTypeHandler(DescriptionHandler);
            SqlMapper.AddTypeHandler(NoteHandler);
            SqlMapper.AddTypeHandler(MessageBodyHandler);
            SqlMapper.AddTypeHandler(CreatedByHandler);
            SqlMapper.AddTypeHandler(ModifiedByHandler);
            SqlMapper.AddTypeHandler(DeletedByHandler);
        }
    }

    private static Result<DateRange> ParseDateRange(string raw) =>
        DateRange.TryParse(raw, CultureInfo.InvariantCulture, out DateRange parsed)
            ? Result<DateRange>.Success(parsed)
            : Result<DateRange>.Failure(Error.Validation("DateRange.InvalidFormat", $"Invalid DateRange '{raw}'."));

    private static Result<TimeRange> ParseTimeRange(string raw) =>
        TimeRange.TryParse(raw, CultureInfo.InvariantCulture, out TimeRange parsed)
            ? Result<TimeRange>.Success(parsed)
            : Result<TimeRange>.Failure(Error.Validation("TimeRange.InvalidFormat", $"Invalid TimeRange '{raw}'."));

    private static Result<GeoCoordinate> ParseGeoCoordinate(string raw) =>
        GeoCoordinate.TryParse(raw, CultureInfo.InvariantCulture, out GeoCoordinate parsed)
            ? Result<GeoCoordinate>.Success(parsed)
            : Result<GeoCoordinate>.Failure(Error.Validation("GeoCoordinate.InvalidFormat", $"Invalid GeoCoordinate '{raw}'."));

    private static string FormatGeoCoordinate(GeoCoordinate coordinate) =>
        string.Concat(
            coordinate.Latitude.ToString("G17", CultureInfo.InvariantCulture),
            ", ",
            coordinate.Longitude.ToString("G17", CultureInfo.InvariantCulture));
}
