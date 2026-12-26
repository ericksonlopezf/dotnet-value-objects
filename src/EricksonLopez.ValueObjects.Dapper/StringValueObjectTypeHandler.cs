// Copyright © Erickson Lopez. MIT License.
using System;
using System.Data;
using System.Diagnostics.CodeAnalysis;
using Dapper;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Dapper;

/// <summary>
/// Provides a Dapper type handler for <see cref="StringValueObject{TSelf}"/> types.
/// </summary>
/// <typeparam name="TVO">The string-backed Value Object type.</typeparam>
public sealed class StringValueObjectTypeHandler<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TVO> : SqlMapper.TypeHandler<TVO>
    where TVO : StringValueObject<TVO>
{
    private static readonly bool IsSensitive = Attribute.IsDefined(typeof(TVO), typeof(SensitiveDataAttribute));
    private readonly Func<string, Result<TVO>> _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="StringValueObjectTypeHandler{TVO}"/> class.
    /// </summary>
    /// <param name="factory">The factory function that creates a string Value Object from a database string value.</param>
    /// <exception cref="ArgumentNullException"><paramref name="factory"/> is <see langword="null"/>.</exception>
    public StringValueObjectTypeHandler(Func<string, Result<TVO>> factory)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
    }

    /// <summary>
    /// Assigns the underlying string value of <paramref name="value"/>, or <see cref="DBNull.Value"/> when <see langword="null"/>, to a database parameter.
    /// </summary>
    /// <param name="parameter">The target database parameter.</param>
    /// <param name="value">The Value Object instance to persist, or <see langword="null"/>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="parameter"/> is <see langword="null"/>.</exception>
    public override void SetValue(IDbDataParameter parameter, TVO? value)
    {
        ArgumentNullException.ThrowIfNull(parameter, nameof(parameter));
        parameter.Value = value is null ? DBNull.Value : value.Value;
    }

    /// <summary>
    /// Parses a database value into a validated <typeparamref name="TVO"/> instance, or <see langword="null"/> when the database value is <see langword="null"/> or <see cref="DBNull"/>.
    /// </summary>
    /// <param name="value">The raw database column value.</param>
    /// <returns>A validated <typeparamref name="TVO"/> instance, or <see langword="null"/> when <paramref name="value"/> is <see langword="null"/> or <see cref="DBNull"/>.</returns>
    /// <exception cref="DataException"><paramref name="value"/> cannot be coerced to <see cref="string"/> or violates <typeparamref name="TVO"/> invariants.</exception>
    public override TVO? Parse(object value)
    {
        if (value is null or DBNull)
        {
            return null;
        }

        string converted = AdoNetValueCoercer.Coerce<string>(value, typeof(TVO).Name, IsSensitive);
        Result<TVO> result = _factory(converted);
        if (result.IsFailure)
        {
            throw AdoNetValueCoercer.CreateMappingException(value, typeof(TVO).Name, IsSensitive, result.Error.Description);
        }

        return result.Value;
    }
}
