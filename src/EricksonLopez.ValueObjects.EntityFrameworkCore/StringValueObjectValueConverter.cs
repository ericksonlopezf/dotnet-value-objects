// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.CodeAnalysis;

namespace EricksonLopez.ValueObjects.EntityFrameworkCore;

/// <summary>
/// Provides an Entity Framework Core <see cref="Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter{TModel, TProvider}"/> for <see cref="StringValueObject{TSelf}"/> types.
/// </summary>
/// <typeparam name="TVO">The concrete StringValueObject type.</typeparam>
public class StringValueObjectValueConverter<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TVO>
    : SingleValueObjectValueConverter<TVO, string>
    where TVO : StringValueObject<TVO>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="StringValueObjectValueConverter{TVO}"/> class using cached validated factory resolution.
    /// </summary>
    /// <exception cref="InvalidOperationException">No valid <c>Create</c>, <c>Parse</c>, or public constructor is available on <typeparamref name="TVO"/>.</exception>
    public StringValueObjectValueConverter()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="StringValueObjectValueConverter{TVO}"/> class with a custom factory delegate.
    /// </summary>
    /// <param name="factory">The delegate used to instantiate the string value object from its underlying string value.</param>
    /// <exception cref="ArgumentNullException"><paramref name="factory"/> is <see langword="null"/>.</exception>
    public StringValueObjectValueConverter(Func<string, TVO> factory)
        : base(factory)
    {
    }
}
