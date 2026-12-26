// Copyright © Erickson Lopez. MIT License.
using System;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EricksonLopez.ValueObjects.EntityFrameworkCore;

/// <summary>
/// Provides an Entity Framework Core <see cref="ValueConverter{TModel, TProvider}"/> for <see cref="BusinessDate"/>.
/// </summary>
public sealed class BusinessDateValueConverter : ValueConverter<BusinessDate, DateOnly>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BusinessDateValueConverter"/> class.
    /// </summary>
    public BusinessDateValueConverter()
        : base(
            date => CoreValueObjectFactories.EnsureInitialized(date, date.IsInitialized, date.Value),
            value => CoreValueObjectFactories.Hydrate(value, BusinessDate.Create))
    {
    }
}
