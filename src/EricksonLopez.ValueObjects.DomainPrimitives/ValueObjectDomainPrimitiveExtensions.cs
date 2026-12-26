// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.DomainPrimitives;

/// <summary>
/// Provides bidirectional extension methods for converting between Value Objects, <see cref="IDomainPrimitive{TSelf, TValue}"/>, and <see cref="IStrongId{TSelf, TValue}"/>.
/// </summary>
public static class ValueObjectDomainPrimitiveExtensions
{
    /// <summary>
    /// Attempts to instantiate a domain primitive from the raw value of a single-value value object.
    /// </summary>
    /// <typeparam name="TSelf">The concrete value object type.</typeparam>
    /// <typeparam name="TValue">The underlying value type.</typeparam>
    /// <typeparam name="TPrimitive">The target domain primitive type.</typeparam>
    /// <param name="valueObject">The source value object to convert.</param>
    /// <returns>A <see cref="Result{TPrimitive}"/> containing the created primitive or a validation error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="valueObject"/> is <see langword="null"/>.</exception>
    public static Result<TPrimitive> ToDomainPrimitive<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TSelf, TValue, TPrimitive>(
        this SingleValueObject<TSelf, TValue> valueObject)
        where TSelf : SingleValueObject<TSelf, TValue>
        where TValue : notnull
        where TPrimitive : struct, IDomainPrimitive<TPrimitive, TValue>
    {
        ArgumentNullException.ThrowIfNull(valueObject);

        if (TPrimitive.TryCreate(valueObject.Value, out var primitive, out var validationError))
        {
            return Result<TPrimitive>.Success(primitive);
        }

        var error = validationError.ToError() ?? Error.Validation("DomainPrimitive.Invalid", "Invalid domain primitive value.");
        return Result<TPrimitive>.Failure(error);
    }

    /// <summary>
    /// Attempts to instantiate a domain primitive from a struct-based value object using the specified value extractor.
    /// </summary>
    /// <typeparam name="TVo">The struct value object type.</typeparam>
    /// <typeparam name="TValue">The underlying value type.</typeparam>
    /// <typeparam name="TPrimitive">The target domain primitive type.</typeparam>
    /// <param name="valueObject">The source struct value object to convert.</param>
    /// <param name="valueSelector">The delegate extracting the underlying raw value from <paramref name="valueObject"/>.</param>
    /// <returns>A <see cref="Result{TPrimitive}"/> containing the created primitive or a validation error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="valueSelector"/> is <see langword="null"/>.</exception>
    public static Result<TPrimitive> ToDomainPrimitive<TVo, TValue, TPrimitive>(
        this TVo valueObject,
        Func<TVo, TValue> valueSelector)
        where TVo : struct, IValueObject<TVo>
        where TValue : notnull
        where TPrimitive : struct, IDomainPrimitive<TPrimitive, TValue>
    {
        ArgumentNullException.ThrowIfNull(valueSelector);

        if (EqualityComparer<TVo>.Default.Equals(valueObject, default))
        {
            return Result<TPrimitive>.Failure(Error.Validation(
                "ValueObject.Uninitialized",
                $"Cannot convert an uninitialized '{typeof(TVo).Name}' value object."));
        }

        if (TPrimitive.TryCreate(valueSelector(valueObject), out var primitive, out var validationError))
        {
            return Result<TPrimitive>.Success(primitive);
        }

        var error = validationError.ToError() ?? Error.Validation("DomainPrimitive.Invalid", "Invalid domain primitive value.");
        return Result<TPrimitive>.Failure(error);
    }

    /// <summary>
    /// Converts a strongly-typed ID value object to an <see cref="IStrongId{TSelf, TValue}"/>.
    /// </summary>
    /// <typeparam name="TSelf">The concrete value object type.</typeparam>
    /// <typeparam name="TValue">The underlying ID value type.</typeparam>
    /// <typeparam name="TStrongId">The target strong ID type.</typeparam>
    /// <param name="valueObject">The source value object to convert.</param>
    /// <returns>A <see cref="Result{TStrongId}"/> containing the created strong ID or a validation error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="valueObject"/> is <see langword="null"/>.</exception>
    public static Result<TStrongId> ToStrongId<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TSelf, TValue, TStrongId>(
        this SingleValueObject<TSelf, TValue> valueObject)
        where TSelf : SingleValueObject<TSelf, TValue>
        where TValue : notnull
        where TStrongId : struct, IStrongId<TStrongId, TValue>
    {
        ArgumentNullException.ThrowIfNull(valueObject);

        if (TStrongId.TryCreate(valueObject.Value, out var strongId, out var validationError))
        {
            return Result<TStrongId>.Success(strongId);
        }

        var error = validationError.ToError() ?? Error.Validation("StrongId.Invalid", "Invalid strong ID value.");
        return Result<TStrongId>.Failure(error);
    }

    /// <summary>
    /// Converts a struct-based value object to an <see cref="IStrongId{TSelf, TValue}"/> using the specified value extractor.
    /// </summary>
    /// <typeparam name="TVo">The struct value object type.</typeparam>
    /// <typeparam name="TValue">The underlying ID value type.</typeparam>
    /// <typeparam name="TStrongId">The target strong ID type.</typeparam>
    /// <param name="valueObject">The source struct value object to convert.</param>
    /// <param name="valueSelector">The delegate extracting the underlying raw ID value from <paramref name="valueObject"/>.</param>
    /// <returns>A <see cref="Result{TStrongId}"/> containing the created strong ID or a validation error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="valueSelector"/> is <see langword="null"/>.</exception>
    public static Result<TStrongId> ToStrongId<TVo, TValue, TStrongId>(
        this TVo valueObject,
        Func<TVo, TValue> valueSelector)
        where TVo : struct, IValueObject<TVo>
        where TValue : notnull
        where TStrongId : struct, IStrongId<TStrongId, TValue>
    {
        ArgumentNullException.ThrowIfNull(valueSelector);

        if (EqualityComparer<TVo>.Default.Equals(valueObject, default))
        {
            return Result<TStrongId>.Failure(Error.Validation(
                "ValueObject.Uninitialized",
                $"Cannot convert an uninitialized '{typeof(TVo).Name}' value object."));
        }

        if (TStrongId.TryCreate(valueSelector(valueObject), out var strongId, out var validationError))
        {
            return Result<TStrongId>.Success(strongId);
        }

        var error = validationError.ToError() ?? Error.Validation("StrongId.Invalid", "Invalid strong ID value.");
        return Result<TStrongId>.Failure(error);
    }

    /// <summary>
    /// Converts an <see cref="IDomainPrimitive{TPrimitive, TValue}"/> instance into a validated Value Object using the specified domain factory.
    /// </summary>
    /// <typeparam name="TPrimitive">The source domain primitive type.</typeparam>
    /// <typeparam name="TValue">The underlying raw value type.</typeparam>
    /// <typeparam name="TValueObject">The target Value Object type.</typeparam>
    /// <param name="primitive">The domain primitive instance to convert.</param>
    /// <param name="factory">The Value Object factory delegate used to validate and instantiate <typeparamref name="TValueObject"/>.</param>
    /// <returns>A <see cref="Result{TValueObject}"/> containing the created Value Object, or a validation error when <paramref name="primitive"/> is uninitialized (<c>IsDefault</c>) or fails factory validation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="primitive"/> or <paramref name="factory"/> is <see langword="null"/>.</exception>
    public static Result<TValueObject> ToValueObject<TPrimitive, TValue, TValueObject>(
        this IDomainPrimitive<TPrimitive, TValue> primitive,
        Func<TValue, Result<TValueObject>> factory)
        where TPrimitive : struct, IDomainPrimitive<TPrimitive, TValue>
        where TValue : notnull
    {
        ArgumentNullException.ThrowIfNull(primitive);
        ArgumentNullException.ThrowIfNull(factory);

        if (primitive.IsDefault)
        {
            return Result<TValueObject>.Failure(Error.Validation(
                "DomainPrimitive.Uninitialized",
                $"Cannot convert an uninitialized '{TPrimitive.PrimitiveName}' domain primitive."));
        }

        return factory(primitive.Value);
    }

    /// <summary>
    /// Converts a struct-based <see cref="IDomainPrimitive{TPrimitive, TValue}"/> instance into a validated Value Object without boxing.
    /// </summary>
    /// <typeparam name="TPrimitive">The source struct domain primitive type.</typeparam>
    /// <typeparam name="TValue">The underlying raw value type.</typeparam>
    /// <typeparam name="TValueObject">The target Value Object type.</typeparam>
    /// <param name="primitive">The struct domain primitive instance to convert without boxing.</param>
    /// <param name="factory">The Value Object factory delegate used to validate and instantiate <typeparamref name="TValueObject"/>.</param>
    /// <returns>A <see cref="Result{TValueObject}"/> containing the created Value Object, or a validation error when <paramref name="primitive"/> is uninitialized (<c>IsDefault</c>) or fails factory validation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="factory"/> is <see langword="null"/>.</exception>
    public static Result<TValueObject> FromDomainPrimitive<TPrimitive, TValue, TValueObject>(
        this TPrimitive primitive,
        Func<TValue, Result<TValueObject>> factory)
        where TPrimitive : struct, IDomainPrimitive<TPrimitive, TValue>
        where TValue : notnull
    {
        ArgumentNullException.ThrowIfNull(factory);

        if (primitive.IsDefault)
        {
            return Result<TValueObject>.Failure(Error.Validation(
                "DomainPrimitive.Uninitialized",
                $"Cannot convert an uninitialized '{TPrimitive.PrimitiveName}' domain primitive."));
        }

        return factory(primitive.Value);
    }

    /// <summary>
    /// Converts an <see cref="IStrongId{TStrongId, TValue}"/> instance into a validated Value Object using the specified domain factory.
    /// </summary>
    /// <typeparam name="TStrongId">The source strongly-typed ID type.</typeparam>
    /// <typeparam name="TValue">The underlying raw ID value type.</typeparam>
    /// <typeparam name="TValueObject">The target Value Object type.</typeparam>
    /// <param name="strongId">The strong ID instance to convert.</param>
    /// <param name="factory">The Value Object factory delegate used to validate and instantiate <typeparamref name="TValueObject"/>.</param>
    /// <returns>A <see cref="Result{TValueObject}"/> containing the created Value Object, or a validation error when <paramref name="strongId"/> is uninitialized (<c>IsDefault</c>) or fails factory validation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="strongId"/> or <paramref name="factory"/> is <see langword="null"/>.</exception>
    public static Result<TValueObject> ToValueObject<TStrongId, TValue, TValueObject>(
        this IStrongId<TStrongId, TValue> strongId,
        Func<TValue, Result<TValueObject>> factory)
        where TStrongId : struct, IStrongId<TStrongId, TValue>
        where TValue : notnull
    {
        ArgumentNullException.ThrowIfNull(strongId);
        ArgumentNullException.ThrowIfNull(factory);

        if (strongId.IsDefault)
        {
            return Result<TValueObject>.Failure(Error.Validation(
                "StrongId.Uninitialized",
                $"Cannot convert an uninitialized '{TStrongId.PrimitiveName}' strong ID."));
        }

        return factory(strongId.Value);
    }

    /// <summary>
    /// Converts a struct-based <see cref="IStrongId{TStrongId, TValue}"/> instance into a validated Value Object without boxing.
    /// </summary>
    /// <typeparam name="TStrongId">The source struct strongly-typed ID type.</typeparam>
    /// <typeparam name="TValue">The underlying raw ID value type.</typeparam>
    /// <typeparam name="TValueObject">The target Value Object type.</typeparam>
    /// <param name="strongId">The struct strong ID instance to convert without boxing.</param>
    /// <param name="factory">The Value Object factory delegate used to validate and instantiate <typeparamref name="TValueObject"/>.</param>
    /// <returns>A <see cref="Result{TValueObject}"/> containing the created Value Object, or a validation error when <paramref name="strongId"/> is uninitialized (<c>IsDefault</c>) or fails factory validation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="factory"/> is <see langword="null"/>.</exception>
    public static Result<TValueObject> FromStrongId<TStrongId, TValue, TValueObject>(
        this TStrongId strongId,
        Func<TValue, Result<TValueObject>> factory)
        where TStrongId : struct, IStrongId<TStrongId, TValue>
        where TValue : notnull
    {
        ArgumentNullException.ThrowIfNull(factory);

        if (strongId.IsDefault)
        {
            return Result<TValueObject>.Failure(Error.Validation(
                "StrongId.Uninitialized",
                $"Cannot convert an uninitialized '{TStrongId.PrimitiveName}' strong ID."));
        }

        return factory(strongId.Value);
    }
}
