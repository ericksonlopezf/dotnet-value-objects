// Copyright © Erickson Lopez. MIT License.
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EricksonLopez.ValueObjects.EntityFrameworkCore;

/// <summary>
/// Provides an Entity Framework Core <see cref="ValueConverter{TModel, TProvider}"/> for <see cref="DiscountRate"/>.
/// </summary>
public sealed class DiscountRateValueConverter : ValueConverter<DiscountRate, decimal>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DiscountRateValueConverter"/> class.
    /// </summary>
    public DiscountRateValueConverter()
        : base(
            discount => CoreValueObjectFactories.EnsureInitialized(discount, discount.IsInitialized, discount.Value),
            value => CoreValueObjectFactories.Hydrate(value, DiscountRate.Create))
    {
    }
}
