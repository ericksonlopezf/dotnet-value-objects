// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Data;
using Dapper;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Dapper;

/// <summary>
/// Provides a Dapper type handler for struct-based Value Object types.
/// </summary>
/// <typeparam name="TVO">The Value Object struct type.</typeparam>
/// <typeparam name="TPrimitive">The underlying database primitive type.</typeparam>
public sealed class StructValueObjectTypeHandler<TVO, TPrimitive> : SqlMapper.TypeHandler<TVO>
    where TVO : struct, IValueObject
    where TPrimitive : notnull
{
    private static readonly bool IsSensitive = Attribute.IsDefined(typeof(TVO), typeof(SensitiveDataAttribute));
    private readonly Func<TPrimitive, Result<TVO>> _factory;
    private readonly Func<TVO, TPrimitive> _valueSelector;
    private readonly Func<TVO, bool> _isInitializedPredicate;

    /// <summary>
    /// Initializes a new instance of the <see cref="StructValueObjectTypeHandler{TVO, TPrimitive}"/> class.
    /// </summary>
    /// <param name="factory">The factory function that creates a Value Object struct from a primitive value.</param>
    /// <param name="valueSelector">The function that extracts the underlying primitive value from the Value Object struct.</param>
    /// <exception cref="ArgumentNullException"><paramref name="factory"/> or <paramref name="valueSelector"/> is <see langword="null"/>.</exception>
    public StructValueObjectTypeHandler(Func<TPrimitive, Result<TVO>> factory, Func<TVO, TPrimitive> valueSelector)
        : this(factory, valueSelector, isInitializedPredicate: null)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="StructValueObjectTypeHandler{TVO, TPrimitive}"/> class with an optional initialization guard predicate.
    /// </summary>
    /// <param name="factory">The factory function that creates a Value Object struct from a primitive value.</param>
    /// <param name="valueSelector">The function that extracts the underlying primitive value from the Value Object struct.</param>
    /// <param name="isInitializedPredicate">An optional predicate returning <see langword="true"/> when the struct instance is initialized; defaults to comparing against <c>default(TVO)</c>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="factory"/> or <paramref name="valueSelector"/> is <see langword="null"/>.</exception>
    public StructValueObjectTypeHandler(
        Func<TPrimitive, Result<TVO>> factory,
        Func<TVO, TPrimitive> valueSelector,
        Func<TVO, bool>? isInitializedPredicate)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
        _valueSelector = valueSelector ?? throw new ArgumentNullException(nameof(valueSelector));
        _isInitializedPredicate = isInitializedPredicate ?? (static v => !EqualityComparer<TVO>.Default.Equals(v, default));
    }

    /// <summary>
    /// Assigns the underlying primitive value of an initialized <typeparamref name="TVO"/> struct to a database parameter.
    /// </summary>
    /// <param name="parameter">The target database parameter.</param>
    /// <param name="value">The struct Value Object instance to persist.</param>
    /// <exception cref="ArgumentNullException"><paramref name="parameter"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="value"/> is an uninitialized <c>default</c> struct instance.</exception>
    public override void SetValue(IDbDataParameter parameter, TVO value)
    {
        ArgumentNullException.ThrowIfNull(parameter, nameof(parameter));

        if (!_isInitializedPredicate(value))
        {
            throw new InvalidOperationException($"Cannot persist an uninitialized '{typeof(TVO).Name}' (default) struct value.");
        }

        parameter.Value = _valueSelector(value);
    }

    /// <summary>
    /// Parses a database value into a validated <typeparamref name="TVO"/> struct instance.
    /// </summary>
    /// <param name="value">The raw database column value.</param>
    /// <returns>A validated <typeparamref name="TVO"/> struct instance.</returns>
    /// <exception cref="DataException"><paramref name="value"/> is <see langword="null"/>, <see cref="DBNull"/>, cannot be coerced to <typeparamref name="TPrimitive"/>, or violates <typeparamref name="TVO"/> invariants.</exception>
    public override TVO Parse(object value)
    {
        if (value is null or DBNull)
        {
            throw new DataException($"Cannot parse null database value into struct '{typeof(TVO).Name}'.");
        }

        TPrimitive converted = AdoNetValueCoercer.Coerce<TPrimitive>(value, typeof(TVO).Name, IsSensitive);
        Result<TVO> result = _factory(converted);
        if (result.IsFailure)
        {
            throw AdoNetValueCoercer.CreateMappingException(value, typeof(TVO).Name, IsSensitive, result.Error.Description);
        }

        return result.Value;
    }
}
