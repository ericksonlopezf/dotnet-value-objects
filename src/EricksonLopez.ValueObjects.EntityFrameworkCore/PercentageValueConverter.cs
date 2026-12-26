// Copyright © Erickson Lopez. MIT License.
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EricksonLopez.ValueObjects.EntityFrameworkCore;

/// <summary>
/// Provides an Entity Framework Core <see cref="ValueConverter{TModel, TProvider}"/> for <see cref="Percentage"/>.
/// </summary>
public sealed class PercentageValueConverter : ValueConverter<Percentage, decimal>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PercentageValueConverter"/> class.
    /// </summary>
    public PercentageValueConverter()
        : base(
            percentage => CoreValueObjectFactories.EnsureInitialized(percentage, percentage.IsInitialized, percentage.Value),
            value => CoreValueObjectFactories.Hydrate(value, Percentage.Create))
    {
    }
}
