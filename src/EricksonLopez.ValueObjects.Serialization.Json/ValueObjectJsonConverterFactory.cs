// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects.Commercial;
using EricksonLopez.ValueObjects.Formatting;

namespace EricksonLopez.ValueObjects.Serialization.Json;

/// <summary>
/// Resolves and instantiates System.Text.Json converters for all Value Objects in the EricksonLopez ecosystem.
/// </summary>
/// <remarks>
/// All built-in core Value Object converters and types registered explicitly via
/// <see cref="RegisterConverter{T}"/>, <see cref="RegisterSingleValueConverter{TSelf, TValue}"/>, or
/// <see cref="RegisterParsableConverter{T}"/> execute without runtime reflection and are Native AOT safe.
/// Non-pre-registered custom Value Objects fall back to dynamic <c>Type.MakeGenericType</c> and reflection inside
/// <see cref="CreateConverter"/>, which is classified as Partial AOT (<c>EX-AOT-PARTIAL</c>) and requires explicit
/// startup registration under <c>PublishAot=true</c>.
/// </remarks>
public sealed class ValueObjectJsonConverterFactory : JsonConverterFactory
{
    private static readonly Dictionary<Type, JsonConverter> BuiltInConverters = CreateBuiltInConverters();
    private static readonly ConcurrentDictionary<Type, JsonConverter> Cache = new();

    /// <summary>
    /// Determines whether the specified type can be converted by this factory.
    /// </summary>
    /// <param name="typeToConvert">The type to inspect.</param>
    /// <returns><see langword="true"/> if a converter can be resolved or constructed for <paramref name="typeToConvert"/>; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="typeToConvert"/> is <see langword="null"/>.</exception>
    public override bool CanConvert(Type typeToConvert)
    {
        ArgumentNullException.ThrowIfNull(typeToConvert, nameof(typeToConvert));

        if (Cache.ContainsKey(typeToConvert) || BuiltInConverters.ContainsKey(typeToConvert))
        {
            return true;
        }

        if (typeToConvert.IsGenericType && typeToConvert.GetGenericTypeDefinition() == typeof(Range<>))
        {
            return true;
        }

        if (FindGenericBase(typeToConvert, "SingleValueObject`2") is not null)
        {
            return true;
        }

        if (IsParsableType(typeToConvert))
        {
            return true;
        }

        if (HasStaticCreateMethod(typeToConvert))
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Explicitly registers a pre-instantiated <see cref="JsonConverter{T}"/> to guarantee Native AOT and Trimming compatibility without runtime reflection.
    /// </summary>
    /// <typeparam name="T">The type to convert.</typeparam>
    /// <param name="converter">The converter instance to register.</param>
    /// <exception cref="ArgumentNullException"><paramref name="converter"/> is <see langword="null"/>.</exception>
    public static void RegisterConverter<T>(JsonConverter<T> converter)
    {
        ArgumentNullException.ThrowIfNull(converter, nameof(converter));
        Cache[typeof(T)] = converter;
    }

    /// <summary>
    /// Pre-registers a reflection-free, Native AOT-safe converter for a <see cref="SingleValueObject{TSelf, TValue}"/> type.
    /// </summary>
    /// <typeparam name="TSelf">The concrete Value Object type.</typeparam>
    /// <typeparam name="TValue">The underlying primitive value type.</typeparam>
    /// <param name="factory">The domain factory delegate used to validate and instantiate <typeparamref name="TSelf"/>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="factory"/> is <see langword="null"/>.</exception>
    public static void RegisterSingleValueConverter<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TSelf, TValue>(Func<TValue, Result<TSelf>> factory)
        where TSelf : SingleValueObject<TSelf, TValue>
        where TValue : notnull
    {
        ArgumentNullException.ThrowIfNull(factory, nameof(factory));
        Cache[typeof(TSelf)] = new CoreSingleValueObjectJsonConverter<TSelf, TValue>(factory);
    }

    /// <summary>
    /// Pre-registers a reflection-free, Native AOT-safe converter for an <see cref="IParsable{TSelf}"/> Value Object
    /// without invoking <c>MakeGenericType</c> at runtime.
    /// </summary>
    /// <typeparam name="T">The parsable Value Object type.</typeparam>
    /// <param name="formatValue">An optional raw value extractor (recommended for <see cref="SensitiveDataAttribute"/> types so masked <c>ToString()</c> output is never serialized).</param>
    /// <param name="isInitialized">An optional predicate returning <see langword="true"/> when a struct instance is initialized.</param>
    public static void RegisterParsableConverter<T>(
        Func<T, string>? formatValue = null,
        Func<T, bool>? isInitialized = null)
        where T : IParsable<T>
    {
        Cache[typeof(T)] = new AotParsableJsonConverter<T>(formatValue, isInitialized);
    }

    internal static void ClearCache() => Cache.Clear();

    /// <summary>
    /// Creates or retrieves a cached <see cref="JsonConverter"/> for the specified Value Object type.
    /// </summary>
    /// <remarks>
    /// Pre-registered built-in converters and types registered via <see cref="RegisterConverter{T}"/>,
    /// <see cref="RegisterSingleValueConverter{TSelf, TValue}"/>, or <see cref="RegisterParsableConverter{T}"/>
    /// return without reflection. Un-registered custom Value Object types invoke dynamic <c>Type.MakeGenericType</c>
    /// and reflection, which is not trim/AOT-safe unless explicitly pre-registered.
    /// </remarks>
    /// <param name="typeToConvert">The Value Object type to convert.</param>
    /// <param name="options">The serializer options in use.</param>
    /// <returns>A <see cref="JsonConverter"/> for <paramref name="typeToConvert"/>, or <see langword="null"/> if the type is not supported.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="typeToConvert"/> is <see langword="null"/>.</exception>
    [UnconditionalSuppressMessage("Trimming", "IL2055", Justification = "Core Value Objects resolve from static pre-registered converters; dynamic fallback is used only for non-pre-registered types.")]
    [UnconditionalSuppressMessage("Trimming", "IL2071", Justification = "Core Value Objects resolve from static pre-registered converters; dynamic fallback is used only for non-pre-registered types.")]
    [UnconditionalSuppressMessage("Trimming", "IL2087", Justification = "Core Value Objects resolve from static pre-registered converters; dynamic fallback is used only for non-pre-registered types.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Core Value Objects resolve from static pre-registered converters without MakeGenericType.")]
    public override JsonConverter? CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(typeToConvert, nameof(typeToConvert));

        if (Cache.TryGetValue(typeToConvert, out JsonConverter? cached))
        {
            return cached;
        }

        if (BuiltInConverters.TryGetValue(typeToConvert, out JsonConverter? builtIn))
        {
            Cache.TryAdd(typeToConvert, builtIn);
            return builtIn;
        }

        if (typeToConvert.IsGenericType && typeToConvert.GetGenericTypeDefinition() == typeof(Range<>))
        {
            Type valueType = typeToConvert.GetGenericArguments()[0];
            Type converterType = typeof(RangeJsonConverter<>).MakeGenericType(valueType);
            var rangeConverter = (JsonConverter)Activator.CreateInstance(converterType)!;
            Cache.TryAdd(typeToConvert, rangeConverter);
            return rangeConverter;
        }

        Type? svoBase = FindGenericBase(typeToConvert, "SingleValueObject`2");
        if (svoBase is not null)
        {
            Type tValue = svoBase.GetGenericArguments()[1];
            Type converterType = typeof(ReflectionSingleValueObjectJsonConverter<,>).MakeGenericType(typeToConvert, tValue);
            var converter = (JsonConverter)Activator.CreateInstance(converterType)!;
            Cache.TryAdd(typeToConvert, converter);
            return converter;
        }

        if (IsParsableType(typeToConvert))
        {
            Type converterType = typeof(ParsableJsonConverter<>).MakeGenericType(typeToConvert);
            var converter = (JsonConverter)Activator.CreateInstance(converterType)!;
            Cache.TryAdd(typeToConvert, converter);
            return converter;
        }

        if (HasStaticCreateMethod(typeToConvert))
        {
            Type converterType = typeof(CompositeValueObjectJsonConverter<>).MakeGenericType(typeToConvert);
            var converter = (JsonConverter)Activator.CreateInstance(converterType)!;
            Cache.TryAdd(typeToConvert, converter);
            return converter;
        }

        return null;
    }

    private static Dictionary<Type, JsonConverter> CreateBuiltInConverters()
    {
        var map = new Dictionary<Type, JsonConverter>(96)
        {
            // Dedicated & Composite Core Value Objects
            [typeof(Money)] = new MoneyJsonConverter(),
            [typeof(ExchangeRate)] = new ExchangeRateJsonConverter(),
            [typeof(Address)] = new AddressJsonConverter(),
            [typeof(FullName)] = new FullNameJsonConverter(),
            [typeof(PhysicalDimensions)] = new PhysicalDimensionsJsonConverter(),
            [typeof(IsoCountry)] = new IsoCountryJsonConverter(),
            [typeof(ContactInfo)] = new ContactInfoJsonConverter(),
            [typeof(ProductDimensions)] = new ProductDimensionsJsonConverter(),
            [typeof(TripleMoney)] = new TripleMoneyJsonConverter(),
            [typeof(UnitConversionFactor)] = new UnitConversionFactorJsonConverter(),
            [typeof(CurrencyLiteralProfile)] = new CurrencyLiteralProfileJsonConverter(),
            [typeof(StandardPaymentTerm)] = new StandardPaymentTermJsonConverter(),
            [typeof(DateDrivenPaymentTerm)] = new DateDrivenPaymentTermJsonConverter(),
            [typeof(PaymentTermSchedule)] = new PaymentTermScheduleJsonConverter(),

            // Core Scalar, Temporal & Spatial Struct Value Objects (1:1 identical across netstandard2.0 & net8.0+)
            [typeof(CurrencyCode)] = new CurrencyCodeJsonConverter(),
            [typeof(Email)] = new CoreStringStructJsonConverter<Email>(static v => v.IsInitialized, static v => v.Value, static s => Email.Create(s)),
            [typeof(PhoneNumber)] = new CoreStringStructJsonConverter<PhoneNumber>(static v => v.IsInitialized, static v => v.Value, static s => PhoneNumber.Create(s)),
            [typeof(CountryCode)] = new CoreStringStructJsonConverter<CountryCode>(static v => v.IsInitialized, static v => v.Value, static s => CountryCode.Create(s)),
            [typeof(MassWeight)] = new CoreStringStructJsonConverter<MassWeight>(static v => v.IsInitialized, JsonReaderHelper.FormatMassWeight, ParseMassWeight),
            [typeof(BusinessDate)] = new CoreStringStructJsonConverter<BusinessDate>(static v => v.IsInitialized, static v => v.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), ParseBusinessDate),
            [typeof(DateRange)] = new DateRangeJsonConverter(),
            [typeof(TimeRange)] = new TimeRangeJsonConverter(),
            [typeof(GeoCoordinate)] = new GeoCoordinateJsonConverter(),
            [typeof(Quantity)] = new CoreInt32StructJsonConverter<Quantity>(static v => v.IsInitialized, static v => v.Value, Quantity.Create, ParseQuantity),
            [typeof(DecimalQuantity)] = new CoreDecimalStructJsonConverter<DecimalQuantity>(static v => v.IsInitialized, static v => v.Value, static d => DecimalQuantity.Create(d), ParseDecimalQuantity),
            [typeof(Percentage)] = new CoreDecimalStructJsonConverter<Percentage>(static v => v.IsInitialized, static v => v.Value, Percentage.Create, ParsePercentage),
            [typeof(TaxRate)] = new CoreDecimalStructJsonConverter<TaxRate>(static v => v.IsInitialized, static v => v.Value, TaxRate.Create, ParseTaxRate),
            [typeof(DiscountRate)] = new CoreDecimalStructJsonConverter<DiscountRate>(static v => v.IsInitialized, static v => v.Value, DiscountRate.Create, ParseDiscountRate),

            // Pre-instantiated closed Range<T> Value Objects (AOT-safe without MakeGenericType)
            [typeof(Range<int>)] = new RangeJsonConverter<int>(),
            [typeof(Range<long>)] = new RangeJsonConverter<long>(),
            [typeof(Range<short>)] = new RangeJsonConverter<short>(),
            [typeof(Range<byte>)] = new RangeJsonConverter<byte>(),
            [typeof(Range<decimal>)] = new RangeJsonConverter<decimal>(),
            [typeof(Range<double>)] = new RangeJsonConverter<double>(),
            [typeof(Range<float>)] = new RangeJsonConverter<float>(),
            [typeof(Range<DateTime>)] = new RangeJsonConverter<DateTime>(),
            [typeof(Range<DateTimeOffset>)] = new RangeJsonConverter<DateTimeOffset>(),
            [typeof(Range<TimeSpan>)] = new RangeJsonConverter<TimeSpan>(),
            [typeof(Range<Guid>)] = new RangeJsonConverter<Guid>(),
            [typeof(Range<DateOnly>)] = new RangeJsonConverter<DateOnly>(),
            [typeof(Range<TimeOnly>)] = new RangeJsonConverter<TimeOnly>(),
            [typeof(Range<BusinessDate>)] = new RangeJsonConverter<BusinessDate>(),
            [typeof(Range<Quantity>)] = new RangeJsonConverter<Quantity>(),
            [typeof(Range<DecimalQuantity>)] = new RangeJsonConverter<DecimalQuantity>(),
            [typeof(Range<Percentage>)] = new RangeJsonConverter<Percentage>(),
            [typeof(Range<TaxRate>)] = new RangeJsonConverter<TaxRate>(),
            [typeof(Range<DiscountRate>)] = new RangeJsonConverter<DiscountRate>(),
            [typeof(Range<MassWeight>)] = new RangeJsonConverter<MassWeight>(),

            // All 48 Core StringValueObject<TSelf> classes (pre-bound delegates, serializing .Value directly)
            [typeof(Barcode)] = new CoreSingleValueObjectJsonConverter<Barcode, string>(Barcode.Create),
            [typeof(BatchNumber)] = new CoreSingleValueObjectJsonConverter<BatchNumber, string>(BatchNumber.Create),
            [typeof(Code)] = new CoreSingleValueObjectJsonConverter<Code, string>(Code.Create),
            [typeof(Comment)] = new CoreSingleValueObjectJsonConverter<Comment, string>(Comment.Create),
            [typeof(CompanyName)] = new CoreSingleValueObjectJsonConverter<CompanyName, string>(CompanyName.Create),
            [typeof(ContentType)] = new CoreSingleValueObjectJsonConverter<ContentType, string>(ContentType.Create),
            [typeof(Country)] = new CoreSingleValueObjectJsonConverter<Country, string>(Country.Create),
            [typeof(CreatedBy)] = new CoreSingleValueObjectJsonConverter<CreatedBy, string>(CreatedBy.Create),
            [typeof(CustomerCode)] = new CoreSingleValueObjectJsonConverter<CustomerCode, string>(CustomerCode.Create),
            [typeof(DeletedBy)] = new CoreSingleValueObjectJsonConverter<DeletedBy, string>(DeletedBy.Create),
            [typeof(DepartmentName)] = new CoreSingleValueObjectJsonConverter<DepartmentName, string>(DepartmentName.Create),
            [typeof(Description)] = new CoreSingleValueObjectJsonConverter<Description, string>(Description.Create),
            [typeof(DisplayName)] = new CoreSingleValueObjectJsonConverter<DisplayName, string>(DisplayName.Create),
            [typeof(DocumentNumber)] = new CoreSingleValueObjectJsonConverter<DocumentNumber, string>(DocumentNumber.Create),
            [typeof(EmployeeCode)] = new CoreSingleValueObjectJsonConverter<EmployeeCode, string>(EmployeeCode.Create),
            [typeof(ExternalReference)] = new CoreSingleValueObjectJsonConverter<ExternalReference, string>(ExternalReference.Create),
            [typeof(FileName)] = new CoreSingleValueObjectJsonConverter<FileName, string>(FileName.Create),
            [typeof(FirstName)] = new CoreSingleValueObjectJsonConverter<FirstName, string>(FirstName.Create),
            [typeof(HierarchyPath)] = new CoreSingleValueObjectJsonConverter<HierarchyPath, string>(HierarchyPath.Create),
            [typeof(HmacSha256Hash)] = new CoreSingleValueObjectJsonConverter<HmacSha256Hash, string>(HmacSha256Hash.Create),
            [typeof(LanguageCode)] = new CoreSingleValueObjectJsonConverter<LanguageCode, string>(LanguageCode.Create),
            [typeof(LastName)] = new CoreSingleValueObjectJsonConverter<LastName, string>(LastName.Create),
            [typeof(LicenseKey)] = new CoreSingleValueObjectJsonConverter<LicenseKey, string>(LicenseKey.Create),
            [typeof(LocaleCode)] = new CoreSingleValueObjectJsonConverter<LocaleCode, string>(LocaleCode.Create),
            [typeof(MessageBody)] = new CoreSingleValueObjectJsonConverter<MessageBody, string>(MessageBody.Create),
            [typeof(MiddleName)] = new CoreSingleValueObjectJsonConverter<MiddleName, string>(MiddleName.Create),
            [typeof(ModifiedBy)] = new CoreSingleValueObjectJsonConverter<ModifiedBy, string>(ModifiedBy.Create),
            [typeof(Name)] = new CoreSingleValueObjectJsonConverter<Name, string>(Name.Create),
            [typeof(NationalId)] = new CoreSingleValueObjectJsonConverter<NationalId, string>(NationalId.Create),
            [typeof(Note)] = new CoreSingleValueObjectJsonConverter<Note, string>(Note.Create),
            [typeof(OrderNumber)] = new CoreSingleValueObjectJsonConverter<OrderNumber, string>(OrderNumber.Create),
            [typeof(PassportNumber)] = new CoreSingleValueObjectJsonConverter<PassportNumber, string>(PassportNumber.Create),
            [typeof(PasswordHash)] = new CoreSingleValueObjectJsonConverter<PasswordHash, string>(PasswordHash.Create),
            [typeof(PositionTitle)] = new CoreSingleValueObjectJsonConverter<PositionTitle, string>(PositionTitle.Create),
            [typeof(PostalCode)] = new CoreSingleValueObjectJsonConverter<PostalCode, string>(PostalCode.Create),
            [typeof(ReceiptNumber)] = new CoreSingleValueObjectJsonConverter<ReceiptNumber, string>(ReceiptNumber.Create),
            [typeof(ReferenceNumber)] = new CoreSingleValueObjectJsonConverter<ReferenceNumber, string>(ReferenceNumber.Create),
            [typeof(SalesChannelCode)] = new CoreSingleValueObjectJsonConverter<SalesChannelCode, string>(SalesChannelCode.Create),
            [typeof(SerialNumber)] = new CoreSingleValueObjectJsonConverter<SerialNumber, string>(SerialNumber.Create),
            [typeof(SKU)] = new CoreSingleValueObjectJsonConverter<SKU, string>(SKU.Create),
            [typeof(Subject)] = new CoreSingleValueObjectJsonConverter<Subject, string>(Subject.Create),
            [typeof(SupplierCode)] = new CoreSingleValueObjectJsonConverter<SupplierCode, string>(SupplierCode.Create),
            [typeof(SwiftBic)] = new CoreSingleValueObjectJsonConverter<SwiftBic, string>(SwiftBic.Create),
            [typeof(TenantCode)] = new CoreSingleValueObjectJsonConverter<TenantCode, string>(TenantCode.Create),
            [typeof(TimeZoneCode)] = new CoreSingleValueObjectJsonConverter<TimeZoneCode, string>(TimeZoneCode.Create),
            [typeof(VehicleVin)] = new CoreSingleValueObjectJsonConverter<VehicleVin, string>(VehicleVin.Create),
            [typeof(WarehouseCode)] = new CoreSingleValueObjectJsonConverter<WarehouseCode, string>(WarehouseCode.Create),
            [typeof(WebsiteUrl)] = new CoreSingleValueObjectJsonConverter<WebsiteUrl, string>(WebsiteUrl.Create),
        };

        return map;
    }

    private static Result<MassWeight> ParseMassWeight(string raw) =>
        MassWeight.TryParse(raw, CultureInfo.InvariantCulture, out MassWeight parsed)
            ? Result<MassWeight>.Success(parsed)
            : Result<MassWeight>.Failure(Error.Validation("MassWeight.InvalidFormat", $"Cannot parse '{raw}' as MassWeight."));

    private static Result<BusinessDate> ParseBusinessDate(string raw) =>
        BusinessDate.TryParse(raw, CultureInfo.InvariantCulture, out BusinessDate parsed)
            ? Result<BusinessDate>.Success(parsed)
            : Result<BusinessDate>.Failure(Error.Validation("BusinessDate.InvalidFormat", $"Cannot parse '{raw}' as BusinessDate."));

    private static Result<Quantity> ParseQuantity(string raw) =>
        Quantity.TryParse(raw, CultureInfo.InvariantCulture, out Quantity parsed)
            ? Result<Quantity>.Success(parsed)
            : Result<Quantity>.Failure(Error.Validation("Quantity.InvalidFormat", $"Cannot parse '{raw}' as Quantity."));

    private static Result<DecimalQuantity> ParseDecimalQuantity(string raw) =>
        DecimalQuantity.TryParse(raw, CultureInfo.InvariantCulture, out DecimalQuantity parsed)
            ? Result<DecimalQuantity>.Success(parsed)
            : Result<DecimalQuantity>.Failure(Error.Validation("DecimalQuantity.InvalidFormat", $"Cannot parse '{raw}' as DecimalQuantity."));

    private static Result<Percentage> ParsePercentage(string raw) =>
        Percentage.TryParse(raw, CultureInfo.InvariantCulture, out Percentage parsed)
            ? Result<Percentage>.Success(parsed)
            : Result<Percentage>.Failure(Error.Validation("Percentage.InvalidFormat", $"Cannot parse '{raw}' as Percentage."));

    private static Result<TaxRate> ParseTaxRate(string raw) =>
        TaxRate.TryParse(raw, CultureInfo.InvariantCulture, out TaxRate parsed)
            ? Result<TaxRate>.Success(parsed)
            : Result<TaxRate>.Failure(Error.Validation("TaxRate.InvalidFormat", $"Cannot parse '{raw}' as TaxRate."));

    private static Result<DiscountRate> ParseDiscountRate(string raw) =>
        DiscountRate.TryParse(raw, CultureInfo.InvariantCulture, out DiscountRate parsed)
            ? Result<DiscountRate>.Success(parsed)
            : Result<DiscountRate>.Failure(Error.Validation("DiscountRate.InvalidFormat", $"Cannot parse '{raw}' as DiscountRate."));

    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Dynamic IParsable<T> interface inspection is invoked only in the non-pre-registered fallback path when the caller registers an open ValueObjectJsonConverterFactory.")]
    private static bool IsParsableType(Type type)
    {
        if (type.IsPrimitive || type.IsEnum || type.Namespace?.StartsWith("System", StringComparison.Ordinal) == true)
        {
            return false;
        }

        foreach (Type iface in type.GetInterfaces())
        {
            if (iface.IsGenericType && iface.GetGenericTypeDefinition() == typeof(IParsable<>))
            {
                return true;
            }
        }

        return false;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Dynamic static Create(...) discovery is invoked only in the non-pre-registered fallback path when the caller registers an open ValueObjectJsonConverterFactory.")]
    private static bool HasStaticCreateMethod(Type type)
    {
        if (type.IsPrimitive || type.IsEnum || type.IsAbstract ||
            type.Namespace?.StartsWith("System", StringComparison.Ordinal) == true)
        {
            return false;
        }

        MethodInfo[] methods = type.GetMethods(BindingFlags.Public | BindingFlags.Static);
        foreach (MethodInfo method in methods)
        {
            if (string.Equals(method.Name, "Create", StringComparison.Ordinal) &&
                method.ReturnType.IsGenericType &&
                method.ReturnType.GetGenericTypeDefinition() == typeof(Result<>) &&
                method.ReturnType.GetGenericArguments()[0] == type &&
                !HasByRefLikeParameter(method.GetParameters()))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasByRefLikeParameter(ParameterInfo[] parameters)
    {
        for (int i = 0; i < parameters.Length; i++)
        {
            if (parameters[i].ParameterType.IsByRefLike)
            {
                return true;
            }
        }

        return false;
    }

    private static Type? FindGenericBase(Type type, string genericTypeName)
    {
        Type? current = type;
        while (current is not null && current != typeof(object))
        {
            if (current.IsGenericType && string.Equals(current.GetGenericTypeDefinition().Name, genericTypeName, StringComparison.Ordinal))
            {
                return current;
            }

            current = current.BaseType;
        }

        return null;
    }

    private static string? ReadCodeOrValueObjectPayload(ref Utf8JsonReader reader, string typeName)
    {
        string? str = null;
        while (JsonReaderHelper.ReadSkippingComments(ref reader))
        {
            if (reader.TokenType == JsonTokenType.EndObject)
            {
                break;
            }

            string? propName = reader.GetString();
            if (string.Equals(propName, "code", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(propName, "value", StringComparison.OrdinalIgnoreCase))
            {
                str = JsonReaderHelper.ReadNullableString(ref reader, propName ?? "value", typeName);
            }
            else
            {
                JsonReaderHelper.SkipPropertyValue(ref reader, typeName);
            }
        }

        if (str is null || string.IsNullOrWhiteSpace(str))
        {
            throw new JsonException($"Cannot deserialize '{typeName}' from empty or invalid JSON object.");
        }

        return str;
    }

    private sealed class CurrencyCodeJsonConverter : JsonConverter<CurrencyCode>
    {
        /// <inheritdoc />
        /// <exception cref="JsonException">The JSON token is invalid or not a valid ISO 4217 currency code.</exception>
        public override CurrencyCode Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                throw new JsonException("Cannot deserialize CurrencyCode from null token.");
            }

            if (reader.TokenType != JsonTokenType.String)
            {
                throw new JsonException($"Expected string token when deserializing CurrencyCode, got '{reader.TokenType}'.");
            }

            string? str = reader.GetString();
            if (str is null || string.IsNullOrWhiteSpace(str))
            {
                throw new JsonException("Cannot deserialize CurrencyCode from empty or whitespace string.");
            }

            var result = CurrencyCode.Create(str);
            if (result.IsFailure)
            {
                throw new JsonException(result.Error.Description);
            }

            return result.Value;
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
        /// <exception cref="JsonException"><paramref name="value"/> is an uninitialized default <see cref="CurrencyCode"/>.</exception>
        public override void Write(Utf8JsonWriter writer, CurrencyCode value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer, nameof(writer));
            if (!value.IsInitialized)
            {
                throw new JsonException(JsonReaderHelper.UninitializedStructMessage);
            }

            writer.WriteStringValue(value.Value);
        }
    }

    private sealed class CoreSingleValueObjectJsonConverter<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TSelf, TValue> : JsonConverter<TSelf>
        where TSelf : SingleValueObject<TSelf, TValue>
        where TValue : notnull
    {
        private readonly bool _isSensitive = Attribute.IsDefined(typeof(TSelf), typeof(SensitiveDataAttribute), inherit: true);
        private readonly Func<TValue, Result<TSelf>> _factory;

        public CoreSingleValueObjectJsonConverter(Func<TValue, Result<TSelf>> factory)
        {
            _factory = factory;
        }

        public override bool HandleNull => true;

        /// <inheritdoc />
        /// <exception cref="JsonException">The JSON token cannot be parsed into <typeparamref name="TSelf"/>.</exception>
        [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Primitive converter lookup is AOT-safe for built-in scalar types.")]
        [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Primitive converter lookup is AOT-safe for built-in scalar types.")]
        public override TSelf? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                return null;
            }

            TValue? primitiveValue;
            if (typeof(TValue) == typeof(string) && TryFindCustomConverter<string>(options) is null)
            {
                if (reader.TokenType != JsonTokenType.String)
                {
                    throw new JsonException($"Expected String token when deserializing '{typeof(TSelf).Name}', got '{reader.TokenType}'.");
                }

                string? strVal = reader.GetString();
                if (strVal is null)
                {
                    return null;
                }

                primitiveValue = (TValue)(object)strVal;
            }
            else
            {
                var valueConverter = (JsonConverter<TValue>)options.GetConverter(typeof(TValue));
                primitiveValue = valueConverter.Read(ref reader, typeof(TValue), options);
                if (primitiveValue is null)
                {
                    return null;
                }
            }

            Result<TSelf> result = _factory(primitiveValue);
            if (result.IsFailure)
            {
                string safePreview = FormatSafeErrorPreview(primitiveValue, _isSensitive);
                throw new JsonException($"Cannot instantiate '{typeof(TSelf).Name}' from '{safePreview}': {result.Error.Description}");
            }

            return result.Value;
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
        [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Primitive converter lookup is AOT-safe for built-in scalar types.")]
        [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Primitive converter lookup is AOT-safe for built-in scalar types.")]
        public override void Write(Utf8JsonWriter writer, TSelf value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer, nameof(writer));
            if (value is null)
            {
                writer.WriteNullValue();
                return;
            }

            if (typeof(TValue) == typeof(string) && TryFindCustomConverter<string>(options) is null)
            {
                writer.WriteStringValue((string)(object)value.Value);
                return;
            }

            var valueConverter = (JsonConverter<TValue>)options.GetConverter(typeof(TValue));
            valueConverter.Write(writer, value.Value, options);
        }

        private static JsonConverter<TPrimitive>? TryFindCustomConverter<TPrimitive>(JsonSerializerOptions? options)
        {
            if (options is null)
            {
                return null;
            }

            var converters = options.Converters;
            for (int i = 0; i < converters.Count; i++)
            {
                if (converters[i] is JsonConverter<TPrimitive> match)
                {
                    return match;
                }
            }

            return null;
        }
    }

    private sealed class CoreStringStructJsonConverter<TStruct> : JsonConverter<TStruct>
        where TStruct : struct
    {
        private readonly Func<TStruct, bool> _isInitialized;
        private readonly Func<TStruct, string> _formatter;
        private readonly Func<string, Result<TStruct>> _factory;

        public CoreStringStructJsonConverter(
            Func<TStruct, bool> isInitialized,
            Func<TStruct, string> formatter,
            Func<string, Result<TStruct>> factory)
        {
            _isInitialized = isInitialized;
            _formatter = formatter;
            _factory = factory;
        }

        /// <inheritdoc />
        /// <exception cref="JsonException">The JSON string is null, not a string token, or fails domain validation.</exception>
        public override TStruct Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                return default;
            }

            string? raw;
            if (reader.TokenType == JsonTokenType.String)
            {
                raw = reader.GetString();
            }
            else if (reader.TokenType == JsonTokenType.StartObject)
            {
                raw = ReadCodeOrValueObjectPayload(ref reader, typeof(TStruct).Name);
            }
            else
            {
                throw new JsonException($"Expected String token when deserializing '{typeof(TStruct).Name}', got '{reader.TokenType}'.");
            }

            if (raw is null)
            {
                return default;
            }

            Result<TStruct> result = _factory(raw);
            if (result.IsFailure)
            {
                throw new JsonException($"Failed to deserialize '{typeof(TStruct).Name}': {result.Error.Description}");
            }

            return result.Value;
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
        /// <exception cref="JsonException"><paramref name="value"/> is an uninitialized default struct.</exception>
        public override void Write(Utf8JsonWriter writer, TStruct value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer, nameof(writer));
            if (!_isInitialized(value))
            {
                throw new JsonException(JsonReaderHelper.UninitializedStructMessage);
            }

            writer.WriteStringValue(_formatter(value));
        }
    }

    private sealed class CoreInt32StructJsonConverter<TStruct> : JsonConverter<TStruct>
        where TStruct : struct
    {
        private readonly Func<TStruct, bool> _isInitialized;
        private readonly Func<TStruct, int> _extractor;
        private readonly Func<int, Result<TStruct>> _numberFactory;
        private readonly Func<string, Result<TStruct>> _stringFactory;

        public CoreInt32StructJsonConverter(
            Func<TStruct, bool> isInitialized,
            Func<TStruct, int> extractor,
            Func<int, Result<TStruct>> numberFactory,
            Func<string, Result<TStruct>> stringFactory)
        {
            _isInitialized = isInitialized;
            _extractor = extractor;
            _numberFactory = numberFactory;
            _stringFactory = stringFactory;
        }

        /// <inheritdoc />
        /// <exception cref="JsonException">The JSON token is invalid or fails domain validation.</exception>
        public override TStruct Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                throw new JsonException($"Cannot deserialize null into non-nullable struct '{typeof(TStruct).Name}'.");
            }

            Result<TStruct> result;
            if (reader.TokenType == JsonTokenType.Number)
            {
                if (!reader.TryGetInt32(out int intVal))
                {
                    throw new JsonException($"Numeric token out of Int32 range when deserializing '{typeof(TStruct).Name}'.");
                }

                result = _numberFactory(intVal);
            }
            else if (reader.TokenType == JsonTokenType.String)
            {
                string raw = reader.GetString() ?? string.Empty;
                result = _stringFactory(raw);
            }
            else if (reader.TokenType == JsonTokenType.StartObject)
            {
                int? val = null;
                string? rawStr = null;
                while (JsonReaderHelper.ReadSkippingComments(ref reader))
                {
                    if (reader.TokenType == JsonTokenType.EndObject)
                    {
                        break;
                    }

                    if (reader.TokenType != JsonTokenType.PropertyName)
                    {
                        throw new JsonException($"Unexpected token '{reader.TokenType}' when deserializing '{typeof(TStruct).Name}'.");
                    }

                    string? prop = reader.GetString();
                    if (string.Equals(prop, "value", StringComparison.OrdinalIgnoreCase))
                    {
                        JsonReaderHelper.AdvanceToPropertyValue(ref reader, "value", typeof(TStruct).Name);
                        if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out int parsedInt))
                        {
                            val = parsedInt;
                        }
                        else if (reader.TokenType == JsonTokenType.String)
                        {
                            rawStr = reader.GetString();
                        }
                        else
                        {
                            throw new JsonException($"Expected Number or String for 'value' when deserializing '{typeof(TStruct).Name}'.");
                        }
                    }
                    else
                    {
                        JsonReaderHelper.SkipPropertyValue(ref reader, typeof(TStruct).Name);
                    }
                }

                if (val.HasValue)
                {
                    result = _numberFactory(val.Value);
                }
                else if (rawStr is not null)
                {
                    result = _stringFactory(rawStr);
                }
                else
                {
                    throw new JsonException($"Cannot deserialize '{typeof(TStruct).Name}' from empty or invalid JSON object.");
                }
            }
            else
            {
                throw new JsonException($"Expected Number or String token when deserializing '{typeof(TStruct).Name}', got '{reader.TokenType}'.");
            }

            if (result.IsFailure)
            {
                throw new JsonException($"Failed to deserialize '{typeof(TStruct).Name}': {result.Error.Description}");
            }

            return result.Value;
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
        /// <exception cref="JsonException"><paramref name="value"/> is an uninitialized default struct.</exception>
        public override void Write(Utf8JsonWriter writer, TStruct value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer, nameof(writer));
            if (!_isInitialized(value))
            {
                throw new JsonException(JsonReaderHelper.UninitializedStructMessage);
            }

            writer.WriteNumberValue(_extractor(value));
        }
    }

    private sealed class CoreDecimalStructJsonConverter<TStruct> : JsonConverter<TStruct>
        where TStruct : struct
    {
        private readonly Func<TStruct, bool> _isInitialized;
        private readonly Func<TStruct, decimal> _extractor;
        private readonly Func<decimal, Result<TStruct>> _numberFactory;
        private readonly Func<string, Result<TStruct>> _stringFactory;

        public CoreDecimalStructJsonConverter(
            Func<TStruct, bool> isInitialized,
            Func<TStruct, decimal> extractor,
            Func<decimal, Result<TStruct>> numberFactory,
            Func<string, Result<TStruct>> stringFactory)
        {
            _isInitialized = isInitialized;
            _extractor = extractor;
            _numberFactory = numberFactory;
            _stringFactory = stringFactory;
        }

        /// <inheritdoc />
        /// <exception cref="JsonException">The JSON token is invalid or fails domain validation.</exception>
        public override TStruct Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                throw new JsonException($"Cannot deserialize null into non-nullable struct '{typeof(TStruct).Name}'.");
            }

            Result<TStruct> result;
            if (reader.TokenType == JsonTokenType.Number)
            {
                if (!reader.TryGetDecimal(out decimal decVal))
                {
                    throw new JsonException($"Numeric token out of decimal range when deserializing '{typeof(TStruct).Name}'.");
                }

                result = _numberFactory(decVal);
            }
            else if (reader.TokenType == JsonTokenType.String)
            {
                string raw = reader.GetString() ?? string.Empty;
                result = _stringFactory(raw);
            }
            else if (reader.TokenType == JsonTokenType.StartObject)
            {
                decimal? val = null;
                string? rawStr = null;
                while (JsonReaderHelper.ReadSkippingComments(ref reader))
                {
                    if (reader.TokenType == JsonTokenType.EndObject)
                    {
                        break;
                    }

                    if (reader.TokenType != JsonTokenType.PropertyName)
                    {
                        throw new JsonException($"Unexpected token '{reader.TokenType}' when deserializing '{typeof(TStruct).Name}'.");
                    }

                    string? prop = reader.GetString();
                    if (string.Equals(prop, "value", StringComparison.OrdinalIgnoreCase))
                    {
                        JsonReaderHelper.AdvanceToPropertyValue(ref reader, "value", typeof(TStruct).Name);
                        if (reader.TokenType == JsonTokenType.Number && reader.TryGetDecimal(out decimal parsedDec))
                        {
                            val = parsedDec;
                        }
                        else if (reader.TokenType == JsonTokenType.String)
                        {
                            rawStr = reader.GetString();
                        }
                        else
                        {
                            throw new JsonException($"Expected Number or String for 'value' when deserializing '{typeof(TStruct).Name}'.");
                        }
                    }
                    else
                    {
                        JsonReaderHelper.SkipPropertyValue(ref reader, typeof(TStruct).Name);
                    }
                }

                if (val.HasValue)
                {
                    result = _numberFactory(val.Value);
                }
                else if (rawStr is not null)
                {
                    result = _stringFactory(rawStr);
                }
                else
                {
                    throw new JsonException($"Cannot deserialize '{typeof(TStruct).Name}' from empty or invalid JSON object.");
                }
            }
            else
            {
                throw new JsonException($"Expected Number or String token when deserializing '{typeof(TStruct).Name}', got '{reader.TokenType}'.");
            }

            if (result.IsFailure)
            {
                throw new JsonException($"Failed to deserialize '{typeof(TStruct).Name}': {result.Error.Description}");
            }

            return result.Value;
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
        /// <exception cref="JsonException"><paramref name="value"/> is an uninitialized default struct.</exception>
        public override void Write(Utf8JsonWriter writer, TStruct value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer, nameof(writer));
            if (!_isInitialized(value))
            {
                throw new JsonException(JsonReaderHelper.UninitializedStructMessage);
            }

            writer.WriteNumberValue(_extractor(value));
        }
    }

    private sealed class GeoCoordinateJsonConverter : JsonConverter<GeoCoordinate>
    {
        /// <inheritdoc />
        /// <exception cref="JsonException">The JSON object is malformed or fails coordinate validation.</exception>
        public override GeoCoordinate Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                throw new JsonException("Cannot deserialize null into non-nullable struct 'GeoCoordinate'.");
            }

            if (reader.TokenType == JsonTokenType.String)
            {
                string? raw = reader.GetString();
                if (raw is null || !GeoCoordinate.TryParse(raw, CultureInfo.InvariantCulture, out GeoCoordinate parsed))
                {
                    throw new JsonException($"Failed to deserialize GeoCoordinate from '{raw}'.");
                }

                return parsed;
            }

            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new JsonException($"Expected String or StartObject token when deserializing GeoCoordinate, got '{reader.TokenType}'.");
            }

            double? latitude = null;
            double? longitude = null;
            while (JsonReaderHelper.ReadSkippingComments(ref reader))
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                {
                    break;
                }

                if (reader.TokenType != JsonTokenType.PropertyName)
                {
                    throw new JsonException($"Unexpected token '{reader.TokenType}' when deserializing GeoCoordinate.");
                }

                string? propName = reader.GetString();
                if (JsonReaderHelper.MatchesProperty(propName, "latitude", "latitude", options, nameof(GeoCoordinate.Latitude)) ||
                    string.Equals(propName, "lat", StringComparison.OrdinalIgnoreCase))
                {
                    latitude = JsonReaderHelper.ReadDouble(ref reader, "latitude", nameof(GeoCoordinate));
                }
                else if (JsonReaderHelper.MatchesProperty(propName, "longitude", "longitude", options, nameof(GeoCoordinate.Longitude)) ||
                         string.Equals(propName, "lon", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(propName, "lng", StringComparison.OrdinalIgnoreCase))
                {
                    longitude = JsonReaderHelper.ReadDouble(ref reader, "longitude", nameof(GeoCoordinate));
                }
                else
                {
                    JsonReaderHelper.SkipPropertyValue(ref reader, nameof(GeoCoordinate));
                }
            }

            if (!latitude.HasValue || !longitude.HasValue)
            {
                throw new JsonException("GeoCoordinate JSON object requires 'latitude' and 'longitude' properties.");
            }

            Result<GeoCoordinate> result = GeoCoordinate.Create(latitude.Value, longitude.Value);
            if (result.IsFailure)
            {
                throw new JsonException($"Failed to deserialize GeoCoordinate: {result.Error.Description}");
            }

            return result.Value;
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
        /// <exception cref="JsonException"><paramref name="value"/> is an uninitialized default <see cref="GeoCoordinate"/>.</exception>
        public override void Write(Utf8JsonWriter writer, GeoCoordinate value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer, nameof(writer));
            if (!value.IsInitialized)
            {
                throw new JsonException(JsonReaderHelper.UninitializedStructMessage);
            }

            writer.WriteStringValue(value.ToString("G17", CultureInfo.InvariantCulture));
        }
    }

    private sealed class DateRangeJsonConverter : JsonConverter<DateRange>
    {
        /// <inheritdoc />
        /// <exception cref="JsonException">The JSON object is malformed or fails <see cref="DateRange"/> validation.</exception>
        public override DateRange Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                throw new JsonException("Cannot deserialize null into non-nullable struct 'DateRange'.");
            }

            if (reader.TokenType == JsonTokenType.String)
            {
                string? raw = reader.GetString();
                if (raw is null || !DateRange.TryParse(raw, CultureInfo.InvariantCulture, out DateRange parsed))
                {
                    throw new JsonException($"Failed to deserialize DateRange from '{raw}'.");
                }

                return parsed;
            }

            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new JsonException($"Expected String or StartObject token when deserializing DateRange, got '{reader.TokenType}'.");
            }

            string? startStr = null;
            string? endStr = null;
            while (JsonReaderHelper.ReadSkippingComments(ref reader))
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                {
                    break;
                }

                if (reader.TokenType != JsonTokenType.PropertyName)
                {
                    throw new JsonException($"Unexpected token '{reader.TokenType}' when deserializing DateRange.");
                }

                string? propName = reader.GetString();
                if (JsonReaderHelper.MatchesProperty(propName, "start", "start", options, nameof(DateRange.Start)))
                {
                    startStr = JsonReaderHelper.ReadNullableString(ref reader, "start", nameof(DateRange));
                }
                else if (JsonReaderHelper.MatchesProperty(propName, "end", "end", options, nameof(DateRange.End)))
                {
                    endStr = JsonReaderHelper.ReadNullableString(ref reader, "end", nameof(DateRange));
                }
                else
                {
                    JsonReaderHelper.SkipPropertyValue(ref reader, nameof(DateRange));
                }
            }

            if (startStr is null || endStr is null ||
                !DateOnly.TryParse(startStr, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly start) ||
                !DateOnly.TryParse(endStr, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly end))
            {
                throw new JsonException("DateRange JSON object requires valid 'start' and 'end' ISO-8601 date strings.");
            }

            Result<DateRange> result = DateRange.Create(start, end);
            if (result.IsFailure)
            {
                throw new JsonException($"Failed to deserialize DateRange: {result.Error.Description}");
            }

            return result.Value;
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
        /// <exception cref="JsonException"><paramref name="value"/> is an uninitialized default <see cref="DateRange"/>.</exception>
        public override void Write(Utf8JsonWriter writer, DateRange value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer, nameof(writer));
            if (!value.IsInitialized)
            {
                throw new JsonException(JsonReaderHelper.UninitializedStructMessage);
            }

            string formatted = string.Concat(
                "[",
                value.Start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                " .. ",
                value.End.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                "]");
            writer.WriteStringValue(formatted);
        }
    }

    private sealed class TimeRangeJsonConverter : JsonConverter<TimeRange>
    {
        /// <inheritdoc />
        /// <exception cref="JsonException">The JSON object is malformed or fails <see cref="TimeRange"/> validation.</exception>
        public override TimeRange Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                throw new JsonException("Cannot deserialize null into non-nullable struct 'TimeRange'.");
            }

            if (reader.TokenType == JsonTokenType.String)
            {
                string? raw = reader.GetString();
                if (raw is null || !TimeRange.TryParse(raw, CultureInfo.InvariantCulture, out TimeRange parsed))
                {
                    throw new JsonException($"Failed to deserialize TimeRange from '{raw}'.");
                }

                return parsed;
            }

            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new JsonException($"Expected String or StartObject token when deserializing TimeRange, got '{reader.TokenType}'.");
            }

            string? startStr = null;
            string? endStr = null;
            bool allowOvernight = true;

            while (JsonReaderHelper.ReadSkippingComments(ref reader))
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                {
                    break;
                }

                if (reader.TokenType != JsonTokenType.PropertyName)
                {
                    throw new JsonException($"Unexpected token '{reader.TokenType}' when deserializing TimeRange.");
                }

                string? propName = reader.GetString();
                if (JsonReaderHelper.MatchesProperty(propName, "start", "start", options, nameof(TimeRange.Start)))
                {
                    startStr = JsonReaderHelper.ReadNullableString(ref reader, "start", nameof(TimeRange));
                }
                else if (JsonReaderHelper.MatchesProperty(propName, "end", "end", options, nameof(TimeRange.End)))
                {
                    endStr = JsonReaderHelper.ReadNullableString(ref reader, "end", nameof(TimeRange));
                }
                else if (JsonReaderHelper.MatchesProperty(propName, "allowOvernight", "allow_overnight", options, "AllowOvernight") ||
                         JsonReaderHelper.MatchesProperty(propName, "crossesMidnight", "crosses_midnight", options, nameof(TimeRange.CrossesMidnight)))
                {
                    allowOvernight = JsonReaderHelper.ReadBoolean(ref reader, "allowOvernight", nameof(TimeRange));
                }
                else
                {
                    JsonReaderHelper.SkipPropertyValue(ref reader, nameof(TimeRange));
                }
            }

            if (startStr is null || endStr is null ||
                !TimeOnly.TryParse(startStr, CultureInfo.InvariantCulture, DateTimeStyles.None, out TimeOnly start) ||
                !TimeOnly.TryParse(endStr, CultureInfo.InvariantCulture, DateTimeStyles.None, out TimeOnly end))
            {
                throw new JsonException("TimeRange JSON object requires valid 'start' and 'end' time strings.");
            }

            Result<TimeRange> result = TimeRange.Create(start, end, allowOvernight: allowOvernight);
            if (result.IsFailure)
            {
                throw new JsonException($"Failed to deserialize TimeRange: {result.Error.Description}");
            }

            return result.Value;
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
        /// <exception cref="JsonException"><paramref name="value"/> is an uninitialized default <see cref="TimeRange"/>.</exception>
        public override void Write(Utf8JsonWriter writer, TimeRange value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer, nameof(writer));
            if (!value.IsInitialized)
            {
                throw new JsonException(JsonReaderHelper.UninitializedStructMessage);
            }

            bool hasSubSeconds = (value.Start.Ticks % TimeSpan.TicksPerSecond) != 0 ||
                                 (value.End.Ticks % TimeSpan.TicksPerSecond) != 0;
            string timeFormat = hasSubSeconds ? "HH:mm:ss.fffffff" : "HH:mm:ss";
            string formatted = string.Concat(
                "[",
                value.Start.ToString(timeFormat, CultureInfo.InvariantCulture),
                " .. ",
                value.End.ToString(timeFormat, CultureInfo.InvariantCulture),
                "]");
            writer.WriteStringValue(formatted);
        }
    }

    private sealed class IsoCountryJsonConverter : JsonConverter<IsoCountry>
    {
        public override bool HandleNull => true;

        /// <inheritdoc />
        /// <exception cref="JsonException">The JSON payload is not a valid <see cref="IsoCountry"/> representation.</exception>
        public override IsoCountry? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                return null;
            }

            string? codeOrName = null;
            if (reader.TokenType == JsonTokenType.String)
            {
                codeOrName = reader.GetString();
            }
            else if (reader.TokenType == JsonTokenType.StartObject)
            {
                bool anyProp = false;
                while (JsonReaderHelper.ReadSkippingComments(ref reader))
                {
                    if (reader.TokenType == JsonTokenType.EndObject)
                    {
                        break;
                    }

                    anyProp = true;
                    string? propName = reader.GetString();
                    if (JsonReaderHelper.MatchesProperty(propName, "alpha2", "alpha_2", options, nameof(IsoCountry.Alpha2)) ||
                        JsonReaderHelper.MatchesProperty(propName, "code", options, nameof(IsoCountry.Code)) ||
                        JsonReaderHelper.MatchesProperty(propName, "codeOrName", "code_or_name", options, "CodeOrName") ||
                        JsonReaderHelper.MatchesProperty(propName, "value", options, "Value"))
                    {
                        string? candidate = JsonReaderHelper.ReadNullableString(ref reader, "alpha2", nameof(IsoCountry));
                        if (candidate is not null && !string.IsNullOrWhiteSpace(candidate))
                        {
                            codeOrName = candidate;
                        }
                    }
                    else if (JsonReaderHelper.MatchesProperty(propName, "alpha3", "alpha_3", options, nameof(IsoCountry.Alpha3)) ||
                             JsonReaderHelper.MatchesProperty(propName, "numericCode", "numeric_code", options, nameof(IsoCountry.NumericCode)) ||
                             JsonReaderHelper.MatchesProperty(propName, "dgiiCode", "dgii_code", options, nameof(IsoCountry.DgiiCode)) ||
                             JsonReaderHelper.MatchesProperty(propName, "englishName", "english_name", options, nameof(IsoCountry.EnglishName)) ||
                             JsonReaderHelper.MatchesProperty(propName, "spanishName", "spanish_name", options, nameof(IsoCountry.SpanishName)))
                    {
                        string? fallback = JsonReaderHelper.ReadNullableString(ref reader, propName ?? "code", nameof(IsoCountry));
                        if (codeOrName is null && fallback is not null && !string.IsNullOrWhiteSpace(fallback))
                        {
                            codeOrName = fallback;
                        }
                    }
                    else
                    {
                        JsonReaderHelper.SkipPropertyValue(ref reader, nameof(IsoCountry));
                    }
                }

                if (!anyProp || codeOrName is null || string.IsNullOrWhiteSpace(codeOrName))
                {
                    throw new JsonException("IsoCountry JSON object requires an 'alpha2', 'alpha3', 'dgiiCode', or 'code' property.");
                }
            }
            else
            {
                throw new JsonException($"Expected String or StartObject token when deserializing IsoCountry, got '{reader.TokenType}'.");
            }

            Result<IsoCountry> result = IsoCountry.FromCode(codeOrName);
            if (result.IsFailure)
            {
                throw new JsonException($"Failed to deserialize IsoCountry: {result.Error.Description}");
            }

            return result.Value;
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
        public override void Write(Utf8JsonWriter writer, IsoCountry value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer, nameof(writer));
            if (value is null)
            {
                writer.WriteNullValue();
                return;
            }

            writer.WriteStringValue(value.Alpha2);
        }
    }

    private sealed class ContactInfoJsonConverter : JsonConverter<ContactInfo>
    {
        /// <inheritdoc />
        /// <exception cref="JsonException">The JSON object is malformed or fails <see cref="ContactInfo"/> validation.</exception>
        public override ContactInfo Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                throw new JsonException("Cannot deserialize null into non-nullable struct 'ContactInfo'.");
            }

            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new JsonException($"Expected StartObject token when deserializing ContactInfo, got '{reader.TokenType}'.");
            }

            string? email = null;
            string? phone = null;
            string? secondaryPhone = null;
            string? website = null;
            bool anyProp = false;

            while (JsonReaderHelper.ReadSkippingComments(ref reader))
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                {
                    break;
                }

                anyProp = true;
                string? propName = reader.GetString();
                if (JsonReaderHelper.MatchesProperty(propName, "email", options, nameof(ContactInfo.Email)))
                {
                    email = JsonReaderHelper.ReadNullableString(ref reader, "email", nameof(ContactInfo));
                }
                else if (JsonReaderHelper.MatchesProperty(propName, "phone", options, nameof(ContactInfo.Phone)))
                {
                    phone = JsonReaderHelper.ReadNullableString(ref reader, "phone", nameof(ContactInfo));
                }
                else if (JsonReaderHelper.MatchesProperty(propName, "secondaryPhone", "secondary_phone", options, nameof(ContactInfo.SecondaryPhone)))
                {
                    secondaryPhone = JsonReaderHelper.ReadNullableString(ref reader, "secondaryPhone", nameof(ContactInfo));
                }
                else if (JsonReaderHelper.MatchesProperty(propName, "website", options, nameof(ContactInfo.Website)))
                {
                    website = JsonReaderHelper.ReadNullableString(ref reader, "website", nameof(ContactInfo));
                }
                else
                {
                    JsonReaderHelper.SkipPropertyValue(ref reader, nameof(ContactInfo));
                }
            }

            if (!anyProp)
            {
                throw new JsonException("Cannot deserialize 'ContactInfo' from empty JSON object '{}'.");
            }

            Result<ContactInfo> result = ContactInfo.Create(email, phone, secondaryPhone, website);
            if (result.IsFailure)
            {
                throw new JsonException($"Failed to deserialize ContactInfo: {result.Error.Description}");
            }

            return result.Value;
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
        /// <exception cref="JsonException"><paramref name="value"/> is an uninitialized default <see cref="ContactInfo"/>.</exception>
        public override void Write(Utf8JsonWriter writer, ContactInfo value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer, nameof(writer));
            if (!value.IsInitialized)
            {
                throw new JsonException(JsonReaderHelper.UninitializedStructMessage);
            }

            writer.WriteStartObject();

            string emailProp = JsonReaderHelper.ResolvePropertyName(options, nameof(ContactInfo.Email), "email");
            if (value.Email.HasValue)
            {
                writer.WriteString(emailProp, value.Email.Value.Value);
            }
            else
            {
                writer.WriteNull(emailProp);
            }

            string phoneProp = JsonReaderHelper.ResolvePropertyName(options, nameof(ContactInfo.Phone), "phone");
            if (value.Phone.HasValue)
            {
                writer.WriteString(phoneProp, value.Phone.Value.Value);
            }
            else
            {
                writer.WriteNull(phoneProp);
            }

            string secondaryProp = JsonReaderHelper.ResolvePropertyName(options, nameof(ContactInfo.SecondaryPhone), "secondaryPhone");
            if (value.SecondaryPhone.HasValue)
            {
                writer.WriteString(secondaryProp, value.SecondaryPhone.Value.Value);
            }
            else
            {
                writer.WriteNull(secondaryProp);
            }

            string websiteProp = JsonReaderHelper.ResolvePropertyName(options, nameof(ContactInfo.Website), "website");
            if (value.Website is not null)
            {
                writer.WriteString(websiteProp, value.Website);
            }
            else
            {
                writer.WriteNull(websiteProp);
            }

            writer.WriteEndObject();
        }
    }

    private sealed class ProductDimensionsJsonConverter : JsonConverter<ProductDimensions>
    {
        /// <inheritdoc />
        /// <exception cref="JsonException">The JSON object is malformed or fails <see cref="ProductDimensions"/> validation.</exception>
        public override ProductDimensions Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                throw new JsonException("Cannot deserialize null into non-nullable struct 'ProductDimensions'.");
            }

            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new JsonException($"Expected StartObject token when deserializing ProductDimensions, got '{reader.TokenType}'.");
            }

            decimal? lengthCm = null;
            decimal? widthCm = null;
            decimal? heightCm = null;
            decimal? grossWeightKg = null;

            while (JsonReaderHelper.ReadSkippingComments(ref reader))
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                {
                    break;
                }

                string? propName = reader.GetString();
                if (JsonReaderHelper.MatchesProperty(propName, "lengthCm", "length_cm", options, nameof(ProductDimensions.LengthCm)))
                {
                    lengthCm = JsonReaderHelper.ReadDecimal(ref reader, "lengthCm", nameof(ProductDimensions));
                }
                else if (JsonReaderHelper.MatchesProperty(propName, "widthCm", "width_cm", options, nameof(ProductDimensions.WidthCm)))
                {
                    widthCm = JsonReaderHelper.ReadDecimal(ref reader, "widthCm", nameof(ProductDimensions));
                }
                else if (JsonReaderHelper.MatchesProperty(propName, "heightCm", "height_cm", options, nameof(ProductDimensions.HeightCm)))
                {
                    heightCm = JsonReaderHelper.ReadDecimal(ref reader, "heightCm", nameof(ProductDimensions));
                }
                else if (JsonReaderHelper.MatchesProperty(propName, "grossWeightKg", "gross_weight_kg", options, nameof(ProductDimensions.GrossWeightKg)))
                {
                    grossWeightKg = JsonReaderHelper.ReadDecimal(ref reader, "grossWeightKg", nameof(ProductDimensions));
                }
                else
                {
                    JsonReaderHelper.SkipPropertyValue(ref reader, nameof(ProductDimensions));
                }
            }

            if (!lengthCm.HasValue || !widthCm.HasValue || !heightCm.HasValue || !grossWeightKg.HasValue)
            {
                throw new JsonException("ProductDimensions JSON requires 'lengthCm', 'widthCm', 'heightCm', and 'grossWeightKg'.");
            }

            Result<ProductDimensions> result = ProductDimensions.Create(lengthCm.Value, widthCm.Value, heightCm.Value, grossWeightKg.Value);
            if (result.IsFailure)
            {
                throw new JsonException($"Failed to deserialize ProductDimensions: {result.Error.Description}");
            }

            return result.Value;
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
        /// <exception cref="JsonException"><paramref name="value"/> is an uninitialized default <see cref="ProductDimensions"/>.</exception>
        public override void Write(Utf8JsonWriter writer, ProductDimensions value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer, nameof(writer));
            if (!value.IsInitialized)
            {
                throw new JsonException(JsonReaderHelper.UninitializedStructMessage);
            }

            writer.WriteStartObject();
            writer.WriteNumber(JsonReaderHelper.ResolvePropertyName(options, nameof(ProductDimensions.LengthCm), "lengthCm"), value.LengthCm);
            writer.WriteNumber(JsonReaderHelper.ResolvePropertyName(options, nameof(ProductDimensions.WidthCm), "widthCm"), value.WidthCm);
            writer.WriteNumber(JsonReaderHelper.ResolvePropertyName(options, nameof(ProductDimensions.HeightCm), "heightCm"), value.HeightCm);
            writer.WriteNumber(JsonReaderHelper.ResolvePropertyName(options, nameof(ProductDimensions.GrossWeightKg), "grossWeightKg"), value.GrossWeightKg);
            writer.WriteEndObject();
        }
    }

    private sealed class TripleMoneyJsonConverter : JsonConverter<TripleMoney>
    {
        private static readonly MoneyJsonConverter MoneyConverter = new();

        /// <inheritdoc />
        /// <exception cref="JsonException">The JSON object is malformed or fails <see cref="TripleMoney"/> validation.</exception>
        public override TripleMoney Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                throw new JsonException("Cannot deserialize null into non-nullable struct 'TripleMoney'.");
            }

            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new JsonException($"Expected StartObject token when deserializing TripleMoney, got '{reader.TokenType}'.");
            }

            Money? local = null;
            Money? foreign = null;
            Money? system = null;

            while (JsonReaderHelper.ReadSkippingComments(ref reader))
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                {
                    break;
                }

                string? propName = reader.GetString();
                if (JsonReaderHelper.MatchesProperty(propName, "localCurrency", "local_currency", options, nameof(TripleMoney.LocalCurrency)))
                {
                    JsonReaderHelper.AdvanceToPropertyValue(ref reader, "localCurrency", nameof(TripleMoney));
                    local = MoneyConverter.Read(ref reader, typeof(Money), options);
                }
                else if (JsonReaderHelper.MatchesProperty(propName, "foreignCurrency", "foreign_currency", options, nameof(TripleMoney.ForeignCurrency)))
                {
                    JsonReaderHelper.AdvanceToPropertyValue(ref reader, "foreignCurrency", nameof(TripleMoney));
                    foreign = MoneyConverter.Read(ref reader, typeof(Money), options);
                }
                else if (JsonReaderHelper.MatchesProperty(propName, "systemCurrency", "system_currency", options, nameof(TripleMoney.SystemCurrency)))
                {
                    JsonReaderHelper.AdvanceToPropertyValue(ref reader, "systemCurrency", nameof(TripleMoney));
                    system = MoneyConverter.Read(ref reader, typeof(Money), options);
                }
                else
                {
                    JsonReaderHelper.SkipPropertyValue(ref reader, nameof(TripleMoney));
                }
            }

            if (!local.HasValue || !foreign.HasValue || !system.HasValue)
            {
                throw new JsonException("TripleMoney JSON requires 'localCurrency', 'foreignCurrency', and 'systemCurrency'.");
            }

            Result<TripleMoney> result = TripleMoney.Create(local.Value, foreign.Value, system.Value);
            if (result.IsFailure)
            {
                throw new JsonException($"Failed to deserialize TripleMoney: {result.Error.Description}");
            }

            return result.Value;
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
        /// <exception cref="JsonException"><paramref name="value"/> is an uninitialized default <see cref="TripleMoney"/>.</exception>
        public override void Write(Utf8JsonWriter writer, TripleMoney value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer, nameof(writer));
            if (!value.IsInitialized)
            {
                throw new JsonException(JsonReaderHelper.UninitializedStructMessage);
            }

            writer.WriteStartObject();
            writer.WritePropertyName(JsonReaderHelper.ResolvePropertyName(options, nameof(TripleMoney.LocalCurrency), "localCurrency"));
            MoneyConverter.Write(writer, value.LocalCurrency, options);
            writer.WritePropertyName(JsonReaderHelper.ResolvePropertyName(options, nameof(TripleMoney.ForeignCurrency), "foreignCurrency"));
            MoneyConverter.Write(writer, value.ForeignCurrency, options);
            writer.WritePropertyName(JsonReaderHelper.ResolvePropertyName(options, nameof(TripleMoney.SystemCurrency), "systemCurrency"));
            MoneyConverter.Write(writer, value.SystemCurrency, options);
            writer.WriteEndObject();
        }
    }

    private sealed class UnitConversionFactorJsonConverter : JsonConverter<UnitConversionFactor>
    {
        /// <inheritdoc />
        /// <exception cref="JsonException">The JSON object is malformed or fails <see cref="UnitConversionFactor"/> validation.</exception>
        public override UnitConversionFactor Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                throw new JsonException("Cannot deserialize null into non-nullable struct 'UnitConversionFactor'.");
            }

            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new JsonException($"Expected StartObject token when deserializing UnitConversionFactor, got '{reader.TokenType}'.");
            }

            decimal? numerator = null;
            decimal denominator = 1m;

            while (JsonReaderHelper.ReadSkippingComments(ref reader))
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                {
                    break;
                }

                string? propName = reader.GetString();
                if (JsonReaderHelper.MatchesProperty(propName, "numerator", options, nameof(UnitConversionFactor.Numerator)))
                {
                    numerator = JsonReaderHelper.ReadDecimal(ref reader, "numerator", nameof(UnitConversionFactor));
                }
                else if (JsonReaderHelper.MatchesProperty(propName, "denominator", options, nameof(UnitConversionFactor.Denominator)))
                {
                    denominator = JsonReaderHelper.ReadDecimal(ref reader, "denominator", nameof(UnitConversionFactor));
                }
                else
                {
                    JsonReaderHelper.SkipPropertyValue(ref reader, nameof(UnitConversionFactor));
                }
            }

            if (!numerator.HasValue)
            {
                throw new JsonException("UnitConversionFactor JSON requires a 'numerator' property.");
            }

            Result<UnitConversionFactor> result = UnitConversionFactor.Create(numerator.Value, denominator);
            if (result.IsFailure)
            {
                throw new JsonException($"Failed to deserialize UnitConversionFactor: {result.Error.Description}");
            }

            return result.Value;
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
        /// <exception cref="JsonException"><paramref name="value"/> is an uninitialized default <see cref="UnitConversionFactor"/>.</exception>
        public override void Write(Utf8JsonWriter writer, UnitConversionFactor value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer, nameof(writer));
            if (!value.IsInitialized)
            {
                throw new JsonException(JsonReaderHelper.UninitializedStructMessage);
            }

            writer.WriteStartObject();
            writer.WriteNumber(JsonReaderHelper.ResolvePropertyName(options, nameof(UnitConversionFactor.Numerator), "numerator"), value.Numerator);
            writer.WriteNumber(JsonReaderHelper.ResolvePropertyName(options, nameof(UnitConversionFactor.Denominator), "denominator"), value.Denominator);
            writer.WriteEndObject();
        }
    }

    private sealed class CurrencyLiteralProfileJsonConverter : JsonConverter<CurrencyLiteralProfile>
    {
        /// <inheritdoc />
        /// <exception cref="JsonException">The JSON object is malformed or fails <see cref="CurrencyLiteralProfile"/> validation.</exception>
        public override CurrencyLiteralProfile Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                throw new JsonException("Cannot deserialize null into non-nullable struct 'CurrencyLiteralProfile'.");
            }

            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new JsonException($"Expected StartObject token when deserializing CurrencyLiteralProfile, got '{reader.TokenType}'.");
            }

            string? isoCode = null;
            string? singularLabel = null;
            string? pluralLabel = null;

            while (JsonReaderHelper.ReadSkippingComments(ref reader))
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                {
                    break;
                }

                string? propName = reader.GetString();
                if (JsonReaderHelper.MatchesProperty(propName, "isoCode", "iso_code", options, nameof(CurrencyLiteralProfile.IsoCode)))
                {
                    isoCode = JsonReaderHelper.ReadNullableString(ref reader, "isoCode", nameof(CurrencyLiteralProfile));
                }
                else if (JsonReaderHelper.MatchesProperty(propName, "singularLabel", "singular_label", options, nameof(CurrencyLiteralProfile.SingularLabel)))
                {
                    singularLabel = JsonReaderHelper.ReadNullableString(ref reader, "singularLabel", nameof(CurrencyLiteralProfile));
                }
                else if (JsonReaderHelper.MatchesProperty(propName, "pluralLabel", "plural_label", options, nameof(CurrencyLiteralProfile.PluralLabel)))
                {
                    pluralLabel = JsonReaderHelper.ReadNullableString(ref reader, "pluralLabel", nameof(CurrencyLiteralProfile));
                }
                else
                {
                    JsonReaderHelper.SkipPropertyValue(ref reader, nameof(CurrencyLiteralProfile));
                }
            }

            if (isoCode is null || singularLabel is null || pluralLabel is null)
            {
                throw new JsonException("CurrencyLiteralProfile JSON requires 'isoCode', 'singularLabel', and 'pluralLabel'.");
            }

            Result<CurrencyLiteralProfile> result = CurrencyLiteralProfile.Create(isoCode, singularLabel, pluralLabel);
            if (result.IsFailure)
            {
                throw new JsonException($"Failed to deserialize CurrencyLiteralProfile: {result.Error.Description}");
            }

            return result.Value;
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
        /// <exception cref="JsonException"><paramref name="value"/> is an uninitialized default <see cref="CurrencyLiteralProfile"/>.</exception>
        public override void Write(Utf8JsonWriter writer, CurrencyLiteralProfile value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer, nameof(writer));
            if (!value.IsInitialized)
            {
                throw new JsonException(JsonReaderHelper.UninitializedStructMessage);
            }

            writer.WriteStartObject();
            writer.WriteString(JsonReaderHelper.ResolvePropertyName(options, nameof(CurrencyLiteralProfile.IsoCode), "isoCode"), value.IsoCode);
            writer.WriteString(JsonReaderHelper.ResolvePropertyName(options, nameof(CurrencyLiteralProfile.SingularLabel), "singularLabel"), value.SingularLabel);
            writer.WriteString(JsonReaderHelper.ResolvePropertyName(options, nameof(CurrencyLiteralProfile.PluralLabel), "pluralLabel"), value.PluralLabel);
            writer.WriteEndObject();
        }
    }

    private sealed class StandardPaymentTermJsonConverter : JsonConverter<StandardPaymentTerm>
    {
        public override bool HandleNull => true;

        /// <inheritdoc />
        /// <exception cref="JsonException">The JSON object is malformed or fails <see cref="StandardPaymentTerm"/> validation.</exception>
        public override StandardPaymentTerm? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                return null;
            }

            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new JsonException($"Expected StartObject token when deserializing StandardPaymentTerm, got '{reader.TokenType}'.");
            }

            int? dueDays = null;
            int? discountDays = null;
            decimal? discountPercentage = null;
            decimal paymentPercentage = 100m;

            while (JsonReaderHelper.ReadSkippingComments(ref reader))
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                {
                    break;
                }

                string? propName = reader.GetString();
                if (JsonReaderHelper.MatchesProperty(propName, "dueDays", "due_days", options, nameof(StandardPaymentTerm.DueDays)))
                {
                    dueDays = JsonReaderHelper.ReadInt32(ref reader, "dueDays", nameof(StandardPaymentTerm));
                }
                else if (JsonReaderHelper.MatchesProperty(propName, "discountDays", "discount_days", options, nameof(StandardPaymentTerm.DiscountDays)))
                {
                    discountDays = JsonReaderHelper.ReadNullableInt32(ref reader, "discountDays", nameof(StandardPaymentTerm));
                }
                else if (JsonReaderHelper.MatchesProperty(propName, "discountPercentage", "discount_percentage", options, nameof(StandardPaymentTerm.DiscountPercentage)))
                {
                    discountPercentage = JsonReaderHelper.ReadNullableDecimal(ref reader, "discountPercentage", nameof(StandardPaymentTerm));
                }
                else if (JsonReaderHelper.MatchesProperty(propName, "paymentPercentage", "payment_percentage", options, nameof(StandardPaymentTerm.PaymentPercentage)))
                {
                    paymentPercentage = JsonReaderHelper.ReadDecimal(ref reader, "paymentPercentage", nameof(StandardPaymentTerm));
                }
                else
                {
                    JsonReaderHelper.SkipPropertyValue(ref reader, nameof(StandardPaymentTerm));
                }
            }

            if (!dueDays.HasValue)
            {
                throw new JsonException("StandardPaymentTerm JSON requires 'dueDays'.");
            }

            Result<StandardPaymentTerm> result = StandardPaymentTerm.Create(dueDays.Value, discountDays, discountPercentage, paymentPercentage);
            if (result.IsFailure)
            {
                throw new JsonException($"Failed to deserialize StandardPaymentTerm: {result.Error.Description}");
            }

            return result.Value;
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
        public override void Write(Utf8JsonWriter writer, StandardPaymentTerm value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer, nameof(writer));
            if (value is null)
            {
                writer.WriteNullValue();
                return;
            }

            WriteStandardTermProperties(writer, value, options, writeKind: false);
        }

        internal static void WriteStandardTermProperties(Utf8JsonWriter writer, StandardPaymentTerm value, JsonSerializerOptions options, bool writeKind)
        {
            writer.WriteStartObject();
            if (writeKind)
            {
                writer.WriteString(JsonReaderHelper.ResolvePropertyName(options, "Kind", "kind"), "standard");
            }

            writer.WriteNumber(JsonReaderHelper.ResolvePropertyName(options, nameof(StandardPaymentTerm.DueDays), "dueDays"), value.DueDays);
            string discountDaysProp = JsonReaderHelper.ResolvePropertyName(options, nameof(StandardPaymentTerm.DiscountDays), "discountDays");
            if (value.DiscountDays.HasValue)
            {
                writer.WriteNumber(discountDaysProp, value.DiscountDays.Value);
            }
            else
            {
                writer.WriteNull(discountDaysProp);
            }

            string discountPctProp = JsonReaderHelper.ResolvePropertyName(options, nameof(StandardPaymentTerm.DiscountPercentage), "discountPercentage");
            if (value.DiscountPercentage.HasValue)
            {
                writer.WriteNumber(discountPctProp, value.DiscountPercentage.Value);
            }
            else
            {
                writer.WriteNull(discountPctProp);
            }

            writer.WriteNumber(JsonReaderHelper.ResolvePropertyName(options, nameof(StandardPaymentTerm.PaymentPercentage), "paymentPercentage"), value.PaymentPercentage);
            writer.WriteEndObject();
        }
    }

    private sealed class DateDrivenPaymentTermJsonConverter : JsonConverter<DateDrivenPaymentTerm>
    {
        public override bool HandleNull => true;

        /// <inheritdoc />
        /// <exception cref="JsonException">The JSON object is malformed or fails <see cref="DateDrivenPaymentTerm"/> validation.</exception>
        public override DateDrivenPaymentTerm? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                return null;
            }

            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new JsonException($"Expected StartObject token when deserializing DateDrivenPaymentTerm, got '{reader.TokenType}'.");
            }

            int? dueDayOfMonth = null;
            int cutoffDays = 0;
            int monthsAfterInvoice = 0;
            int? discountDayOfMonth = null;
            decimal? discountPercentage = null;
            bool isEndOfMonth = false;
            bool hasIsEndOfMonth = false;
            decimal paymentPercentage = 100m;

            while (JsonReaderHelper.ReadSkippingComments(ref reader))
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                {
                    break;
                }

                string? propName = reader.GetString();
                if (JsonReaderHelper.MatchesProperty(propName, "dueDayOfMonth", "due_day_of_month", options, nameof(DateDrivenPaymentTerm.DueDayOfMonth)))
                {
                    dueDayOfMonth = JsonReaderHelper.ReadInt32(ref reader, "dueDayOfMonth", nameof(DateDrivenPaymentTerm));
                }
                else if (JsonReaderHelper.MatchesProperty(propName, "cutoffDays", "cutoff_days", options, nameof(DateDrivenPaymentTerm.CutoffDays)))
                {
                    cutoffDays = JsonReaderHelper.ReadInt32(ref reader, "cutoffDays", nameof(DateDrivenPaymentTerm));
                }
                else if (JsonReaderHelper.MatchesProperty(propName, "monthsAfterInvoice", "months_after_invoice", options, nameof(DateDrivenPaymentTerm.MonthsAfterInvoice)))
                {
                    monthsAfterInvoice = JsonReaderHelper.ReadInt32(ref reader, "monthsAfterInvoice", nameof(DateDrivenPaymentTerm));
                }
                else if (JsonReaderHelper.MatchesProperty(propName, "discountDayOfMonth", "discount_day_of_month", options, nameof(DateDrivenPaymentTerm.DiscountDayOfMonth)))
                {
                    discountDayOfMonth = JsonReaderHelper.ReadNullableInt32(ref reader, "discountDayOfMonth", nameof(DateDrivenPaymentTerm));
                }
                else if (JsonReaderHelper.MatchesProperty(propName, "discountPercentage", "discount_percentage", options, nameof(DateDrivenPaymentTerm.DiscountPercentage)))
                {
                    discountPercentage = JsonReaderHelper.ReadNullableDecimal(ref reader, "discountPercentage", nameof(DateDrivenPaymentTerm));
                }
                else if (JsonReaderHelper.MatchesProperty(propName, "isEndOfMonth", "is_end_of_month", options, nameof(DateDrivenPaymentTerm.IsEndOfMonth)))
                {
                    isEndOfMonth = JsonReaderHelper.ReadBoolean(ref reader, "isEndOfMonth", nameof(DateDrivenPaymentTerm));
                    hasIsEndOfMonth = true;
                }
                else if (JsonReaderHelper.MatchesProperty(propName, "paymentPercentage", "payment_percentage", options, nameof(DateDrivenPaymentTerm.PaymentPercentage)))
                {
                    paymentPercentage = JsonReaderHelper.ReadDecimal(ref reader, "paymentPercentage", nameof(DateDrivenPaymentTerm));
                }
                else
                {
                    JsonReaderHelper.SkipPropertyValue(ref reader, nameof(DateDrivenPaymentTerm));
                }
            }

            if (!dueDayOfMonth.HasValue && !(hasIsEndOfMonth && isEndOfMonth))
            {
                throw new JsonException("DateDrivenPaymentTerm JSON requires 'dueDayOfMonth' or 'isEndOfMonth': true.");
            }

            Result<DateDrivenPaymentTerm> result = DateDrivenPaymentTerm.Create(
                dueDayOfMonth ?? 31,
                cutoffDays,
                monthsAfterInvoice,
                discountDayOfMonth,
                discountPercentage,
                isEndOfMonth,
                paymentPercentage);
            if (result.IsFailure)
            {
                throw new JsonException($"Failed to deserialize DateDrivenPaymentTerm: {result.Error.Description}");
            }

            return result.Value;
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
        public override void Write(Utf8JsonWriter writer, DateDrivenPaymentTerm value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer, nameof(writer));
            if (value is null)
            {
                writer.WriteNullValue();
                return;
            }

            WriteDateDrivenTermProperties(writer, value, options, writeKind: false);
        }

        internal static void WriteDateDrivenTermProperties(Utf8JsonWriter writer, DateDrivenPaymentTerm value, JsonSerializerOptions options, bool writeKind)
        {
            writer.WriteStartObject();
            if (writeKind)
            {
                writer.WriteString(JsonReaderHelper.ResolvePropertyName(options, "Kind", "kind"), "dateDriven");
            }

            writer.WriteNumber(JsonReaderHelper.ResolvePropertyName(options, nameof(DateDrivenPaymentTerm.DueDayOfMonth), "dueDayOfMonth"), value.DueDayOfMonth);
            writer.WriteNumber(JsonReaderHelper.ResolvePropertyName(options, nameof(DateDrivenPaymentTerm.CutoffDays), "cutoffDays"), value.CutoffDays);
            writer.WriteNumber(JsonReaderHelper.ResolvePropertyName(options, nameof(DateDrivenPaymentTerm.MonthsAfterInvoice), "monthsAfterInvoice"), value.MonthsAfterInvoice);

            string discountDayProp = JsonReaderHelper.ResolvePropertyName(options, nameof(DateDrivenPaymentTerm.DiscountDayOfMonth), "discountDayOfMonth");
            if (value.DiscountDayOfMonth.HasValue)
            {
                writer.WriteNumber(discountDayProp, value.DiscountDayOfMonth.Value);
            }
            else
            {
                writer.WriteNull(discountDayProp);
            }

            string discountPctProp = JsonReaderHelper.ResolvePropertyName(options, nameof(DateDrivenPaymentTerm.DiscountPercentage), "discountPercentage");
            if (value.DiscountPercentage.HasValue)
            {
                writer.WriteNumber(discountPctProp, value.DiscountPercentage.Value);
            }
            else
            {
                writer.WriteNull(discountPctProp);
            }

            writer.WriteBoolean(JsonReaderHelper.ResolvePropertyName(options, nameof(DateDrivenPaymentTerm.IsEndOfMonth), "isEndOfMonth"), value.IsEndOfMonth);
            writer.WriteNumber(JsonReaderHelper.ResolvePropertyName(options, nameof(DateDrivenPaymentTerm.PaymentPercentage), "paymentPercentage"), value.PaymentPercentage);
            writer.WriteEndObject();
        }
    }

    private sealed class PaymentTermScheduleJsonConverter : JsonConverter<PaymentTermSchedule>
    {
        private static readonly StandardPaymentTermJsonConverter StandardConverter = new();
        private static readonly DateDrivenPaymentTermJsonConverter DateDrivenConverter = new();

        public override bool HandleNull => true;

        /// <inheritdoc />
        /// <exception cref="JsonException">The JSON payload is malformed or fails <see cref="PaymentTermSchedule"/> validation.</exception>
        public override PaymentTermSchedule? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                return null;
            }

            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new JsonException($"Expected StartObject token when deserializing PaymentTermSchedule, got '{reader.TokenType}'.");
            }

            Utf8JsonReader lookahead = reader;
            bool isDateDriven = false;
            while (JsonReaderHelper.ReadSkippingComments(ref lookahead))
            {
                if (lookahead.TokenType == JsonTokenType.EndObject)
                {
                    break;
                }

                if (lookahead.TokenType == JsonTokenType.PropertyName)
                {
                    string? prop = lookahead.GetString();
                    if (string.Equals(prop, "kind", StringComparison.OrdinalIgnoreCase))
                    {
                        string? kind = JsonReaderHelper.ReadNullableString(ref lookahead, "kind", nameof(PaymentTermSchedule));
                        isDateDriven = string.Equals(kind, "dateDriven", StringComparison.OrdinalIgnoreCase);
                        break;
                    }

                    if (JsonReaderHelper.MatchesProperty(prop, "dueDayOfMonth", "due_day_of_month", options, nameof(DateDrivenPaymentTerm.DueDayOfMonth)) ||
                        JsonReaderHelper.MatchesProperty(prop, "isEndOfMonth", "is_end_of_month", options, nameof(DateDrivenPaymentTerm.IsEndOfMonth)))
                    {
                        isDateDriven = true;
                        break;
                    }

                    JsonReaderHelper.SkipPropertyValue(ref lookahead, nameof(PaymentTermSchedule));
                }
            }

            return isDateDriven
                ? DateDrivenConverter.Read(ref reader, typeof(DateDrivenPaymentTerm), options)
                : StandardConverter.Read(ref reader, typeof(StandardPaymentTerm), options);
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
        /// <exception cref="JsonException"><paramref name="value"/> cannot be serialized due to missing payment term state.</exception>
        public override void Write(Utf8JsonWriter writer, PaymentTermSchedule value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer, nameof(writer));
            if (value is null)
            {
                writer.WriteNullValue();
                return;
            }

            if (value is StandardPaymentTerm standard)
            {
                StandardPaymentTermJsonConverter.WriteStandardTermProperties(writer, standard, options, writeKind: true);
                return;
            }

            if (value is DateDrivenPaymentTerm dateDriven)
            {
                DateDrivenPaymentTermJsonConverter.WriteDateDrivenTermProperties(writer, dateDriven, options, writeKind: true);
                return;
            }

            throw new JsonException($"Unsupported PaymentTermSchedule subtype '{value.GetType().Name}'.");
        }
    }

    private sealed class AotParsableJsonConverter<T> : JsonConverter<T>
        where T : IParsable<T>
    {
        private readonly Func<T, string>? _formatValue;
        private readonly Func<T, bool>? _isInitialized;

        public AotParsableJsonConverter(Func<T, string>? formatValue, Func<T, bool>? isInitialized)
        {
            _formatValue = formatValue;
            _isInitialized = isInitialized;
        }

        /// <inheritdoc />
        /// <exception cref="JsonException">The JSON token cannot be parsed into <typeparamref name="T"/>.</exception>
        public override T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                return default;
            }

            string? str;
            if (reader.TokenType == JsonTokenType.String)
            {
                str = reader.GetString();
            }
            else if (reader.TokenType == JsonTokenType.StartObject)
            {
                str = ReadCodeOrValueObjectPayload(ref reader, typeof(T).Name);
            }
            else
            {
                throw new JsonException($"Expected String or Object token when deserializing '{typeof(T).Name}', got '{reader.TokenType}'.");
            }

            if (str is null)
            {
                return default;
            }

            try
            {
                return T.Parse(str, CultureInfo.InvariantCulture);
            }
            catch (Exception ex) when (ex is not JsonException)
            {
                throw new JsonException($"Failed to deserialize '{typeof(T).Name}': {ex.Message}", ex);
            }
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
        /// <exception cref="JsonException"><paramref name="value"/> is an uninitialized default struct.</exception>
        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer, nameof(writer));
            if (value is null)
            {
                writer.WriteNullValue();
                return;
            }

            if (typeof(T).IsValueType)
            {
                bool initialized = _isInitialized is not null
                    ? _isInitialized(value)
                    : !EqualityComparer<T>.Default.Equals(value, default!);
                if (!initialized)
                {
                    throw new JsonException(JsonReaderHelper.UninitializedStructMessage);
                }
            }

            string? formatted = _formatValue is not null ? _formatValue(value) : value.ToString();
            writer.WriteStringValue(formatted ?? string.Empty);
        }
    }

    private sealed class ParsableJsonConverter<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T> : JsonConverter<T>
        where T : IParsable<T>
    {
        private readonly Func<T, bool>? _isInitializedGetter = ResolveIsInitializedGetter();
        private readonly Func<T, string>? _sensitiveRawValueGetter = ResolveSensitiveRawValueGetter();

        /// <inheritdoc />
        /// <exception cref="JsonException">The JSON token cannot be parsed into <typeparamref name="T"/>.</exception>
        public override T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                return default;
            }

            string? str;
            if (reader.TokenType == JsonTokenType.String)
            {
                str = reader.GetString();
            }
            else if (reader.TokenType == JsonTokenType.StartObject)
            {
                str = ReadCodeOrValueObjectPayload(ref reader, typeof(T).Name);
            }
            else
            {
                throw new JsonException($"Expected String or Object token when deserializing '{typeof(T).Name}', got '{reader.TokenType}'.");
            }

            if (str is null)
            {
                return default;
            }

            try
            {
                return T.Parse(str, CultureInfo.InvariantCulture);
            }
            catch (Exception ex) when (ex is not JsonException)
            {
                throw new JsonException($"Failed to deserialize '{typeof(T).Name}': {ex.Message}", ex);
            }
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
        /// <exception cref="JsonException"><paramref name="value"/> is an uninitialized default struct.</exception>
        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer, nameof(writer));
            if (value is null)
            {
                writer.WriteNullValue();
                return;
            }

            if (typeof(T).IsValueType)
            {
                bool initialized = _isInitializedGetter is not null
                    ? _isInitializedGetter(value)
                    : !EqualityComparer<T>.Default.Equals(value, default!);
                if (!initialized)
                {
                    throw new JsonException(JsonReaderHelper.UninitializedStructMessage);
                }
            }

            string? serialized = _sensitiveRawValueGetter is not null
                ? _sensitiveRawValueGetter(value)
                : value.ToString();
            writer.WriteStringValue(serialized ?? string.Empty);
        }

        private static Func<T, bool>? ResolveIsInitializedGetter()
        {
            if (!typeof(T).IsValueType)
            {
                return null;
            }

            PropertyInfo? prop = typeof(T).GetProperty("IsInitialized", BindingFlags.Public | BindingFlags.Instance);
            if (prop?.PropertyType == typeof(bool) && prop.GetMethod is not null)
            {
                return static v => (bool)typeof(T).GetProperty("IsInitialized", BindingFlags.Public | BindingFlags.Instance)!.GetValue(v)!;
            }

            return null;
        }

        private static Func<T, string>? ResolveSensitiveRawValueGetter()
        {
            if (!typeof(T).IsDefined(typeof(SensitiveDataAttribute), inherit: true))
            {
                return null;
            }

            PropertyInfo? valueProp = typeof(T).GetProperty("Value", BindingFlags.Public | BindingFlags.Instance);
            if (valueProp?.PropertyType == typeof(string) && valueProp.GetMethod is not null)
            {
                if (!typeof(T).IsValueType)
                {
                    return (Func<T, string>)Delegate.CreateDelegate(typeof(Func<T, string>), valueProp.GetMethod);
                }

                return static v => (string?)typeof(T).GetProperty("Value", BindingFlags.Public | BindingFlags.Instance)!.GetValue(v) ?? string.Empty;
            }

            return null;
        }
    }

    private sealed class CompositeValueObjectJsonConverter<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.PublicProperties)] T> : JsonConverter<T>
    {
        private readonly MethodInfo _createMethod;
        private readonly ParameterInfo[] _parameters;
        private readonly PropertyInfo[] _properties;
        private readonly PropertyInfo? _isInitializedProperty;

        /// <summary>
        /// Initializes the dynamic composite Value Object converter.
        /// </summary>
        /// <exception cref="InvalidOperationException">No suitable static <c>Create</c> factory method could be resolved on <typeparamref name="T"/>.</exception>
        public CompositeValueObjectJsonConverter()
        {
            Type targetType = typeof(T);
            MethodInfo[] methods = targetType.GetMethods(BindingFlags.Public | BindingFlags.Static);
            MethodInfo? bestCreate = null;
            int maxParams = -1;

            foreach (MethodInfo method in methods)
            {
                if (string.Equals(method.Name, "Create", StringComparison.Ordinal) &&
                    method.ReturnType.IsGenericType &&
                    method.ReturnType.GetGenericTypeDefinition() == typeof(Result<>) &&
                    method.ReturnType.GetGenericArguments()[0] == targetType)
                {
                    ParameterInfo[] pars = method.GetParameters();
                    if (!HasByRefLikeParameter(pars) && pars.Length > maxParams)
                    {
                        maxParams = pars.Length;
                        bestCreate = method;
                    }
                }
            }

            _createMethod = bestCreate ?? throw new InvalidOperationException($"No suitable Create method found on {targetType.Name}.");
            _parameters = _createMethod.GetParameters();
            _properties = targetType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            _isInitializedProperty = targetType.IsValueType
                ? targetType.GetProperty("IsInitialized", BindingFlags.Public | BindingFlags.Instance)
                : null;
        }

        public override bool HandleNull => true;

        /// <inheritdoc />
        /// <exception cref="JsonException">The JSON object is malformed or fails <typeparamref name="T"/> invariant validation.</exception>
        [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Dynamic composite fallback deserializes constructor parameter types from JsonSerializerOptions preserved by the caller.")]
        [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Result<T> IsSuccess, Error, and Value members are preserved on the constructed generic Result<T> returned by Create.")]
        [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Dynamic composite fallback deserializes parameter types resolved through caller-supplied JsonSerializerOptions.")]
        public override T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                if (typeof(T).IsValueType)
                {
                    throw new JsonException($"Cannot deserialize null into non-nullable struct '{typeof(T).Name}'.");
                }

                return default;
            }

            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new JsonException($"Expected StartObject token when deserializing '{typeof(T).Name}', got '{reader.TokenType}'.");
            }

            using var doc = JsonDocument.ParseValue(ref reader);
            JsonElement root = doc.RootElement;

            int propCount = 0;
            foreach (JsonProperty _ in root.EnumerateObject())
            {
                propCount++;
                break;
            }

            if (propCount == 0)
            {
                throw new JsonException($"Cannot deserialize '{typeof(T).Name}' from empty JSON object '{{}}'. Invariants violated.");
            }

            var args = new object?[_parameters.Length];
            for (int i = 0; i < _parameters.Length; i++)
            {
                ParameterInfo param = _parameters[i];

                // Prevent untrusted JSON payloads from disabling internal validation flags (e.g., validateCheckDigit = false)
                if (param.ParameterType == typeof(bool) && param.HasDefaultValue && !HasMatchingProperty(param.Name))
                {
                    args[i] = param.DefaultValue;
                    continue;
                }

                JsonProperty? matchedProp = null;
                foreach (JsonProperty jsonProp in root.EnumerateObject())
                {
                    if (string.Equals(jsonProp.Name, param.Name, StringComparison.OrdinalIgnoreCase))
                    {
                        matchedProp = jsonProp;
                        break;
                    }
                }

                if (matchedProp.HasValue && matchedProp.Value.Value.ValueKind != JsonValueKind.Null)
                {
                    args[i] = JsonSerializer.Deserialize(matchedProp.Value.Value.GetRawText(), param.ParameterType, options);
                }
                else if (param.HasDefaultValue)
                {
                    args[i] = param.DefaultValue;
                }
                else if (Nullable.GetUnderlyingType(param.ParameterType) is not null || !param.ParameterType.IsValueType)
                {
                    args[i] = null;
                }
                else
                {
                    throw new JsonException($"Missing required property '{param.Name}' when deserializing '{typeof(T).Name}'.");
                }
            }

            object? invokeResult = _createMethod.Invoke(null, args);
            if (invokeResult is null)
            {
                throw new JsonException($"Create method returned null when deserializing '{typeof(T).Name}'.");
            }

            PropertyInfo isSuccessProp = invokeResult.GetType().GetProperty("IsSuccess")!;
            bool isSuccess = (bool)isSuccessProp.GetValue(invokeResult)!;
            if (!isSuccess)
            {
                PropertyInfo errorProp = invokeResult.GetType().GetProperty("Error")!;
                object error = errorProp.GetValue(invokeResult)!;
                PropertyInfo descProp = error.GetType().GetProperty("Description")!;
                string desc = (string)descProp.GetValue(error)!;
                throw new JsonException($"Failed to deserialize '{typeof(T).Name}': {desc}");
            }

            PropertyInfo valProp = invokeResult.GetType().GetProperty("Value")!;
            return (T?)valProp.GetValue(invokeResult);
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
        /// <exception cref="JsonException"><paramref name="value"/> is an uninitialized default struct.</exception>
        [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Dynamic composite fallback serializes property values using caller-supplied JsonSerializerOptions and preserved composite metadata.")]
        [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Dynamic composite fallback serializes property values using caller-supplied JsonSerializerOptions.")]
        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer, nameof(writer));
            if (value is null)
            {
                writer.WriteNullValue();
                return;
            }

            if (typeof(T).IsValueType)
            {
                bool initialized = _isInitializedProperty?.PropertyType == typeof(bool)
                    ? (bool)_isInitializedProperty.GetValue(value)!
                    : !EqualityComparer<T>.Default.Equals(value, default!);
                if (!initialized)
                {
                    throw new JsonException(JsonReaderHelper.UninitializedStructMessage);
                }
            }

            writer.WriteStartObject();

            foreach (ParameterInfo param in _parameters)
            {
                PropertyInfo? matchedProp = FindMatchingProperty(param.Name);
                if (matchedProp is not null)
                {
                    object? propVal = matchedProp.GetValue(value);
                    string propName = options.PropertyNamingPolicy?.ConvertName(matchedProp.Name) ??
                        string.Concat(char.ToLowerInvariant(matchedProp.Name[0]).ToString(CultureInfo.InvariantCulture), matchedProp.Name.Substring(1));

                    writer.WritePropertyName(propName);
                    if (propVal is null)
                    {
                        writer.WriteNullValue();
                    }
                    else
                    {
                        JsonSerializer.Serialize(writer, propVal, matchedProp.PropertyType, options);
                    }
                }
            }

            writer.WriteEndObject();
        }

        private bool HasMatchingProperty(string? parameterName) =>
            FindMatchingProperty(parameterName) is not null;

        private PropertyInfo? FindMatchingProperty(string? parameterName)
        {
            if (parameterName is null)
            {
                return null;
            }

            for (int i = 0; i < _properties.Length; i++)
            {
                if (string.Equals(_properties[i].Name, parameterName, StringComparison.OrdinalIgnoreCase))
                {
                    return _properties[i];
                }
            }

            return null;
        }
    }

    private static string FormatSafeErrorPreview<TVal>(TVal rawValue, bool isSensitive)
    {
        if (isSensitive)
        {
            return "[REDACTED]";
        }

        string text = rawValue?.ToString() ?? string.Empty;
        return text.Length <= 64 ? text : string.Concat(text.Substring(0, 64), "...");
    }

    private sealed class ReflectionSingleValueObjectJsonConverter<TSelf, TValue> : JsonConverter<TSelf>
        where TSelf : class
        where TValue : notnull
    {
        private readonly bool _isSensitive = Attribute.IsDefined(typeof(TSelf), typeof(SensitiveDataAttribute), inherit: true);
        private readonly MethodInfo? _createMethod;
        private readonly object?[]? _defaultArgsTemplate;

        [UnconditionalSuppressMessage("Trimming", "IL2065", Justification = "Dynamic SingleValueObject<TSelf, TValue> fallback resolves static Create on the caller-supplied concrete type.")]
        [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Dynamic SingleValueObject<TSelf, TValue> fallback resolves static Create on the caller-supplied concrete type.")]
        [UnconditionalSuppressMessage("Trimming", "IL2090", Justification = "Dynamic SingleValueObject<TSelf, TValue> fallback inspects public static Create overloads on TSelf.")]
        public ReflectionSingleValueObjectJsonConverter()
        {
            Type targetType = typeof(TSelf);
            if (targetType.IsAbstract && targetType.IsGenericType &&
                string.Equals(targetType.GetGenericTypeDefinition().Name, "SingleValueObject`2", StringComparison.Ordinal))
            {
                targetType = targetType.GetGenericArguments()[0];
            }

            MethodInfo? exact = targetType.GetMethod("Create", BindingFlags.Public | BindingFlags.Static, binder: null, types: new[] { typeof(TValue) }, modifiers: null);
            if (exact is not null)
            {
                _createMethod = exact;
                return;
            }

            MethodInfo[] methods = targetType.GetMethods(BindingFlags.Public | BindingFlags.Static);
            foreach (MethodInfo candidate in methods)
            {
                if (!string.Equals(candidate.Name, "Create", StringComparison.Ordinal))
                {
                    continue;
                }

                ParameterInfo[] pars = candidate.GetParameters();
                if (pars.Length >= 1 && pars[0].ParameterType == typeof(TValue) && AllTrailingParametersOptional(pars))
                {
                    _createMethod = candidate;
                    var template = new object?[pars.Length];
                    for (int i = 1; i < pars.Length; i++)
                    {
                        template[i] = pars[i].DefaultValue;
                    }

                    _defaultArgsTemplate = template;
                    break;
                }
            }
        }

        public override bool HandleNull => true;

        /// <inheritdoc />
        /// <exception cref="JsonException">The JSON payload cannot be converted into <typeparamref name="TSelf"/>.</exception>
        [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Converter lookup resolves TValue converter from caller-supplied JsonSerializerOptions.")]
        [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Result<TSelf> IsSuccess and Value properties are preserved on the Create return instance.")]
        [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Converter lookup resolves TValue converter from caller-supplied JsonSerializerOptions.")]
        public override TSelf? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                return null;
            }

            var valueConverter = (JsonConverter<TValue>)options.GetConverter(typeof(TValue));
            TValue? primitiveValue = valueConverter.Read(ref reader, typeof(TValue), options);
            if (primitiveValue is null)
            {
                return null;
            }

            if (_createMethod is not null)
            {
                object?[] args;
                if (_defaultArgsTemplate is null)
                {
                    args = new object?[] { primitiveValue };
                }
                else
                {
                    args = (object?[])_defaultArgsTemplate.Clone();
                    args[0] = primitiveValue;
                }

                object? result = _createMethod.Invoke(null, args);
                if (result is not null)
                {
                    PropertyInfo? isSuccessProp = result.GetType().GetProperty("IsSuccess");
                    if (isSuccessProp is not null && (bool)isSuccessProp.GetValue(result)!)
                    {
                        PropertyInfo? valueProp = result.GetType().GetProperty("Value");
                        return (TSelf?)valueProp?.GetValue(result);
                    }
                }
            }

            string safePreview = FormatSafeErrorPreview(primitiveValue, _isSensitive);
            throw new JsonException($"Cannot instantiate '{typeof(TSelf).Name}' from '{safePreview}'.");
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException"><paramref name="writer"/> is <see langword="null"/>.</exception>
        [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Converter lookup resolves TValue converter from caller-supplied JsonSerializerOptions.")]
        [UnconditionalSuppressMessage("Trimming", "IL2090", Justification = "Public Value property is preserved on SingleValueObject<TSelf, TValue>.")]
        [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Converter lookup resolves TValue converter from caller-supplied JsonSerializerOptions.")]
        public override void Write(Utf8JsonWriter writer, TSelf value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer, nameof(writer));
            if (value is null)
            {
                writer.WriteNullValue();
                return;
            }

            if (!_isSensitive && typeof(TValue) == typeof(string))
            {
                string canonical = value.ToString() ?? string.Empty;
                var strConverter = (JsonConverter<string>)options.GetConverter(typeof(string));
                strConverter.Write(writer, canonical, options);
                return;
            }

            PropertyInfo? prop = typeof(TSelf).GetProperty("Value");
            var rawValue = (TValue?)prop?.GetValue(value);

            var valueConverter = (JsonConverter<TValue>)options.GetConverter(typeof(TValue));
            valueConverter.Write(writer, rawValue!, options);
        }

        private static bool AllTrailingParametersOptional(ParameterInfo[] parameters)
        {
            for (int i = 1; i < parameters.Length; i++)
            {
                if (!parameters[i].HasDefaultValue)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
