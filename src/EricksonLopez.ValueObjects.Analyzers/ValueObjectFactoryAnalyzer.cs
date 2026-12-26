// Copyright © Erickson Lopez. MIT License.
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace EricksonLopez.ValueObjects.Analyzers;

/// <summary>
/// Provides a Roslyn diagnostic analyzer that enforces Value Objects declare at least one public static factory method named 'Create'.
/// </summary>
/// <remarks>
/// Reports diagnostic <c>ELVO002</c> on concrete Value Object types that lack a public static <c>Create</c> method returning
/// either the Value Object type or a <c>Result&lt;T&gt;</c>.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ValueObjectFactoryAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    /// Represents the diagnostic identifier for this rule (<c>ELVO002</c>).
    /// </summary>
    public const string DiagnosticId = "ELVO002";

    private static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        "Value Objects must provide a static Create factory method",
        "Value Object '{0}' must declare at least one public static 'Create' factory method returning a Result",
        "Architecture.Domain",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Value Objects in Domain-Driven Design must provide a static factory method named 'Create' that encapsulates invariant validation and returns a Result.",
        helpLinkUri: "https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/rules/elvo002.md");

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
        if (namedType.IsAbstract || !symbols.IsValueObject(namedType))
        {
            return;
        }

        bool hasValidCreateFactory = false;
        foreach (var member in namedType.GetMembers("Create"))
        {
            if (member is IMethodSymbol
                {
                    MethodKind: MethodKind.Ordinary,
                    IsStatic: true,
                    DeclaredAccessibility: Accessibility.Public,
                } method &&
                symbols.IsValidFactoryReturnType(method.ReturnType, namedType))
            {
                hasValidCreateFactory = true;
                break;
            }
        }

        if (!hasValidCreateFactory)
        {
            context.ReportDiagnostic(Diagnostic.Create(Rule, namedType.Locations[0], namedType.Name));
        }
    }
}
