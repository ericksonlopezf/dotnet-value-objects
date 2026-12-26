// Copyright © Erickson Lopez. MIT License.
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EricksonLopez.ValueObjects.EntityFrameworkCore;

/// <summary>
/// Provides an Entity Framework Core <see cref="ValueConverter{TModel, TProvider}"/> for <see cref="CountryCode"/>.
/// </summary>
public sealed class CountryCodeValueConverter : ValueConverter<CountryCode, string>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CountryCodeValueConverter"/> class.
    /// </summary>
    public CountryCodeValueConverter()
        : base(
            code => CoreValueObjectFactories.EnsureInitialized(code, code.IsInitialized, code.Value),
            value => HydrateCountryCode(value))
    {
    }

    private static CountryCode HydrateCountryCode(string value) =>
        CoreValueObjectFactories.Hydrate(value, static raw => CountryCode.Create(raw));
}
