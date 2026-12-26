// Copyright © Erickson Lopez. MIT License.
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit;

namespace EricksonLopez.ValueObjects.Analyzers.UnitTests;

public sealed class AnalyzerBranchCoverageTests
{
    [Fact]
    public async Task AllAnalyzers_ShortCircuitCleanly_WhenValueObjectSymbolsAreAbsent()
    {
        const string plainSource = """
        namespace PlainApp;

        public struct PlainStruct
        {
            public int X;
        }

        public class PlainConsumer
        {
            public PlainStruct CreateDefault() => default;
            public PlainStruct[] CreateArray() => new PlainStruct[4];
        }
        """;

        (await RoslynAnalyzerTestHelper.RunAnalyzerWithoutVoReferencesAsync(new ValueObjectConstructorAnalyzer(), plainSource)).Should().BeEmpty();
        (await RoslynAnalyzerTestHelper.RunAnalyzerWithoutVoReferencesAsync(new ValueObjectFactoryAnalyzer(), plainSource)).Should().BeEmpty();
        (await RoslynAnalyzerTestHelper.RunAnalyzerWithoutVoReferencesAsync(new ValueObjectImmutabilityAnalyzer(), plainSource)).Should().BeEmpty();
        (await RoslynAnalyzerTestHelper.RunAnalyzerWithoutVoReferencesAsync(new ValueObjectDefaultInitializationAnalyzer(), plainSource)).Should().BeEmpty();
    }

    [Fact]
    public async Task ImmutabilityAnalyzer_DetectsNonGenericMutableCollections_And_AllowsTypeParameterFields()
    {
        const string source = """
        using System.Collections;
        using System.Collections.Generic;
        using EricksonLopez.Result;
        using EricksonLopez.ValueObjects;

        namespace System.Collections
        {
            public class Queue { }
            public class Stack { }
        }

        namespace TestApp
        {
            public sealed class LegacyCollectionVo : ValueObject
            {
                public ArrayList Items { get; } = new();
                public Hashtable Map { get; } = new();
                public System.Collections.Queue WorkQueue { get; } = new();
                public System.Collections.Stack WorkStack { get; } = new();

                private LegacyCollectionVo() { }
                public static Result<LegacyCollectionVo> Create() => Result.Success(new LegacyCollectionVo());
                protected override IEnumerable<object?> GetEqualityComponents() { yield break; }
            }

            public sealed class GenericHolderVo<T> : IValueObject
            {
                public T Payload { get; }
                private GenericHolderVo(T payload) => Payload = payload;
                public static Result<GenericHolderVo<T>> Create(T payload) => Result.Success(new GenericHolderVo<T>(payload));
            }
        }
        """;

        var diags = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(new ValueObjectImmutabilityAnalyzer(), source);
        diags.Where(d => d.Id == ValueObjectImmutabilityAnalyzer.DiagnosticId).Should().HaveCount(4);
    }

    [Fact]
    public async Task DefaultInitializationAnalyzer_CoversZeroLengthArraysAcrossIntegerTypes_NonVoArrays_Patterns_And_ImplicitConversions()
    {
        const string source = """
        using EricksonLopez.ValueObjects;

        namespace TestApp;

        public static class DefaultEdgeCases
        {
            public static void AllowedUsages(Money sample, out Money? nullableOut)
            {
                _ = new int[5];
                _ = new Money[0];
                _ = new Money[0L];
                _ = new Money[0U];
                _ = new Money[0UL];
                const short zeroShort = 0;
                const ushort zeroUShort = 0;
                const byte zeroByte = 0;
                const sbyte zeroSByte = 0;
                _ = new Money[zeroShort];
                _ = new Money[zeroUShort];
                _ = new Money[zeroByte];
                _ = new Money[zeroSByte];

                bool isDef = sample is default(Money);
                bool eqNullable = (Money?)sample == default(Money);
                nullableOut = default(Money);
                WithOptional(sample);
            }

            private static void WithOptional(Money opt = default) { }

            public static Money DisallowedDynamicSize(int n)
            {
                var arr = new Money[n];
                return arr[0];
            }
        }
        """;

        var diags = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(new ValueObjectDefaultInitializationAnalyzer(), source);
        diags.Where(d => d.Id == ValueObjectDefaultInitializationAnalyzer.DiagnosticId).Should().ContainSingle();
    }

    [Fact]
    public async Task ValueObjectSymbols_FallbackResultNamespaceCheck_WorksWhenResultAssemblyIsDeclaredInline()
    {
        const string inlineSource = """
        namespace EricksonLopez.ValueObjects
        {
            public interface IValueObject { }
        }

        namespace EricksonLopez.Result
        {
            public readonly struct Result<T>
            {
                public T Value { get; }
            }
        }

        namespace MyDomain
        {
            using EricksonLopez.ValueObjects;
            using EricksonLopez.Result;

            public sealed class InlineVo : IValueObject
            {
                private InlineVo() { }
                public static Result<InlineVo> Create() => default;
            }

            public sealed class BadInlineVo : IValueObject
            {
                private BadInlineVo() { }
                public static int Create() => 0;
            }
        }
        """;

        var tree = CSharpSyntaxTree.ParseText(inlineSource);
        var runtimeDir = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var refs = new MetadataReference[]
        {
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
            MetadataReference.CreateFromFile(Path.Combine(runtimeDir, "System.Runtime.dll")),
        };

        var compilation = CSharpCompilation.Create(
            "InlineSymbolsTest",
            [tree],
            refs,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var withAnalyzers = compilation.WithAnalyzers([new ValueObjectFactoryAnalyzer()]);
        var diags = await withAnalyzers.GetAnalyzerDiagnosticsAsync();
        diags.Where(d => d.Id == ValueObjectFactoryAnalyzer.DiagnosticId).Should().ContainSingle()
            .Which.GetMessage().Should().Contain("BadInlineVo");
    }

    [Fact]
    public async Task DefaultInitialization_And_Symbols_CoverAllowedDefaultContexts_ZeroIntegerTypes_And_AmbiguousResultFallback()
    {
        const string defaultContextsSource = """
        using EricksonLopez.Result;
        using EricksonLopez.ValueObjects;

        namespace MyDomain;

        public readonly record struct SafeStructVo : IValueObject<SafeStructVo>
        {
            public int Value { get; }
            private SafeStructVo(int v) => Value = v;
            public static Result<SafeStructVo> Create(int v) => Result.Success(new SafeStructVo(v));
        }

        public sealed class CompositeDerivedVo : ValueObject
        {
            public int Code { get; }
            private CompositeDerivedVo(int c) => Code = c;
            public static Result<CompositeDerivedVo> Create(int c) => Result.Success(new CompositeDerivedVo(c));
            protected override System.Collections.Generic.IEnumerable<object?> GetAtomicValues() { yield return Code; }
        }

        public static class AllowedDefaultUsage
        {
            public static SafeStructVo WithOptionalParam(SafeStructVo p = (default)) => p;
            public static bool CheckEq(SafeStructVo x) => x == (default) || x != (default);
            public static bool CheckPattern(SafeStructVo x) => x is default(SafeStructVo);
            public static void CheckOut(out SafeStructVo o) => o = default;
            public static void ZeroArrays()
            {
                _ = new SafeStructVo[(short)0];
                _ = new SafeStructVo[(ushort)0];
                _ = new SafeStructVo[(byte)0];
                _ = new SafeStructVo[(sbyte)0];
                _ = new SafeStructVo[0L];
                _ = new SafeStructVo[0U];
                _ = new SafeStructVo[0UL];
            }
        }
        """;

        var diags = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(new ValueObjectDefaultInitializationAnalyzer(), defaultContextsSource);
        diags.Where(d => d.Id == ValueObjectDefaultInitializationAnalyzer.DiagnosticId).Should().BeEmpty();

        var ctorDiags = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(new ValueObjectConstructorAnalyzer(), defaultContextsSource);
        ctorDiags.Where(d => d.Id == ValueObjectConstructorAnalyzer.DiagnosticId).Should().BeEmpty();

        // Cover all 12 generic mutable collection types in ValueObjectImmutabilityAnalyzer
        const string allGenericCollectionsSource = """
        using System.Collections.Generic;
        using EricksonLopez.Result;
        using EricksonLopez.ValueObjects;

        namespace MyDomain;

        public sealed class AllMutableGenericCollectionsVo : IValueObject
        {
            public List<int> C1 { get; } = new();
            public Dictionary<int, int> C2 { get; } = new();
            public HashSet<int> C3 { get; } = new();
            public ICollection<int> C4 { get; } = new List<int>();
            public IList<int> C5 { get; } = new List<int>();
            public IDictionary<int, int> C6 { get; } = new Dictionary<int, int>();
            public Queue<int> C7 { get; } = new();
            public Stack<int> C8 { get; } = new();
            public LinkedList<int> C9 { get; } = new();
            public SortedDictionary<int, int> C10 { get; } = new();
            public SortedList<int, int> C11 { get; } = new();
            public SortedSet<int> C12 { get; } = new();

            private AllMutableGenericCollectionsVo() { }
            public static Result<AllMutableGenericCollectionsVo> Create() => Result.Success(new AllMutableGenericCollectionsVo());
        }
        """;

        var immutDiags = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(new ValueObjectImmutabilityAnalyzer(), allGenericCollectionsSource);
        immutDiags.Where(d => d.Id == ValueObjectImmutabilityAnalyzer.DiagnosticId).Should().HaveCount(12);

        // Ambiguous EricksonLopez.Result.Result<T> in global alias across two assemblies -> forces GetTypeByMetadataName("EricksonLopez.Result.Result`1") == null fallback!
        var runtimeDir = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var baseRefs = new MetadataReference[]
        {
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
            MetadataReference.CreateFromFile(Path.Combine(runtimeDir, "System.Runtime.dll")),
        };

        const string resultStub = "namespace EricksonLopez.Result { public readonly struct Result<T> { } }";
        static MetadataReference BuildInMemoryRef(string asmName, string code, MetadataReference[] refs)
        {
            var comp = CSharpCompilation.Create(asmName, [CSharpSyntaxTree.ParseText(code)], refs, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            using var ms = new MemoryStream();
            comp.Emit(ms).Success.Should().BeTrue();
            return MetadataReference.CreateFromImage(ms.ToArray());
        }

        var refA = BuildInMemoryRef("ResultAsmA", resultStub, baseRefs).WithAliases(["global", "AliasA"]);
        var refB = BuildInMemoryRef("ResultAsmB", resultStub, baseRefs);

        const string consumerCode = """
        extern alias AliasA;

        namespace EricksonLopez.ValueObjects { public interface IValueObject { } }
        namespace ConsumerDomain
        {
            public sealed class AmbiguousResultVo : EricksonLopez.ValueObjects.IValueObject
            {
                private AmbiguousResultVo() { }
                public static AliasA::EricksonLopez.Result.Result<AmbiguousResultVo> Create() => default;
            }
        }
        """;

        var ambigComp = CSharpCompilation.Create(
            "AmbigConsumer",
            [CSharpSyntaxTree.ParseText(consumerCode)],
            [.. baseRefs, refA, refB],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var ambigDiags = await ambigComp.WithAnalyzers([new ValueObjectFactoryAnalyzer()]).GetAnalyzerDiagnosticsAsync();
        ambigDiags.Where(d => d.Id == ValueObjectFactoryAnalyzer.DiagnosticId).Should().BeEmpty();
    }

    [Fact]
    public async Task Analyzers_CoverMinimalSymbolSets_PrivateStaticMutableProperty_And_ExactDiagnosticMessages()
    {
        // 1. Only ValueObjectAttribute present + ValueObject/SingleValueObject/StringValueObject/IValueObject<T> individually tested
        foreach (string singleDecl in new[]
        {
            "namespace EricksonLopez.ValueObjects { [System.AttributeUsage(System.AttributeTargets.Class | System.AttributeTargets.Struct)] public sealed class ValueObjectAttribute : System.Attribute { } }\nnamespace App { [EricksonLopez.ValueObjects.ValueObject] public sealed class BadVo { public BadVo() { } } }",
            "namespace EricksonLopez.ValueObjects { public abstract record ValueObject { } }\nnamespace App { public sealed record BadVo : EricksonLopez.ValueObjects.ValueObject { public BadVo() { } } }",
            "namespace EricksonLopez.ValueObjects { public abstract record SingleValueObject<TSelf, TValue> where TSelf : SingleValueObject<TSelf, TValue> where TValue : notnull { } }\nnamespace App { public sealed record BadVo : EricksonLopez.ValueObjects.SingleValueObject<BadVo, string> { public BadVo() { } } }",
            "namespace EricksonLopez.ValueObjects { public abstract record StringValueObject<TSelf> where TSelf : StringValueObject<TSelf> { } }\nnamespace App { public sealed record BadVo : EricksonLopez.ValueObjects.StringValueObject<BadVo> { public BadVo() { } } }",
            "namespace EricksonLopez.ValueObjects { public interface IValueObject<TSelf> where TSelf : IValueObject<TSelf> { } }\nnamespace App { public sealed class BadVo : EricksonLopez.ValueObjects.IValueObject<BadVo> { public BadVo() { } } }"
        })
        {
            var rtDir = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
            var c = CSharpCompilation.Create(
                "SingleSymTest",
                [CSharpSyntaxTree.ParseText(singleDecl)],
                [
                    MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                    MetadataReference.CreateFromFile(Path.Combine(rtDir, "System.Runtime.dll")),
                ],
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            var diags = await c.WithAnalyzers([new ValueObjectConstructorAnalyzer()]).GetAnalyzerDiagnosticsAsync();
            diags.Where(d => d.Id == ValueObjectConstructorAnalyzer.DiagnosticId).Should().ContainSingle();
        }

        // 2. Private static mutable collection property & field are permitted; mutable struct, non-private property/field & non-readonly field trigger exact ELVO003 messages
        const string immutSource = """
        using System.Collections.Generic;
        using EricksonLopez.Result;
        using EricksonLopez.ValueObjects;

        namespace App
        {
            public struct MutableStructVo : IValueObject
            {
                public int X { get; }
                private MutableStructVo(int x) => X = x;
                public static Result<MutableStructVo> Create(int x) => Result.Success(new MutableStructVo(x));
            }

            public sealed class MixedImmutVo : IValueObject
            {
                private static List<string> PrivateStaticAllowedProp { get; } = new();
                private static readonly List<string> PrivateStaticAllowedField = new();
                public static List<string> PublicStaticForbiddenProp { get; } = new();
                public string BadSetterProp { get; set; } = "";
                public List<string> MutableProp { get; } = new();
                public int MutableField = 0;
                public readonly List<string> MutableFieldCol = new();

                private MixedImmutVo() { }
                public static Result<MixedImmutVo> Create() => Result.Success(new MixedImmutVo());
            }
        }
        """;

        var elvo003 = (await RoslynAnalyzerTestHelper.RunAnalyzerAsync(new ValueObjectImmutabilityAnalyzer(), immutSource))
            .Where(d => d.Id == ValueObjectImmutabilityAnalyzer.DiagnosticId)
            .Select(d => d.GetMessage())
            .ToArray();

        elvo003.Should().Contain(m => m.Contains("Struct declaration") && m.Contains("must be declared readonly to preserve domain immutability"));
        elvo003.Should().Contain(m => m.Contains("Property 'BadSetterProp'") && m.Contains("must be read-only or private init-only"));
        elvo003.Should().Contain(m => m.Contains("Property 'PublicStaticForbiddenProp'") && m.Contains("must not expose mutable collection type"));
        elvo003.Should().Contain(m => m.Contains("Property 'MutableProp'") && m.Contains("must not expose mutable collection type"));
        elvo003.Should().Contain(m => m.Contains("Field 'MutableField'") && m.Contains("must be declared readonly"));
        elvo003.Should().Contain(m => m.Contains("Field 'MutableFieldCol'") && m.Contains("must not expose mutable collection type"));
        elvo003.Should().NotContain(m => m.Contains("PrivateStaticAllowed"));

        // 3. ELVO001 record primary/implicit constructor & ELVO002/ELVO004 exact message + disallowed default usages
        const string elvo001And004Source = """
        using System;
        using EricksonLopez.Result;
        using EricksonLopez.ValueObjects;

        namespace App
        {
            public readonly record struct BadRecordStruct(int X) : IValueObject
            {
                public static Result<BadRecordStruct> Create(int x) => Result.Success(new BadRecordStruct(x));
            }

            public readonly record struct GoodVo : IValueObject
            {
                public int Value { get; }
                private GoodVo(int v) => Value = v;
                public static Result<GoodVo> Create(int v) => Result.Success(new GoodVo(v));
            }

            public static class Consumer
            {
                public static GoodVo BadDefault() => default;
                public static GoodVo BadNew() => new GoodVo();
                public static GoodVo[] BadMultiDimZero() => new GoodVo[2, 0];
                public static GoodVo[] BadConstNonZero() => new GoodVo[2];
                public static bool AllowedBinary(GoodVo a) => default(GoodVo) == a && a != default(GoodVo);
                public static bool AllowedSwitch(GoodVo a) => a switch { default => true, _ => false };
                public static void AllowedOutLambda(Action<GoodVo> cb)
                {
                    Action f = () => { _ = new GoodVo[0]; };
                    f();
                    cb(GoodVo.Create(1).Value);
                }
            }
        }
        """;

        var elvo001 = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(new ValueObjectConstructorAnalyzer(), elvo001And004Source);
        elvo001.Where(d => d.Id == ValueObjectConstructorAnalyzer.DiagnosticId)
            .Should().ContainSingle().Which.Location.IsInSource.Should().BeTrue();

        var elvo004 = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(new ValueObjectDefaultInitializationAnalyzer(), elvo001And004Source);
        elvo004.Where(d => d.Id == ValueObjectDefaultInitializationAnalyzer.DiagnosticId)
            .Select(d => d.GetMessage())
            .Should().HaveCount(3)
            .And.AllSatisfy(m => m.Should().Contain("GoodVo"));

        // 4. Verify SupportedDiagnostics metadata for all 4 analyzers + explicit ctor location + explicit public copy ctor on record
        foreach (DiagnosticAnalyzer analyzer in new DiagnosticAnalyzer[]
        {
            new ValueObjectConstructorAnalyzer(),
            new ValueObjectFactoryAnalyzer(),
            new ValueObjectImmutabilityAnalyzer(),
            new ValueObjectDefaultInitializationAnalyzer()
        })
        {
            var desc = analyzer.SupportedDiagnostics.Should().ContainSingle().Subject;
            desc.Category.Should().Be("Architecture.Domain");
            desc.IsEnabledByDefault.Should().BeTrue();
            desc.Title.ToString().Should().NotBeNullOrWhiteSpace();
            desc.MessageFormat.ToString().Should().NotBeNullOrWhiteSpace();
            desc.Description.ToString().Should().NotBeNullOrWhiteSpace();
            desc.DefaultSeverity.Should().Be(DiagnosticSeverity.Error);
        }

        const string explicitCtorAndCopySource = """
        using System.Collections.Generic;
        using EricksonLopez.Result;
        using EricksonLopez.ValueObjects;

        namespace App
        {
            public sealed class ExplicitBadCtor : IValueObject
            {
                public ExplicitBadCtor() { }
                public static Result<ExplicitBadCtor> Create() => Result.Success(new ExplicitBadCtor());
            }

            public sealed record ExplicitPublicCopyRecord : IValueObject
            {
                public int X { get; }
                public ExplicitPublicCopyRecord(ExplicitPublicCopyRecord original) => X = original.X;
                private ExplicitPublicCopyRecord(int x) => X = x;
                public static Result<ExplicitPublicCopyRecord> Create(int x) => Result.Success(new ExplicitPublicCopyRecord(x));
            }

            public interface IVoSubInterface : IValueObject { }
        }
        """;

        var explicitDiags = (await RoslynAnalyzerTestHelper.RunAnalyzerAsync(new ValueObjectConstructorAnalyzer(), explicitCtorAndCopySource))
            .Where(d => d.Id == ValueObjectConstructorAnalyzer.DiagnosticId)
            .OrderBy(d => d.Location.SourceSpan.Start)
            .ToArray();
        explicitDiags.Should().HaveCount(2);
        explicitDiags[0].Location.GetLineSpan().StartLinePosition.Line.Should().Be(8);
        explicitDiags[1].Location.GetLineSpan().StartLinePosition.Line.Should().Be(15);

        var wrongNsResultSource = """
        namespace WrongNs { public readonly struct Result<T> { } }
        namespace EricksonLopez.ValueObjects { public interface IValueObject { } }
        namespace App
        {
            public sealed class CustomList<T> { }
            public sealed class BadReturnVo : EricksonLopez.ValueObjects.IValueObject
            {
                public CustomList<int> SafeList { get; } = new();
                private BadReturnVo() { }
                public static WrongNs.Result<BadReturnVo> Create() => default;
            }
        }
        """;
        var rtDir2 = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var wrongComp = CSharpCompilation.Create(
            "WrongNsTest",
            [CSharpSyntaxTree.ParseText(wrongNsResultSource)],
            [
                MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                MetadataReference.CreateFromFile(Path.Combine(rtDir2, "System.Runtime.dll")),
            ],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        (await wrongComp.WithAnalyzers([new ValueObjectFactoryAnalyzer()]).GetAnalyzerDiagnosticsAsync())
            .Where(d => d.Id == ValueObjectFactoryAnalyzer.DiagnosticId).Should().ContainSingle();
        (await wrongComp.WithAnalyzers([new ValueObjectImmutabilityAnalyzer()]).GetAnalyzerDiagnosticsAsync())
            .Where(d => d.Id == ValueObjectImmutabilityAnalyzer.DiagnosticId).Should().BeEmpty();
    }
}
