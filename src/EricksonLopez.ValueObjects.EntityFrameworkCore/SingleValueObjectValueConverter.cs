// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using EricksonLopez.Result;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EricksonLopez.ValueObjects.EntityFrameworkCore;

/// <summary>
/// Provides an Entity Framework Core <see cref="ValueConverter{TModel, TProvider}"/> for <see cref="SingleValueObject{TSelf, TValue}"/> types.
/// </summary>
/// <typeparam name="TVO">The concrete SingleValueObject type.</typeparam>
/// <typeparam name="TValue">The underlying database primitive type.</typeparam>
public class SingleValueObjectValueConverter<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TVO, TValue> : ValueConverter<TVO, TValue>
    where TVO : SingleValueObject<TVO, TValue>
    where TValue : notnull
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SingleValueObjectValueConverter{TVO, TValue}"/> class using validated factory resolution.
    /// </summary>
    /// <remarks>
    /// Uses prebound core factories when available and otherwise resolves a static <c>Create</c> or <c>Parse</c> method or public constructor.
    /// </remarks>
    /// <exception cref="InvalidOperationException">No valid <c>Create</c>, <c>Parse</c>, or public constructor is available on <typeparamref name="TVO"/>.</exception>
    public SingleValueObjectValueConverter()
        : this(CreateDefaultFactory())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="SingleValueObjectValueConverter{TVO, TValue}"/> class with a custom factory delegate.
    /// </summary>
    /// <param name="factory">The delegate used to instantiate the value object from its underlying primitive value.</param>
    /// <exception cref="ArgumentNullException"><paramref name="factory"/> is <see langword="null"/>.</exception>
    public SingleValueObjectValueConverter(Func<TValue, TVO> factory)
        : base(
            v => v.Value,
            p => factory(p))
    {
        ArgumentNullException.ThrowIfNull(factory);
    }

    private static Func<TValue, TVO> CreateDefaultFactory()
    {
        if (typeof(TValue) == typeof(string))
        {
            Func<string, TVO>? prebound = CoreValueObjectFactories.TryGetStringFactory<TVO>();
            if (prebound is not null)
            {
                return (Func<TValue, TVO>)(object)prebound;
            }
        }

        MethodInfo? exactMethod = typeof(TVO).GetMethod("Create", BindingFlags.Public | BindingFlags.Static, [typeof(TValue)]);
        if (exactMethod is not null)
        {
            return BindExactCreateMethod(exactMethod);
        }

        MethodInfo? optionalMethod = FindCreateMethodWithOptionalParameters();
        if (optionalMethod is not null)
        {
            return BindOptionalCreateMethod(optionalMethod);
        }

        if (typeof(TValue) == typeof(string))
        {
            MethodInfo? parseMethod = typeof(TVO).GetMethod("Parse", BindingFlags.Public | BindingFlags.Static, [typeof(string), typeof(IFormatProvider)]);
            if (parseMethod is not null && parseMethod.ReturnType == typeof(TVO))
            {
                var parseDelegate = (Func<string, IFormatProvider?, TVO>)Delegate.CreateDelegate(
                    typeof(Func<string, IFormatProvider?, TVO>),
                    parseMethod);
                Func<string, TVO> stringFactory = raw =>
                {
                    try
                    {
                        return parseDelegate(raw, CultureInfo.InvariantCulture);
                    }
                    catch (Exception ex) when (ex is not InvalidOperationException)
                    {
                        throw new InvalidOperationException($"Cannot convert '{raw}' to '{typeof(TVO).Name}': {ex.Message}", ex);
                    }
                };

                return (Func<TValue, TVO>)(object)stringFactory;
            }
        }

        ConstructorInfo? publicCtor = typeof(TVO).GetConstructor(BindingFlags.Instance | BindingFlags.Public, binder: null, [typeof(TValue)], modifiers: null);
        if (publicCtor is not null)
        {
            ParameterExpression valueParam = Expression.Parameter(typeof(TValue), "value");
            return Expression.Lambda<Func<TValue, TVO>>(Expression.New(publicCtor, valueParam), valueParam).Compile();
        }

        throw new InvalidOperationException($"No 'Create({typeof(TValue).Name})' method or constructor found on '{typeof(TVO).FullName}'.");
    }

    private static Func<TValue, TVO> BindExactCreateMethod(MethodInfo method)
    {
        if (method.ReturnType == typeof(Result<TVO>))
        {
            var createDelegate = (Func<TValue, Result<TVO>>)Delegate.CreateDelegate(typeof(Func<TValue, Result<TVO>>), method);
            return val => CoreValueObjectFactories.Hydrate(val, createDelegate);
        }

        if (method.ReturnType == typeof(TVO))
        {
            return (Func<TValue, TVO>)Delegate.CreateDelegate(typeof(Func<TValue, TVO>), method);
        }

        return _ => throw new InvalidOperationException($"Unexpected result from factory method 'Create' on '{typeof(TVO).Name}'.");
    }

    private static Func<TValue, TVO> BindOptionalCreateMethod(MethodInfo method)
    {
        ParameterInfo[] parameters = method.GetParameters();
        ParameterExpression valueParam = Expression.Parameter(typeof(TValue), "value");
        var callArguments = new Expression[parameters.Length];
        callArguments[0] = valueParam;

        for (int i = 1; i < parameters.Length; i++)
        {
            Type paramType = parameters[i].ParameterType;
            object? rawDefault = parameters[i].DefaultValue;
            if (rawDefault is null || rawDefault is DBNull || rawDefault is Missing)
            {
                callArguments[i] = Expression.Default(paramType);
            }
            else if (rawDefault.GetType() == paramType)
            {
                callArguments[i] = Expression.Constant(rawDefault, paramType);
            }
            else
            {
                callArguments[i] = Expression.Convert(Expression.Constant(rawDefault), paramType);
            }
        }

        MethodCallExpression callExpr = Expression.Call(method, callArguments);

        if (method.ReturnType == typeof(Result<TVO>))
        {
            Func<TValue, Result<TVO>> createDelegate = Expression.Lambda<Func<TValue, Result<TVO>>>(callExpr, valueParam).Compile();
            return val => CoreValueObjectFactories.Hydrate(val, createDelegate);
        }

        if (method.ReturnType == typeof(TVO))
        {
            return Expression.Lambda<Func<TValue, TVO>>(callExpr, valueParam).Compile();
        }

        return _ => throw new InvalidOperationException($"Unexpected result from factory method 'Create' on '{typeof(TVO).Name}'.");
    }

    private static MethodInfo? FindCreateMethodWithOptionalParameters()
    {
        MethodInfo[] methods = typeof(TVO).GetMethods(BindingFlags.Public | BindingFlags.Static);
        MethodInfo? bestMatch = null;
        int bestParamCount = int.MaxValue;

        foreach (MethodInfo candidate in methods)
        {
            if (!string.Equals(candidate.Name, "Create", StringComparison.Ordinal))
            {
                continue;
            }

            ParameterInfo[] parameters = candidate.GetParameters();
            if (parameters.Length <= 1 || parameters[0].ParameterType != typeof(TValue))
            {
                continue;
            }

            bool allTrailingOptional = true;
            for (int i = 1; i < parameters.Length; i++)
            {
                if (parameters[i].ParameterType.IsByRefLike || !parameters[i].HasDefaultValue)
                {
                    allTrailingOptional = false;
                    break;
                }
            }

            if (allTrailingOptional && parameters.Length < bestParamCount)
            {
                bestMatch = candidate;
                bestParamCount = parameters.Length;
            }
        }

        return bestMatch;
    }
}
