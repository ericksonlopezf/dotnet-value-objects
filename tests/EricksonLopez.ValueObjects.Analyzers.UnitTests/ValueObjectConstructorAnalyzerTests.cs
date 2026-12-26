// Copyright © Erickson Lopez. MIT License.
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.ValueObjects.Analyzers;
using Microsoft.CodeAnalysis;
using Xunit;

namespace EricksonLopez.ValueObjects.Analyzers.UnitTests;

public sealed class ValueObjectConstructorAnalyzerTests
{
    private readonly ValueObjectConstructorAnalyzer _analyzer = new();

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
    public void SupportedDiagnostics_WhenInstantiated_ExposesELVO001Descriptor()
    {
        var analyzer = new ValueObjectConstructorAnalyzer();
        analyzer.SupportedDiagnostics.Should().HaveCount(1);
        var rule = analyzer.SupportedDiagnostics[0];
        rule.Id.Should().Be("ELVO001");
        rule.Title.ToString().Should().Be("Value Objects must have private or protected constructors");
        rule.DefaultSeverity.Should().Be(DiagnosticSeverity.Error);
        rule.Category.Should().Be("Architecture.Domain");
        rule.IsEnabledByDefault.Should().BeTrue();
    }

    [Fact]
    public async Task Analyze_WhenValueObjectHasPublicConstructor_ReportsDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public sealed class MySampleVo : IValueObject
        {
            public string Value { get; }
            public MySampleVo(string value) => Value = value;
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().ContainSingle(d => d.Id == "ELVO001" && d.GetMessage().Contains("MySampleVo"));
    }

    [Fact]
    public async Task Analyze_WhenGenericInterfaceIValueObjectHasPublicConstructor_ReportsDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using System;
        using EricksonLopez.ValueObjects;

        public sealed class GenericVo : IValueObject<GenericVo>
        {
            public GenericVo(int value) {}
            public bool Equals(GenericVo? other) => other is not null;
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().ContainSingle(d => d.Id == "ELVO001" && d.GetMessage().Contains("GenericVo"));
    }

    [Fact]
    public async Task Analyze_WhenValueObjectHasInternalConstructor_ReportsDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public sealed record MyVo : ValueObject
        {
            public string Value { get; }
            internal MyVo(string value) => Value = value;
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().ContainSingle(d => d.Id == "ELVO001" && d.GetMessage().Contains("MyVo"));
    }

    [Fact]
    public async Task Analyze_WhenNonAbstractValueObjectHasProtectedConstructor_ReportsDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public class NonAbstractVo : IValueObject
        {
            public string Value { get; }
            protected NonAbstractVo(string value) => Value = value;
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().ContainSingle(d => d.Id == "ELVO001" && d.GetMessage().Contains("NonAbstractVo"));
    }

    [Fact]
    public async Task Analyze_WhenBaseClassIsSingleValueObjectHasPublicConstructor_ReportsDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public sealed record ScalarVo : SingleValueObject<ScalarVo, int>
        {
            public ScalarVo(int value) : base(value) {}
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().ContainSingle(d => d.Id == "ELVO001" && d.GetMessage().Contains("ScalarVo"));
    }

    [Fact]
    public async Task Analyze_WhenBaseClassIsStringValueObjectHasPublicConstructor_ReportsDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public sealed record StringVo : StringValueObject<StringVo>
        {
            public StringVo(string value) : base(value) {}
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().ContainSingle(d => d.Id == "ELVO001" && d.GetMessage().Contains("StringVo"));
    }

    [Fact]
    public async Task Analyze_WhenAbstractValueObjectHasPublicConstructor_ReportsDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public abstract class AbstractVoWithPublicCtor : IValueObject
        {
            public AbstractVoWithPublicCtor(string value) {}
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().ContainSingle(d => d.Id == "ELVO001" && d.GetMessage().Contains("AbstractVoWithPublicCtor"));
    }

    [Fact]
    public async Task Analyze_WhenAbstractValueObjectHasInternalOrProtectedInternalConstructor_ReportsDiagnostics()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public abstract class AbstractVoBadCtors : IValueObject
        {
            internal AbstractVoBadCtors(int a) {}
            protected internal AbstractVoBadCtors(string b) {}
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().HaveCount(2);
        diagnostics.Should().OnlyContain(d => d.Id == "ELVO001");
    }

    [Fact]
    public async Task Analyze_WhenValueObjectHasPrivateConstructor_DoesNotReportDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public sealed class ValidVo : IValueObject
        {
            public string Value { get; }
            private ValidVo(string value) => Value = value;
            public static ValidVo Create(string value) => new(value);
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Analyze_WhenRecordClassValueObjectHasPrivateConstructor_DoesNotReportFalsePositiveOnCopyCtor()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.Result;
        using EricksonLopez.ValueObjects;

        public sealed record class DepartmentCode : StringValueObject<DepartmentCode>
        {
            private DepartmentCode(string value) : base(value) {}
            public static Result<DepartmentCode> Create(string value) => new DepartmentCode(value);
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Analyze_WhenValueObjectHasStaticReadonlyFieldSynthesizingStaticCtor_DoesNotReportDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.Result;
        using EricksonLopez.ValueObjects;

        public sealed class TenantId : IValueObject
        {
            public static readonly TenantId System = new("SYS");
            public string Value { get; }
            private TenantId(string value) => Value = value;
            public static Result<TenantId> Create(string value) => new TenantId(value);
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Analyze_WhenAbstractValueObjectHasProtectedOrPrivateProtectedConstructor_DoesNotReportDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public abstract record BaseVo : ValueObject
        {
            public string Value { get; }
            protected BaseVo(string value) => Value = value;
            private protected BaseVo(string value, int code) => Value = value;
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Analyze_WhenReadonlyRecordStructHasPrivateConstructor_DoesNotReportFalsePositiveOnImplicitStructCtor()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.Result;
        using EricksonLopez.ValueObjects;

        public readonly record struct QuantityVo : IValueObject<QuantityVo>
        {
            public int Value { get; }
            private QuantityVo(int value) => Value = value;
            public static Result<QuantityVo> Create(int value) => new QuantityVo(value);
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Analyze_WhenPositionalRecordHasPublicPrimaryConstructor_ReportsDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public sealed record PositionalVo(string Value) : ValueObject;
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().ContainSingle(d => d.Id == "ELVO001" && d.GetMessage().Contains("PositionalVo"));
    }

    [Fact]
    public async Task Analyze_WhenNonValueObjectTypeHasPublicConstructor_DoesNotReportDiagnostic()
    {
        var source = """
        namespace SampleNamespace;

        public sealed class RegularClass
        {
            public string Value { get; }
            public RegularClass(string value) => Value = value;
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Analyze_WhenThirdPartyTypeNamedValueObjectInDifferentNamespace_DoesNotReportDiagnostic()
    {
        var source = """
        namespace ThirdParty.Legacy;

        public interface IValueObject {}
        public abstract class ValueObject {}

        public sealed class LegacyDto : ValueObject, IValueObject
        {
            public LegacyDto(string name) {}
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Analyze_WhenValueObjectDecoratedWithAttributeHasPublicConstructor_ReportsDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        [ValueObject]
        public sealed partial class AttributeDecoratedVo
        {
            public string Value { get; }
            public AttributeDecoratedVo(string value) => Value = value;
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().ContainSingle(d => d.Id == "ELVO001" && d.GetMessage().Contains("AttributeDecoratedVo"));
    }

    [Fact]
    public async Task Analyze_WhenValueObjectDecoratedWithAttributeHasPrivateConstructor_DoesNotReportDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        [ValueObject]
        public sealed partial class AttributeDecoratedVo
        {
            public string Value { get; }
            private AttributeDecoratedVo(string value) => Value = value;
            public static AttributeDecoratedVo Create(string value) => new(value);
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Analyze_WhenValueObjectHasImplicitConstructor_ReportsDiagnostic()
    {
        var source = """
        namespace SampleNamespace;
        using EricksonLopez.ValueObjects;

        public sealed class ImplicitVo : IValueObject
        {
            public string Value { get; set; } = string.Empty;
        }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().ContainSingle(d => d.Id == "ELVO001" && d.GetMessage().Contains("ImplicitVo"));
    }

    [Fact]
    public async Task Analyze_WhenCompilationDoesNotReferenceValueObjects_AbortsCleanly()
    {
        var source = """
        namespace SampleNamespace;
        public sealed class PlainDto { public PlainDto() {} }
        """;

        var diagnostics = await RoslynAnalyzerTestHelper.RunAnalyzerWithoutVoReferencesAsync(_analyzer, source, TestContext.Current.CancellationToken);
        diagnostics.Should().BeEmpty();
    }
}
