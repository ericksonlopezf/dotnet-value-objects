// Copyright © Erickson Lopez. MIT License.
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EricksonLopez.ValueObjects.EntityFrameworkCore;

/// <summary>
/// Provides an Entity Framework Core <see cref="ValueConverter{TModel, TProvider}"/> for <see cref="Email"/>.
/// </summary>
public sealed class EmailValueConverter : ValueConverter<Email, string>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="EmailValueConverter"/> class.
    /// </summary>
    public EmailValueConverter()
        : base(
            email => CoreValueObjectFactories.EnsureInitialized(email, email.IsInitialized, email.Value),
            value => HydrateEmail(value))
    {
    }

    private static Email HydrateEmail(string value) =>
        CoreValueObjectFactories.Hydrate(value, static raw => Email.Create(raw));
}
