// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Samples.Support;

/// <summary>
/// Compile-time source-generated struct Value Object demonstrating
/// <see cref="ValueObjectAttribute"/> synthesis of <see cref="IParsable{TSelf}"/>,
/// <see cref="ISpanParsable{TSelf}"/>, explicit conversion operators,
/// Native AOT <c>JsonConverter</c>, Dapper <c>TypeHandler</c>, and EF Core <c>ValueConverter</c>.
/// </summary>
[ValueObject(GenerateConversionOperators = true, GeneratePersistenceHooks = true)]
public readonly partial record struct ShipmentTag
{
    /// <summary>Gets the normalized uppercase shipment tag value.</summary>
    public string Value { get; }

    /// <summary>Gets a value indicating whether this instance was initialized via <see cref="Create"/>.</summary>
    public bool IsInitialized { get; }

    private ShipmentTag(string value)
    {
        Value = value;
        IsInitialized = true;
    }

    /// <summary>Creates a validated <see cref="ShipmentTag"/> prefixed with <c>SHP-</c>.</summary>
    public static Result<ShipmentTag> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Result<ShipmentTag>.Failure(Error.Validation(
                "ShipmentTag.Required",
                "Shipment tag is required."));
        }

        string normalized = value.Trim().ToUpperInvariant();
        if (!normalized.StartsWith("SHP-", StringComparison.Ordinal) || normalized.Length < 8)
        {
            return Result<ShipmentTag>.Failure(Error.Validation(
                "ShipmentTag.InvalidFormat",
                "Shipment tag must start with 'SHP-' and contain at least 8 characters."));
        }

        return Result<ShipmentTag>.Success(new ShipmentTag(normalized));
    }

    /// <inheritdoc />
    public override string ToString() => Value ?? string.Empty;
}

/// <summary>
/// Compile-time source-generated reference-type <see cref="StringValueObject{TSelf}"/>
/// demonstrating <see cref="ValueObjectAttribute"/> integration with Roslyn analyzers
/// (<c>ELVO001</c>–<c>ELVO004</c>).
/// </summary>
[ValueObject(GenerateConversionOperators = false, GeneratePersistenceHooks = true)]
public sealed partial record WarehouseZoneCode : StringValueObject<WarehouseZoneCode>
{
    private WarehouseZoneCode(string value) : base(value) { }

    /// <summary>Creates a validated warehouse zone code (e.g. <c>ZONE-A1</c>).</summary>
    public static Result<WarehouseZoneCode> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Result<WarehouseZoneCode>.Failure(Error.Validation(
                "WarehouseZoneCode.Required",
                "Warehouse zone code is required."));
        }

        string normalized = value.Trim().ToUpperInvariant();
        if (!normalized.StartsWith("ZONE-", StringComparison.Ordinal))
        {
            return Result<WarehouseZoneCode>.Failure(Error.Validation(
                "WarehouseZoneCode.InvalidPrefix",
                "Warehouse zone code must start with 'ZONE-'."));
        }

        return Result<WarehouseZoneCode>.Success(new WarehouseZoneCode(normalized));
    }
}
