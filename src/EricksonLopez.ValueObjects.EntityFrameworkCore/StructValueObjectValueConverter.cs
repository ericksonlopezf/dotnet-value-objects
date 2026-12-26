// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using EricksonLopez.Result;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EricksonLopez.ValueObjects.EntityFrameworkCore;

/// <summary>
/// Provides a reflection-free, NativeAOT-safe Entity Framework Core <see cref="ValueConverter{TModel, TProvider}"/>
/// for stack-allocated struct Value Objects with uninitialized-default persistence protection.
/// </summary>
/// <typeparam name="TVO">The concrete struct Value Object type.</typeparam>
/// <typeparam name="TValue">The underlying database primitive type.</typeparam>
public class StructValueObjectValueConverter<TVO, TValue> : ValueConverter<TVO, TValue>
    where TVO : struct, IValueObject
    where TValue : notnull
{
    /// <summary>
    /// Initializes a new instance of the <see cref="StructValueObjectValueConverter{TVO, TValue}"/> class.
    /// </summary>
    /// <param name="valueSelector">The delegate extracting the underlying primitive value from an initialized <typeparamref name="TVO"/>.</param>
    /// <param name="factory">The domain factory delegate validating and constructing <typeparamref name="TVO"/> from <typeparamref name="TValue"/>.</param>
    /// <param name="isInitializedPredicate">An optional predicate returning <see langword="true"/> when the struct is initialized; defaults to non-default structural inequality.</param>
    /// <exception cref="ArgumentNullException"><paramref name="valueSelector"/> or <paramref name="factory"/> is <see langword="null"/>.</exception>
    public StructValueObjectValueConverter(
        Func<TVO, TValue> valueSelector,
        Func<TValue, Result<TVO>> factory,
        Func<TVO, bool>? isInitializedPredicate = null)
        : base(
            vo => ConvertToProviderCore(vo, valueSelector, isInitializedPredicate),
            raw => CoreValueObjectFactories.Hydrate(raw, factory))
    {
        ArgumentNullException.ThrowIfNull(valueSelector);
        ArgumentNullException.ThrowIfNull(factory);
    }

    private static TValue ConvertToProviderCore(
        TVO value,
        Func<TVO, TValue> valueSelector,
        Func<TVO, bool>? isInitializedPredicate)
    {
        bool initialized = isInitializedPredicate is not null
            ? isInitializedPredicate(value)
            : !EqualityComparer<TVO>.Default.Equals(value, default);
        return CoreValueObjectFactories.EnsureInitialized(value, initialized, valueSelector(value));
    }
}
