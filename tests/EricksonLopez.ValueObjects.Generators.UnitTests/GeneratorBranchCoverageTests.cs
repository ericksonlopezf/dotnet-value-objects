// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace EricksonLopez.ValueObjects.Generators.UnitTests;

public sealed class GeneratorBranchCoverageTests
{
    private const string CoreStubs = """
    namespace EricksonLopez.ValueObjects
    {
        [System.AttributeUsage(System.AttributeTargets.Class | System.AttributeTargets.Struct, Inherited = false, AllowMultiple = false)]
        public sealed class ValueObjectAttribute : System.Attribute
        {
            public bool GenerateConversionOperators { get; set; }
            public bool GeneratePersistenceHooks { get; set; } = true;
        }

        [System.AttributeUsage(System.AttributeTargets.Class | System.AttributeTargets.Struct, Inherited = true, AllowMultiple = false)]
        public sealed class SensitiveDataAttribute : System.Attribute { }

        public interface IValueObject { }
        public interface IValueObject<TSelf> : IValueObject where TSelf : IValueObject<TSelf> { }

        public abstract record class SingleValueObject<TSelf, TValue> : IValueObject<TSelf>
            where TSelf : SingleValueObject<TSelf, TValue>
            where TValue : notnull
        {
            public TValue Value { get; }
            protected virtual bool IsSensitive => false;
            protected SingleValueObject(TValue value) => Value = value;
        }
    }
    """;

    [Fact]
    public void Generator_SkipsAbstract_NonPartial_And_NonPartialContainingTypes_And_CoversDeepContainerHeaders()
    {
        const string source = """
        using System;
        using System.Text.Json;
        using System.Text.Json.Serialization;
        using EricksonLopez.Result;
        using EricksonLopez.ValueObjects;

        namespace DeepDomain;

        // Should be ignored: abstract
        [ValueObject]
        public abstract partial class AbstractVo
        {
            public string Value { get; } = "";
        }

        // Should be ignored: non-partial target
        [ValueObject]
        public sealed class NonPartialVo
        {
            public string Value { get; } = "";
            public static Result<NonPartialVo> Create(string s) => Result.Success(new NonPartialVo());
        }

        // Should be ignored: non-partial outer container
        public class NonPartialOuter
        {
            [ValueObject]
            public sealed partial class NestedIgnoredVo
            {
                public string Value { get; } = "";
                public static Result<NestedIgnoredVo> Create(string s) => Result.Success(new NestedIgnoredVo());
            }
        }

        // Deeply nested across generic partial interface, readonly partial record struct, partial record class, readonly partial struct, and partial class
        public partial interface IOuterContract<TMarker>
        {
            public readonly partial record struct OuterRecStruct
            {
                public partial record class OuterRecClass
                {
                    public readonly partial struct OuterStruct
                    {
                        public partial class OuterClass
                        {
                            [ValueObject(GenerateConversionOperators = true)]
                            protected internal readonly partial struct DeepFieldVo
                            {
                                public readonly int Value;
                                private DeepFieldVo(int v) => Value = v;
                                public static Result<DeepFieldVo> Create(int v) => Result.Success(new DeepFieldVo(v));
                            }
                        }
                    }
                }
            }
        }

        public partial class PredeclaredConverterContainer
        {
            [ValueObject]
            [JsonConverter(typeof(CustomPredeclaredConverter))]
            public readonly partial struct PredeclaredJsonVo
            {
                public int Value { get; }
                private PredeclaredJsonVo(int v) => Value = v;
                public static Result<PredeclaredJsonVo> Create(int v) => Result.Success(new PredeclaredJsonVo(v));
            }

            public sealed class CustomPredeclaredConverter : JsonConverter<PredeclaredJsonVo>
            {
                public override PredeclaredJsonVo Read(ref Utf8JsonReader reader, Type t, JsonSerializerOptions o) => PredeclaredJsonVo.Create(reader.GetInt32()).Value;
                public override void Write(Utf8JsonWriter writer, PredeclaredJsonVo value, JsonSerializerOptions o) => writer.WriteNumberValue(value.Value);
            }
        }

        public partial class AccessibilityContainer
        {
            [ValueObject]
            private sealed partial class PrivateNestedVo
            {
                public string Value { get; }
                private PrivateNestedVo(string v) => Value = v;
                public static Result<PrivateNestedVo> Create(string v) => Result.Success(new PrivateNestedVo(v));
            }

            [ValueObject]
            protected sealed partial class ProtectedNestedVo
            {
                public string Value { get; }
                private ProtectedNestedVo(string v) => Value = v;
                public static Result<ProtectedNestedVo> Create(string v) => Result.Success(new ProtectedNestedVo(v));
            }

            [ValueObject]
            private protected sealed partial class PrivateProtectedNestedVo
            {
                public string Value { get; }
                private PrivateProtectedNestedVo(string v) => Value = v;
                public static Result<PrivateProtectedNestedVo> Create(string v) => Result.Success(new PrivateProtectedNestedVo(v));
            }
        }
        """;

        var (compilation, generated, diagnostics) = RunWithTracking(source);
        diagnostics.Should().BeEmpty();
        generated.Should().HaveCount(5);

        using var ms = new MemoryStream();
        var emit = compilation.Emit(ms);
        emit.Success.Should().BeTrue(string.Join("\n", emit.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error)));
    }

    [Fact]
    public void Generator_CoversIsSensitiveOverrides_CustomUnderlyingFormattableAndReferenceTypes_And_IncrementalCachingHashCodes()
    {
        const string source = """
        using System;
        using System.Diagnostics.CodeAnalysis;
        using System.Globalization;
        using EricksonLopez.Result;
        using EricksonLopez.ValueObjects;

        namespace CustomScalars;

        public readonly struct CustomFormattableScalar : IParsable<CustomFormattableScalar>, ISpanParsable<CustomFormattableScalar>, IFormattable
        {
            public int Number { get; }
            public CustomFormattableScalar(int n) => Number = n;
            public string ToString(string? format, IFormatProvider? formatProvider) => Number.ToString(CultureInfo.InvariantCulture);
            public static CustomFormattableScalar Parse(string s, IFormatProvider? p) => new(int.Parse(s, CultureInfo.InvariantCulture));
            public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? p, out CustomFormattableScalar r)
            {
                if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)) { r = new(n); return true; }
                r = default; return false;
            }
            public static CustomFormattableScalar Parse(ReadOnlySpan<char> s, IFormatProvider? p) => new(int.Parse(s, CultureInfo.InvariantCulture));
            public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? p, out CustomFormattableScalar r)
            {
                if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)) { r = new(n); return true; }
                r = default; return false;
            }
        }

        public readonly struct CustomPlainScalar : IParsable<CustomPlainScalar>
        {
            public int Number { get; }
            public CustomPlainScalar(int n) => Number = n;
            public override string ToString() => Number.ToString(CultureInfo.InvariantCulture);
            public static CustomPlainScalar Parse(string s, IFormatProvider? p) => new(int.Parse(s, CultureInfo.InvariantCulture));
            public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? p, out CustomPlainScalar r)
            {
                if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)) { r = new(n); return true; }
                r = default; return false;
            }
        }

        public sealed class CustomRefScalar : IParsable<CustomRefScalar>
        {
            public string Raw { get; }
            public CustomRefScalar(string r) => Raw = r;
            public override string ToString() => Raw;
            public static CustomRefScalar Parse(string s, IFormatProvider? p) => new(s);
            public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? p, [MaybeNullWhen(false)] out CustomRefScalar r)
            {
                if (!string.IsNullOrEmpty(s)) { r = new(s); return true; }
                r = null; return false;
            }
        }

        [ValueObject]
        public sealed partial record class FormattableWrapperVo : SingleValueObject<FormattableWrapperVo, CustomFormattableScalar>
        {
            protected override bool IsSensitive => false;
            private FormattableWrapperVo(CustomFormattableScalar v) : base(v) { }
            public static Result<FormattableWrapperVo> Create(CustomFormattableScalar v) => Result.Success(new FormattableWrapperVo(v));
        }

        [ValueObject]
        public sealed partial record class PlainScalarWrapperVo : SingleValueObject<PlainScalarWrapperVo, CustomPlainScalar>
        {
            protected override bool IsSensitive => true;
            private PlainScalarWrapperVo(CustomPlainScalar v) : base(v) { }
            public static Result<PlainScalarWrapperVo> Create(CustomPlainScalar v) => Result.Success(new PlainScalarWrapperVo(v));
        }

        [ValueObject]
        public sealed partial record class RefScalarWrapperVo : SingleValueObject<RefScalarWrapperVo, CustomRefScalar>
        {
            private RefScalarWrapperVo(CustomRefScalar v) : base(v) { }
            public static Result<RefScalarWrapperVo> Create(CustomRefScalar v) => Result.Success(new RefScalarWrapperVo(v));
        }
        """;

        var trees = new[]
        {
            CSharpSyntaxTree.ParseText(CoreStubs),
            CSharpSyntaxTree.ParseText(source),
        };

        var compilation1 = CSharpCompilation.Create(
            "CustomScalarsAssembly",
            trees,
            GetRefs(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var generator = new ValueObjectIncrementalGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [generator.AsSourceGenerator()],
            driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation1, out var outComp1, out var diags1);
        diags1.Should().BeEmpty();

        // Second incremental run with unrelated syntax tree exercises GetHashCode and Equals on VoGenerationSpec, ContainingTypeSpec, EquatableArray, and AssemblyCapabilities
        var compilation2 = compilation1.AddSyntaxTrees(CSharpSyntaxTree.ParseText("namespace CustomScalars { internal static class NoOp { } }"));
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation2, out var outComp2, out var diags2);
        diags2.Should().BeEmpty();

        // Also invoke internal FindValueObjectAttribute helper directly
        var voSymbol = outComp2.GetTypeByMetadataName("CustomScalars.FormattableWrapperVo")!;
        ValueObjectIncrementalGenerator.FindValueObjectAttribute(voSymbol).Should().NotBeNull();
        var nonVoSymbol = outComp2.GetTypeByMetadataName("CustomScalars.CustomRefScalar")!;
        ValueObjectIncrementalGenerator.FindValueObjectAttribute(nonVoSymbol).Should().BeNull();

        using var ms = new MemoryStream();
        var emit = outComp1.Emit(ms);
        emit.Success.Should().BeTrue(string.Join("\n", emit.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error)));
    }

    [Fact]
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Reflection over dynamically emitted test assembly.")]
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Reflection over dynamically emitted test assembly.")]
    public void InternalModelStructs_EqualsAndGetHashCode_AreCoveredCompletely()
    {
        var genType = typeof(ValueObjectIncrementalGenerator);

        var capType = genType.GetNestedType("AssemblyCapabilities", BindingFlags.NonPublic)!;
        var capA = Activator.CreateInstance(capType, true, true, false)!;
        var capB = Activator.CreateInstance(capType, true, true, false)!;
        var capC = Activator.CreateInstance(capType, false, false, true)!;
        capA.Equals(capB).Should().BeTrue();
        capA.Equals(capC).Should().BeFalse();
        capA.Equals("other").Should().BeFalse();
        capA.GetHashCode().Should().Be(capB.GetHashCode());
        capC.GetHashCode().Should().NotBe(0);

        var containType = genType.GetNestedType("ContainingTypeSpec", BindingFlags.NonPublic)!;
        var ctA = Activator.CreateInstance(containType, "Outer", "partial class Outer")!;
        var ctB = Activator.CreateInstance(containType, "Outer", "partial class Outer")!;
        var ctC = Activator.CreateInstance(containType, "Other", "partial class Other")!;
        ctA.Equals(ctB).Should().BeTrue();
        ctA.Equals(ctC).Should().BeFalse();
        ctA.GetHashCode().Should().Be(ctB.GetHashCode());
        ctA.Equals(null).Should().BeFalse();

        var eqArrOpen = genType.GetNestedType("EquatableArray`1", BindingFlags.NonPublic)!;
        var eqArrType = eqArrOpen.MakeGenericType(containType);
        var arr1 = Array.CreateInstance(containType, 1);
        arr1.SetValue(ctA, 0);
        var arr2 = Array.CreateInstance(containType, 1);
        arr2.SetValue(ctB, 0);
        var arr3 = Array.CreateInstance(containType, 1);
        arr3.SetValue(ctC, 0);
        var arrEmpty = Array.CreateInstance(containType, 0);

        var eq1 = Activator.CreateInstance(eqArrType, arr1)!;
        var eq2 = Activator.CreateInstance(eqArrType, arr2)!;
        var eq3 = Activator.CreateInstance(eqArrType, arr3)!;
        var eqEmpty = Activator.CreateInstance(eqArrType, arrEmpty)!;
        var eqDefault = Activator.CreateInstance(eqArrType)!;

        eq1.Equals(eq1).Should().BeTrue();
        eq1.Equals(eq2).Should().BeTrue();
        eq1.Equals(eq3).Should().BeFalse();
        eq1.Equals(eqEmpty).Should().BeFalse();
        eq1.Equals("not-array").Should().BeFalse();
        eqEmpty.Equals(eqDefault).Should().BeTrue();
        eq1.GetHashCode().Should().Be(eq2.GetHashCode());
        eqEmpty.GetHashCode().Should().Be(0);
        eqDefault.GetHashCode().Should().Be(0);

        // Exercise VoGenerationSpec.Equals(null / object / different fields) & GetHashCode
        var specType = typeof(ValueObjectIncrementalGenerator).GetNestedType("VoGenerationSpec", System.Reflection.BindingFlags.NonPublic)!;
        var kindType = typeof(ValueObjectIncrementalGenerator).GetNestedType("UnderlyingPrimitiveKind", System.Reflection.BindingFlags.NonPublic)!;
        object strKind = Enum.ToObject(kindType, 0);
        object intKind = Enum.ToObject(kindType, 7);

        object MakeSpec(bool flag, object kind) => Activator.CreateInstance(
            specType,
            "Hint.g.cs",
            "MyNs",
            eq1,
            "public readonly partial struct",
            "MyVo",
            "public",
            flag,
            "string",
            flag,
            kind,
            flag,
            flag,
            flag,
            "Value",
            flag,
            flag,
            flag,
            flag,
            flag,
            flag)!;

        var specTrue1 = MakeSpec(true, strKind);
        var specTrue2 = MakeSpec(true, strKind);
        var specFalse = MakeSpec(false, intKind);
        var typedSpecEquals = specType.GetMethod("Equals", [specType])!;

        specTrue1.GetHashCode().Should().Be(specTrue2.GetHashCode());
        specFalse.GetHashCode();
        specTrue1.Equals((object)specTrue1).Should().BeTrue();
        specTrue1.Equals((object)specTrue2).Should().BeTrue();
        specTrue1.Equals((object)specFalse).Should().BeFalse();
        specTrue1.Equals("not-a-spec").Should().BeFalse();
        ((bool)typedSpecEquals.Invoke(specTrue1, [null])!).Should().BeFalse();
    }

    [Fact]
    public void Generator_EfCoreAndDapperHooks_CompileWithZeroWarnings_WhenWarningsAsErrorsEnabled()
    {
        const string source = """
        #nullable enable
        using System;
        using System.Data;
        using System.Linq.Expressions;
        using EricksonLopez.Result;
        using EricksonLopez.ValueObjects;

        namespace Dapper
        {
            public static class SqlMapper
            {
                public abstract class TypeHandler<T>
                {
                    public abstract void SetValue(IDbDataParameter parameter, T? value);
                    public abstract T? Parse(object value);
                }
            }
        }

        namespace Microsoft.EntityFrameworkCore.Storage.ValueConversion
        {
            public abstract class ValueConverter
            {
                public virtual Func<object?, object?> ConvertToProvider => static x => x;
                public virtual Func<object?, object?> ConvertFromProvider => static x => x;
            }

            public class ValueConverter<TModel, TProvider> : ValueConverter
            {
                public ValueConverter(
                    Expression<Func<TModel, TProvider>> convertToProviderExpression,
                    Expression<Func<TProvider, TModel>> convertFromProviderExpression)
                {
                }
            }
        }

        namespace WarningsAsErrorsRegression
        {
            [ValueObject]
            public readonly partial record struct StructHookCode
            {
                public string Value { get; }
                private StructHookCode(string value) => Value = value;
                public static Result<StructHookCode> Create(string? value) =>
                    string.IsNullOrWhiteSpace(value)
                        ? Result.Failure<StructHookCode>(Error.Validation("Code.Empty", "Required."))
                        : Result.Success(new StructHookCode(value));
            }

            [ValueObject]
            public sealed partial class ClassHookCode
            {
                public string Value { get; }
                private ClassHookCode(string value) => Value = value;
                public static Result<ClassHookCode> Create(string? value) =>
                    string.IsNullOrWhiteSpace(value)
                        ? Result.Failure<ClassHookCode>(Error.Validation("Code.Empty", "Required."))
                        : Result.Success(new ClassHookCode(value));
            }
        }
        """;

        var trees = new[]
        {
            CSharpSyntaxTree.ParseText(CoreStubs),
            CSharpSyntaxTree.ParseText(source),
        };

        var extraRefs = GetRefs().Concat(
            [MetadataReference.CreateFromFile(typeof(System.Data.IDbDataParameter).Assembly.Location)]).ToArray();

        var compilation = CSharpCompilation.Create(
            "WarningsAsErrorsRegressionAssembly",
            trees,
            extraRefs,
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable,
                generalDiagnosticOption: ReportDiagnostic.Error));

        var generator = new ValueObjectIncrementalGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var genDiagnostics);
        genDiagnostics.Should().BeEmpty();

        using var ms = new MemoryStream();
        var emit = outputCompilation.Emit(ms);
        emit.Diagnostics.Where(d => d.Severity >= DiagnosticSeverity.Warning)
            .Should().BeEmpty();
        emit.Success.Should().BeTrue();
    }

    [Fact]
    public void Generator_RuntimeExecutionAcrossPrimitivesSensitivityAndFormatting_KillsMutants()
    {
        const string persistenceStubs = """
        namespace Dapper
        {
            public static class SqlMapper
            {
                public abstract class TypeHandler<T>
                {
                    public abstract void SetValue(System.Data.IDbDataParameter parameter, T? value);
                    public abstract T? Parse(object value);
                }
            }
        }

        namespace Microsoft.EntityFrameworkCore.Storage.ValueConversion
        {
            public class ValueConverter<TModel, TProvider>
            {
                public System.Linq.Expressions.Expression<System.Func<TModel, TProvider>> ConvertToProviderExpression { get; }
                public System.Linq.Expressions.Expression<System.Func<TProvider, TModel>> ConvertFromProviderExpression { get; }

                public ValueConverter(
                    System.Linq.Expressions.Expression<System.Func<TModel, TProvider>> convertToProviderExpression,
                    System.Linq.Expressions.Expression<System.Func<TProvider, TModel>> convertFromProviderExpression)
                {
                    ConvertToProviderExpression = convertToProviderExpression;
                    ConvertFromProviderExpression = convertFromProviderExpression;
                }
            }
        }
        """;

        const string source = """
        using System;
        using System.Diagnostics.CodeAnalysis;
        using System.Globalization;
        using System.Text.Json;
        using EricksonLopez.Result;
        using EricksonLopez.ValueObjects;

        // Global namespace VO (tests indentLevel == 0 path)
        [ValueObject(GenerateConversionOperators = true, GeneratePersistenceHooks = false)]
        public partial struct GlobalIntVo
        {
            public int Value { get; }
            private GlobalIntVo(int v) => Value = v;
            public static Result<GlobalIntVo> Create(int v) => v > 0 ? Result.Success(new GlobalIntVo(v)) : Result.Failure<GlobalIntVo>(Error.Validation("G.Bad", "Must be > 0."));
        }

        namespace RuntimeSuite
        {
            public sealed class FakeDbParameter : System.Data.IDbDataParameter
            {
                public System.Data.DbType DbType { get; set; }
                public System.Data.ParameterDirection Direction { get; set; }
                public bool IsNullable => true;
                [AllowNull] public string ParameterName { get; set; } = string.Empty;
                [AllowNull] public string SourceColumn { get; set; } = string.Empty;
                public System.Data.DataRowVersion SourceVersion { get; set; }
                public object? Value { get; set; }
                public byte Precision { get; set; }
                public byte Scale { get; set; }
                public int Size { get; set; }
            }

            public partial class AccessContainer
            {
                [ValueObject]
                private partial struct PrivVo { public int Value { get; } private PrivVo(int v) => Value = v; public static Result<PrivVo> Create(int v) => Result.Success(new PrivVo(v)); }
                [ValueObject]
                protected partial struct ProtVo { public int Value { get; } private ProtVo(int v) => Value = v; public static Result<ProtVo> Create(int v) => Result.Success(new ProtVo(v)); }
                [ValueObject]
                protected internal partial struct ProtIntVo { public int Value { get; } private ProtIntVo(int v) => Value = v; public static Result<ProtIntVo> Create(int v) => Result.Success(new ProtIntVo(v)); }
                [ValueObject]
                private protected partial struct PrivProtVo { public int Value { get; } private PrivProtVo(int v) => Value = v; public static Result<PrivProtVo> Create(int v) => Result.Success(new PrivProtVo(v)); }
            }

            [ValueObject(GenerateConversionOperators = true)]
            public partial struct NonReadOnlyIntVo
            {
                public int Value { get; }
                private NonReadOnlyIntVo(int v) => Value = v;
                public static Result<NonReadOnlyIntVo> Create(int v) => v > 0 ? Result.Success(new NonReadOnlyIntVo(v)) : Result.Failure<NonReadOnlyIntVo>(Error.Validation("Int.Neg", "Bad int."));
            }

            [ValueObject(GenerateConversionOperators = true)]
            [SensitiveData]
            public partial class NonSealedSensitiveDecimalVo
            {
                public decimal Value { get; }
                private NonSealedSensitiveDecimalVo(decimal v) => Value = v;
                public static Result<NonSealedSensitiveDecimalVo> Create(decimal v) => v > 0m ? Result.Success(new NonSealedSensitiveDecimalVo(v)) : Result.Failure<NonSealedSensitiveDecimalVo>(Error.Validation("Dec.Neg", "Bad dec."));
            }

            [ValueObject(GenerateConversionOperators = true)]
            public readonly partial record struct PlainCharVo
            {
                public char Value { get; }
                private PlainCharVo(char v) => Value = v;
                public static Result<PlainCharVo> Create(char v) => v == 'A' ? Result.Success(new PlainCharVo(v)) : Result.Failure<PlainCharVo>(Error.Validation("Char.Bad", "Must be A."));
            }

            [ValueObject(GenerateConversionOperators = true)]
            [SensitiveData]
            public sealed partial class SensitiveCharVo
            {
                public char Value { get; }
                private SensitiveCharVo(char v) => Value = v;
                public static Result<SensitiveCharVo> Create(char v) => v == 'A' ? Result.Success(new SensitiveCharVo(v)) : Result.Failure<SensitiveCharVo>(Error.Validation("Char.Bad", "Must be A."));
            }

            [ValueObject(GenerateConversionOperators = true)]
            public sealed partial class StringWithSpanVo
            {
                public string Value { get; }
                private StringWithSpanVo(string v) => Value = v;
                public static Result<StringWithSpanVo> Create(string? v) => string.IsNullOrEmpty(v) ? Result.Failure<StringWithSpanVo>(Error.Validation("S.Req", "Req.")) : Create(v.AsSpan());
                public static Result<StringWithSpanVo> Create(ReadOnlySpan<char> v) => v.Length >= 2 ? Result.Success(new StringWithSpanVo(v.ToString())) : Result.Failure<StringWithSpanVo>(Error.Validation("S.Short", "Too short."));
            }

            [ValueObject(GenerateConversionOperators = true)]
            [SensitiveData]
            public sealed partial class SensitiveStringSpanVo
            {
                public string Value { get; }
                private SensitiveStringSpanVo(string v) => Value = v;
                public static Result<SensitiveStringSpanVo> Create(string? v) => string.IsNullOrEmpty(v) ? Result.Failure<SensitiveStringSpanVo>(Error.Validation("S.Req", "Req.")) : Create(v.AsSpan());
                public static Result<SensitiveStringSpanVo> Create(ReadOnlySpan<char> v) => v.Length >= 2 ? Result.Success(new SensitiveStringSpanVo(v.ToString())) : Result.Failure<SensitiveStringSpanVo>(Error.Validation("S.Short", "Too short."));
            }

            [ValueObject(GenerateConversionOperators = true)]
            public sealed partial class StringNoSpanVo
            {
                public string Value { get; }
                private StringNoSpanVo(string v) => Value = v;
                public static Result<StringNoSpanVo> Create(string? v) => v is { Length: >= 2 } ? Result.Success(new StringNoSpanVo(v)) : Result.Failure<StringNoSpanVo>(Error.Validation("S.Short", "Too short."));
            }

            [ValueObject(GenerateConversionOperators = true)]
            [SensitiveData]
            public sealed partial class SensitiveStringNoSpanVo
            {
                public string Value { get; }
                private SensitiveStringNoSpanVo(string v) => Value = v;
                public static Result<SensitiveStringNoSpanVo> Create(string? v) => v is { Length: >= 2 } ? Result.Success(new SensitiveStringNoSpanVo(v)) : Result.Failure<SensitiveStringNoSpanVo>(Error.Validation("S.Short", "Too short."));
            }

            [ValueObject] public readonly partial record struct BoolVo { public bool Value { get; } private BoolVo(bool v) => Value = v; public static Result<BoolVo> Create(bool v) => Result.Success(new BoolVo(v)); }
            [ValueObject] public readonly partial record struct ByteVo { public byte Value { get; } private ByteVo(byte v) => Value = v; public static Result<ByteVo> Create(byte v) => Result.Success(new ByteVo(v)); }
            [ValueObject] public readonly partial record struct SByteVo { public sbyte Value { get; } private SByteVo(sbyte v) => Value = v; public static Result<SByteVo> Create(sbyte v) => Result.Success(new SByteVo(v)); }
            [ValueObject] public readonly partial record struct ShortVo { public short Value { get; } private ShortVo(short v) => Value = v; public static Result<ShortVo> Create(short v) => Result.Success(new ShortVo(v)); }
            [ValueObject] public readonly partial record struct UShortVo { public ushort Value { get; } private UShortVo(ushort v) => Value = v; public static Result<UShortVo> Create(ushort v) => Result.Success(new UShortVo(v)); }
            [ValueObject] public readonly partial record struct UIntVo { public uint Value { get; } private UIntVo(uint v) => Value = v; public static Result<UIntVo> Create(uint v) => Result.Success(new UIntVo(v)); }
            [ValueObject] public readonly partial record struct LongVo { public long Value { get; } private LongVo(long v) => Value = v; public static Result<LongVo> Create(long v) => Result.Success(new LongVo(v)); }
            [ValueObject] public readonly partial record struct ULongVo { public ulong Value { get; } private ULongVo(ulong v) => Value = v; public static Result<ULongVo> Create(ulong v) => Result.Success(new ULongVo(v)); }
            [ValueObject] public readonly partial record struct FloatVo { public float Value { get; } private FloatVo(float v) => Value = v; public static Result<FloatVo> Create(float v) => Result.Success(new FloatVo(v)); }
            [ValueObject] public readonly partial record struct DoubleVo { public double Value { get; } private DoubleVo(double v) => Value = v; public static Result<DoubleVo> Create(double v) => Result.Success(new DoubleVo(v)); }
            [ValueObject] public readonly partial record struct GuidVo { public Guid Value { get; } private GuidVo(Guid v) => Value = v; public static Result<GuidVo> Create(Guid v) => Result.Success(new GuidVo(v)); }
            [ValueObject] public readonly partial record struct DateOnlyVo { public DateOnly Value { get; } private DateOnlyVo(DateOnly v) => Value = v; public static Result<DateOnlyVo> Create(DateOnly v) => Result.Success(new DateOnlyVo(v)); }
            [ValueObject] public readonly partial record struct TimeOnlyVo { public TimeOnly Value { get; } private TimeOnlyVo(TimeOnly v) => Value = v; public static Result<TimeOnlyVo> Create(TimeOnly v) => Result.Success(new TimeOnlyVo(v)); }
            [ValueObject] public readonly partial record struct DateTimeVo { public DateTime Value { get; } private DateTimeVo(DateTime v) => Value = v; public static Result<DateTimeVo> Create(DateTime v) => Result.Success(new DateTimeVo(v)); }
            [ValueObject] public readonly partial record struct DateTimeOffsetVo { public DateTimeOffset Value { get; } private DateTimeOffsetVo(DateTimeOffset v) => Value = v; public static Result<DateTimeOffsetVo> Create(DateTimeOffset v) => Result.Success(new DateTimeOffsetVo(v)); }

            public readonly struct CustomFormattableType : IFormattable, IParsable<CustomFormattableType>
            {
                public int N { get; }
                public CustomFormattableType(int n) => N = n;
                public string ToString(string? f, IFormatProvider? p) => N.ToString(CultureInfo.InvariantCulture);
                public static CustomFormattableType Parse(string s, IFormatProvider? p) => new(int.Parse(s, CultureInfo.InvariantCulture));
                public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? p, out CustomFormattableType r)
                {
                    if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)) { r = new(n); return true; }
                    r = default; return false;
                }
                public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? p, out CustomFormattableType r)
                {
                    if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)) { r = new(n); return true; }
                    r = default; return false;
                }
            }

            public sealed class CustomPlainClassType : IParsable<CustomPlainClassType>
            {
                public string Text { get; }
                public CustomPlainClassType(string t) => Text = t;
                public override string ToString() => Text;
                public static CustomPlainClassType Parse(string s, IFormatProvider? p) => new(s);
                public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? p, [MaybeNullWhen(false)] out CustomPlainClassType r)
                {
                    if (!string.IsNullOrEmpty(s)) { r = new(s); return true; }
                    r = null; return false;
                }
            }

            [ValueObject]
            public readonly partial record struct CustomStructWrapper
            {
                public CustomFormattableType Value { get; }
                private CustomStructWrapper(CustomFormattableType v) => Value = v;
                public static Result<CustomStructWrapper> Create(CustomFormattableType v) => Result.Success(new CustomStructWrapper(v));
            }

            [ValueObject]
            public sealed partial class CustomClassWrapper
            {
                public CustomPlainClassType Value { get; }
                private CustomClassWrapper(CustomPlainClassType v) => Value = v;
                public static Result<CustomClassWrapper> Create(CustomPlainClassType v) => Result.Success(new CustomClassWrapper(v));
            }

            public static class Runner
            {
                public static void ExerciseAll()
                {
                    // Explicit casts + errors (sensitive & non-sensitive)
                    var gi = (GlobalIntVo)42;
                    if ((int)gi != 42) throw new InvalidOperationException("Cast failed");
                    var nri = (NonReadOnlyIntVo)7;
                    if ((int)nri != 7) throw new InvalidOperationException("Cast failed");
                    try { _ = (NonReadOnlyIntVo)(-1); throw new Exception("Should fail"); }
                    catch (InvalidCastException ex) when (ex.Message.Contains("Cannot cast '-1'", StringComparison.Ordinal)) { }

                    var dsv = (NonSealedSensitiveDecimalVo)12.5m;
                    if ((decimal)dsv != 12.5m) throw new InvalidOperationException("Cast failed");
                    try { _ = (NonSealedSensitiveDecimalVo)(-1m); throw new Exception("Should fail"); }
                    catch (InvalidCastException ex) when (ex.Message.Contains("Cannot cast sensitive value", StringComparison.Ordinal)) { }

                    // Parsable / SpanParsable / CharParsable / Sensitive vs Non-Sensitive errors
                    if (NonReadOnlyIntVo.Parse("5", null).Value != 5) throw new Exception("Parse int");
                    if (NonReadOnlyIntVo.Parse("5".AsSpan(), null).Value != 5) throw new Exception("Parse span int");
                    if (!NonReadOnlyIntVo.TryParse("5", null, out var iOut) || iOut.Value != 5) throw new Exception("TryParse int");
                    if (NonReadOnlyIntVo.TryParse("abc", null, out _)) throw new Exception("Bad TryParse int");
                    if (!NonReadOnlyIntVo.TryParse("5".AsSpan(), null, out _)) throw new Exception("Span TryParse");
                    if (NonReadOnlyIntVo.TryParse("abc".AsSpan(), null, out _)) throw new Exception("Span bad TryParse");
                    try { NonReadOnlyIntVo.Parse((string)null!, null); throw new Exception("Null"); } catch (ArgumentNullException) { }
                    try { NonReadOnlyIntVo.Parse("bad", null); throw new Exception("Bad"); } catch (FormatException ex) when (ex.Message.Contains("Cannot parse 'bad'", StringComparison.Ordinal)) { }
                    try { NonReadOnlyIntVo.Parse("-1", null); throw new Exception("Neg"); } catch (FormatException ex) when (ex.Message.Contains("Cannot parse '-1'", StringComparison.Ordinal)) { }
                    try { NonReadOnlyIntVo.Parse("bad".AsSpan(), null); throw new Exception("SpanBad"); } catch (FormatException ex) when (ex.Message.Contains("Cannot parse span", StringComparison.Ordinal)) { }
                    try { NonReadOnlyIntVo.Parse("-1".AsSpan(), null); throw new Exception("SpanNeg"); } catch (FormatException ex) when (ex.Message.Contains("Cannot parse span as NonReadOnlyIntVo", StringComparison.Ordinal)) { }

                    try { NonSealedSensitiveDecimalVo.Parse("bad", null); throw new Exception("SensBad"); } catch (FormatException ex) when (ex.Message.Contains("Cannot parse sensitive input for NonSealedSensitiveDecimalVo", StringComparison.Ordinal)) { }
                    try { NonSealedSensitiveDecimalVo.Parse("-1", null); throw new Exception("SensNeg"); } catch (FormatException ex) when (ex.Message.Contains("Cannot parse sensitive input as NonSealedSensitiveDecimalVo", StringComparison.Ordinal)) { }
                    try { NonSealedSensitiveDecimalVo.Parse("bad".AsSpan(), null); throw new Exception("SensSpanBad"); } catch (FormatException ex) when (ex.Message.Contains("Cannot parse sensitive input for NonSealedSensitiveDecimalVo", StringComparison.Ordinal)) { }
                    try { NonSealedSensitiveDecimalVo.Parse("-1".AsSpan(), null); throw new Exception("SensSpanNeg"); } catch (FormatException ex) when (ex.Message.Contains("Cannot parse sensitive input as NonSealedSensitiveDecimalVo", StringComparison.Ordinal)) { }

                    // Char
                    if (PlainCharVo.Parse("A", null).Value != 'A' || PlainCharVo.Parse("A".AsSpan(), null).Value != 'A') throw new Exception("Char");
                    if (!PlainCharVo.TryParse("A", null, out _) || PlainCharVo.TryParse("AB", null, out _) || PlainCharVo.TryParse((string?)null, null, out _)) throw new Exception("Char TryParse");
                    if (!PlainCharVo.TryParse("A".AsSpan(), null, out _) || PlainCharVo.TryParse("AB".AsSpan(), null, out _) || PlainCharVo.TryParse("B".AsSpan(), null, out _)) throw new Exception("Char Span TryParse");
                    try { PlainCharVo.Parse("AB", null); throw new Exception("Char2"); } catch (FormatException ex) when (ex.Message.Contains("global::System.Char", StringComparison.Ordinal)) { }
                    try { PlainCharVo.Parse("B", null); throw new Exception("CharB"); } catch (FormatException) { }
                    try { PlainCharVo.Parse("AB".AsSpan(), null); throw new Exception("CharSpan2"); } catch (FormatException ex) when (ex.Message.Contains("Cannot parse span as global::System.Char", StringComparison.Ordinal)) { }
                    try { PlainCharVo.Parse("B".AsSpan(), null); throw new Exception("CharSpanB"); } catch (FormatException) { }

                    try { SensitiveCharVo.Parse("AB", null); throw new Exception("SChar2"); } catch (FormatException ex) when (ex.Message.Contains("Cannot parse sensitive input for SensitiveCharVo", StringComparison.Ordinal)) { }
                    try { SensitiveCharVo.Parse("B", null); throw new Exception("SCharB"); } catch (FormatException ex) when (ex.Message.Contains("Cannot parse sensitive input as SensitiveCharVo", StringComparison.Ordinal)) { }
                    try { SensitiveCharVo.Parse("AB".AsSpan(), null); throw new Exception("SCharSpan2"); } catch (FormatException ex) when (ex.Message.Contains("Cannot parse sensitive input for SensitiveCharVo", StringComparison.Ordinal)) { }
                    try { SensitiveCharVo.Parse("B".AsSpan(), null); throw new Exception("SCharSpanB"); } catch (FormatException ex) when (ex.Message.Contains("Cannot parse sensitive input as SensitiveCharVo", StringComparison.Ordinal)) { }
                    if (!SensitiveCharVo.TryParse("A", null, out _) || SensitiveCharVo.TryParse("B", null, out _)) throw new Exception("SChar TryParse");

                    // String (with & without span Create, sensitive & non-sensitive)
                    if (StringWithSpanVo.Parse("ab", null).Value != "ab" || StringWithSpanVo.Parse("ab".AsSpan(), null).Value != "ab") throw new Exception("StrSpan");
                    if (!StringWithSpanVo.TryParse("ab", null, out _) || StringWithSpanVo.TryParse((string?)null, null, out _) || StringWithSpanVo.TryParse("a", null, out _)) throw new Exception("StrTry");
                    if (!StringWithSpanVo.TryParse("ab".AsSpan(), null, out _) || StringWithSpanVo.TryParse("a".AsSpan(), null, out _)) throw new Exception("StrSpanTry");
                    try { StringWithSpanVo.Parse("a", null); throw new Exception("S1"); } catch (FormatException ex) when (ex.Message.Contains("Cannot parse 'a'", StringComparison.Ordinal)) { }
                    try { StringWithSpanVo.Parse("a".AsSpan(), null); throw new Exception("S2"); } catch (FormatException ex) when (ex.Message.Contains("Cannot parse 'a'", StringComparison.Ordinal)) { }
                    try { SensitiveStringSpanVo.Parse("a", null); throw new Exception("SS1"); } catch (FormatException ex) when (ex.Message.Contains("Cannot parse sensitive input", StringComparison.Ordinal)) { }
                    try { SensitiveStringSpanVo.Parse("a".AsSpan(), null); throw new Exception("SS2"); } catch (FormatException ex) when (ex.Message.Contains("Cannot parse sensitive input", StringComparison.Ordinal)) { }
                    if (StringNoSpanVo.Parse("ab".AsSpan(), null).Value != "ab" || !StringNoSpanVo.TryParse("ab".AsSpan(), null, out _) || StringNoSpanVo.TryParse("a".AsSpan(), null, out _)) throw new Exception("NoSpan");
                    try { StringNoSpanVo.Parse("a".AsSpan(), null); throw new Exception("NS1"); } catch (FormatException ex) when (ex.Message.Contains("Cannot parse 'a'", StringComparison.Ordinal)) { }
                    try { SensitiveStringNoSpanVo.Parse("a".AsSpan(), null); throw new Exception("SNS1"); } catch (FormatException ex) when (ex.Message.Contains("Cannot parse sensitive input", StringComparison.Ordinal)) { }

                    // JSON round-trip & invalid token paths across all primitive kinds
                    RoundTrip(BoolVo.Create(true).Value, "123");
                    RoundTrip(ByteVo.Create(5).Value, "\"x\"");
                    RoundTrip(SByteVo.Create(-5).Value, "\"x\"");
                    RoundTrip(ShortVo.Create(5).Value, "\"x\"");
                    RoundTrip(UShortVo.Create(5).Value, "\"x\"");
                    RoundTrip(NonReadOnlyIntVo.Create(5).Value, "\"x\"");
                    RoundTrip(UIntVo.Create(5u).Value, "\"x\"");
                    RoundTrip(LongVo.Create(5L).Value, "\"x\"");
                    RoundTrip(ULongVo.Create(5UL).Value, "\"x\"");
                    RoundTrip(FloatVo.Create(1.5f).Value, "\"x\"");
                    RoundTrip(DoubleVo.Create(1.5).Value, "\"x\"");
                    RoundTrip(NonSealedSensitiveDecimalVo.Create(1.5m).Value, "\"x\"");
                    RoundTrip(PlainCharVo.Create('A').Value, "123");
                    RoundTrip(GuidVo.Create(Guid.NewGuid()).Value, "123");
                    RoundTrip(DateOnlyVo.Create(new DateOnly(2026, 1, 2)).Value, "123");
                    RoundTrip(TimeOnlyVo.Create(new TimeOnly(12, 30)).Value, "123");
                    RoundTrip(DateTimeVo.Create(new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc)).Value, "123");
                    RoundTrip(DateTimeOffsetVo.Create(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero)).Value, "123");
                    RoundTrip(StringWithSpanVo.Create("ok").Value, "123");
                    RoundTrip(CustomStructWrapper.Create(new CustomFormattableType(7)).Value, "123");
                    RoundTrip(CustomClassWrapper.Create(new CustomPlainClassType("hi")).Value, "123");
                    if (JsonSerializer.Serialize((StringWithSpanVo?)null) != "null") throw new Exception("Null write");
                    if (JsonSerializer.Deserialize<StringWithSpanVo>("null") is not null) throw new Exception("Null read");
                    try { JsonSerializer.Deserialize<PlainCharVo>("\"AB\""); throw new Exception("CharLen"); } catch (JsonException) { }
                    try { JsonSerializer.Deserialize<DateOnlyVo>("\"bad\""); throw new Exception("DateOnlyBad"); } catch (JsonException) { }
                    try { JsonSerializer.Deserialize<TimeOnlyVo>("\"bad\""); throw new Exception("TimeOnlyBad"); } catch (JsonException) { }
                    try { JsonSerializer.Deserialize<CustomStructWrapper>("\"bad\""); throw new Exception("CustomBad"); } catch (JsonException) { }

                    // Dapper TypeHandler & EF ValueConverter runtime execution
                    var dapper = new StringWithSpanVoDapperTypeHandler();
                    var p = new FakeDbParameter();
                    dapper.SetValue(p, StringWithSpanVo.Create("ab").Value);
                    if ((string?)p.Value != "ab") throw new Exception("Dapper set");
                    dapper.SetValue(p, null!);
                    if (p.Value != DBNull.Value) throw new Exception("Dapper null");
                    if (dapper.Parse("ab")?.Value != "ab") throw new Exception("Dapper parse");
                    try { dapper.Parse("a"); throw new Exception("Dapper bad"); } catch (FormatException) { }

                    var intDapper = new NonReadOnlyIntVoDapperTypeHandler();
                    var p2 = new FakeDbParameter();
                    intDapper.SetValue(p2, NonReadOnlyIntVo.Create(9).Value);
                    if ((int?)p2.Value != 9) throw new Exception("Int dapper");

                    var ef = new StringWithSpanVoValueConverter();
                    var toProv = ef.ConvertToProviderExpression.Compile();
                    var fromProv = ef.ConvertFromProviderExpression.Compile();
                    if (toProv(StringWithSpanVo.Create("ab").Value) != "ab") throw new Exception("EF to");
                    if (fromProv("ab").Value != "ab") throw new Exception("EF from");
                    try { fromProv("a"); throw new Exception("EF bad"); } catch (FormatException) { }
                }

                private static void RoundTrip<T>(T value, string badJson)
                {
                    string json = JsonSerializer.Serialize(value);
                    var back = JsonSerializer.Deserialize<T>(json);
                    if (back is null) throw new Exception("Null back");
                    try { JsonSerializer.Deserialize<T>(badJson); throw new Exception("Should throw JsonException"); }
                    catch (JsonException) { }
                }
            }
        }
        """;

        var trees = new[]
        {
            CSharpSyntaxTree.ParseText(CoreStubs),
            CSharpSyntaxTree.ParseText(persistenceStubs),
            CSharpSyntaxTree.ParseText(source),
        };

        var extraRefs = GetRefs().Concat(
            [
                MetadataReference.CreateFromFile(typeof(System.Data.IDbDataParameter).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(CultureInfo).Assembly.Location),
            ]).ToArray();

        var compilation = CSharpCompilation.Create(
            "RuntimeExecutionAssembly",
            trees,
            extraRefs,
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable,
                generalDiagnosticOption: ReportDiagnostic.Error));

        var generator = new ValueObjectIncrementalGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [generator.AsSourceGenerator()],
            driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outComp, out var genDiags);
        genDiags.Should().BeEmpty();

        var runResult = driver.GetRunResult();
        var sources = runResult.Results.SelectMany(r => r.GeneratedSources).ToList();
        sources.Should().Contain(s => s.HintName == "GlobalIntVo_ValueObject.g.cs");

        // Verify Rule 9 formatting & XML documentation across emitted sources (kills XML/blank-line/GetIndent mutants)
        var nonReadOnlySrc = sources.Single(s => s.HintName == "RuntimeSuite.NonReadOnlyIntVo_ValueObject.g.cs").SourceText.ToString();
        nonReadOnlySrc.Should().Contain("// <auto-generated/>");
        nonReadOnlySrc.Should().Contain("#nullable enable");
        nonReadOnlySrc.Should().Contain("/// <summary>");
        nonReadOnlySrc.Should().Contain("/// <param name=\"value\">");
        nonReadOnlySrc.Should().Contain("/// <returns>");
        nonReadOnlySrc.Should().Contain("/// <exception cref=\"global::System.InvalidCastException\">");
        nonReadOnlySrc.Should().Contain("[global::System.CodeDom.Compiler.GeneratedCodeAttribute(");
        nonReadOnlySrc.Should().Contain("    partial struct NonReadOnlyIntVo");
        nonReadOnlySrc.Should().Contain("        public static explicit operator");
        nonReadOnlySrc.Should().Contain("            global::System.ArgumentNullException.ThrowIfNull(s);");
        nonReadOnlySrc.Should().Contain("                throw new global::System.FormatException(");

        // Incremental inequality test: mutate one attribute property (GenerateConversionOperators = false) and check Modified
        var modifiedTree = CSharpSyntaxTree.ParseText(
            source.Replace("[ValueObject(GenerateConversionOperators = true, GeneratePersistenceHooks = false)]", "[ValueObject(GenerateConversionOperators = false, GeneratePersistenceHooks = true)]", StringComparison.Ordinal));
        var comp2 = compilation.ReplaceSyntaxTree(trees[2], modifiedTree);
        var driver2 = driver.RunGeneratorsAndUpdateCompilation(comp2, out _, out _);
        driver2.GetRunResult().Results[0].TrackedSteps.Values
            .SelectMany(s => s)
            .SelectMany(s => s.Outputs)
            .Should().Contain(o => o.Reason == IncrementalStepRunReason.Modified);

        using var ms = new MemoryStream();
        var emit = outComp.Emit(ms);
        emit.Success.Should().BeTrue(string.Join("\n", emit.Diagnostics));
        emit.Diagnostics.Where(d => d.Severity >= DiagnosticSeverity.Warning).Should().BeEmpty();

        var asm = Assembly.Load(ms.ToArray());
        var runnerType = asm.GetType("RuntimeSuite.Runner", throwOnError: true)!;
        runnerType.GetMethod("ExerciseAll", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null);

        // Verify exact generated formatting, XML doc comments, error messages, and 4-level indentation
        var norm = static (string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal);

        string strSpanNorm = norm(sources.Single(s => s.HintName == "RuntimeSuite.StringWithSpanVo_ValueObject.g.cs").SourceText.ToString());
        strSpanNorm.Should().Contain("\n        /// <summary>\n        /// Explicitly extracts the underlying value from a <c>StringWithSpanVo</c> instance.\n        /// </summary>\n        /// <param name=\"value\">The value object instance to unwrap.</param>\n        /// <returns>The underlying scalar value.</returns>\n        [global::System.CodeDom.Compiler.GeneratedCodeAttribute(");
        strSpanNorm.Should().Contain("        /// Explicitly converts an underlying scalar value into a validated <c>StringWithSpanVo</c> instance.\n        /// </summary>\n        /// <param name=\"value\">The raw scalar value to validate and wrap.</param>\n        /// <returns>A validated <c>StringWithSpanVo</c> instance.</returns>\n        /// <exception cref=\"global::System.InvalidCastException\">");
        strSpanNorm.Should().Contain("    /// Provides NativeAOT-compatible JSON serialization for <c>StringWithSpanVo</c> without dynamic reflection.");
        strSpanNorm.Should().Contain("            throw new global::System.Text.Json.JsonException(\"Expected a non-null JSON string for StringWithSpanVo.\");");
        strSpanNorm.Should().Contain("            throw new global::System.Text.Json.JsonException(\"Expected a JSON string token for StringWithSpanVo.\");");
        strSpanNorm.Should().Contain("            throw new global::System.Text.Json.JsonException(\"Expected a valid string for StringWithSpanVo.\");");
        strSpanNorm.Should().Contain("    /// Provides Dapper parameter binding and column parsing for <c>StringWithSpanVo</c>.");
        strSpanNorm.Should().Contain("    /// Provides an Entity Framework Core value converter for <c>StringWithSpanVo</c>.\n    /// </summary>\n    [global::System.CodeDom.Compiler.GeneratedCodeAttribute(");
        strSpanNorm.Should().Contain("        /// Initializes a new instance of the <c>StringWithSpanVoValueConverter</c> class.");
        strSpanNorm.Should().Contain("            if (s is null)\n            {\n                result = default!;\n                return false;\n            }");

        string charNorm = norm(sources.Single(s => s.HintName == "RuntimeSuite.PlainCharVo_ValueObject.g.cs").SourceText.ToString());
        charNorm.Should().Contain("throw new global::System.FormatException($\"Cannot parse '{s}' as global::System.Char for PlainCharVo.\");");
        charNorm.Should().Contain("throw new global::System.FormatException(\"Cannot parse span as global::System.Char for PlainCharVo.\");");
        charNorm.Should().Contain("throw new global::System.FormatException($\"Cannot parse span as PlainCharVo: {result.Error.Description}\");");
        charNorm.Should().Contain("throw new global::System.Text.Json.JsonException(\"Expected a single-character JSON string for PlainCharVo.\");");
        charNorm.Should().Contain("writer.WriteStringValue(value.Value.ToString());");

        string sensCharNorm = norm(sources.Single(s => s.HintName == "RuntimeSuite.SensitiveCharVo_ValueObject.g.cs").SourceText.ToString());
        sensCharNorm.Should().Contain("Cannot parse sensitive input for SensitiveCharVo.");
        sensCharNorm.Should().Contain("Cannot parse sensitive input as SensitiveCharVo:");

        string sensStrNorm = norm(sources.Single(s => s.HintName == "RuntimeSuite.SensitiveStringSpanVo_ValueObject.g.cs").SourceText.ToString());
        sensStrNorm.Should().Contain("Cannot parse sensitive input as SensitiveStringSpanVo:");

        string dateOnlyNorm = norm(sources.Single(s => s.HintName == "RuntimeSuite.DateOnlyVo_ValueObject.g.cs").SourceText.ToString());
        dateOnlyNorm.Should().Contain("Expected a JSON DateOnly string for DateOnlyVo.");

        string timeOnlyNorm = norm(sources.Single(s => s.HintName == "RuntimeSuite.TimeOnlyVo_ValueObject.g.cs").SourceText.ToString());
        timeOnlyNorm.Should().Contain("Expected a JSON TimeOnly string for TimeOnlyVo.");

        string customStructNorm = norm(sources.Single(s => s.HintName == "RuntimeSuite.CustomStructWrapper_ValueObject.g.cs").SourceText.ToString());
        customStructNorm.Should().Contain("Expected a JSON string token for CustomStructWrapper.");
        customStructNorm.Should().Contain("writer.WriteStringValue(((global::System.IFormattable)value.Value).ToString(null, global::System.Globalization.CultureInfo.InvariantCulture));");

        string customClassNorm = norm(sources.Single(s => s.HintName == "RuntimeSuite.CustomClassWrapper_ValueObject.g.cs").SourceText.ToString());
        customClassNorm.Should().Contain("writer.WriteStringValue(value.Value?.ToString());");

        string boolNorm = norm(sources.Single(s => s.HintName == "RuntimeSuite.BoolVo_ValueObject.g.cs").SourceText.ToString());
        boolNorm.Should().Contain("Expected a JSON boolean token for BoolVo.");

        string protNorm = norm(sources.Single(s => s.HintName == "RuntimeSuite.AccessContainer.PrivVo_ValueObject.g.cs").SourceText.ToString());
        protNorm.Should().Contain("private sealed class PrivVoJsonConverter");
        norm(sources.Single(s => s.HintName == "RuntimeSuite.AccessContainer.ProtVo_ValueObject.g.cs").SourceText.ToString())
            .Should().Contain("protected sealed class ProtVoJsonConverter");
        norm(sources.Single(s => s.HintName == "RuntimeSuite.AccessContainer.ProtIntVo_ValueObject.g.cs").SourceText.ToString())
            .Should().Contain("protected internal sealed class ProtIntVoJsonConverter");
        norm(sources.Single(s => s.HintName == "RuntimeSuite.AccessContainer.PrivProtVo_ValueObject.g.cs").SourceText.ToString())
            .Should().Contain("private protected sealed class PrivProtVoJsonConverter");
    }

    [Fact]
    public void Generator_NestingIndentLevels3And4_GenericContainers_FileLocal_And_SingleValueBase_KillsMutants()
    {
        const string extraStubs = """
        namespace EricksonLopez.ValueObjects
        {
            public abstract record SingleValueObject<TSelf, TValue> where TSelf : SingleValueObject<TSelf, TValue>
            {
                public TValue Value { get; }
                protected SingleValueObject(TValue value) => Value = value;
            }
        }
        """;

        const string src = """
        using System;
        using System.Diagnostics.CodeAnalysis;
        using EricksonLopez.Result;
        using EricksonLopez.ValueObjects;

        namespace NestingSuite
        {
            public sealed partial class L1
            {
                public readonly partial struct L2
                {
                    public sealed partial class L3<T>
                    {
                        [ValueObject]
                        public partial struct Deep3Vo
                        {
                            public int Value { get; }
                            private Deep3Vo(int v) => Value = v;
                            public static Result<Deep3Vo> Create(int v) => Result.Success(new Deep3Vo(v));
                        }
                    }

                    public sealed partial class L3Plain
                    {
                        public sealed partial class L4
                        {
                            [ValueObject]
                            public partial struct Deep4Vo
                            {
                                public bool IsInitialized => true;
                                public int Value { get; }
                                private Deep4Vo(int v) => Value = v;
                                public static Result<Deep4Vo> Create(int v) => Result.Success(new Deep4Vo(v));
                            }
                        }
                    }
                }
            }

            [ValueObject]
            public sealed partial record DerivedSingleVo : SingleValueObject<DerivedSingleVo, int>
            {
                private DerivedSingleVo(int value) : base(value) { }
                public static Result<DerivedSingleVo> Create(int value) => Result.Success(new DerivedSingleVo(value));
            }

            [ValueObject]
            public sealed partial class FieldValueVo
            {
                public readonly int Value;
                private FieldValueVo(int v) => Value = v;
                public static Result<FieldValueVo> Create(int v) => Result.Success(new FieldValueVo(v));
            }

            [ValueObject]
            public sealed partial class ExplicitSensitivityFalseVo
            {
                public static bool IsSensitive => false;
                public string Value { get; }
                private ExplicitSensitivityFalseVo(string v) => Value = v;
                public static Result<ExplicitSensitivityFalseVo> Create(string? v) =>
                    v is null ? Result.Failure<ExplicitSensitivityFalseVo>(Error.Validation("E", "Err")) : Result.Success(new ExplicitSensitivityFalseVo(v));
            }

            [ValueObject]
            public sealed partial class FilePathTestVo
            {
                public string Value { get; }
                private FilePathTestVo(string v) => Value = v;
                public static Result<FilePathTestVo> Create(string? v) => Result.Success(new FilePathTestVo(v ?? string.Empty));
            }
        }
        """;

        GeneratorDriver driver = CSharpGeneratorDriver.Create(new ValueObjectIncrementalGenerator());
        var compilation = CSharpCompilation.Create(
            "NestingAsm",
            [
                CSharpSyntaxTree.ParseText(CoreStubs),
                CSharpSyntaxTree.ParseText(extraStubs),
                CSharpSyntaxTree.ParseText(src, path: @"C:\dir-name\sub.test+file.cs"),
            ],
            GetRefs(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outComp, out var diags);
        diags.Should().BeEmpty();
        var sources = driver.GetRunResult().Results.SelectMany(r => r.GeneratedSources).ToList();

        var deep3 = sources.Single(s => s.HintName.Contains("Deep3Vo", StringComparison.Ordinal)).SourceText.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
        deep3.Should().Contain("        readonly partial struct L2");
        deep3.Should().Contain("            partial class L3<T>");
        deep3.Should().Contain("                partial struct Deep3Vo :");
        deep3.Should().NotContain("[global::System.Text.Json.Serialization.JsonConverter(");

        var deep4 = sources.Single(s => s.HintName.Contains("Deep4Vo", StringComparison.Ordinal)).SourceText.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
        deep4.Should().Contain("                partial struct Deep4Vo :");
        deep4.Should().Contain("                    public static Deep4Vo Parse(");

        var derived = sources.Single(s => s.HintName.Contains("DerivedSingleVo", StringComparison.Ordinal)).SourceText.ToString();
        derived.Should().Contain("DerivedSingleVo.Create");

        var fieldVo = sources.Single(s => s.HintName.Contains("FieldValueVo", StringComparison.Ordinal)).SourceText.ToString();
        fieldVo.Should().Contain("writer.WriteNumberValue(value.Value);");

        var expFalse = sources.Single(s => s.HintName.Contains("ExplicitSensitivityFalseVo", StringComparison.Ordinal)).SourceText.ToString();
        expFalse.Should().NotContain("Cannot parse sensitive input");

        var fileVo = sources.Single(s => s.HintName.Contains("FilePathTestVo", StringComparison.Ordinal)).SourceText.ToString();
        fileVo.Should().Contain("FilePathTestVoJsonConverter");
    }

    [Fact]
    public void Generator_InternalEquatableModels_EqualityAndHashCodeAllFields_KillsMutants()
    {
        var genType = typeof(ValueObjectIncrementalGenerator);
        var capType = genType.GetNestedType("AssemblyCapabilities", BindingFlags.NonPublic)!;
        var ctsType = genType.GetNestedType("ContainingTypeSpec", BindingFlags.NonPublic)!;
        var specType = genType.GetNestedType("VoGenerationSpec", BindingFlags.NonPublic)!;
        var primKindType = genType.GetNestedType("UnderlyingPrimitiveKind", BindingFlags.NonPublic)!;
        var eqArrOpenType = genType.GetNestedType("EquatableArray`1", BindingFlags.NonPublic)!;
        var eqArrCtsType = eqArrOpenType.MakeGenericType(ctsType);

        // AssemblyCapabilities
        object capBase = Activator.CreateInstance(capType, true, true, true)!;
        object capNoJson = Activator.CreateInstance(capType, false, true, true)!;
        object capNoEf = Activator.CreateInstance(capType, true, false, true)!;
        object capNoDapper = Activator.CreateInstance(capType, true, true, false)!;
        object capNone = Activator.CreateInstance(capType, false, false, false)!;
        capBase.Equals(capNoJson).Should().BeFalse();
        capBase.Equals(capNoEf).Should().BeFalse();
        capBase.Equals(capNoDapper).Should().BeFalse();
        var capHashes = new HashSet<int> { capBase.GetHashCode(), capNoJson.GetHashCode(), capNoEf.GetHashCode(), capNoDapper.GetHashCode(), capNone.GetHashCode() };
        capHashes.Count.Should().Be(5);
        int expectedCapBaseHash = (((((17 * 31) + 1) * 31) + 1) * 31) + 1;
        capBase.GetHashCode().Should().Be(expectedCapBaseHash);

        // ContainingTypeSpec
        object cts1 = Activator.CreateInstance(ctsType, "A", "public partial class A")!;
        object cts2 = Activator.CreateInstance(ctsType, "B", "public partial class A")!;
        object cts3 = Activator.CreateInstance(ctsType, "A", "public partial class B")!;
        cts1.Equals(cts2).Should().BeFalse();
        cts1.Equals(cts3).Should().BeFalse();
        new HashSet<int> { cts1.GetHashCode(), cts2.GetHashCode(), cts3.GetHashCode() }.Count.Should().Be(3);

        // EquatableArray<ContainingTypeSpec>
        var arrCts1 = Array.CreateInstance(ctsType, 1);
        arrCts1.SetValue(cts1, 0);
        var arrCts2 = Array.CreateInstance(ctsType, 1);
        arrCts2.SetValue(cts2, 0);
        object eq1 = Activator.CreateInstance(eqArrCtsType, arrCts1)!;
        object eq2 = Activator.CreateInstance(eqArrCtsType, arrCts2)!;
        eq1.Equals(eq2).Should().BeFalse();
        eq1.GetHashCode().Should().Be((17 * 31) + cts1.GetHashCode());

        // VoGenerationSpec: mutate EVERY single one of the 20 constructor fields one at a time
        object MakeSpec(
            string hint = "H.g.cs",
            string ns = "Ns",
            object? ct = null,
            string kw = "public partial struct",
            string tn = "Vo",
            string acc = "public",
            bool isVt = true,
            string ut = "global::System.Int32",
            bool uVt = true,
            int pk = 5,
            bool uFmt = true,
            bool uSpanTp = true,
            bool hasVal = true,
            string valName = "Value",
            bool hasInit = false,
            bool hasSpanCr = false,
            bool isSens = false,
            bool genConv = false,
            bool genPers = true,
            bool hasUsrJson = false)
        {
            object primVal = Enum.ToObject(primKindType, pk);
            return Activator.CreateInstance(
                specType,
                hint, ns, ct ?? eq1, kw, tn, acc, isVt, ut, uVt, primVal,
                uFmt, uSpanTp, hasVal, valName, hasInit, hasSpanCr, isSens, genConv, genPers, hasUsrJson)!;
        }

        object sBase = MakeSpec();
        var variants = new object[]
        {
            MakeSpec(hint: "H2.g.cs"),
            MakeSpec(ns: "Ns2"),
            MakeSpec(ct: eq2),
            MakeSpec(kw: "public sealed partial class"),
            MakeSpec(tn: "Vo2"),
            MakeSpec(acc: "internal"),
            MakeSpec(isVt: false),
            MakeSpec(ut: "global::System.String"),
            MakeSpec(uVt: false),
            MakeSpec(pk: 1),
            MakeSpec(uFmt: false),
            MakeSpec(uSpanTp: false),
            MakeSpec(hasVal: false),
            MakeSpec(valName: "Code"),
            MakeSpec(hasInit: true),
            MakeSpec(hasSpanCr: true),
            MakeSpec(isSens: true),
            MakeSpec(genConv: true),
            MakeSpec(genPers: false),
            MakeSpec(hasUsrJson: true),
        };

        var seenHashes = new HashSet<int> { sBase.GetHashCode() };
        foreach (var v in variants)
        {
            sBase.Equals(v).Should().BeFalse();
            seenHashes.Add(v.GetHashCode()).Should().BeTrue();
        }
        specType.GetMethod("Equals", [typeof(object)])!.Invoke(sBase, [null]).Should().Be(false);
        specType.GetMethod("Equals", [typeof(object)])!.Invoke(sBase, [sBase]).Should().Be(true);

        // Exact hash computation assertions kill every (hash / 31) and (hash - ...) mutant!
        int expCts1Hash = unchecked(((17 * 31) + StringComparer.Ordinal.GetHashCode("A")) * 31 + StringComparer.Ordinal.GetHashCode("public partial class A"));
        cts1.GetHashCode().Should().Be(expCts1Hash);

        int expSpecHash = 17;
        unchecked
        {
            expSpecHash = (expSpecHash * 31) + StringComparer.Ordinal.GetHashCode("H.g.cs");
            expSpecHash = (expSpecHash * 31) + StringComparer.Ordinal.GetHashCode("Ns");
            expSpecHash = (expSpecHash * 31) + eq1.GetHashCode();
            expSpecHash = (expSpecHash * 31) + StringComparer.Ordinal.GetHashCode("public partial struct");
            expSpecHash = (expSpecHash * 31) + StringComparer.Ordinal.GetHashCode("Vo");
            expSpecHash = (expSpecHash * 31) + StringComparer.Ordinal.GetHashCode("public");
            expSpecHash = (expSpecHash * 31) + 1;
            expSpecHash = (expSpecHash * 31) + StringComparer.Ordinal.GetHashCode("global::System.Int32");
            expSpecHash = (expSpecHash * 31) + 1;
            expSpecHash = (expSpecHash * 31) + 5;
            expSpecHash = (expSpecHash * 31) + 1;
            expSpecHash = (expSpecHash * 31) + 1;
            expSpecHash = (expSpecHash * 31) + 1;
            expSpecHash = (expSpecHash * 31) + StringComparer.Ordinal.GetHashCode("Value");
            expSpecHash = (expSpecHash * 31) + 0;
            expSpecHash = (expSpecHash * 31) + 0;
            expSpecHash = (expSpecHash * 31) + 0;
            expSpecHash = (expSpecHash * 31) + 0;
            expSpecHash = (expSpecHash * 31) + 1;
            expSpecHash = (expSpecHash * 31) + 0;
        }
        sBase.GetHashCode().Should().Be(expSpecHash);
    }

    [Fact]
    public void Generator_ExactNormalizedGeneratedOutput_KillsAllXmlAndWhitespaceMutants()
    {
        const string persistenceStubs = """
        namespace Dapper { public static class SqlMapper { public abstract class TypeHandler<T> { public abstract void SetValue(System.Data.IDbDataParameter parameter, T value); public abstract T Parse(object value); } } }
        namespace Microsoft.EntityFrameworkCore.Storage.ValueConversion { public class ValueConverter<TModel, TProvider> { public ValueConverter(System.Linq.Expressions.Expression<System.Func<TModel, TProvider>> a, System.Linq.Expressions.Expression<System.Func<TProvider, TModel>> b) {} } }
        """;

        const string src = """
        using System;
        using EricksonLopez.Result;
        using EricksonLopez.ValueObjects;

        namespace ExactSuite
        {
            [ValueObject(GenerateConversionOperators = true)]
            public readonly partial record struct PlainCharVo
            {
                public char Value { get; }
                private PlainCharVo(char v) => Value = v;
                public static Result<PlainCharVo> Create(char v) => Result.Success(new PlainCharVo(v));
            }

            [ValueObject(GenerateConversionOperators = true)]
            public sealed partial class StringSpanVo
            {
                public string Value { get; }
                private StringSpanVo(string v) => Value = v;
                public static Result<StringSpanVo> Create(string? v) => Result.Success(new StringSpanVo(v ?? string.Empty));
                public static Result<StringSpanVo> Create(ReadOnlySpan<char> v) => Result.Success(new StringSpanVo(v.ToString()));
            }

            [ValueObject(GenerateConversionOperators = true)]
            public sealed partial class StringNoSpanVo
            {
                public string Value { get; }
                private StringNoSpanVo(string v) => Value = v;
                public static Result<StringNoSpanVo> Create(string? v) => Result.Success(new StringNoSpanVo(v ?? string.Empty));
            }

            [ValueObject(GenerateConversionOperators = true)]
            public sealed partial class GuidVo
            {
                public Guid Value { get; }
                private GuidVo(Guid v) => Value = v;
                public static Result<GuidVo> Create(Guid v) => Result.Success(new GuidVo(v));
            }
        }
        """;

        GeneratorDriver driver = CSharpGeneratorDriver.Create(new ValueObjectIncrementalGenerator());
        var compilation = CSharpCompilation.Create(
            "ExactNormAsm",
            [CSharpSyntaxTree.ParseText(CoreStubs), CSharpSyntaxTree.ParseText(persistenceStubs), CSharpSyntaxTree.ParseText(src)],
            GetRefs(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out var diags);
        diags.Should().BeEmpty();
        var sources = driver.GetRunResult().Results.SelectMany(r => r.GeneratedSources).ToList();

        string charCode = sources.Single(s => s.HintName == "ExactSuite.PlainCharVo_ValueObject.g.cs").SourceText.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
        string spanCode = sources.Single(s => s.HintName == "ExactSuite.StringSpanVo_ValueObject.g.cs").SourceText.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
        string noSpanCode = sources.Single(s => s.HintName == "ExactSuite.StringNoSpanVo_ValueObject.g.cs").SourceText.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
        string guidCode = sources.Single(s => s.HintName == "ExactSuite.GuidVo_ValueObject.g.cs").SourceText.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);

        // Check every blank-line + XML summary + ExcludeFromCodeCoverage + inheritdoc + Dapper + EF boundaries
        const string expectedCharPrefix = """
// Copyright © Erickson Lopez. MIT License.
// <auto-generated/>
#nullable enable

namespace ExactSuite
{
    [global::System.Text.Json.Serialization.JsonConverter(typeof(PlainCharVoJsonConverter))]
    readonly partial record struct PlainCharVo : global::System.IParsable<PlainCharVo>, global::System.ISpanParsable<PlainCharVo>, global::EricksonLopez.ValueObjects.IValueObject<PlainCharVo>
    {
        /// <summary>
        /// Explicitly extracts the underlying value from a <c>PlainCharVo</c> instance.
        /// </summary>
        /// <param name="value">The value object instance to unwrap.</param>
        /// <returns>The underlying scalar value.</returns>
        [global::System.CodeDom.Compiler.GeneratedCodeAttribute("EricksonLopez.ValueObjects.Generators", "3.0.0")]
        [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute]
        public static explicit operator global::System.Char(PlainCharVo value) => value.Value;

        /// <summary>
        /// Explicitly converts an underlying scalar value into a validated <c>PlainCharVo</c> instance.
        /// </summary>
        /// <param name="value">The raw scalar value to validate and wrap.</param>
        /// <returns>A validated <c>PlainCharVo</c> instance.</returns>
        /// <exception cref="global::System.InvalidCastException"><paramref name="value"/> violates domain invariants.</exception>
        [global::System.CodeDom.Compiler.GeneratedCodeAttribute("EricksonLopez.ValueObjects.Generators", "3.0.0")]
        [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute]
        public static explicit operator PlainCharVo(global::System.Char value)
        {
            var result = Create(value);
            if (result.IsFailure)
            {
                throw new global::System.InvalidCastException($"Cannot cast '{value}' to PlainCharVo: {result.Error.Description}");
            }
            return result.Value;
        }

        /// <summary>
        /// Parses a single-character string into a <c>PlainCharVo</c> instance.
        /// </summary>
        /// <param name="s">The single-character string representation to parse.</param>
        /// <param name="provider">An optional culture-specific format provider.</param>
        /// <returns>A validated <c>PlainCharVo</c> instance.</returns>
        /// <exception cref="global::System.ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
        /// <exception cref="global::System.FormatException"><paramref name="s"/> is not a single character or violates domain invariants.</exception>
        [global::System.CodeDom.Compiler.GeneratedCodeAttribute("EricksonLopez.ValueObjects.Generators", "3.0.0")]
        [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute]
        public static PlainCharVo Parse(string s, global::System.IFormatProvider? provider = null)
        {
            global::System.ArgumentNullException.ThrowIfNull(s);
            if (s.Length != 1)
            {
                throw new global::System.FormatException($"Cannot parse '{s}' as global::System.Char for PlainCharVo.");
            }
            var result = Create(s[0]);
            if (result.IsFailure)
            {
                throw new global::System.FormatException($"Cannot parse '{s}' as PlainCharVo: {result.Error.Description}");
            }
            return result.Value;
        }

        /// <summary>
        /// Attempts to parse a single-character string into a <c>PlainCharVo</c> instance.
        /// </summary>
        /// <param name="s">The single-character string representation to parse.</param>
        /// <param name="provider">An optional culture-specific format provider.</param>
        /// <param name="result">When this method returns, contains the parsed <c>PlainCharVo</c> instance if parsing succeeded; otherwise, the default value.</param>
        /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
        [global::System.CodeDom.Compiler.GeneratedCodeAttribute("EricksonLopez.ValueObjects.Generators", "3.0.0")]
        [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute]
        public static bool TryParse(string? s, global::System.IFormatProvider? provider, out PlainCharVo result)
""";
        charCode.Should().StartWith(expectedCharPrefix.Replace("\r\n", "\n", StringComparison.Ordinal));
        charCode.Should().Contain("\n        }\n\n        /// <summary>\n        /// Parses a single-character span into a <c>PlainCharVo</c> instance.\n        /// </summary>\n        /// <param name=\"s\">The single-character span to parse.</param>\n        /// <param name=\"provider\">An optional culture-specific format provider.</param>\n        /// <returns>A validated <c>PlainCharVo</c> instance.</returns>\n        /// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> does not contain a single character or violates domain invariants.</exception>\n        [global::System.CodeDom.Compiler.GeneratedCodeAttribute(\"EricksonLopez.ValueObjects.Generators\", \"3.0.0\")]\n        [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute]\n        public static PlainCharVo Parse(global::System.ReadOnlySpan<char> s");
        charCode.Should().Contain("\n        }\n\n        /// <summary>\n        /// Attempts to parse a single-character span into a <c>PlainCharVo</c> instance.\n        /// </summary>\n        /// <param name=\"s\">The single-character span to parse.</param>\n        /// <param name=\"provider\">An optional culture-specific format provider.</param>\n        /// <param name=\"result\">When this method returns, contains the parsed <c>PlainCharVo</c> instance if parsing succeeded; otherwise, the default value.</param>\n        /// <returns><see langword=\"true\"/> if <paramref name=\"s\"/> was parsed successfully; otherwise, <see langword=\"false\"/>.</returns>\n        [global::System.CodeDom.Compiler.GeneratedCodeAttribute(\"EricksonLopez.ValueObjects.Generators\", \"3.0.0\")]\n        [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute]\n        public static bool TryParse(global::System.ReadOnlySpan<char> s");
        charCode.Should().Contain("\n    }\n\n    /// <summary>\n    /// Provides NativeAOT-compatible JSON serialization for <c>PlainCharVo</c> without dynamic reflection.\n    /// </summary>\n    [global::System.CodeDom.Compiler.GeneratedCodeAttribute(");
        charCode.Should().Contain("\n        /// <summary>\n        /// Reads and validates a <c>PlainCharVo</c> value from JSON.\n        /// </summary>");
        charCode.Should().Contain("\n        }\n\n        /// <summary>\n        /// Writes a <c>PlainCharVo</c> value as its underlying JSON representation.\n        /// </summary>");
        charCode.Should().Contain("\n    }\n\n    /// <summary>\n    /// Provides Dapper parameter binding and column parsing for <c>PlainCharVo</c>.\n    /// </summary>\n    [global::System.CodeDom.Compiler.GeneratedCodeAttribute(");
        charCode.Should().Contain("\n        /// <summary>\n        /// Assigns the underlying scalar value of a <c>PlainCharVo</c> instance to a database parameter.\n        /// </summary>");
        charCode.Should().Contain("\n        }\n\n        /// <summary>\n        /// Parses a database scalar value into a validated <c>PlainCharVo</c> instance.\n        /// </summary>");
        charCode.Should().Contain("\n    }\n\n    /// <summary>\n    /// Provides an Entity Framework Core value converter for <c>PlainCharVo</c>.\n    /// </summary>\n    [global::System.CodeDom.Compiler.GeneratedCodeAttribute(");
        charCode.Should().Contain("\n        /// <summary>\n        /// Initializes a new instance of the <c>PlainCharVoValueConverter</c> class.\n        /// </summary>\n        public PlainCharVoValueConverter()");

        spanCode.Should().Contain("        /// <summary>\n        /// Parses a string into a <c>StringSpanVo</c> instance.\n        /// </summary>");
        spanCode.Should().Contain("\n        public static StringSpanVo Parse(string s");
        spanCode.Should().Contain("\n        }\n\n        /// <summary>\n        /// Attempts to parse a string into a <c>StringSpanVo</c> instance.\n        /// </summary>");
        spanCode.Should().Contain("\n        public static bool TryParse(string? s");
        spanCode.Should().Contain("\n        }\n\n        /// <summary>\n        /// Parses a character span into a <c>StringSpanVo</c> instance.\n        /// </summary>");
        spanCode.Should().Contain("\n        public static StringSpanVo Parse(global::System.ReadOnlySpan<char> s");
        spanCode.Should().Contain("\n        }\n\n        /// <summary>\n        /// Attempts to parse a character span into a <c>StringSpanVo</c> instance.\n        /// </summary>");
        spanCode.Should().Contain("\n        public static bool TryParse(global::System.ReadOnlySpan<char> s");
        spanCode.Should().Contain("\n        }\n\n        /// <summary>\n        /// Writes a <c>StringSpanVo</c> value as its underlying JSON representation.\n        /// </summary>");
        spanCode.Should().Contain("\n        public override void Write(global::System.Text.Json.Utf8JsonWriter writer, StringSpanVo value");
        spanCode.Should().Contain("            if (value is null)\n            {\n                writer.WriteNullValue();\n                return;\n            }");

        noSpanCode.Should().Contain("\n        }\n\n        /// <summary>\n        /// Parses a character span into a <c>StringNoSpanVo</c> instance.\n        /// </summary>");
        noSpanCode.Should().Contain("\n        public static StringNoSpanVo Parse(global::System.ReadOnlySpan<char> s");
        noSpanCode.Should().Contain("\n        }\n\n        /// <summary>\n        /// Attempts to parse a character span into a <c>StringNoSpanVo</c> instance.\n        /// </summary>");
        noSpanCode.Should().Contain("\n        public static bool TryParse(global::System.ReadOnlySpan<char> s");

        guidCode.Should().Contain("global::System.Guid.TryParse(s, out global::System.Guid parsedVal)");
        guidCode.Should().Contain("\n        }\n\n        /// <summary>\n        /// Attempts to parse a string into a <c>GuidVo</c> instance.\n        /// </summary>");
        guidCode.Should().Contain("\n        public static bool TryParse(string? s");
        guidCode.Should().Contain("\n        }\n\n        /// <summary>\n        /// Parses a character span into a <c>GuidVo</c> instance.\n        /// </summary>");
        guidCode.Should().Contain("\n        public static GuidVo Parse(global::System.ReadOnlySpan<char> s");
        guidCode.Should().Contain("\n        }\n\n        /// <summary>\n        /// Attempts to parse a character span into a <c>GuidVo</c> instance.\n        /// </summary>");
        guidCode.Should().Contain("\n        public static bool TryParse(global::System.ReadOnlySpan<char> s");
        guidCode.Should().Contain("        /// <summary>\n        /// Parses a string into a <c>GuidVo</c> instance.\n        /// </summary>");
        guidCode.Should().Contain("\n        public static GuidVo Parse(string s");
    }

    [Fact]
    public void Generator_StrykerRound5_KillsParseDapperIndentAndNonFormattableMutants()
    {
        const string source = """
        using System;
        using System.Diagnostics.CodeAnalysis;
        using System.Globalization;
        using System.Linq.Expressions;
        using EricksonLopez.Result;
        using EricksonLopez.ValueObjects;

        namespace System.Data
        {
            public interface IDbDataParameter
            {
                object? Value { get; set; }
            }
        }

        namespace Dapper
        {
            public static class SqlMapper
            {
                public abstract class TypeHandler<T>
                {
                    public abstract void SetValue(System.Data.IDbDataParameter parameter, T? value);
                    public abstract T? Parse(object value);
                }
            }
        }

        namespace Microsoft.EntityFrameworkCore.Storage.ValueConversion
        {
            public class ConverterMappingHints { }

            public abstract class ValueConverter<TModel, TProvider>
            {
                protected ValueConverter(
                    Expression<Func<TModel, TProvider>> convertToProviderExpression,
                    Expression<Func<TProvider, TModel>> convertFromProviderExpression,
                    ConverterMappingHints? mappingHints = null)
                {
                }
            }
        }

        namespace Fake.EricksonLopez.ValueObjects
        {
            [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
            public sealed class ValueObjectAttribute : Attribute { }

            public abstract class SingleValueObject<TSelf, TValue>
            {
                public TValue Value => default!;
            }
        }

        [ValueObject(GenerateConversionOperators = true)]
        public readonly partial struct GlobalIntVo
        {
            public int Value { get; }
            private GlobalIntVo(int v) => Value = v;
            public static Result<GlobalIntVo> Create(int v) => Result.Success(new GlobalIntVo(v));
        }

        namespace Round5Domain
        {
            [Fake.EricksonLopez.ValueObjects.ValueObject]
            public readonly partial struct WrongAttrVo
            {
                public int Value { get; }
                private WrongAttrVo(int v) => Value = v;
            }

            [ValueObject]
            public partial class WrongBaseVo : Fake.EricksonLopez.ValueObjects.SingleValueObject<WrongBaseVo, string>
            {
                private WrongBaseVo() { }
                public static Result<WrongBaseVo> Create(string s) => Result.Success(new WrongBaseVo());
            }

            public partial struct NonReadOnlyOuter
            {
                [ValueObject]
                public readonly partial struct InnerRoVo
                {
                    public int Value { get; }
                    private InnerRoVo(int v) => Value = v;
                    public static Result<InnerRoVo> Create(int v) => Result.Success(new InnerRoVo(v));
                }
            }

            [ValueObject]
            public partial class NonSealedPlainVo : IValueObject<NonSealedPlainVo>
            {
                public string Value { get; }
                private NonSealedPlainVo(string v) => Value = v;
                public static Result<NonSealedPlainVo> Create(string v) => Result.Success(new NonSealedPlainVo(v));
            }

            public partial class OuterGen<TA, TB>
            {
                [ValueObject]
                public readonly partial record struct GenInnerVo
                {
                    public int Value { get; }
                    private GenInnerVo(int v) => Value = v;
                    public static Result<GenInnerVo> Create(int v) => Result.Success(new GenInnerVo(v));
                }
            }

            public readonly struct NonFormattableCustomStruct : IParsable<NonFormattableCustomStruct>
            {
                private readonly string _v;
                public NonFormattableCustomStruct(string v) => _v = v;
                public override string ToString() => _v ?? string.Empty;
                public static NonFormattableCustomStruct Parse(string s, IFormatProvider? provider) => new(s);
                public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out NonFormattableCustomStruct result)
                {
                    result = new NonFormattableCustomStruct(s ?? string.Empty);
                    return s is not null;
                }
            }

            [ValueObject]
            public readonly partial record struct NonFormattableWrapVo
            {
                public NonFormattableCustomStruct Value { get; }
                private NonFormattableWrapVo(NonFormattableCustomStruct v) => Value = v;
                public static Result<NonFormattableWrapVo> Create(NonFormattableCustomStruct v) => Result.Success(new NonFormattableWrapVo(v));
            }

            [ValueObject]
            public readonly partial struct InitDapperVo
            {
                public int Value { get; }
                public bool IsInitialized => Value > 0;
                private InitDapperVo(int v) => Value = v;
                public static Result<InitDapperVo> Create(int v) => Result.Success(new InitDapperVo(v));
            }

            [ValueObject]
            public readonly partial struct NoValueMemberVo
            {
                private readonly string _raw;
                private NoValueMemberVo(string raw) => _raw = raw;
                public static Result<NoValueMemberVo> Create(string raw) => Result.Success(new NoValueMemberVo(raw));
                public override string ToString() => _raw ?? string.Empty;
            }

            [ValueObject]
            public sealed partial class MismatchCreateVo
            {
                public string Label { get; } = "";
                private MismatchCreateVo(int v) => Label = v.ToString(CultureInfo.InvariantCulture);
                public static Result<MismatchCreateVo> Create(int v) => Result.Success(new MismatchCreateVo(v));
            }

            [ValueObject] public readonly partial record struct SByteVo { public sbyte Value { get; } private SByteVo(sbyte v) => Value = v; public static Result<SByteVo> Create(sbyte v) => Result.Success(new SByteVo(v)); }
            [ValueObject] public readonly partial record struct ByteVo { public byte Value { get; } private ByteVo(byte v) => Value = v; public static Result<ByteVo> Create(byte v) => Result.Success(new ByteVo(v)); }
            [ValueObject] public readonly partial record struct ShortVo { public short Value { get; } private ShortVo(short v) => Value = v; public static Result<ShortVo> Create(short v) => Result.Success(new ShortVo(v)); }
            [ValueObject] public readonly partial record struct UShortVo { public ushort Value { get; } private UShortVo(ushort v) => Value = v; public static Result<UShortVo> Create(ushort v) => Result.Success(new UShortVo(v)); }
            [ValueObject] public readonly partial record struct IntVo { public int Value { get; } private IntVo(int v) => Value = v; public static Result<IntVo> Create(int v) => Result.Success(new IntVo(v)); }
            [ValueObject] public readonly partial record struct UIntVo { public uint Value { get; } private UIntVo(uint v) => Value = v; public static Result<UIntVo> Create(uint v) => Result.Success(new UIntVo(v)); }
            [ValueObject] public readonly partial record struct LongVo { public long Value { get; } private LongVo(long v) => Value = v; public static Result<LongVo> Create(long v) => Result.Success(new LongVo(v)); }
            [ValueObject] public readonly partial record struct ULongVo { public ulong Value { get; } private ULongVo(ulong v) => Value = v; public static Result<ULongVo> Create(ulong v) => Result.Success(new ULongVo(v)); }
            [ValueObject] public readonly partial record struct DateOnlyVo { public DateOnly Value { get; } private DateOnlyVo(DateOnly v) => Value = v; public static Result<DateOnlyVo> Create(DateOnly v) => Result.Success(new DateOnlyVo(v)); }
            [ValueObject] public readonly partial record struct TimeOnlyVo { public TimeOnly Value { get; } private TimeOnlyVo(TimeOnly v) => Value = v; public static Result<TimeOnlyVo> Create(TimeOnly v) => Result.Success(new TimeOnlyVo(v)); }
            [ValueObject] public readonly partial record struct DateTimeVo { public DateTime Value { get; } private DateTimeVo(DateTime v) => Value = v; public static Result<DateTimeVo> Create(DateTime v) => Result.Success(new DateTimeVo(v)); }
            [ValueObject] public readonly partial record struct DateTimeOffsetVo { public DateTimeOffset Value { get; } private DateTimeOffsetVo(DateTimeOffset v) => Value = v; public static Result<DateTimeOffsetVo> Create(DateTimeOffset v) => Result.Success(new DateTimeOffsetVo(v)); }
            [ValueObject] public readonly partial record struct PlainCharVo { public char Value { get; } private PlainCharVo(char v) => Value = v; public static Result<PlainCharVo> Create(char v) => Result.Success(new PlainCharVo(v)); }
        }
        """;

        var (_, sources, diags) = RunWithTracking(source);
        diags.Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        sources.Should().NotContain(s => s.HintName.Contains("WrongAttrVo", StringComparison.Ordinal));

        string globalCode = sources.Single(s => s.HintName == "GlobalIntVo_ValueObject.g.cs").SourceText.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
        globalCode.Should().Contain("\n    readonly partial struct GlobalIntVo :");
        globalCode.Should().Contain("\n    {\n        /// <summary>\n        /// Explicitly extracts");

        string innerRoCode = sources.Single(s => s.HintName == "Round5Domain.NonReadOnlyOuter.InnerRoVo_ValueObject.g.cs").SourceText.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
        innerRoCode.Should().Contain("\n    partial struct NonReadOnlyOuter\n    {\n");
        innerRoCode.Should().NotContain("readonly partial struct NonReadOnlyOuter");

        string nonSealedCode = sources.Single(s => s.HintName == "Round5Domain.NonSealedPlainVo_ValueObject.g.cs").SourceText.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
        nonSealedCode.Should().Contain("\n    partial class NonSealedPlainVo :");
        nonSealedCode.Should().NotContain("sealed partial class NonSealedPlainVo");

        string outerGenCode = sources.Single(s => s.HintName.Contains("GenInnerVo_ValueObject.g.cs", StringComparison.Ordinal)).SourceText.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
        outerGenCode.Should().Contain("partial class OuterGen<TA, TB>");

        string noFmtCode = sources.Single(s => s.HintName == "Round5Domain.NonFormattableWrapVo_ValueObject.g.cs").SourceText.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
        noFmtCode.Should().Contain("NonFormattableCustomStruct.TryParse(s.ToString(),");
        noFmtCode.Should().Contain("writer.WriteStringValue(value.Value.ToString());");

        string initDapperCode = sources.Single(s => s.HintName == "Round5Domain.InitDapperVo_ValueObject.g.cs").SourceText.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
        initDapperCode.Should().Contain("            if (!value.IsInitialized)\n            {\n                throw new global::System.InvalidOperationException(\"Cannot persist an uninitialized 'InitDapperVo' struct Value Object.\");\n            }");
        initDapperCode.Should().Contain("                throw new global::System.FormatException(res.Error.Description);");
        initDapperCode.Should().Contain("        private static global::System.Int32 ConvertModelToProvider(InitDapperVo v)\n        {\n            if (!v.IsInitialized)\n            {\n                throw new global::System.InvalidOperationException(\"Cannot persist an uninitialized 'InitDapperVo' struct Value Object.\");\n            }\n            return v.Value;\n        }");
        initDapperCode.Should().Contain("\n        }\n    }\n\n    /// <summary>\n    /// Provides an Entity Framework Core");

        string noValCode = sources.Single(s => s.HintName == "Round5Domain.NoValueMemberVo_ValueObject.g.cs").SourceText.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
        noValCode.Should().Contain("            return v.ToString();\n");

        string charCode = sources.Single(s => s.HintName == "Round5Domain.PlainCharVo_ValueObject.g.cs").SourceText.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
        charCode.Should().Contain("throw new global::System.Text.Json.JsonException(\"Expected a single-character JSON string for PlainCharVo.\");");

        string wrongBaseCode = sources.Single(s => s.HintName == "Round5Domain.WrongBaseVo_ValueObject.g.cs").SourceText.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
        wrongBaseCode.Should().NotContain("v => v.Value");

        string mismatchCode = sources.Single(s => s.HintName == "Round5Domain.MismatchCreateVo_ValueObject.g.cs").SourceText.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
        mismatchCode.Should().Contain("value.ToString()");

        string[] integerHints =
        [
            "Round5Domain.SByteVo_ValueObject.g.cs",
            "Round5Domain.ByteVo_ValueObject.g.cs",
            "Round5Domain.ShortVo_ValueObject.g.cs",
            "Round5Domain.UShortVo_ValueObject.g.cs",
            "Round5Domain.IntVo_ValueObject.g.cs",
            "Round5Domain.UIntVo_ValueObject.g.cs",
            "Round5Domain.LongVo_ValueObject.g.cs",
            "Round5Domain.ULongVo_ValueObject.g.cs",
        ];
        foreach (string hint in integerHints)
        {
            string code = sources.Single(s => s.HintName == hint).SourceText.ToString();
            code.Should().Contain("global::System.Globalization.NumberStyles.Integer");
        }

        string[] temporalHints =
        [
            "Round5Domain.DateOnlyVo_ValueObject.g.cs",
            "Round5Domain.TimeOnlyVo_ValueObject.g.cs",
            "Round5Domain.DateTimeVo_ValueObject.g.cs",
            "Round5Domain.DateTimeOffsetVo_ValueObject.g.cs",
        ];
        foreach (string hint in temporalHints)
        {
            string code = sources.Single(s => s.HintName == hint).SourceText.ToString();
            code.Should().Contain("global::System.Globalization.DateTimeStyles.");
        }
    }

    private static (Compilation OutputCompilation, IReadOnlyList<GeneratedSourceResult> Generated, IReadOnlyList<Diagnostic> Diagnostics) RunWithTracking(string source)
    {
        var trees = new[]
        {
            CSharpSyntaxTree.ParseText(CoreStubs),
            CSharpSyntaxTree.ParseText(source),
        };

        var compilation = CSharpCompilation.Create(
            "BranchCovGenAssembly",
            trees,
            GetRefs(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var generator = new ValueObjectIncrementalGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        var runDriver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var diagnostics);
        var generated = runDriver.GetRunResult().Results.SelectMany(r => r.GeneratedSources).ToList();
        return (outputCompilation, generated, diagnostics);
    }

    private static MetadataReference[] GetRefs()
    {
        var runtimeDir = Path.GetDirectoryName(typeof(object).Assembly.Location) ?? string.Empty;
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            typeof(object).Assembly.Location,
            typeof(Attribute).Assembly.Location,
            typeof(IParsable<>).Assembly.Location,
            typeof(Expression).Assembly.Location,
            typeof(EricksonLopez.Result.Result).Assembly.Location,
            typeof(JsonSerializer).Assembly.Location,
            typeof(JsonConverter).Assembly.Location,
            Path.Combine(runtimeDir, "System.Runtime.dll"),
        };

        return paths
            .Where(static p => !string.IsNullOrEmpty(p) && File.Exists(p))
            .Select(static p => (MetadataReference)MetadataReference.CreateFromFile(p))
            .ToArray();
    }
}
