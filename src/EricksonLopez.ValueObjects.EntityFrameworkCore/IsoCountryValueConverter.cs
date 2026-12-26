// Copyright © Erickson Lopez. MIT License.
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EricksonLopez.ValueObjects.EntityFrameworkCore;

/// <summary>
/// Provides an Entity Framework Core <see cref="ValueConverter{TModel, TProvider}"/> for <see cref="IsoCountry"/>.
/// </summary>
public sealed class IsoCountryValueConverter : ValueConverter<IsoCountry, string>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="IsoCountryValueConverter"/> class.
    /// </summary>
    public IsoCountryValueConverter()
        : base(
            country => country.Alpha2,
            value => CoreValueObjectFactories.Hydrate(value, IsoCountry.FromCode))
    {
    }
}
