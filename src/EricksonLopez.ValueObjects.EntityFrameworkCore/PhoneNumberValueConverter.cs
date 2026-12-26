// Copyright © Erickson Lopez. MIT License.
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EricksonLopez.ValueObjects.EntityFrameworkCore;

/// <summary>
/// Provides an Entity Framework Core <see cref="ValueConverter{TModel, TProvider}"/> for <see cref="PhoneNumber"/>.
/// </summary>
public sealed class PhoneNumberValueConverter : ValueConverter<PhoneNumber, string>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PhoneNumberValueConverter"/> class.
    /// </summary>
    public PhoneNumberValueConverter()
        : base(
            phone => CoreValueObjectFactories.EnsureInitialized(phone, phone.IsInitialized, phone.Value),
            value => HydratePhoneNumber(value))
    {
    }

    private static PhoneNumber HydratePhoneNumber(string value) =>
        CoreValueObjectFactories.Hydrate(value, static raw => PhoneNumber.Create(raw));
}
