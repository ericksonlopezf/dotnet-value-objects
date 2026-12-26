// Copyright © Erickson Lopez. MIT License.
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EricksonLopez.ValueObjects.EntityFrameworkCore;

/// <summary>
/// Provides an Entity Framework Core <see cref="ValueConverter{TModel, TProvider}"/> for <see cref="Quantity"/>.
/// </summary>
public sealed class QuantityValueConverter : ValueConverter<Quantity, int>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="QuantityValueConverter"/> class.
    /// </summary>
    public QuantityValueConverter()
        : base(
            qty => CoreValueObjectFactories.EnsureInitialized(qty, qty.IsInitialized, qty.Value),
            value => CoreValueObjectFactories.Hydrate(value, Quantity.Create))
    {
    }
}
