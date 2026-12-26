// Copyright © Erickson Lopez. MIT License.
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.ValueObjects.Analyzers;
using Microsoft.CodeAnalysis;
using Xunit;

namespace EricksonLopez.ValueObjects.Analyzers.UnitTests;

public sealed class ValueObjectImmutabilityAnalyzerTests
{
    private readonly ValueObjectImmutabilityAnalyzer _analyzer = new();

    [Fact]
    public void SupportedDiagnostics_WhenInstantiated_ExposesELVO003Descriptor()
    {
        var analyzer = new ValueObjectImmutabilityAnalyzer();
        analyzer.SupportedDiagnostics.Should().HaveCount(1);
        var rule = analyzer.SupportedDiagnostics[0];
        rule.Id.Should().Be("ELVO003");
        rule.Title.ToString().Should().Be("Value Objects must be immutable");
        rule.DefaultSeverity.Should().Be(DiagnosticSeverity.Error);
        rule.Category.Should().Be("Architecture.Domain");
        rule.IsEnabledByDefault.Should().BeTrue();
    }

    [Fact]
    public async Task Analyze_WhenInterfaceIValueObjectHasMutableProperty_ReportsDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public sealed class MySampleVo : IValueObject
        {
            public string Name { get; set; } = string.Empty;
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().ContainSingle(d => d.Id == "ELVO003" && d.GetMessage().Contains("Property 'Name' on Value Object 'MySampleVo'"));
    }

    [Fact]
    public async Task Analyze_WhenGenericInterfaceIValueObjectHasMutableProperty_ReportsDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using System;
        using EricksonLopez.ValueObjects;

        public sealed class MySampleVo : IValueObject<MySampleVo>
        {
            public int Value { get; set; }
            public bool Equals(MySampleVo? other) => other is not null;
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().ContainSingle(d => d.Id == "ELVO003" && d.GetMessage().Contains("Property 'Value' on Value Object 'MySampleVo'"));
    }

    [Fact]
    public async Task Analyze_WhenBaseTypeIsValueObjectWithMutableProperty_ReportsDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public sealed record ComplexAddress : ValueObject
        {
            public string Street { get; set; } = string.Empty;
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().ContainSingle(d => d.Id == "ELVO003" && d.GetMessage().Contains("Street"));
    }

    [Fact]
    public async Task Analyze_WhenBaseTypeIsSingleValueObjectWithMutableField_ReportsFieldDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public sealed record MoneyVo : SingleValueObject<MoneyVo, decimal>
        {
            public decimal RawAmount;
            private MoneyVo(decimal v) : base(v) {}
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().ContainSingle(d => d.Id == "ELVO003" && d.GetMessage().Contains("Field 'RawAmount' on Value Object 'MoneyVo'"));
    }

    [Fact]
    public async Task Analyze_WhenBaseTypeIsStringValueObjectWithPrivateSetterProperty_ReportsDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public sealed record CustomerCode : StringValueObject<CustomerCode>
        {
            public string Code { get; private set; } = string.Empty;
            private CustomerCode(string v) : base(v) {}
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().ContainSingle(d => d.Id == "ELVO003" && d.GetMessage().Contains("Code"));
    }

    [Fact]
    public async Task Analyze_WhenPropertyHasNonPrivateInitAccessor_ReportsDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public readonly record struct PositiveAmount : IValueObject<PositiveAmount>
        {
            public decimal Value { get; init; }
            internal string Tag { get; init; }
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().HaveCount(2);
        diagnostics.Should().Contain(d => d.Id == "ELVO003" && d.GetMessage().Contains("Property 'Value'"));
        diagnostics.Should().Contain(d => d.Id == "ELVO003" && d.GetMessage().Contains("Property 'Tag'"));
    }

    [Fact]
    public async Task Analyze_WhenStructValueObjectIsNotReadOnly_ReportsDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public struct MutableStructVo : IValueObject
        {
            public int Code { get; }
        }

        public record struct MutableRecordStructVo : IValueObject
        {
            public int Code { get; }
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().HaveCount(2);
        diagnostics.Should().Contain(d => d.Id == "ELVO003" && d.GetMessage().Contains("MutableStructVo"));
        diagnostics.Should().Contain(d => d.Id == "ELVO003" && d.GetMessage().Contains("MutableRecordStructVo"));
    }

    [Fact]
    public async Task Analyze_WhenMembersExposeArrayOrMutableCollections_ReportsDiagnostics()
    {
        var source = """
        namespace SampleNamespace;
        using System.Collections.Generic;
        using EricksonLopez.ValueObjects;

        public sealed record OrderLinesVo : ValueObject
        {
            public string[] Skus { get; } = [];
            public List<int> Quantities { get; } = [];
            public Dictionary<string, int> Map { get; } = [];
            public HashSet<string> Tags { get; } = [];
            public ICollection<int> Items { get; } = [];
            private readonly IList<string> _backingList = [];
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().HaveCount(6);
        diagnostics.Should().OnlyContain(d => d.Id == "ELVO003");
    }

    [Fact]
    public async Task Analyze_WhenValueObjectIsFullyImmutable_DoesNotReportDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using System.Collections.Generic;
        using System.Collections.Immutable;
        using EricksonLopez.ValueObjects;

        public sealed class ValidVo : IValueObject
        {
            public const int MaxLength = 100;
            public static readonly string DefaultKey = "DEF";
            private static readonly int[] ChecksumWeights = [1, 3, 7];
            private readonly string _internalValue;

            private ValidVo(string val) => _internalValue = val;

            public string ReadOnlyProp { get; } = string.Empty;
            public string PrivateInitProp { get; private init; } = string.Empty;
            public ImmutableArray<string> Codes { get; } = ImmutableArray<string>.Empty;
            public IReadOnlyList<int> Scores { get; } = [];
        }

        public readonly record struct ValidReadOnlyStructVo : IValueObject<ValidReadOnlyStructVo>
        {
            public int Value { get; private init; }
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Analyze_WhenNonValueObjectOrThirdPartyTypeHasMutableProperty_DoesNotReportDiagnostic()
    {
        var source = """
        namespace ThirdParty.Domain;

        public interface IValueObject {}

        public sealed class RegularEntity : IValueObject
        {
            public string Name { get; set; } = string.Empty;
            public int Age;
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Analyze_WhenValueObjectInheritsDeeplyWithMutableProperty_ReportsDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public abstract record IntermediateBase : ValueObject;

        public sealed record DeepVo : IntermediateBase
        {
            public int MutableCounter { get; set; }
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().ContainSingle(d => d.Id == "ELVO003" && d.GetMessage().Contains("MutableCounter"));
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
}
