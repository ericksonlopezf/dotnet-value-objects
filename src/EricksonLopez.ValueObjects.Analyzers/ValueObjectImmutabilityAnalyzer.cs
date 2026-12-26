// Copyright © Erickson Lopez. MIT License.
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace EricksonLopez.ValueObjects.Analyzers;

/// <summary>
/// Provides a Roslyn diagnostic analyzer that enforces Value Object types, properties, and fields are deeply immutable.
/// </summary>
/// <remarks>
/// Reports diagnostic <c>ELVO003</c> for non-readonly structs, properties with public <c>set</c> or public <c>init</c>
/// accessors, non-readonly fields, and mutable array or collection members.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ValueObjectImmutabilityAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    /// Represents the diagnostic identifier for this rule (<c>ELVO003</c>).
    /// </summary>
    public const string DiagnosticId = "ELVO003";

    private static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        "Value Objects must be immutable",
        "{0} on Value Object '{1}' {2}",
        "Architecture.Domain",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Value Objects in Domain-Driven Design must be deeply immutable by design. Non-readonly structs, mutable setters, public init accessors, non-readonly fields, and mutable collections violate value equality and domain invariants.",
        helpLinkUri: "https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/rules/elvo003.md");

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(static startContext =>
        {
            var symbols = ValueObjectSymbols.TryCreate(startContext.Compilation);
            if (symbols is null)
            {
                return;
            }

            startContext.RegisterSymbolAction(ctx => AnalyzeNamedType(ctx, symbols), SymbolKind.NamedType);
        });
    }

    private static void AnalyzeNamedType(SymbolAnalysisContext context, ValueObjectSymbols symbols)
    {
        var namedType = (INamedTypeSymbol)context.Symbol;
        if (!symbols.IsValueObject(namedType))
        {
            return;
        }

        if (namedType.TypeKind == TypeKind.Struct && !namedType.IsReadOnly)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Rule,
                namedType.Locations[0],
                "Struct declaration",
                namedType.Name,
                "must be declared readonly to preserve domain immutability"));
        }

        foreach (var member in namedType.GetMembers())
        {
            if (member is IPropertySymbol { IsImplicitlyDeclared: false } propertySymbol)
            {
                if (!propertySymbol.IsStatic &&
                    propertySymbol.SetMethod is { } setMethod &&
                    (!setMethod.IsInitOnly || setMethod.DeclaredAccessibility != Accessibility.Private))
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        Rule,
                        propertySymbol.Locations[0],
                        $"Property '{propertySymbol.Name}'",
                        namedType.Name,
                        "must be read-only or private init-only to preserve domain immutability"));
                }
                else if ((!propertySymbol.IsStatic || propertySymbol.DeclaredAccessibility != Accessibility.Private) &&
                         IsMutableCollectionType(propertySymbol.Type))
                {
                    var displayType = propertySymbol.Type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
                    context.ReportDiagnostic(Diagnostic.Create(
                        Rule,
                        propertySymbol.Locations[0],
                        $"Property '{propertySymbol.Name}'",
                        namedType.Name,
                        $"must not expose mutable collection type '{displayType}' to preserve deep domain immutability"));
                }
            }
            else if (member is IFieldSymbol { IsImplicitlyDeclared: false, IsConst: false } fieldSymbol)
            {
                if (!fieldSymbol.IsStatic && !fieldSymbol.IsReadOnly)
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        Rule,
                        fieldSymbol.Locations[0],
                        $"Field '{fieldSymbol.Name}'",
                        namedType.Name,
                        "must be declared readonly to preserve domain immutability"));
                }
                else if ((!fieldSymbol.IsStatic || fieldSymbol.DeclaredAccessibility != Accessibility.Private) &&
                         IsMutableCollectionType(fieldSymbol.Type))
                {
                    var displayType = fieldSymbol.Type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
                    context.ReportDiagnostic(Diagnostic.Create(
                        Rule,
                        fieldSymbol.Locations[0],
                        $"Field '{fieldSymbol.Name}'",
                        namedType.Name,
                        $"must not expose mutable collection type '{displayType}' to preserve deep domain immutability"));
                }
            }
        }
    }

    private static bool IsMutableCollectionType(ITypeSymbol typeSymbol)
    {
        if (typeSymbol.TypeKind == TypeKind.Array)
        {
            return true;
        }

        if (typeSymbol is not INamedTypeSymbol namedType)
        {
            return false;
        }

        if (namedType.IsGenericType &&
            namedType.ContainingNamespace is
            {
                Name: "Generic",
                ContainingNamespace:
                {
                    Name: "Collections",
                    ContainingNamespace:
                    {
                        Name: "System",
                        ContainingNamespace.IsGlobalNamespace: true,
                    },
                },
            })
        {
            return namedType.MetadataName is
                "List`1" or
                "Dictionary`2" or
                "HashSet`1" or
                "ICollection`1" or
                "IList`1" or
                "IDictionary`2" or
                "Queue`1" or
                "Stack`1" or
                "LinkedList`1" or
                "SortedDictionary`2" or
                "SortedList`2" or
                "SortedSet`1";
        }

        if (!namedType.IsGenericType &&
            namedType.ContainingNamespace is
            {
                Name: "Collections",
                ContainingNamespace:
                {
                    Name: "System",
                    ContainingNamespace.IsGlobalNamespace: true,
                },
            })
        {
            return namedType.MetadataName is "ArrayList" or "Hashtable" or "Queue" or "Stack";
        }

        return false;
    }
}
