// Copyright © Erickson Lopez. MIT License.
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace EricksonLopez.ValueObjects.Analyzers;

/// <summary>
/// Provides a Roslyn diagnostic analyzer that enforces Value Objects declare private or protected constructors.
/// </summary>
/// <remarks>
/// Reports diagnostic <c>ELVO001</c> when a type decorated with <c>ValueObjectAttribute</c> or deriving from
/// <c>ValueObject</c> exposes a non-private (or non-protected on abstract base types) constructor, ensuring instantiation
/// goes through validated static factories.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ValueObjectConstructorAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    /// Represents the diagnostic identifier for this rule (<c>ELVO001</c>).
    /// </summary>
    public const string DiagnosticId = "ELVO001";

    private static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        "Value Objects must have private or protected constructors",
        "Constructor on Value Object '{0}' must be private or protected to enforce factory method creation",
        "Architecture.Domain",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Constructors of Value Objects in Domain-Driven Design must be private (or protected for abstract base types) to prevent instantiation in invalid states and enforce static factory methods.",
        helpLinkUri: "https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/rules/elvo001.md");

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

        foreach (var ctor in namedType.InstanceConstructors)
        {
            if (namedType.TypeKind == TypeKind.Struct &&
                ctor.IsImplicitlyDeclared &&
                ctor.Parameters.Length == 0)
            {
                continue;
            }

            if (namedType.IsRecord &&
                ctor.IsImplicitlyDeclared &&
                ctor.Parameters.Length == 1 &&
                SymbolEqualityComparer.Default.Equals(ctor.Parameters[0].Type, namedType))
            {
                continue;
            }

            bool isAllowed = ctor.DeclaredAccessibility == Accessibility.Private ||
                (namedType.IsAbstract &&
                 (ctor.DeclaredAccessibility == Accessibility.Protected ||
                  ctor.DeclaredAccessibility == Accessibility.ProtectedAndInternal));

            if (!isAllowed)
            {
                var location = ctor.IsImplicitlyDeclared || ctor.Locations.IsEmpty
                    ? namedType.Locations[0]
                    : ctor.Locations[0];
                context.ReportDiagnostic(Diagnostic.Create(Rule, location, namedType.Name));
            }
        }
    }
}
