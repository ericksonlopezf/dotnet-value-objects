// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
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

public sealed class GeneratedXmlDocumentationMutationTests
{
    private const string StubsWithDapperAndEfCore = """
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
    }

    namespace Dapper
    {
        public static class SqlMapper
        {
            public abstract class TypeHandler<T>
            {
                public abstract void SetValue(System.Data.IDbDataParameter parameter, T? value);
                public abstract T Parse(object value);
            }
        }
    }

    namespace Microsoft.EntityFrameworkCore.Storage.ValueConversion
    {
        public class ValueConverter<TModel, TProvider>
        {
            public ValueConverter(
                System.Linq.Expressions.Expression<System.Func<TModel, TProvider>> convertToProviderExpression,
                System.Linq.Expressions.Expression<System.Func<TProvider, TModel>> convertFromProviderExpression)
            {
            }
        }
    }
    """;

    [Fact]
    public void GenerateCode_PrimitiveStringSpanCharJsonDapperAndEfCore_EmitsCompleteXmlDocumentation()
    {
        const string source = """
        using System;
        using EricksonLopez.Result;
        using EricksonLopez.ValueObjects;

        namespace XmlDocSuite;

        [ValueObject(GenerateConversionOperators = true, GeneratePersistenceHooks = true)]
        public readonly partial struct IntCodeVo
        {
            public int Value { get; }
            public bool IsInitialized { get; }
            private IntCodeVo(int v) { Value = v; IsInitialized = true; }
            public static Result<IntCodeVo> Create(int v) => Result.Success(new IntCodeVo(v));
        }

        [ValueObject(GenerateConversionOperators = true, GeneratePersistenceHooks = true)]
        public sealed partial class SpanStringVo
        {
            public string Value { get; }
            private SpanStringVo(string v) => Value = v;
            public static Result<SpanStringVo> Create(string v) => Result.Success(new SpanStringVo(v));
            public static Result<SpanStringVo> Create(ReadOnlySpan<char> v) => Result.Success(new SpanStringVo(v.ToString()));
        }

        [ValueObject(GenerateConversionOperators = false, GeneratePersistenceHooks = true)]
        public sealed partial class PlainStringVo
        {
            public string Value { get; }
            private PlainStringVo(string v) => Value = v;
            public static Result<PlainStringVo> Create(string v) => Result.Success(new PlainStringVo(v));
        }

        [ValueObject(GenerateConversionOperators = true, GeneratePersistenceHooks = true)]
        public readonly partial struct CharFlagVo
        {
            public char Value { get; }
            public bool IsInitialized { get; }
            private CharFlagVo(char v) { Value = v; IsInitialized = true; }
            public static Result<CharFlagVo> Create(char v) => Result.Success(new CharFlagVo(v));
        }
        """;

        var trees = new[]
        {
            CSharpSyntaxTree.ParseText(StubsWithDapperAndEfCore),
            CSharpSyntaxTree.ParseText(source),
        };

        var runtimeDir = Path.GetDirectoryName(typeof(object).Assembly.Location) ?? string.Empty;
        var refPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            typeof(object).Assembly.Location,
            typeof(Attribute).Assembly.Location,
            typeof(IParsable<>).Assembly.Location,
            typeof(Expression).Assembly.Location,
            typeof(System.Data.IDbDataParameter).Assembly.Location,
            typeof(EricksonLopez.Result.Result).Assembly.Location,
            typeof(JsonSerializer).Assembly.Location,
            typeof(JsonConverter).Assembly.Location,
            Path.Combine(runtimeDir, "System.Runtime.dll"),
        };

        var refs = refPaths
            .Where(static p => !string.IsNullOrEmpty(p) && File.Exists(p))
            .Select(static p => (MetadataReference)MetadataReference.CreateFromFile(p))
            .ToArray();

        var compilation = CSharpCompilation.Create(
            "XmlDocGenAssembly",
            trees,
            refs,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var driver = CSharpGeneratorDriver.Create(new ValueObjectIncrementalGenerator());
        var runDriver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var diagnostics);
        diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        outputCompilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();

        var generated = runDriver.GetRunResult().Results.SelectMany(r => r.GeneratedSources).ToDictionary(s => s.HintName, s => s.SourceText.ToString());

        // 1. IntCodeVo: Conversion operators + Primitive Parsable + JsonConverter + DapperTypeHandler + EfCoreValueConverter
        string intSrc = generated["XmlDocSuite.IntCodeVo_ValueObject.g.cs"];
        string[] expectedIntLines =
        [
            "/// <summary>",
            "/// Explicitly extracts the underlying value from a <c>IntCodeVo</c> instance.",
            "/// </summary>",
            "/// <param name=\"value\">The value object instance to unwrap.</param>",
            "/// <returns>The underlying scalar value.</returns>",
            "/// Explicitly converts an underlying scalar value into a validated <c>IntCodeVo</c> instance.",
            "/// <param name=\"value\">The raw scalar value to validate and wrap.</param>",
            "/// <returns>A validated <c>IntCodeVo</c> instance.</returns>",
            "/// <exception cref=\"global::System.InvalidCastException\"><paramref name=\"value\"/> violates domain invariants.</exception>",
            "/// Parses a string into a <c>IntCodeVo</c> instance.",
            "/// <param name=\"s\">The string representation to parse.</param>",
            "/// <param name=\"provider\">An optional culture-specific format provider.</param>",
            "/// <exception cref=\"global::System.ArgumentNullException\"><paramref name=\"s\"/> is <see langword=\"null\"/>.</exception>",
            "/// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> is not in a valid format or violates domain invariants.</exception>",
            "/// Attempts to parse a string into a <c>IntCodeVo</c> instance.",
            "/// <param name=\"result\">When this method returns, contains the parsed <c>IntCodeVo</c> instance if parsing succeeded; otherwise, the default value.</param>",
            "/// <returns><see langword=\"true\"/> if <paramref name=\"s\"/> was parsed successfully; otherwise, <see langword=\"false\"/>.</returns>",
            "/// Parses a character span into a <c>IntCodeVo</c> instance.",
            "/// <param name=\"s\">The character span to parse.</param>",
            "/// Attempts to parse a character span into a <c>IntCodeVo</c> instance.",
            "/// Provides NativeAOT-compatible JSON serialization for <c>IntCodeVo</c> without dynamic reflection.",
            "/// Reads and validates a <c>IntCodeVo</c> value from JSON.",
            "/// <param name=\"reader\">The JSON reader positioned at the token to read.</param>",
            "/// <param name=\"typeToConvert\">The type to convert.</param>",
            "/// <param name=\"options\">The serializer options in use.</param>",
            "/// <returns>The deserialized and validated <c>IntCodeVo</c> instance.</returns>",
            "/// <exception cref=\"global::System.Text.Json.JsonException\">The JSON token has an invalid type or violates domain invariants.</exception>",
            "/// Writes a <c>IntCodeVo</c> value as its underlying JSON representation.",
            "/// <param name=\"writer\">The JSON writer to write to.</param>",
            "/// <param name=\"value\">The <c>IntCodeVo</c> value to serialize.</param>",
            "/// <exception cref=\"global::System.Text.Json.JsonException\"><paramref name=\"value\"/> is an uninitialized <c>default</c> instance.</exception>",
            "/// Provides Dapper parameter binding and column parsing for <c>IntCodeVo</c>.",
            "/// Assigns the underlying scalar value of a <c>IntCodeVo</c> instance to a database parameter.",
            "/// <param name=\"parameter\">The target database parameter.</param>",
            "/// <param name=\"value\">The <c>IntCodeVo</c> value to persist.</param>",
            "/// <exception cref=\"global::System.InvalidOperationException\"><paramref name=\"value\"/> is an uninitialized <c>default</c> instance.</exception>",
            "/// Parses a database scalar value into a validated <c>IntCodeVo</c> instance.",
            "/// <param name=\"value\">The raw database value to convert.</param>",
            "/// <exception cref=\"global::System.FormatException\"><paramref name=\"value\"/> does not match the expected scalar type or violates domain invariants.</exception>",
            "/// Provides an Entity Framework Core value converter for <c>IntCodeVo</c>.",
            "/// Initializes a new instance of the <c>IntCodeVoValueConverter</c> class.",
        ];
        foreach (string line in expectedIntLines)
        {
            intSrc.Should().Contain(line);
        }

        // Verify exact count of XML doc comment lines in IntCodeVo so deleting any closing /// </summary> fails
        intSrc.Split('\n').Count(l => l.TrimStart().StartsWith("///", StringComparison.Ordinal)).Should().Be(79);

        // 2. SpanStringVo (HasSpanCreate == true) & PlainStringVo (HasSpanCreate == false)
        string spanStrSrc = generated["XmlDocSuite.SpanStringVo_ValueObject.g.cs"];
        spanStrSrc.Should().Contain("/// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> violates domain invariants.</exception>");
        spanStrSrc.Should().Contain("/// Parses a character span into a <c>SpanStringVo</c> instance.");
        spanStrSrc.Should().Contain("/// Attempts to parse a character span into a <c>SpanStringVo</c> instance.");
        spanStrSrc.Split('\n').Count(l => l.TrimStart().StartsWith("///", StringComparison.Ordinal)).Should().Be(77);

        string plainStrSrc = generated["XmlDocSuite.PlainStringVo_ValueObject.g.cs"];
        plainStrSrc.Should().Contain("/// Parses a string into a <c>PlainStringVo</c> instance.");
        plainStrSrc.Should().Contain("/// Attempts to parse a string into a <c>PlainStringVo</c> instance.");
        plainStrSrc.Should().Contain("/// Parses a character span into a <c>PlainStringVo</c> instance.");
        plainStrSrc.Should().Contain("/// Attempts to parse a character span into a <c>PlainStringVo</c> instance.");
        plainStrSrc.Split('\n').Count(l => l.TrimStart().StartsWith("///", StringComparison.Ordinal)).Should().Be(66);

        // 3. CharFlagVo: AppendCharParsableMethods XML docs
        string charSrc = generated["XmlDocSuite.CharFlagVo_ValueObject.g.cs"];
        string[] expectedCharLines =
        [
            "/// Parses a single-character string into a <c>CharFlagVo</c> instance.",
            "/// <param name=\"s\">The single-character string representation to parse.</param>",
            "/// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> is not a single character or violates domain invariants.</exception>",
            "/// Attempts to parse a single-character string into a <c>CharFlagVo</c> instance.",
            "/// Parses a single-character span into a <c>CharFlagVo</c> instance.",
            "/// <param name=\"s\">The single-character span to parse.</param>",
            "/// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> does not contain a single character or violates domain invariants.</exception>",
            "/// Attempts to parse a single-character span into a <c>CharFlagVo</c> instance.",
        ];
        foreach (string line in expectedCharLines)
        {
            charSrc.Should().Contain(line);
        }
        charSrc.Split('\n').Count(l => l.TrimStart().StartsWith("///", StringComparison.Ordinal)).Should().Be(79);
    }

    [Fact]
    public void InternalEquatableValueTypes_EqualityAndHashCode_KillMutants()
    {
        var genType = typeof(ValueObjectIncrementalGenerator);

        var capType = genType.GetNestedType("AssemblyCapabilities", BindingFlags.NonPublic)!;
        var cap1 = Activator.CreateInstance(capType, true, false, true)!;
        var cap2 = Activator.CreateInstance(capType, true, false, true)!;
        var cap3 = Activator.CreateInstance(capType, true, true, true)!;
        var cap4 = Activator.CreateInstance(capType, false, false, true)!;
        var cap5 = Activator.CreateInstance(capType, true, false, false)!;

        cap1.Equals(cap2).Should().BeTrue();
        cap1.Equals((object)cap2).Should().BeTrue();
        cap1.Equals((object)"other").Should().BeFalse();
        cap1.Equals(cap3).Should().BeFalse();
        cap1.Equals(cap4).Should().BeFalse();
        cap1.Equals(cap5).Should().BeFalse();
        cap1.GetHashCode().Should().Be(cap2.GetHashCode()).And.NotBe(cap3.GetHashCode());

        var ctType = genType.GetNestedType("ContainingTypeSpec", BindingFlags.NonPublic)!;
        var ct1 = Activator.CreateInstance(ctType, "Outer", "public partial class Outer")!;
        var ct2 = Activator.CreateInstance(ctType, "Outer", "public partial class Outer")!;
        var ct3 = Activator.CreateInstance(ctType, "Outer2", "public partial class Outer")!;
        var ct4 = Activator.CreateInstance(ctType, "Outer", "internal partial class Outer")!;

        ct1.Equals(ct2).Should().BeTrue();
        ct1.Equals((object)ct2).Should().BeTrue();
        ct1.Equals((object)123).Should().BeFalse();
        ct1.Equals(ct3).Should().BeFalse();
        ct1.Equals(ct4).Should().BeFalse();
        ct1.GetHashCode().Should().Be(ct2.GetHashCode()).And.NotBe(ct3.GetHashCode());

        var eqArrOpen = genType.GetNestedType("EquatableArray`1", BindingFlags.NonPublic)!;
        var eqArrInt = eqArrOpen.MakeGenericType(typeof(int));
        var emptyField = eqArrInt.GetField("Empty", BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!;
        var arrA = Activator.CreateInstance(eqArrInt, new object[] { SampleArray1020 })!;
        var arrB = Activator.CreateInstance(eqArrInt, new object[] { SampleArray1020Copy })!;
        var arrC = Activator.CreateInstance(eqArrInt, new object[] { SampleArray1030 })!;
        var arrD = Activator.CreateInstance(eqArrInt, new object[] { SampleArray10 })!;

        emptyField.GetHashCode().Should().Be(0);
        arrA.Equals(arrB).Should().BeTrue();
        arrA.Equals((object)arrB).Should().BeTrue();
        arrA.Equals((object)"x").Should().BeFalse();
        arrA.Equals(arrC).Should().BeFalse();
        arrA.Equals(arrD).Should().BeFalse();
        arrA.Equals(emptyField).Should().BeFalse();
        arrA.GetHashCode().Should().Be(arrB.GetHashCode()).And.NotBe(arrC.GetHashCode());
    }

    private static readonly int[] SampleArray1020 = [10, 20];
    private static readonly int[] SampleArray1020Copy = [10, 20];
    private static readonly int[] SampleArray1030 = [10, 30];
    private static readonly int[] SampleArray10 = [10];
}
