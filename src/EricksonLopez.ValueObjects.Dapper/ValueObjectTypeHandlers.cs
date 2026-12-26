// Copyright © Erickson Lopez. MIT License.

namespace EricksonLopez.ValueObjects.Dapper;

/// <summary>
/// Provides idempotent bulk registration of Dapper type handlers for all Core Value Objects.
/// </summary>
public static class ValueObjectTypeHandlers
{
    /// <summary>
    /// Registers Dapper type handlers idempotently for <see cref="CountryCode"/>, <see cref="PhysicalDimensions"/>,
    /// <see cref="MassWeight"/>, and all Core scalar and struct Value Objects.
    /// </summary>
    public static void RegisterAll() => ValueObjectTypeHandler.RegisterCoreHandlers();
}
