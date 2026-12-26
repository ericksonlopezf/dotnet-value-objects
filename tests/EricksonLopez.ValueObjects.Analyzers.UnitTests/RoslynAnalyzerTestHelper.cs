// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace EricksonLopez.ValueObjects.Analyzers.UnitTests;

/// <summary>
/// Reusable test fixture helper for executing Roslyn diagnostic analyzers against in-memory C# compilations.
/// </summary>
internal static class RoslynAnalyzerTestHelper
{
    public static Task<ImmutableArray<Diagnostic>> RunAnalyzerAsync(
        DiagnosticAnalyzer analyzer,
        string source,
        CancellationToken cancellationToken = default) =>
        RunAnalyzerCoreAsync(analyzer, source, includeValueObjectReferences: true, cancellationToken);

    public static Task<ImmutableArray<Diagnostic>> RunAnalyzerWithoutVoReferencesAsync(
        DiagnosticAnalyzer analyzer,
        string source,
        CancellationToken cancellationToken = default) =>
        RunAnalyzerCoreAsync(analyzer, source, includeValueObjectReferences: false, cancellationToken);

    private static async Task<ImmutableArray<Diagnostic>> RunAnalyzerCoreAsync(
        DiagnosticAnalyzer analyzer,
        string source,
        bool includeValueObjectReferences,
        CancellationToken cancellationToken)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(source, cancellationToken: cancellationToken);

        var referenceList = new List<MetadataReference>();
        var assemblies = new List<System.Reflection.Assembly>
        {
            typeof(object).Assembly,
            typeof(Attribute).Assembly,
            typeof(Enumerable).Assembly,
            typeof(ValueTask).Assembly,
            typeof(HashSet<>).Assembly,
            typeof(LinkedList<>).Assembly,
            typeof(ArrayList).Assembly,
            typeof(ImmutableArray<>).Assembly,
        };

        if (includeValueObjectReferences)
        {
            assemblies.Add(typeof(IValueObject).Assembly);
            assemblies.Add(typeof(Result<>).Assembly);
        }

        foreach (var assembly in assemblies.Distinct())
        {
            if (!string.IsNullOrEmpty(assembly.Location) && File.Exists(assembly.Location))
            {
                referenceList.Add(MetadataReference.CreateFromFile(assembly.Location));
            }
        }

        var runtimeDir = Path.GetDirectoryName(typeof(object).Assembly.Location);
        if (!string.IsNullOrEmpty(runtimeDir))
        {
            var systemRuntimePath = Path.Combine(runtimeDir, "System.Runtime.dll");
            if (File.Exists(systemRuntimePath) &&
                referenceList.All(r => (r as PortableExecutableReference)?.FilePath != systemRuntimePath))
            {
                referenceList.Add(MetadataReference.CreateFromFile(systemRuntimePath));
            }
        }

        var compilation = CSharpCompilation.Create(
            "TestAssembly",
            [syntaxTree],
            referenceList,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var compilationWithAnalyzers = compilation.WithAnalyzers(ImmutableArray.Create(analyzer));
        return await compilationWithAnalyzers.GetAnalyzerDiagnosticsAsync(cancellationToken);
    }

    internal sealed class TrackingAnalysisContext : AnalysisContext
    {
        public bool ConcurrentExecutionEnabled { get; private set; }

        public GeneratedCodeAnalysisFlags GeneratedCodeFlags { get; private set; } = (GeneratedCodeAnalysisFlags)(-1);

        public bool SymbolActionRegistered { get; private set; }

        public bool SyntaxNodeActionRegistered { get; private set; }

        public bool CompilationStartActionRegistered { get; private set; }

        public override void EnableConcurrentExecution() => ConcurrentExecutionEnabled = true;

        public override void ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags flags) => GeneratedCodeFlags = flags;

        public override void RegisterSymbolAction(Action<SymbolAnalysisContext> action, ImmutableArray<SymbolKind> symbolKinds) =>
            SymbolActionRegistered = true;

        public override void RegisterSyntaxNodeAction<TLanguageKindEnum>(
            Action<SyntaxNodeAnalysisContext> action,
            ImmutableArray<TLanguageKindEnum> syntaxKinds) =>
            SyntaxNodeActionRegistered = true;

        public override void RegisterCompilationStartAction(Action<CompilationStartAnalysisContext> action) =>
            CompilationStartActionRegistered = true;

        public override void RegisterCodeBlockAction(Action<CodeBlockAnalysisContext> action)
        {
        }

        public override void RegisterCodeBlockStartAction<TLanguageKindEnum>(Action<CodeBlockStartAnalysisContext<TLanguageKindEnum>> action)
        {
        }

        public override void RegisterCompilationAction(Action<CompilationAnalysisContext> action)
        {
        }

        public override void RegisterSemanticModelAction(Action<SemanticModelAnalysisContext> action)
        {
        }

        public override void RegisterSyntaxTreeAction(Action<SyntaxTreeAnalysisContext> action)
        {
        }
    }
}
