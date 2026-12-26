// Copyright © Erickson Lopez. MIT License.
using Microsoft.CodeAnalysis;

namespace EricksonLopez.ValueObjects.Analyzers;

/// <summary>
/// Caches well-known <c>EricksonLopez.ValueObjects</c> and <c>EricksonLopez.Result</c> metadata symbols per compilation.
/// </summary>
internal sealed class ValueObjectSymbols
{
    private readonly INamedTypeSymbol? _valueObjectInterface;
    private readonly INamedTypeSymbol? _valueObjectGenericInterface;
    private readonly INamedTypeSymbol? _valueObjectBase;
    private readonly INamedTypeSymbol? _singleValueObjectBase;
    private readonly INamedTypeSymbol? _stringValueObjectBase;
    private readonly INamedTypeSymbol? _valueObjectAttribute;
    private readonly INamedTypeSymbol? _resultOfT;

    private ValueObjectSymbols(
        INamedTypeSymbol? valueObjectInterface,
        INamedTypeSymbol? valueObjectGenericInterface,
        INamedTypeSymbol? valueObjectBase,
        INamedTypeSymbol? singleValueObjectBase,
        INamedTypeSymbol? stringValueObjectBase,
        INamedTypeSymbol? valueObjectAttribute,
        INamedTypeSymbol? resultOfT)
    {
        _valueObjectInterface = valueObjectInterface;
        _valueObjectGenericInterface = valueObjectGenericInterface;
        _valueObjectBase = valueObjectBase;
        _singleValueObjectBase = singleValueObjectBase;
        _stringValueObjectBase = stringValueObjectBase;
        _valueObjectAttribute = valueObjectAttribute;
        _resultOfT = resultOfT;
    }

    /// <summary>
    /// Resolves known Value Object metadata symbols from the specified <paramref name="compilation"/>,
    /// returning <see langword="null"/> when none are referenced or declared.
    /// </summary>
    public static ValueObjectSymbols? TryCreate(Compilation compilation)
    {
        var valueObjectInterface = compilation.GetTypeByMetadataName("EricksonLopez.ValueObjects.IValueObject");
        var valueObjectGenericInterface = compilation.GetTypeByMetadataName("EricksonLopez.ValueObjects.IValueObject`1");
        var valueObjectBase = compilation.GetTypeByMetadataName("EricksonLopez.ValueObjects.ValueObject");
        var singleValueObjectBase = compilation.GetTypeByMetadataName("EricksonLopez.ValueObjects.SingleValueObject`2");
        var stringValueObjectBase = compilation.GetTypeByMetadataName("EricksonLopez.ValueObjects.StringValueObject`1");
        var valueObjectAttribute = compilation.GetTypeByMetadataName("EricksonLopez.ValueObjects.ValueObjectAttribute");

        if (valueObjectInterface is null &&
            valueObjectGenericInterface is null &&
            valueObjectBase is null &&
            singleValueObjectBase is null &&
            stringValueObjectBase is null &&
            valueObjectAttribute is null)
        {
            return null;
        }

        var resultOfT = compilation.GetTypeByMetadataName("EricksonLopez.Result.Result`1");

        return new ValueObjectSymbols(
            valueObjectInterface,
            valueObjectGenericInterface,
            valueObjectBase,
            singleValueObjectBase,
            stringValueObjectBase,
            valueObjectAttribute,
            resultOfT);
    }

    /// <summary>
    /// Determines whether the specified <paramref name="namedType"/> is a Value Object class or struct.
    /// </summary>
    public bool IsValueObject(INamedTypeSymbol namedType)
    {
        if (namedType.TypeKind != TypeKind.Class && namedType.TypeKind != TypeKind.Struct)
        {
            return false;
        }

        foreach (var iface in namedType.AllInterfaces)
        {
            if (_valueObjectInterface is not null && SymbolEqualityComparer.Default.Equals(iface, _valueObjectInterface))
            {
                return true;
            }

            if (_valueObjectGenericInterface is not null &&
                iface.IsGenericType &&
                SymbolEqualityComparer.Default.Equals(iface.OriginalDefinition, _valueObjectGenericInterface))
            {
                return true;
            }
        }

        for (var baseType = namedType.BaseType; baseType is not null; baseType = baseType.BaseType)
        {
            var originalBase = baseType.OriginalDefinition;
            if ((_valueObjectBase is not null && SymbolEqualityComparer.Default.Equals(originalBase, _valueObjectBase)) ||
                (_singleValueObjectBase is not null && SymbolEqualityComparer.Default.Equals(originalBase, _singleValueObjectBase)) ||
                (_stringValueObjectBase is not null && SymbolEqualityComparer.Default.Equals(originalBase, _stringValueObjectBase)))
            {
                return true;
            }
        }

        if (_valueObjectAttribute is not null)
        {
            foreach (var attribute in namedType.GetAttributes())
            {
                if (attribute.AttributeClass is not null &&
                    SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, _valueObjectAttribute))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Determines whether the specified <paramref name="typeSymbol"/> is a non-nullable Value Object struct.
    /// </summary>
    public bool IsStructValueObject(ITypeSymbol? typeSymbol)
    {
        if (typeSymbol is not INamedTypeSymbol namedType || namedType.TypeKind != TypeKind.Struct)
        {
            return false;
        }

        if (namedType.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
        {
            return false;
        }

        return IsValueObject(namedType);
    }

    /// <summary>
    /// Determines whether <paramref name="returnType"/> is either <paramref name="voType"/> or <c>EricksonLopez.Result.Result&lt;TVo&gt;</c>.
    /// </summary>
    public bool IsValidFactoryReturnType(ITypeSymbol returnType, INamedTypeSymbol voType)
    {
        if (SymbolEqualityComparer.Default.Equals(returnType, voType))
        {
            return true;
        }

        if (returnType is INamedTypeSymbol { IsGenericType: true, TypeArguments.Length: 1 } genericReturn &&
            SymbolEqualityComparer.Default.Equals(genericReturn.TypeArguments[0], voType))
        {
            if (_resultOfT is not null)
            {
                return SymbolEqualityComparer.Default.Equals(genericReturn.OriginalDefinition, _resultOfT);
            }

            return genericReturn.Name == "Result" &&
                   genericReturn.ContainingNamespace is
                   {
                       Name: "Result",
                       ContainingNamespace:
                       {
                           Name: "EricksonLopez",
                           ContainingNamespace.IsGlobalNamespace: true,
                       },
                   };
        }

        return false;
    }
}
