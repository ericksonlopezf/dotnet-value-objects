// Copyright © Erickson Lopez. MIT License.
using System.Text.Json.Serialization;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Samples.Support;

/// <summary>
/// Native AOT transfer payload composed of core Value Objects and source-generated types.
/// </summary>
public sealed record ShowcaseAotPayload(
    ShipmentTag Tag,
    WarehouseZoneCode Zone,
    Email ContactEmail,
    PhoneNumber ContactPhone,
    CurrencyCode Currency,
    Percentage DiscountPct,
    BusinessDate ScheduledDate);

/// <summary>
/// Compile-time System.Text.Json <see cref="JsonSerializerContext"/> enabling reflection-free
/// Native AOT serialization of Showcase payloads and Value Objects.
/// </summary>
[JsonSourceGenerationOptions(WriteIndented = false)]
[JsonSerializable(typeof(ShowcaseAotPayload))]
[JsonSerializable(typeof(Money))]
[JsonSerializable(typeof(Address))]
[JsonSerializable(typeof(FullName))]
[JsonSerializable(typeof(ExchangeRate))]
[JsonSerializable(typeof(PhysicalDimensions))]
[JsonSerializable(typeof(Range<int>))]
public partial class ShowcaseJsonContext : JsonSerializerContext
{
}
