// Copyright © Erickson Lopez. MIT License.
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EricksonLopez.ValueObjects.EntityFrameworkCore;

/// <summary>
/// Provides an Entity Framework Core <see cref="ValueConverter{TModel, TProvider}"/> for <see cref="TaxRate"/>.
/// </summary>
public sealed class TaxRateValueConverter : ValueConverter<TaxRate, decimal>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TaxRateValueConverter"/> class.
    /// </summary>
    public TaxRateValueConverter()
        : base(
            tax => CoreValueObjectFactories.EnsureInitialized(tax, tax.IsInitialized, tax.Value),
            value => CoreValueObjectFactories.Hydrate(value, TaxRate.Create))
    {
    }
}
