// Copyright © Erickson Lopez. MIT License.
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.ValueObjects.Analyzers;
using Microsoft.CodeAnalysis;
using Xunit;

namespace EricksonLopez.ValueObjects.Analyzers.UnitTests;

public sealed class ValueObjectDefaultInitializationAnalyzerTests
{
    private readonly ValueObjectDefaultInitializationAnalyzer _analyzer = new();

    [Fact]
    public void SupportedDiagnostics_WhenInstantiated_ExposesELVO004Descriptor()
    {
        var analyzer = new ValueObjectDefaultInitializationAnalyzer();
        analyzer.SupportedDiagnostics.Should().HaveCount(1);
        var rule = analyzer.SupportedDiagnostics[0];
        rule.Id.Should().Be("ELVO004");
        rule.Title.ToString().Should().Be("Value Objects should not be initialized with default");
        rule.DefaultSeverity.Should().Be(DiagnosticSeverity.Error);
        rule.Category.Should().Be("Architecture.Domain");
        rule.IsEnabledByDefault.Should().BeTrue();
    }

    [Fact]
    public async Task Analyze_WhenDefaultExpressionUsedOnStructValueObject_ReportsDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public readonly record struct MyStructVo : IValueObject
        {
            public string Value { get; }
        }

        public class Consumer
        {
            public void Run()
            {
                var x = default(MyStructVo);
            }
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().ContainSingle(d => d.Id == "ELVO004" && d.GetMessage().Contains("MyStructVo"));
    }

    [Fact]
    public async Task Analyze_WhenDefaultLiteralUsedOnStructValueObject_ReportsDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public readonly record struct MyStructVo : IValueObject<MyStructVo>
        {
            public int Value { get; }
        }

        public class Consumer
        {
            public void Run()
            {
                MyStructVo x = default;
            }
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().ContainSingle(d => d.Id == "ELVO004" && d.GetMessage().Contains("MyStructVo"));
    }

    [Fact]
    public async Task Analyze_WhenObjectCreationParameterlessUsedOnStructValueObject_ReportsDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public readonly struct MyStructVo : IValueObject
        {
            public string Value { get; }
        }

        public class Consumer
        {
            public void Run()
            {
                var x = new MyStructVo();
            }
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().ContainSingle(d => d.Id == "ELVO004" && d.GetMessage().Contains("MyStructVo"));
    }

    [Fact]
    public async Task Analyze_WhenImplicitTargetTypedObjectCreationUsedOnStructValueObject_ReportsDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public readonly record struct MyStructVo : IValueObject<MyStructVo>
        {
            public int Value { get; }
        }

        public class Consumer
        {
            public MyStructVo Run()
            {
                MyStructVo x = new();
                return new();
            }
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().HaveCount(2);
        diagnostics.Should().OnlyContain(d => d.Id == "ELVO004" && d.GetMessage().Contains("MyStructVo"));
    }

    [Fact]
    public async Task Analyze_WhenNonEmptyArrayOfStructValueObjectAllocated_ReportsDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public readonly record struct MyStructVo : IValueObject<MyStructVo>
        {
            public int Value { get; }
        }

        public class Consumer
        {
            public void Run(int dynamicCount)
            {
                var single = new MyStructVo[1];
                var dynamicArr = new MyStructVo[dynamicCount];
            }
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().HaveCount(2);
        diagnostics.Should().OnlyContain(d => d.Id == "ELVO004" && d.GetMessage().Contains("MyStructVo"));
    }

    [Fact]
    public async Task Analyze_WhenEmptyOrInitializedArrayOfStructValueObjectAllocated_DoesNotReportDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public readonly record struct MyStructVo : IValueObject<MyStructVo>
        {
            public int Value { get; }
            public MyStructVo(int value) => Value = value;
        }

        public class Consumer
        {
            public void Run()
            {
                var empty = new MyStructVo[0];
                var emptyInit = new MyStructVo[] { };
                var populated = new MyStructVo[] { new MyStructVo(10) };
                var sizedPopulated = new MyStructVo[1] { new MyStructVo(20) };
            }
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Analyze_WhenExemptNullableOutComparisonAndOptionalParameterUsages_DoesNotReportDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public readonly record struct MyStructVo : IValueObject<MyStructVo>
        {
            public int Value { get; }
            private MyStructVo(int value) => Value = value;

            public static bool TryCreate(int raw, out MyStructVo result)
            {
                if (raw <= 0)
                {
                    result = default;
                    return false;
                }

                result = new MyStructVo(raw);
                return true;
            }
        }

        public class Consumer
        {
            public bool Check(MyStructVo item, MyStructVo optionalItem = default)
            {
                MyStructVo? nullableVo = default;
                if (nullableVo is null)
                {
                }

                if (item == default || item != default || default == item || default != optionalItem)
                {
                    return false;
                }

                return true;
            }
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Analyze_WhenPatternComparisonAgainstDefaultUsed_DoesNotReportELVO004()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public readonly record struct MyStructVo : IValueObject<MyStructVo>
        {
            public int Value { get; }
        }

        public class Consumer
        {
            public bool Check(MyStructVo x) => x is default || x is not default;
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().NotContain(d => d.Id == "ELVO004");
    }

    [Fact]
    public async Task Analyze_WhenAttributeAppliedOnStruct_ReportsDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        [ValueObject]
        public readonly partial struct AttributedStructVo
        {
            public int Value { get; }
        }

        public class Consumer
        {
            public void Run()
            {
                var x = default(AttributedStructVo);
            }
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().ContainSingle(d => d.Id == "ELVO004" && d.GetMessage().Contains("AttributedStructVo"));
    }

    [Fact]
    public async Task Analyze_WhenValueObjectIsClass_DoesNotReportDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public sealed class MyClassVo : IValueObject
        {
            public string Value { get; }
            private MyClassVo(string val) => Value = val;
        }

        public class Consumer
        {
            public void Run()
            {
                var x = default(MyClassVo);
            }
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Analyze_WhenNormalOrThirdPartyStruct_DoesNotReportDiagnostic()
    {
        var source = """
        namespace ThirdParty;
        using System;

        public interface IValueObject {}
        [AttributeUsage(AttributeTargets.Struct)]
        public sealed class ValueObjectAttribute : Attribute {}

        [ValueObject]
        public struct NormalStruct : IValueObject
        {
            public int Value;
        }

        public class Consumer
        {
            public void Run()
            {
                var x = default(NormalStruct);
                var y = new NormalStruct();
                NormalStruct z = default;
            }
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public void Initialize_ConfiguresConcurrentExecutionAndGeneratedCode()
    {
        var context = new RoslynAnalyzerTestHelper.TrackingAnalysisContext();
        _analyzer.Initialize(context);

        context.ConcurrentExecutionEnabled.Should().BeTrue();
        context.GeneratedCodeFlags.Should().Be(Microsoft.CodeAnalysis.Diagnostics.GeneratedCodeAnalysisFlags.None);
        context.CompilationStartActionRegistered.Should().BeTrue();
    }

    [Fact]
    public async Task Analyze_WhenObjectCreationWithoutArgumentListUsed_ReportsDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public struct MyStructVo : IValueObject
        {
            public int Amount { get; set; }
        }

        public class Consumer
        {
            public void Run()
            {
                var x = new MyStructVo { Amount = 10 };
            }
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().ContainSingle(d => d.Id == "ELVO004" && d.GetMessage().Contains("MyStructVo"));
    }

    [Fact]
    public async Task Analyze_WhenObjectCreationHasArguments_DoesNotReportDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public readonly struct MyStructVo : IValueObject
        {
            public MyStructVo(int x) {}
        }

        public class Consumer
        {
            public void Run()
            {
                var x = new MyStructVo(42);
            }
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().BeEmpty();
    }
}
