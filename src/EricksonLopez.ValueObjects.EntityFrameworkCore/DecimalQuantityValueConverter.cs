// Copyright © Erickson Lopez. MIT License.
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EricksonLopez.ValueObjects.EntityFrameworkCore;

/// <summary>
/// Provides an Entity Framework Core <see cref="ValueConverter{TModel, TProvider}"/> for <see cref="DecimalQuantity"/>.
/// </summary>
public sealed class DecimalQuantityValueConverter : ValueConverter<DecimalQuantity, decimal>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DecimalQuantityValueConverter"/> class.
    /// </summary>
    public DecimalQuantityValueConverter()
        : base(
            qty => CoreValueObjectFactories.EnsureInitialized(qty, qty.IsInitialized, qty.Value),
            value => HydrateDecimalQuantity(value))
    {
    }

    private static DecimalQuantity HydrateDecimalQuantity(decimal value) =>
        CoreValueObjectFactories.Hydrate(value, static raw => DecimalQuantity.Create(raw));
}
