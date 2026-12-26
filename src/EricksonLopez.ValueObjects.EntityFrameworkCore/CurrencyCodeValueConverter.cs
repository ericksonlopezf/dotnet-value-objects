// Copyright © Erickson Lopez. MIT License.
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EricksonLopez.ValueObjects.EntityFrameworkCore;

/// <summary>
/// Provides an Entity Framework Core <see cref="ValueConverter{TModel, TProvider}"/> for <see cref="CurrencyCode"/>.
/// </summary>
public sealed class CurrencyCodeValueConverter : ValueConverter<CurrencyCode, string>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CurrencyCodeValueConverter"/> class.
    /// </summary>
    public CurrencyCodeValueConverter()
        : base(
            currency => CoreValueObjectFactories.EnsureInitialized(currency, currency.IsInitialized, currency.Value),
            value => CoreValueObjectFactories.Hydrate(value, CurrencyCode.Create))
    {
    }
}
