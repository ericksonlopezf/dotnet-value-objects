// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.EntityFrameworkCore;

internal static class CoreValueObjectFactories
{
    private static readonly Dictionary<Type, Delegate> StringFactories = CreateStringFactories();

    internal static Func<string, TVO>? TryGetStringFactory<TVO>() =>
        StringFactories.TryGetValue(typeof(TVO), out Delegate? factory)
            ? (Func<string, TVO>)factory
            : null;

    internal static TVO Hydrate<TVO, TPrimitive>(TPrimitive raw, Func<TPrimitive, Result<TVO>> factory)
    {
        Result<TVO> result = factory(raw);
        if (result.IsSuccess)
        {
            return result.Value;
        }

        bool isSensitive = Attribute.IsDefined(typeof(TVO), typeof(SensitiveDataAttribute), inherit: true);
        string safeRaw = isSensitive ? "[REDACTED]" : $"{raw}";
        throw new InvalidOperationException($"Cannot convert '{safeRaw}' to '{typeof(TVO).Name}': {result.Error.Description}");
    }

    internal static TPrimitive EnsureInitialized<TVO, TPrimitive>(TVO value, bool isInitialized, TPrimitive rawValue)
        where TVO : struct
    {
        if (!isInitialized)
        {
            throw new InvalidOperationException($"Cannot persist an uninitialized '{typeof(TVO).Name}' struct Value Object.");
        }

        return rawValue;
    }

    private static Func<string, TVO> Bind<TVO>(Func<string, Result<TVO>> factory) =>
        raw => Hydrate(raw, factory);

    private static Dictionary<Type, Delegate> CreateStringFactories() => new(48)
    {
        [typeof(Barcode)] = Bind<Barcode>(Barcode.Create),
        [typeof(BatchNumber)] = Bind<BatchNumber>(BatchNumber.Create),
        [typeof(Code)] = Bind<Code>(Code.Create),
        [typeof(Comment)] = Bind<Comment>(Comment.Create),
        [typeof(CompanyName)] = Bind<CompanyName>(CompanyName.Create),
        [typeof(ContentType)] = Bind<ContentType>(ContentType.Create),
        [typeof(Country)] = Bind<Country>(Country.Create),
        [typeof(CreatedBy)] = Bind<CreatedBy>(CreatedBy.Create),
        [typeof(CustomerCode)] = Bind<CustomerCode>(CustomerCode.Create),
        [typeof(DeletedBy)] = Bind<DeletedBy>(DeletedBy.Create),
        [typeof(DepartmentName)] = Bind<DepartmentName>(DepartmentName.Create),
        [typeof(Description)] = Bind<Description>(Description.Create),
        [typeof(DisplayName)] = Bind<DisplayName>(DisplayName.Create),
        [typeof(DocumentNumber)] = Bind<DocumentNumber>(DocumentNumber.Create),
        [typeof(EmployeeCode)] = Bind<EmployeeCode>(EmployeeCode.Create),
        [typeof(ExternalReference)] = Bind<ExternalReference>(ExternalReference.Create),
        [typeof(FileName)] = Bind<FileName>(FileName.Create),
        [typeof(FirstName)] = Bind<FirstName>(FirstName.Create),
        [typeof(HierarchyPath)] = Bind<HierarchyPath>(HierarchyPath.Create),
        [typeof(HmacSha256Hash)] = Bind<HmacSha256Hash>(HmacSha256Hash.Create),
        [typeof(LanguageCode)] = Bind<LanguageCode>(LanguageCode.Create),
        [typeof(LastName)] = Bind<LastName>(LastName.Create),
        [typeof(LicenseKey)] = Bind<LicenseKey>(LicenseKey.Create),
        [typeof(LocaleCode)] = Bind<LocaleCode>(LocaleCode.Create),
        [typeof(MessageBody)] = Bind<MessageBody>(MessageBody.Create),
        [typeof(MiddleName)] = Bind<MiddleName>(MiddleName.Create),
        [typeof(ModifiedBy)] = Bind<ModifiedBy>(ModifiedBy.Create),
        [typeof(Name)] = Bind<Name>(Name.Create),
        [typeof(NationalId)] = Bind<NationalId>(NationalId.Create),
        [typeof(Note)] = Bind<Note>(Note.Create),
        [typeof(OrderNumber)] = Bind<OrderNumber>(OrderNumber.Create),
        [typeof(PassportNumber)] = Bind<PassportNumber>(PassportNumber.Create),
        [typeof(PasswordHash)] = Bind<PasswordHash>(PasswordHash.Create),
        [typeof(PositionTitle)] = Bind<PositionTitle>(PositionTitle.Create),
        [typeof(PostalCode)] = Bind<PostalCode>(PostalCode.Create),
        [typeof(ReceiptNumber)] = Bind<ReceiptNumber>(ReceiptNumber.Create),
        [typeof(ReferenceNumber)] = Bind<ReferenceNumber>(ReferenceNumber.Create),
        [typeof(SalesChannelCode)] = Bind<SalesChannelCode>(SalesChannelCode.Create),
        [typeof(SerialNumber)] = Bind<SerialNumber>(SerialNumber.Create),
        [typeof(SKU)] = Bind<SKU>(SKU.Create),
        [typeof(Subject)] = Bind<Subject>(Subject.Create),
        [typeof(SupplierCode)] = Bind<SupplierCode>(SupplierCode.Create),
        [typeof(SwiftBic)] = Bind<SwiftBic>(SwiftBic.Create),
        [typeof(TenantCode)] = Bind<TenantCode>(TenantCode.Create),
        [typeof(TimeZoneCode)] = Bind<TimeZoneCode>(TimeZoneCode.Create),
        [typeof(VehicleVin)] = Bind<VehicleVin>(VehicleVin.Create),
        [typeof(WarehouseCode)] = Bind<WarehouseCode>(WarehouseCode.Create),
        [typeof(WebsiteUrl)] = Bind<WebsiteUrl>(WebsiteUrl.Create),
    };
}
