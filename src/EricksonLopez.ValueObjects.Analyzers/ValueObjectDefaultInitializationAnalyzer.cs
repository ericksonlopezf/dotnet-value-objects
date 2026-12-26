// Copyright © Erickson Lopez. MIT License.
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace EricksonLopez.ValueObjects.Analyzers;

/// <summary>
/// Provides a Roslyn diagnostic analyzer that prevents Value Object structs from being instantiated in an uninitialized default state.
/// </summary>
/// <remarks>
/// Reports diagnostic <c>ELVO004</c> on <c>default</c> expressions or parameterless <c>new()</c> object creations targeting
/// struct Value Objects, preventing bypass of invariant-enforcing factory methods.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ValueObjectDefaultInitializationAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    /// Represents the diagnostic identifier for this rule (<c>ELVO004</c>).
    /// </summary>
    public const string DiagnosticId = "ELVO004";

    private static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        "Value Objects should not be initialized with default",
        "Value Object '{0}' cannot be initialized with default; use its Create method to ensure validation",
        "Architecture.Domain",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Value Objects defined as structs bypass their factory methods when initialized with default(T) or parameterless new(). This can result in objects with an invalid state, violating Domain-Driven Design principles.",
        helpLinkUri: "https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/docs/rules/elvo004.md");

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

            startContext.RegisterOperationAction(ctx => AnalyzeDefaultValue(ctx, symbols), OperationKind.DefaultValue);
            startContext.RegisterOperationAction(ctx => AnalyzeObjectCreation(ctx, symbols), OperationKind.ObjectCreation);
            startContext.RegisterOperationAction(ctx => AnalyzeArrayCreation(ctx, symbols), OperationKind.ArrayCreation);
        });
    }

    private static void AnalyzeDefaultValue(OperationAnalysisContext context, ValueObjectSymbols symbols)
    {
        var defaultOp = (IDefaultValueOperation)context.Operation;
        if (!symbols.IsStructValueObject(defaultOp.Type))
        {
            return;
        }

        if (IsExemptDefaultUsage(defaultOp))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rule, defaultOp.Syntax.GetLocation(), defaultOp.Type!.Name));
    }

    private static void AnalyzeObjectCreation(OperationAnalysisContext context, ValueObjectSymbols symbols)
    {
        var creationOp = (IObjectCreationOperation)context.Operation;
        if (!symbols.IsStructValueObject(creationOp.Type))
        {
            return;
        }

        if (creationOp.Arguments.Length == 0)
        {
            context.ReportDiagnostic(Diagnostic.Create(Rule, creationOp.Syntax.GetLocation(), creationOp.Type!.Name));
        }
    }

    private static void AnalyzeArrayCreation(OperationAnalysisContext context, ValueObjectSymbols symbols)
    {
        var arrayOp = (IArrayCreationOperation)context.Operation;
        if (arrayOp.Type is not IArrayTypeSymbol arrayType ||
            !symbols.IsStructValueObject(arrayType.ElementType))
        {
            return;
        }

        if (arrayOp.Initializer is not null && !arrayOp.Initializer.ElementValues.IsEmpty)
        {
            return;
        }

        if (arrayOp.DimensionSizes.IsEmpty || arrayOp.DimensionSizes.Any(IsConstantZero))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rule, arrayOp.Syntax.GetLocation(), arrayType.ElementType.Name));
    }

    private static bool IsExemptDefaultUsage(IDefaultValueOperation defaultOp)
    {
        // 1. Optional parameter default value in signature: void Foo(TVo x = default)
        if (defaultOp.Syntax.Parent is EqualsValueClauseSyntax { Parent: ParameterSyntax })
        {
            return true;
        }

        // 2. Syntax-level equality/inequality or pattern matching (`x == default`, `x != default`, `x is default`, `x is not default`)
        if (defaultOp.Syntax.Parent is BinaryExpressionSyntax binarySyntax &&
            (binarySyntax.IsKind(SyntaxKind.EqualsExpression) || binarySyntax.IsKind(SyntaxKind.NotEqualsExpression)))
        {
            return true;
        }

        for (var syntaxParent = defaultOp.Syntax.Parent; syntaxParent is not null; syntaxParent = syntaxParent.Parent)
        {
            if (syntaxParent is PatternSyntax)
            {
                return true;
            }

            if (syntaxParent is StatementSyntax or MemberDeclarationSyntax or AnonymousFunctionExpressionSyntax)
            {
                break;
            }
        }

        // 3. Operation-level checks (unwrapping implicit conversions)
        IOperation current = defaultOp;
        while (current.Parent is IConversionOperation { IsImplicit: true } implicitConversion)
        {
            current = implicitConversion;
        }

        var parent = current.Parent;
        if (parent is IParameterInitializerOperation)
        {
            return true;
        }

        if (parent is IBinaryOperation { OperatorKind: BinaryOperatorKind.Equals or BinaryOperatorKind.NotEquals })
        {
            return true;
        }

        if (parent is ISimpleAssignmentOperation assignment &&
            ReferenceEquals(assignment.Value, current) &&
            UnwrapImplicitConversions(assignment.Target) is IParameterReferenceOperation { Parameter.RefKind: RefKind.Out })
        {
            return true;
        }

        for (var opParent = parent; opParent is not null; opParent = opParent.Parent)
        {
            if (opParent is IPatternOperation or IParameterInitializerOperation)
            {
                return true;
            }
        }

        return false;
    }

    private static IOperation UnwrapImplicitConversions(IOperation operation)
    {
        while (operation is IConversionOperation { IsImplicit: true } conversion)
        {
            operation = conversion.Operand;
        }

        return operation;
    }

    private static bool IsConstantZero(IOperation operation)
    {
        if (!operation.ConstantValue.HasValue)
        {
            return false;
        }

        return operation.ConstantValue.Value switch
        {
            int i => i == 0,
            long l => l == 0L,
            uint u => u == 0U,
            ulong ul => ul == 0UL,
            short s => s == 0,
            ushort us => us == 0,
            byte b => b == 0,
            sbyte sb => sb == 0,
            _ => false,
        };
    }
}
