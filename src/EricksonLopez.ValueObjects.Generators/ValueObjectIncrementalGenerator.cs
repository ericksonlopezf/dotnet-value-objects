// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace EricksonLopez.ValueObjects.Generators;

/// <summary>
/// Provides an incremental source generator that synthesizes parsing, NativeAOT-safe JSON serialization,
/// explicit conversions, and persistence adapters for <c>[ValueObject]</c> types.
/// </summary>
/// <remarks>
/// Inspects types annotated with <c>ValueObjectAttribute</c> and emits partial implementations including
/// explicit scalar conversions, <c>System.IParsable&lt;TSelf&gt;</c> and <c>System.ISpanParsable&lt;TSelf&gt;</c>
/// parsing members, and optional System.Text.Json, Dapper, and Entity Framework Core integration adapters.
/// </remarks>
[Generator]
public sealed class ValueObjectIncrementalGenerator : IIncrementalGenerator
{
    private const string ValueObjectAttributeMetadataName = "EricksonLopez.ValueObjects.ValueObjectAttribute";
    private const string GeneratorName = "EricksonLopez.ValueObjects.Generators";
    private const string GeneratorVersion = "3.0.0";

    private static readonly SymbolDisplayFormat FullyQualifiedNonSpecialTypeFormat = new(
        globalNamespaceStyle: SymbolDisplayGlobalNamespaceStyle.Included,
        typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces,
        genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
        miscellaneousOptions: SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers);

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var specs = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                fullyQualifiedMetadataName: ValueObjectAttributeMetadataName,
                predicate: static (node, _) => IsCandidateType(node),
                transform: static (ctx, ct) => ExtractGenerationSpec(ctx, ct))
            .Where(static spec => spec is not null)
            .Select(static (spec, _) => spec!);

        var capabilities = context.CompilationProvider
            .Select(static (comp, _) => new AssemblyCapabilities(
                hasJson: comp.GetTypeByMetadataName("System.Text.Json.Serialization.JsonConverter`1") is not null,
                hasEfCore: comp.GetTypeByMetadataName("Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter`2") is not null,
                hasDapper: comp.GetTypeByMetadataName("Dapper.SqlMapper") is not null));

        var combined = specs.Combine(capabilities);

        context.RegisterSourceOutput(combined, static (spc, source) => Execute(spc, source.Left, source.Right));
    }

    internal static bool IsCandidateType(SyntaxNode node) =>
        node is TypeDeclarationSyntax { AttributeLists.Count: > 0 };

    internal static bool IsValueObjectAttribute(INamedTypeSymbol attributeClass) =>
        attributeClass.Name == "ValueObjectAttribute" &&
        attributeClass.ContainingNamespace is
        {
            Name: "ValueObjects",
            ContainingNamespace:
            {
                Name: "EricksonLopez",
                ContainingNamespace.IsGlobalNamespace: true,
            },
        };

    internal static AttributeData? FindValueObjectAttribute(INamedTypeSymbol typeSymbol)
    {
        foreach (var attribute in typeSymbol.GetAttributes())
        {
            if (attribute.AttributeClass is { } attributeClass && IsValueObjectAttribute(attributeClass))
            {
                return attribute;
            }
        }

        return null;
    }

    private static VoGenerationSpec? ExtractGenerationSpec(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (context.TargetSymbol is not INamedTypeSymbol typeSymbol)
        {
            return null;
        }

        if (typeSymbol.TypeKind != TypeKind.Class && typeSymbol.TypeKind != TypeKind.Struct)
        {
            return null;
        }

        if (typeSymbol.IsAbstract || !IsDeclaredPartial(typeSymbol))
        {
            return null;
        }

        var containingTypesList = new List<ContainingTypeSpec>();
        for (var containing = typeSymbol.ContainingType; containing is not null; containing = containing.ContainingType)
        {
            if (!IsDeclaredPartial(containing))
            {
                return null;
            }

            containingTypesList.Add(new ContainingTypeSpec(
                containing.Name,
                BuildContainingTypeHeader(containing)));
        }

        containingTypesList.Reverse();
        var containingTypes = containingTypesList.Count == 0
            ? EquatableArray<ContainingTypeSpec>.Empty
            : new EquatableArray<ContainingTypeSpec>(containingTypesList.ToArray());

        bool generateConversionOperators = false;
        bool generatePersistenceHooks = true;

        if (context.Attributes.Length > 0)
        {
            foreach (var namedArg in context.Attributes[0].NamedArguments)
            {
                if (namedArg.Key == "GenerateConversionOperators" && namedArg.Value.Value is bool genConv)
                {
                    generateConversionOperators = genConv;
                }
                else if (namedArg.Key == "GeneratePersistenceHooks" && namedArg.Value.Value is bool genHooks)
                {
                    generatePersistenceHooks = genHooks;
                }
            }
        }

        bool hasUserJsonConverterAttribute = HasJsonConverterAttribute(typeSymbol);
        bool isSensitive = DetectSensitiveData(typeSymbol);

        ResolveUnderlyingValueInfo(
            typeSymbol,
            context.SemanticModel.Compilation,
            out var underlyingType,
            out bool hasValueMember,
            out string valueMemberName,
            out bool hasSpanCreate);

        var primitiveKind = ClassifyPrimitiveKind(underlyingType);
        var underlyingTypeFullName = underlyingType.ToDisplayString(FullyQualifiedNonSpecialTypeFormat);
        bool underlyingIsValueType = underlyingType.IsValueType;

        bool underlyingImplementsFormattable = false;
        bool underlyingHasSpanTryParse = false;
        if (primitiveKind == UnderlyingPrimitiveKind.Other)
        {
            underlyingImplementsFormattable = ImplementsSystemIFormattable(underlyingType);
            underlyingHasSpanTryParse = HasSpanTryParseMethod(underlyingType);
        }

        bool hasIsInitializedProperty = typeSymbol.IsValueType && HasBooleanIsInitializedProperty(typeSymbol);

        var namespaceName = typeSymbol.ContainingNamespace.IsGlobalNamespace
            ? string.Empty
            : typeSymbol.ContainingNamespace.ToDisplayString();

        var typeDeclarationKeywords = BuildTargetTypeKeywords(typeSymbol);
        var converterAccessibility = ResolveConverterAccessibility(typeSymbol);
        var hintName = BuildHintName(namespaceName, containingTypes, typeSymbol.Name, typeSymbol.IsFileLocal, context.TargetNode.SyntaxTree.FilePath);

        return new VoGenerationSpec(
            hintName: hintName,
            namespaceName: namespaceName,
            containingTypes: containingTypes,
            typeDeclarationKeywords: typeDeclarationKeywords,
            typeName: typeSymbol.Name,
            converterAccessibility: converterAccessibility,
            isValueType: typeSymbol.IsValueType,
            underlyingTypeFullName: underlyingTypeFullName,
            underlyingIsValueType: underlyingIsValueType,
            primitiveKind: primitiveKind,
            underlyingImplementsFormattable: underlyingImplementsFormattable,
            underlyingHasSpanTryParse: underlyingHasSpanTryParse,
            hasValueMember: hasValueMember,
            valueMemberName: valueMemberName,
            hasIsInitializedProperty: hasIsInitializedProperty,
            hasSpanCreate: hasSpanCreate,
            isSensitive: isSensitive,
            generateConversionOperators: generateConversionOperators,
            generatePersistenceHooks: generatePersistenceHooks,
            hasUserJsonConverterAttribute: hasUserJsonConverterAttribute);
    }

    private static void Execute(SourceProductionContext context, VoGenerationSpec spec, AssemblyCapabilities capabilities)
    {
        var source = GenerateCode(spec, capabilities);
        if (!string.IsNullOrEmpty(source))
        {
            context.AddSource(spec.HintName, SourceText.From(source, Encoding.UTF8));
        }
    }

    private static bool IsDeclaredPartial(INamedTypeSymbol typeSymbol)
    {
        if (typeSymbol.DeclaringSyntaxReferences.Length == 0)
        {
            return false;
        }

        foreach (var syntaxRef in typeSymbol.DeclaringSyntaxReferences)
        {
            if (syntaxRef.GetSyntax() is TypeDeclarationSyntax typeDecl &&
                !typeDecl.Modifiers.Any(static m => m.IsKind(SyntaxKind.PartialKeyword)))
            {
                return false;
            }
        }

        return true;
    }

    private static string BuildContainingTypeHeader(INamedTypeSymbol containingType)
    {
        var typeParams = containingType.TypeParameters.Length == 0
            ? string.Empty
            : "<" + string.Join(", ", containingType.TypeParameters.Select(static tp => tp.Name)) + ">";

        if (containingType.IsStatic)
        {
            return $"static partial class {containingType.Name}{typeParams}";
        }

        if (containingType.TypeKind == TypeKind.Interface)
        {
            return $"partial interface {containingType.Name}{typeParams}";
        }

        var readonlyPrefix = containingType.IsValueType && containingType.IsReadOnly ? "readonly " : string.Empty;
        if (containingType.IsRecord)
        {
            return containingType.IsValueType
                ? $"{readonlyPrefix}partial record struct {containingType.Name}{typeParams}"
                : $"partial record class {containingType.Name}{typeParams}";
        }

        return containingType.IsValueType
            ? $"{readonlyPrefix}partial struct {containingType.Name}{typeParams}"
            : $"partial class {containingType.Name}{typeParams}";
    }

    private static string BuildTargetTypeKeywords(INamedTypeSymbol typeSymbol)
    {
        var filePrefix = typeSymbol.IsFileLocal ? "file " : string.Empty;
        if (typeSymbol.IsValueType)
        {
            var readonlyPrefix = typeSymbol.IsReadOnly ? "readonly " : string.Empty;
            return typeSymbol.IsRecord
                ? $"{filePrefix}{readonlyPrefix}partial record struct"
                : $"{filePrefix}{readonlyPrefix}partial struct";
        }

        var sealedPrefix = typeSymbol.IsSealed ? "sealed " : string.Empty;
        return typeSymbol.IsRecord
            ? $"{filePrefix}{sealedPrefix}partial record class"
            : $"{filePrefix}{sealedPrefix}partial class";
    }

    private static string ResolveConverterAccessibility(INamedTypeSymbol typeSymbol)
    {
        if (typeSymbol.IsFileLocal)
        {
            return "file";
        }

        return typeSymbol.DeclaredAccessibility switch
        {
            Accessibility.Public => "public",
            Accessibility.Private => "private",
            Accessibility.Protected => "protected",
            Accessibility.ProtectedOrInternal => "protected internal",
            Accessibility.ProtectedAndInternal => "private protected",
            _ => "internal",
        };
    }

    private static string BuildHintName(
        string namespaceName,
        EquatableArray<ContainingTypeSpec> containingTypes,
        string typeName,
        bool isFileLocal,
        string filePath)
    {
        var sb = new StringBuilder();
        if (!string.IsNullOrEmpty(namespaceName))
        {
            sb.Append(namespaceName);
            sb.Append('.');
        }

        for (int i = 0; i < containingTypes.Length; i++)
        {
            sb.Append(containingTypes[i].Name);
            sb.Append('.');
        }

        sb.Append(typeName);

        if (isFileLocal && !string.IsNullOrEmpty(filePath))
        {
            var rawFile = Path.GetFileNameWithoutExtension(filePath);
            if (!string.IsNullOrEmpty(rawFile))
            {
                sb.Append('_');
                foreach (char ch in rawFile)
                {
                    sb.Append(char.IsLetterOrDigit(ch) ? ch : '_');
                }
            }
        }

        sb.Append("_ValueObject.g.cs");
        return sb.ToString();
    }

    private static bool HasJsonConverterAttribute(INamedTypeSymbol typeSymbol)
    {
        foreach (var attribute in typeSymbol.GetAttributes())
        {
            if (attribute.AttributeClass is
                {
                    Name: "JsonConverterAttribute",
                    ContainingNamespace:
                    {
                        Name: "Serialization",
                        ContainingNamespace:
                        {
                            Name: "Json",
                            ContainingNamespace:
                            {
                                Name: "Text",
                                ContainingNamespace:
                                {
                                    Name: "System",
                                    ContainingNamespace.IsGlobalNamespace: true,
                                },
                            },
                        },
                    },
                })
            {
                return true;
            }
        }

        return false;
    }

    private static bool DetectSensitiveData(INamedTypeSymbol typeSymbol)
    {
        for (var current = typeSymbol; current is not null && current.SpecialType != SpecialType.System_Object; current = current.BaseType)
        {
            foreach (var attribute in current.GetAttributes())
            {
                if (attribute.AttributeClass is
                    {
                        Name: "SensitiveDataAttribute",
                        ContainingNamespace:
                        {
                            Name: "ValueObjects",
                            ContainingNamespace:
                            {
                                Name: "EricksonLopez",
                                ContainingNamespace.IsGlobalNamespace: true,
                            },
                        },
                    })
                {
                    return true;
                }
            }

            foreach (var member in current.GetMembers("IsSensitive"))
            {
                if (member is IPropertySymbol { IsOverride: true } prop && !IsLiteralFalseProperty(prop))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool IsLiteralFalseProperty(IPropertySymbol property)
    {
        foreach (var syntaxRef in property.DeclaringSyntaxReferences)
        {
            if (syntaxRef.GetSyntax() is PropertyDeclarationSyntax
                {
                    ExpressionBody.Expression: LiteralExpressionSyntax literal,
                } &&
                literal.IsKind(SyntaxKind.FalseLiteralExpression))
            {
                return true;
            }
        }

        return false;
    }

    private static void ResolveUnderlyingValueInfo(
        INamedTypeSymbol typeSymbol,
        Compilation compilation,
        out ITypeSymbol underlyingType,
        out bool hasValueMember,
        out string valueMemberName,
        out bool hasSpanCreate)
    {
        ITypeSymbol? baseSingleVoType = null;
        for (var baseType = typeSymbol.BaseType; baseType is not null; baseType = baseType.BaseType)
        {
            var originalDef = baseType.OriginalDefinition;
            if (baseType.IsGenericType &&
                originalDef.MetadataName == "SingleValueObject`2" &&
                originalDef.ContainingNamespace is
                {
                    Name: "ValueObjects",
                    ContainingNamespace:
                    {
                        Name: "EricksonLopez",
                        ContainingNamespace.IsGlobalNamespace: true,
                    },
                })
            {
                baseSingleVoType = UnwrapUnderlyingType(baseType.TypeArguments[1]);
                break;
            }
        }

        ITypeSymbol? foundValueMemberType = null;
        string? foundValueMemberName = null;

        for (var current = typeSymbol; current is not null && current.SpecialType != SpecialType.System_Object; current = current.BaseType)
        {
            bool isSelf = SymbolEqualityComparer.Default.Equals(current, typeSymbol);
            foreach (var member in current.GetMembers("Value"))
            {
                if (member is IPropertySymbol { IsStatic: false, IsIndexer: false, GetMethod: not null } prop &&
                    (isSelf || prop.DeclaredAccessibility != Accessibility.Private))
                {
                    foundValueMemberName = "Value";
                    foundValueMemberType = UnwrapUnderlyingType(prop.Type);
                    break;
                }

                if (member is IFieldSymbol { IsStatic: false, IsImplicitlyDeclared: false } field &&
                    (isSelf || field.DeclaredAccessibility != Accessibility.Private))
                {
                    foundValueMemberName = "Value";
                    foundValueMemberType = UnwrapUnderlyingType(field.Type);
                    break;
                }
            }

            if (foundValueMemberName is not null)
            {
                break;
            }
        }

        if (baseSingleVoType is not null && foundValueMemberName is null)
        {
            foundValueMemberName = "Value";
            foundValueMemberType = baseSingleVoType;
        }

        hasSpanCreate = false;
        var createParamTypes = new List<ITypeSymbol>();
        foreach (var member in typeSymbol.GetMembers("Create"))
        {
            if (member is IMethodSymbol { MethodKind: MethodKind.Ordinary, IsStatic: true, Parameters.Length: 1 } method)
            {
                var paramType = method.Parameters[0].Type;
                if (IsReadOnlySpanOfChar(paramType))
                {
                    hasSpanCreate = true;
                }
                else if (!paramType.IsRefLikeType)
                {
                    createParamTypes.Add(UnwrapUnderlyingType(paramType));
                }
            }
        }

        if (baseSingleVoType is not null)
        {
            underlyingType = baseSingleVoType;
        }
        else if (foundValueMemberType is not null &&
                 createParamTypes.Any(t => SymbolEqualityComparer.Default.Equals(t, foundValueMemberType)))
        {
            underlyingType = foundValueMemberType;
        }
        else if (createParamTypes.Count > 0)
        {
            underlyingType = createParamTypes[0];
        }
        else if (foundValueMemberType is not null)
        {
            underlyingType = foundValueMemberType;
        }
        else
        {
            underlyingType = compilation.GetSpecialType(SpecialType.System_String);
        }

        if (foundValueMemberName is null)
        {
            IPropertySymbol? singleMatchingProperty = null;
            int candidateCount = 0;
            foreach (var member in typeSymbol.GetMembers())
            {
                if (member is IPropertySymbol
                    {
                        IsStatic: false,
                        IsIndexer: false,
                        IsImplicitlyDeclared: false,
                        GetMethod: not null,
                    } prop &&
                    prop.Name != "EqualityContract" &&
                    prop.Name != "IsInitialized" &&
                    prop.Name != "IsEmpty")
                {
                    candidateCount++;
                    if (SymbolEqualityComparer.Default.Equals(UnwrapUnderlyingType(prop.Type), underlyingType))
                    {
                        singleMatchingProperty = prop;
                    }
                }
            }

            if (candidateCount == 1 && singleMatchingProperty is not null)
            {
                foundValueMemberName = singleMatchingProperty.Name;
            }
        }

        hasValueMember = foundValueMemberName is not null;
        valueMemberName = foundValueMemberName ?? "Value";
    }

    private static ITypeSymbol UnwrapUnderlyingType(ITypeSymbol typeSymbol)
    {
        var nonAnnotated = typeSymbol.WithNullableAnnotation(NullableAnnotation.NotAnnotated);
        if (nonAnnotated is INamedTypeSymbol
            {
                OriginalDefinition.SpecialType: SpecialType.System_Nullable_T,
                TypeArguments.Length: 1,
            } nullableValueType)
        {
            return nullableValueType.TypeArguments[0].WithNullableAnnotation(NullableAnnotation.NotAnnotated);
        }

        return nonAnnotated;
    }

    private static bool IsReadOnlySpanOfChar(ITypeSymbol typeSymbol) =>
        typeSymbol is INamedTypeSymbol
        {
            IsGenericType: true,
            MetadataName: "ReadOnlySpan`1",
            TypeArguments.Length: 1,
        } spanType &&
        spanType.TypeArguments[0].SpecialType == SpecialType.System_Char &&
        spanType.ContainingNamespace is
        {
            Name: "System",
            ContainingNamespace.IsGlobalNamespace: true,
        };

    private static bool HasBooleanIsInitializedProperty(INamedTypeSymbol typeSymbol)
    {
        foreach (var member in typeSymbol.GetMembers("IsInitialized"))
        {
            if (member is IPropertySymbol
                {
                    IsStatic: false,
                    GetMethod: not null,
                    Type.SpecialType: SpecialType.System_Boolean,
                })
            {
                return true;
            }
        }

        return false;
    }

    private static UnderlyingPrimitiveKind ClassifyPrimitiveKind(ITypeSymbol typeSymbol)
    {
        switch (typeSymbol.SpecialType)
        {
            case SpecialType.System_String:
                return UnderlyingPrimitiveKind.String;
            case SpecialType.System_Boolean:
                return UnderlyingPrimitiveKind.Boolean;
            case SpecialType.System_Char:
                return UnderlyingPrimitiveKind.Char;
            case SpecialType.System_SByte:
                return UnderlyingPrimitiveKind.SByte;
            case SpecialType.System_Byte:
                return UnderlyingPrimitiveKind.Byte;
            case SpecialType.System_Int16:
                return UnderlyingPrimitiveKind.Int16;
            case SpecialType.System_UInt16:
                return UnderlyingPrimitiveKind.UInt16;
            case SpecialType.System_Int32:
                return UnderlyingPrimitiveKind.Int32;
            case SpecialType.System_UInt32:
                return UnderlyingPrimitiveKind.UInt32;
            case SpecialType.System_Int64:
                return UnderlyingPrimitiveKind.Int64;
            case SpecialType.System_UInt64:
                return UnderlyingPrimitiveKind.UInt64;
            case SpecialType.System_Single:
                return UnderlyingPrimitiveKind.Single;
            case SpecialType.System_Double:
                return UnderlyingPrimitiveKind.Double;
            case SpecialType.System_Decimal:
                return UnderlyingPrimitiveKind.Decimal;
            case SpecialType.System_DateTime:
                return UnderlyingPrimitiveKind.DateTime;
        }

        if (typeSymbol is INamedTypeSymbol
            {
                ContainingNamespace:
                {
                    Name: "System",
                    ContainingNamespace.IsGlobalNamespace: true,
                },
            } systemType)
        {
            return systemType.MetadataName switch
            {
                "Guid" => UnderlyingPrimitiveKind.Guid,
                "DateOnly" => UnderlyingPrimitiveKind.DateOnly,
                "TimeOnly" => UnderlyingPrimitiveKind.TimeOnly,
                "DateTimeOffset" => UnderlyingPrimitiveKind.DateTimeOffset,
                _ => UnderlyingPrimitiveKind.Other,
            };
        }

        return UnderlyingPrimitiveKind.Other;
    }

    private static bool ImplementsSystemIFormattable(ITypeSymbol typeSymbol)
    {
        foreach (var iface in typeSymbol.AllInterfaces)
        {
            if (iface.MetadataName == "IFormattable" &&
                iface.ContainingNamespace is
                {
                    Name: "System",
                    ContainingNamespace.IsGlobalNamespace: true,
                })
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasSpanTryParseMethod(ITypeSymbol typeSymbol)
    {
        foreach (var member in typeSymbol.GetMembers("TryParse"))
        {
            if (member is IMethodSymbol
                {
                    IsStatic: true,
                    DeclaredAccessibility: Accessibility.Public,
                    ReturnType.SpecialType: SpecialType.System_Boolean,
                    Parameters.Length: 3,
                } method &&
                IsReadOnlySpanOfChar(method.Parameters[0].Type) &&
                method.Parameters[2].RefKind == RefKind.Out &&
                SymbolEqualityComparer.Default.Equals(method.Parameters[2].Type, typeSymbol))
            {
                return true;
            }
        }

        return false;
    }

    private static string GenerateCode(VoGenerationSpec spec, AssemblyCapabilities capabilities)
    {
        var sb = new StringBuilder(4096);
        sb.AppendLine("// Copyright © Erickson Lopez. MIT License.");
        sb.AppendLine("// <auto-generated/>");
        sb.AppendLine("#nullable enable");
        sb.AppendLine();

        int indentLevel = 0;
        if (!string.IsNullOrEmpty(spec.NamespaceName))
        {
            sb.AppendLine($"namespace {spec.NamespaceName}");
            sb.AppendLine("{");
            indentLevel = 1;
        }

        for (int i = 0; i < spec.ContainingTypes.Length; i++)
        {
            var outerIndent = GetIndent(indentLevel);
            sb.AppendLine($"{outerIndent}{spec.ContainingTypes[i].DeclarationHeader}");
            sb.AppendLine($"{outerIndent}{{");
            indentLevel++;
        }

        int memberContainerIndentLevel = indentLevel == 0 ? 1 : indentLevel;
        string typeIndent = GetIndent(memberContainerIndentLevel);
        string memberIndent = GetIndent(memberContainerIndentLevel + 1);

        bool emitJsonConverter = capabilities.HasJson;
        bool hasGenericContainingType = false;
        for (int i = 0; i < spec.ContainingTypes.Length; i++)
        {
            if (spec.ContainingTypes[i].DeclarationHeader.IndexOf('<') >= 0)
            {
                hasGenericContainingType = true;
                break;
            }
        }

        if (emitJsonConverter && !spec.HasUserJsonConverterAttribute && !hasGenericContainingType)
        {
            sb.AppendLine($"{typeIndent}[global::System.Text.Json.Serialization.JsonConverter(typeof({spec.TypeName}JsonConverter))]");
        }

        sb.AppendLine($"{typeIndent}{spec.TypeDeclarationKeywords} {spec.TypeName} : global::System.IParsable<{spec.TypeName}>, global::System.ISpanParsable<{spec.TypeName}>, global::EricksonLopez.ValueObjects.IValueObject<{spec.TypeName}>");
        sb.AppendLine($"{typeIndent}{{");

        if (spec.GenerateConversionOperators)
        {
            AppendConversionOperators(sb, spec, memberIndent);
        }

        AppendParsableMethods(sb, spec, memberIndent);

        sb.AppendLine($"{typeIndent}}}");

        if (emitJsonConverter)
        {
            AppendJsonConverter(sb, spec, typeIndent, memberIndent);
        }

        if (spec.GeneratePersistenceHooks && capabilities.HasDapper)
        {
            AppendDapperTypeHandler(sb, spec, typeIndent, memberIndent);
        }

        if (spec.GeneratePersistenceHooks && capabilities.HasEfCore &&
            (spec.HasValueMember || spec.PrimitiveKind == UnderlyingPrimitiveKind.String))
        {
            AppendEfCoreValueConverter(sb, spec, typeIndent, memberIndent);
        }

        for (int i = spec.ContainingTypes.Length - 1; i >= 0; i--)
        {
            indentLevel--;
            sb.AppendLine($"{GetIndent(indentLevel)}}}");
        }

        if (!string.IsNullOrEmpty(spec.NamespaceName))
        {
            sb.AppendLine("}");
        }

        return sb.ToString();
    }

    private static void AppendConversionOperators(StringBuilder sb, VoGenerationSpec spec, string indent)
    {
        var castFailureMessage = spec.IsSensitive
            ? $"$\"Cannot cast sensitive value to {spec.TypeName}: {{result.Error.Description}}\""
            : $"$\"Cannot cast '{{value}}' to {spec.TypeName}: {{result.Error.Description}}\"";

        sb.AppendLine($"{indent}/// <summary>");
        sb.AppendLine($"{indent}/// Explicitly extracts the underlying value from a <c>{spec.TypeName}</c> instance.");
        sb.AppendLine($"{indent}/// </summary>");
        sb.AppendLine($"{indent}/// <param name=\"value\">The value object instance to unwrap.</param>");
        sb.AppendLine($"{indent}/// <returns>The underlying scalar value.</returns>");
        AppendGeneratedAttributes(sb, indent);
        sb.AppendLine($"{indent}public static explicit operator {spec.UnderlyingTypeFullName}({spec.TypeName} value) => value.{spec.ValueMemberName};");
        sb.AppendLine();
        sb.AppendLine($"{indent}/// <summary>");
        sb.AppendLine($"{indent}/// Explicitly converts an underlying scalar value into a validated <c>{spec.TypeName}</c> instance.");
        sb.AppendLine($"{indent}/// </summary>");
        sb.AppendLine($"{indent}/// <param name=\"value\">The raw scalar value to validate and wrap.</param>");
        sb.AppendLine($"{indent}/// <returns>A validated <c>{spec.TypeName}</c> instance.</returns>");
        sb.AppendLine($"{indent}/// <exception cref=\"global::System.InvalidCastException\"><paramref name=\"value\"/> violates domain invariants.</exception>");
        AppendGeneratedAttributes(sb, indent);
        sb.AppendLine($"{indent}public static explicit operator {spec.TypeName}({spec.UnderlyingTypeFullName} value)");
        sb.AppendLine($"{indent}{{");
        sb.AppendLine($"{indent}    var result = Create(value);");
        sb.AppendLine($"{indent}    if (result.IsFailure)");
        sb.AppendLine($"{indent}    {{");
        sb.AppendLine($"{indent}        throw new global::System.InvalidCastException({castFailureMessage});");
        sb.AppendLine($"{indent}    }}");
        sb.AppendLine($"{indent}    return result.Value;");
        sb.AppendLine($"{indent}}}");
        sb.AppendLine();
    }

    private static void AppendParsableMethods(StringBuilder sb, VoGenerationSpec spec, string indent)
    {
        if (spec.PrimitiveKind == UnderlyingPrimitiveKind.String)
        {
            AppendStringParsableMethods(sb, spec, indent);
            return;
        }

        if (spec.PrimitiveKind == UnderlyingPrimitiveKind.Char)
        {
            AppendCharParsableMethods(sb, spec, indent);
            return;
        }

        string stringTryParseCall = BuildPrimitiveTryParseExpression(spec, "s");
        string spanSourceExpr = spec.PrimitiveKind == UnderlyingPrimitiveKind.Other && !spec.UnderlyingHasSpanTryParse
            ? "s.ToString()"
            : "s";
        string spanTryParseCall = BuildPrimitiveTryParseExpression(spec, spanSourceExpr);

        string stringRawFailMsg = spec.IsSensitive
            ? $"$\"Cannot parse sensitive input for {spec.TypeName}.\""
            : $"$\"Cannot parse '{{s}}' as {spec.UnderlyingTypeFullName} for {spec.TypeName}.\"";
        string stringDomainFailMsg = spec.IsSensitive
            ? $"$\"Cannot parse sensitive input as {spec.TypeName}: {{result.Error.Description}}\""
            : $"$\"Cannot parse '{{s}}' as {spec.TypeName}: {{result.Error.Description}}\"";

        string spanRawFailMsg = spec.IsSensitive
            ? $"$\"Cannot parse sensitive input for {spec.TypeName}.\""
            : $"$\"Cannot parse span as {spec.UnderlyingTypeFullName} for {spec.TypeName}.\"";
        string spanDomainFailMsg = spec.IsSensitive
            ? $"$\"Cannot parse sensitive input as {spec.TypeName}: {{result.Error.Description}}\""
            : $"$\"Cannot parse span as {spec.TypeName}: {{result.Error.Description}}\"";

        sb.AppendLine($"{indent}/// <summary>");
        sb.AppendLine($"{indent}/// Parses a string into a <c>{spec.TypeName}</c> instance.");
        sb.AppendLine($"{indent}/// </summary>");
        sb.AppendLine($"{indent}/// <param name=\"s\">The string representation to parse.</param>");
        sb.AppendLine($"{indent}/// <param name=\"provider\">An optional culture-specific format provider.</param>");
        sb.AppendLine($"{indent}/// <returns>A validated <c>{spec.TypeName}</c> instance.</returns>");
        sb.AppendLine($"{indent}/// <exception cref=\"global::System.ArgumentNullException\"><paramref name=\"s\"/> is <see langword=\"null\"/>.</exception>");
        sb.AppendLine($"{indent}/// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> is not in a valid format or violates domain invariants.</exception>");
        AppendGeneratedAttributes(sb, indent);
        sb.AppendLine($"{indent}public static {spec.TypeName} Parse(string s, global::System.IFormatProvider? provider = null)");
        sb.AppendLine($"{indent}{{");
        sb.AppendLine($"{indent}    global::System.ArgumentNullException.ThrowIfNull(s);");
        sb.AppendLine($"{indent}    if (!{stringTryParseCall})");
        sb.AppendLine($"{indent}    {{");
        sb.AppendLine($"{indent}        throw new global::System.FormatException({stringRawFailMsg});");
        sb.AppendLine($"{indent}    }}");
        sb.AppendLine($"{indent}    var result = Create(parsedVal);");
        sb.AppendLine($"{indent}    if (result.IsFailure)");
        sb.AppendLine($"{indent}    {{");
        sb.AppendLine($"{indent}        throw new global::System.FormatException({stringDomainFailMsg});");
        sb.AppendLine($"{indent}    }}");
        sb.AppendLine($"{indent}    return result.Value;");
        sb.AppendLine($"{indent}}}");
        sb.AppendLine();

        sb.AppendLine($"{indent}/// <summary>");
        sb.AppendLine($"{indent}/// Attempts to parse a string into a <c>{spec.TypeName}</c> instance.");
        sb.AppendLine($"{indent}/// </summary>");
        sb.AppendLine($"{indent}/// <param name=\"s\">The string representation to parse.</param>");
        sb.AppendLine($"{indent}/// <param name=\"provider\">An optional culture-specific format provider.</param>");
        sb.AppendLine($"{indent}/// <param name=\"result\">When this method returns, contains the parsed <c>{spec.TypeName}</c> instance if parsing succeeded; otherwise, the default value.</param>");
        sb.AppendLine($"{indent}/// <returns><see langword=\"true\"/> if <paramref name=\"s\"/> was parsed successfully; otherwise, <see langword=\"false\"/>.</returns>");
        AppendGeneratedAttributes(sb, indent);
        sb.AppendLine($"{indent}public static bool TryParse(string? s, global::System.IFormatProvider? provider, out {spec.TypeName} result)");
        sb.AppendLine($"{indent}{{");
        sb.AppendLine($"{indent}    if (s is null || !{stringTryParseCall})");
        sb.AppendLine($"{indent}    {{");
        sb.AppendLine($"{indent}        result = default!;");
        sb.AppendLine($"{indent}        return false;");
        sb.AppendLine($"{indent}    }}");
        sb.AppendLine($"{indent}    var res = Create(parsedVal);");
        sb.AppendLine($"{indent}    if (res.IsSuccess)");
        sb.AppendLine($"{indent}    {{");
        sb.AppendLine($"{indent}        result = res.Value;");
        sb.AppendLine($"{indent}        return true;");
        sb.AppendLine($"{indent}    }}");
        sb.AppendLine($"{indent}    result = default!;");
        sb.AppendLine($"{indent}    return false;");
        sb.AppendLine($"{indent}}}");
        sb.AppendLine();

        sb.AppendLine($"{indent}/// <summary>");
        sb.AppendLine($"{indent}/// Parses a character span into a <c>{spec.TypeName}</c> instance.");
        sb.AppendLine($"{indent}/// </summary>");
        sb.AppendLine($"{indent}/// <param name=\"s\">The character span to parse.</param>");
        sb.AppendLine($"{indent}/// <param name=\"provider\">An optional culture-specific format provider.</param>");
        sb.AppendLine($"{indent}/// <returns>A validated <c>{spec.TypeName}</c> instance.</returns>");
        sb.AppendLine($"{indent}/// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> is not in a valid format or violates domain invariants.</exception>");
        AppendGeneratedAttributes(sb, indent);
        sb.AppendLine($"{indent}public static {spec.TypeName} Parse(global::System.ReadOnlySpan<char> s, global::System.IFormatProvider? provider = null)");
        sb.AppendLine($"{indent}{{");
        sb.AppendLine($"{indent}    if (!{spanTryParseCall})");
        sb.AppendLine($"{indent}    {{");
        sb.AppendLine($"{indent}        throw new global::System.FormatException({spanRawFailMsg});");
        sb.AppendLine($"{indent}    }}");
        sb.AppendLine($"{indent}    var result = Create(parsedVal);");
        sb.AppendLine($"{indent}    if (result.IsFailure)");
        sb.AppendLine($"{indent}    {{");
        sb.AppendLine($"{indent}        throw new global::System.FormatException({spanDomainFailMsg});");
        sb.AppendLine($"{indent}    }}");
        sb.AppendLine($"{indent}    return result.Value;");
        sb.AppendLine($"{indent}}}");
        sb.AppendLine();

        sb.AppendLine($"{indent}/// <summary>");
        sb.AppendLine($"{indent}/// Attempts to parse a character span into a <c>{spec.TypeName}</c> instance.");
        sb.AppendLine($"{indent}/// </summary>");
        sb.AppendLine($"{indent}/// <param name=\"s\">The character span to parse.</param>");
        sb.AppendLine($"{indent}/// <param name=\"provider\">An optional culture-specific format provider.</param>");
        sb.AppendLine($"{indent}/// <param name=\"result\">When this method returns, contains the parsed <c>{spec.TypeName}</c> instance if parsing succeeded; otherwise, the default value.</param>");
        sb.AppendLine($"{indent}/// <returns><see langword=\"true\"/> if <paramref name=\"s\"/> was parsed successfully; otherwise, <see langword=\"false\"/>.</returns>");
        AppendGeneratedAttributes(sb, indent);
        sb.AppendLine($"{indent}public static bool TryParse(global::System.ReadOnlySpan<char> s, global::System.IFormatProvider? provider, out {spec.TypeName} result)");
        sb.AppendLine($"{indent}{{");
        sb.AppendLine($"{indent}    if (!{spanTryParseCall})");
        sb.AppendLine($"{indent}    {{");
        sb.AppendLine($"{indent}        result = default!;");
        sb.AppendLine($"{indent}        return false;");
        sb.AppendLine($"{indent}    }}");
        sb.AppendLine($"{indent}    var res = Create(parsedVal);");
        sb.AppendLine($"{indent}    if (res.IsSuccess)");
        sb.AppendLine($"{indent}    {{");
        sb.AppendLine($"{indent}        result = res.Value;");
        sb.AppendLine($"{indent}        return true;");
        sb.AppendLine($"{indent}    }}");
        sb.AppendLine($"{indent}    result = default!;");
        sb.AppendLine($"{indent}    return false;");
        sb.AppendLine($"{indent}}}");
    }

    private static void AppendStringParsableMethods(StringBuilder sb, VoGenerationSpec spec, string indent)
    {
        string stringFailMsg = spec.IsSensitive
            ? $"$\"Cannot parse sensitive input as {spec.TypeName}: {{result.Error.Description}}\""
            : $"$\"Cannot parse '{{s}}' as {spec.TypeName}: {{result.Error.Description}}\"";

        sb.AppendLine($"{indent}/// <summary>");
        sb.AppendLine($"{indent}/// Parses a string into a <c>{spec.TypeName}</c> instance.");
        sb.AppendLine($"{indent}/// </summary>");
        sb.AppendLine($"{indent}/// <param name=\"s\">The string representation to parse.</param>");
        sb.AppendLine($"{indent}/// <param name=\"provider\">An optional culture-specific format provider.</param>");
        sb.AppendLine($"{indent}/// <returns>A validated <c>{spec.TypeName}</c> instance.</returns>");
        sb.AppendLine($"{indent}/// <exception cref=\"global::System.ArgumentNullException\"><paramref name=\"s\"/> is <see langword=\"null\"/>.</exception>");
        sb.AppendLine($"{indent}/// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> violates domain invariants.</exception>");
        AppendGeneratedAttributes(sb, indent);
        sb.AppendLine($"{indent}public static {spec.TypeName} Parse(string s, global::System.IFormatProvider? provider = null)");
        sb.AppendLine($"{indent}{{");
        sb.AppendLine($"{indent}    global::System.ArgumentNullException.ThrowIfNull(s);");
        sb.AppendLine($"{indent}    var result = Create(s);");
        sb.AppendLine($"{indent}    if (result.IsFailure)");
        sb.AppendLine($"{indent}    {{");
        sb.AppendLine($"{indent}        throw new global::System.FormatException({stringFailMsg});");
        sb.AppendLine($"{indent}    }}");
        sb.AppendLine($"{indent}    return result.Value;");
        sb.AppendLine($"{indent}}}");
        sb.AppendLine();

        sb.AppendLine($"{indent}/// <summary>");
        sb.AppendLine($"{indent}/// Attempts to parse a string into a <c>{spec.TypeName}</c> instance.");
        sb.AppendLine($"{indent}/// </summary>");
        sb.AppendLine($"{indent}/// <param name=\"s\">The string representation to parse.</param>");
        sb.AppendLine($"{indent}/// <param name=\"provider\">An optional culture-specific format provider.</param>");
        sb.AppendLine($"{indent}/// <param name=\"result\">When this method returns, contains the parsed <c>{spec.TypeName}</c> instance if parsing succeeded; otherwise, the default value.</param>");
        sb.AppendLine($"{indent}/// <returns><see langword=\"true\"/> if <paramref name=\"s\"/> was parsed successfully; otherwise, <see langword=\"false\"/>.</returns>");
        AppendGeneratedAttributes(sb, indent);
        sb.AppendLine($"{indent}public static bool TryParse(string? s, global::System.IFormatProvider? provider, out {spec.TypeName} result)");
        sb.AppendLine($"{indent}{{");
        sb.AppendLine($"{indent}    if (s is null)");
        sb.AppendLine($"{indent}    {{");
        sb.AppendLine($"{indent}        result = default!;");
        sb.AppendLine($"{indent}        return false;");
        sb.AppendLine($"{indent}    }}");
        sb.AppendLine($"{indent}    var res = Create(s);");
        sb.AppendLine($"{indent}    if (res.IsSuccess)");
        sb.AppendLine($"{indent}    {{");
        sb.AppendLine($"{indent}        result = res.Value;");
        sb.AppendLine($"{indent}        return true;");
        sb.AppendLine($"{indent}    }}");
        sb.AppendLine($"{indent}    result = default!;");
        sb.AppendLine($"{indent}    return false;");
        sb.AppendLine($"{indent}}}");
        sb.AppendLine();

        if (spec.HasSpanCreate)
        {
            string spanFailMsg = spec.IsSensitive
                ? $"$\"Cannot parse sensitive input as {spec.TypeName}: {{result.Error.Description}}\""
                : $"$\"Cannot parse '{{s.ToString()}}' as {spec.TypeName}: {{result.Error.Description}}\"";

            sb.AppendLine($"{indent}/// <summary>");
            sb.AppendLine($"{indent}/// Parses a character span into a <c>{spec.TypeName}</c> instance.");
            sb.AppendLine($"{indent}/// </summary>");
            sb.AppendLine($"{indent}/// <param name=\"s\">The character span to parse.</param>");
            sb.AppendLine($"{indent}/// <param name=\"provider\">An optional culture-specific format provider.</param>");
            sb.AppendLine($"{indent}/// <returns>A validated <c>{spec.TypeName}</c> instance.</returns>");
            sb.AppendLine($"{indent}/// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> violates domain invariants.</exception>");
            AppendGeneratedAttributes(sb, indent);
            sb.AppendLine($"{indent}public static {spec.TypeName} Parse(global::System.ReadOnlySpan<char> s, global::System.IFormatProvider? provider = null)");
            sb.AppendLine($"{indent}{{");
            sb.AppendLine($"{indent}    var result = Create(s);");
            sb.AppendLine($"{indent}    if (result.IsFailure)");
            sb.AppendLine($"{indent}    {{");
            sb.AppendLine($"{indent}        throw new global::System.FormatException({spanFailMsg});");
            sb.AppendLine($"{indent}    }}");
            sb.AppendLine($"{indent}    return result.Value;");
            sb.AppendLine($"{indent}}}");
            sb.AppendLine();

            sb.AppendLine($"{indent}/// <summary>");
            sb.AppendLine($"{indent}/// Attempts to parse a character span into a <c>{spec.TypeName}</c> instance.");
            sb.AppendLine($"{indent}/// </summary>");
            sb.AppendLine($"{indent}/// <param name=\"s\">The character span to parse.</param>");
            sb.AppendLine($"{indent}/// <param name=\"provider\">An optional culture-specific format provider.</param>");
            sb.AppendLine($"{indent}/// <param name=\"result\">When this method returns, contains the parsed <c>{spec.TypeName}</c> instance if parsing succeeded; otherwise, the default value.</param>");
            sb.AppendLine($"{indent}/// <returns><see langword=\"true\"/> if <paramref name=\"s\"/> was parsed successfully; otherwise, <see langword=\"false\"/>.</returns>");
            AppendGeneratedAttributes(sb, indent);
            sb.AppendLine($"{indent}public static bool TryParse(global::System.ReadOnlySpan<char> s, global::System.IFormatProvider? provider, out {spec.TypeName} result)");
            sb.AppendLine($"{indent}{{");
            sb.AppendLine($"{indent}    var res = Create(s);");
            sb.AppendLine($"{indent}    if (res.IsSuccess)");
            sb.AppendLine($"{indent}    {{");
            sb.AppendLine($"{indent}        result = res.Value;");
            sb.AppendLine($"{indent}        return true;");
            sb.AppendLine($"{indent}    }}");
            sb.AppendLine($"{indent}    result = default!;");
            sb.AppendLine($"{indent}    return false;");
            sb.AppendLine($"{indent}}}");
        }
        else
        {
            string spanFailMsg = spec.IsSensitive
                ? $"$\"Cannot parse sensitive input as {spec.TypeName}: {{result.Error.Description}}\""
                : $"$\"Cannot parse '{{str}}' as {spec.TypeName}: {{result.Error.Description}}\"";

            sb.AppendLine($"{indent}/// <summary>");
            sb.AppendLine($"{indent}/// Parses a character span into a <c>{spec.TypeName}</c> instance.");
            sb.AppendLine($"{indent}/// </summary>");
            sb.AppendLine($"{indent}/// <param name=\"s\">The character span to parse.</param>");
            sb.AppendLine($"{indent}/// <param name=\"provider\">An optional culture-specific format provider.</param>");
            sb.AppendLine($"{indent}/// <returns>A validated <c>{spec.TypeName}</c> instance.</returns>");
            sb.AppendLine($"{indent}/// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> violates domain invariants.</exception>");
            AppendGeneratedAttributes(sb, indent);
            sb.AppendLine($"{indent}public static {spec.TypeName} Parse(global::System.ReadOnlySpan<char> s, global::System.IFormatProvider? provider = null)");
            sb.AppendLine($"{indent}{{");
            sb.AppendLine($"{indent}    var str = s.ToString();");
            sb.AppendLine($"{indent}    var result = Create(str);");
            sb.AppendLine($"{indent}    if (result.IsFailure)");
            sb.AppendLine($"{indent}    {{");
            sb.AppendLine($"{indent}        throw new global::System.FormatException({spanFailMsg});");
            sb.AppendLine($"{indent}    }}");
            sb.AppendLine($"{indent}    return result.Value;");
            sb.AppendLine($"{indent}}}");
            sb.AppendLine();

            sb.AppendLine($"{indent}/// <summary>");
            sb.AppendLine($"{indent}/// Attempts to parse a character span into a <c>{spec.TypeName}</c> instance.");
            sb.AppendLine($"{indent}/// </summary>");
            sb.AppendLine($"{indent}/// <param name=\"s\">The character span to parse.</param>");
            sb.AppendLine($"{indent}/// <param name=\"provider\">An optional culture-specific format provider.</param>");
            sb.AppendLine($"{indent}/// <param name=\"result\">When this method returns, contains the parsed <c>{spec.TypeName}</c> instance if parsing succeeded; otherwise, the default value.</param>");
            sb.AppendLine($"{indent}/// <returns><see langword=\"true\"/> if <paramref name=\"s\"/> was parsed successfully; otherwise, <see langword=\"false\"/>.</returns>");
            AppendGeneratedAttributes(sb, indent);
            sb.AppendLine($"{indent}public static bool TryParse(global::System.ReadOnlySpan<char> s, global::System.IFormatProvider? provider, out {spec.TypeName} result)");
            sb.AppendLine($"{indent}{{");
            sb.AppendLine($"{indent}    var str = s.ToString();");
            sb.AppendLine($"{indent}    var res = Create(str);");
            sb.AppendLine($"{indent}    if (res.IsSuccess)");
            sb.AppendLine($"{indent}    {{");
            sb.AppendLine($"{indent}        result = res.Value;");
            sb.AppendLine($"{indent}        return true;");
            sb.AppendLine($"{indent}    }}");
            sb.AppendLine($"{indent}    result = default!;");
            sb.AppendLine($"{indent}    return false;");
            sb.AppendLine($"{indent}}}");
        }
    }

    private static void AppendCharParsableMethods(StringBuilder sb, VoGenerationSpec spec, string indent)
    {
        string stringRawFailMsg = spec.IsSensitive
            ? $"$\"Cannot parse sensitive input for {spec.TypeName}.\""
            : $"$\"Cannot parse '{{s}}' as global::System.Char for {spec.TypeName}.\"";
        string stringDomainFailMsg = spec.IsSensitive
            ? $"$\"Cannot parse sensitive input as {spec.TypeName}: {{result.Error.Description}}\""
            : $"$\"Cannot parse '{{s}}' as {spec.TypeName}: {{result.Error.Description}}\"";
        string spanRawFailMsg = spec.IsSensitive
            ? $"$\"Cannot parse sensitive input for {spec.TypeName}.\""
            : $"\"Cannot parse span as global::System.Char for {spec.TypeName}.\"";
        string spanDomainFailMsg = spec.IsSensitive
            ? $"$\"Cannot parse sensitive input as {spec.TypeName}: {{result.Error.Description}}\""
            : $"$\"Cannot parse span as {spec.TypeName}: {{result.Error.Description}}\"";

        sb.AppendLine($"{indent}/// <summary>");
        sb.AppendLine($"{indent}/// Parses a single-character string into a <c>{spec.TypeName}</c> instance.");
        sb.AppendLine($"{indent}/// </summary>");
        sb.AppendLine($"{indent}/// <param name=\"s\">The single-character string representation to parse.</param>");
        sb.AppendLine($"{indent}/// <param name=\"provider\">An optional culture-specific format provider.</param>");
        sb.AppendLine($"{indent}/// <returns>A validated <c>{spec.TypeName}</c> instance.</returns>");
        sb.AppendLine($"{indent}/// <exception cref=\"global::System.ArgumentNullException\"><paramref name=\"s\"/> is <see langword=\"null\"/>.</exception>");
        sb.AppendLine($"{indent}/// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> is not a single character or violates domain invariants.</exception>");
        AppendGeneratedAttributes(sb, indent);
        sb.AppendLine($"{indent}public static {spec.TypeName} Parse(string s, global::System.IFormatProvider? provider = null)");
        sb.AppendLine($"{indent}{{");
        sb.AppendLine($"{indent}    global::System.ArgumentNullException.ThrowIfNull(s);");
        sb.AppendLine($"{indent}    if (s.Length != 1)");
        sb.AppendLine($"{indent}    {{");
        sb.AppendLine($"{indent}        throw new global::System.FormatException({stringRawFailMsg});");
        sb.AppendLine($"{indent}    }}");
        sb.AppendLine($"{indent}    var result = Create(s[0]);");
        sb.AppendLine($"{indent}    if (result.IsFailure)");
        sb.AppendLine($"{indent}    {{");
        sb.AppendLine($"{indent}        throw new global::System.FormatException({stringDomainFailMsg});");
        sb.AppendLine($"{indent}    }}");
        sb.AppendLine($"{indent}    return result.Value;");
        sb.AppendLine($"{indent}}}");
        sb.AppendLine();

        sb.AppendLine($"{indent}/// <summary>");
        sb.AppendLine($"{indent}/// Attempts to parse a single-character string into a <c>{spec.TypeName}</c> instance.");
        sb.AppendLine($"{indent}/// </summary>");
        sb.AppendLine($"{indent}/// <param name=\"s\">The single-character string representation to parse.</param>");
        sb.AppendLine($"{indent}/// <param name=\"provider\">An optional culture-specific format provider.</param>");
        sb.AppendLine($"{indent}/// <param name=\"result\">When this method returns, contains the parsed <c>{spec.TypeName}</c> instance if parsing succeeded; otherwise, the default value.</param>");
        sb.AppendLine($"{indent}/// <returns><see langword=\"true\"/> if <paramref name=\"s\"/> was parsed successfully; otherwise, <see langword=\"false\"/>.</returns>");
        AppendGeneratedAttributes(sb, indent);
        sb.AppendLine($"{indent}public static bool TryParse(string? s, global::System.IFormatProvider? provider, out {spec.TypeName} result)");
        sb.AppendLine($"{indent}{{");
        sb.AppendLine($"{indent}    if (s is null || s.Length != 1)");
        sb.AppendLine($"{indent}    {{");
        sb.AppendLine($"{indent}        result = default!;");
        sb.AppendLine($"{indent}        return false;");
        sb.AppendLine($"{indent}    }}");
        sb.AppendLine($"{indent}    var res = Create(s[0]);");
        sb.AppendLine($"{indent}    if (res.IsSuccess)");
        sb.AppendLine($"{indent}    {{");
        sb.AppendLine($"{indent}        result = res.Value;");
        sb.AppendLine($"{indent}        return true;");
        sb.AppendLine($"{indent}    }}");
        sb.AppendLine($"{indent}    result = default!;");
        sb.AppendLine($"{indent}    return false;");
        sb.AppendLine($"{indent}}}");
        sb.AppendLine();

        sb.AppendLine($"{indent}/// <summary>");
        sb.AppendLine($"{indent}/// Parses a single-character span into a <c>{spec.TypeName}</c> instance.");
        sb.AppendLine($"{indent}/// </summary>");
        sb.AppendLine($"{indent}/// <param name=\"s\">The single-character span to parse.</param>");
        sb.AppendLine($"{indent}/// <param name=\"provider\">An optional culture-specific format provider.</param>");
        sb.AppendLine($"{indent}/// <returns>A validated <c>{spec.TypeName}</c> instance.</returns>");
        sb.AppendLine($"{indent}/// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> does not contain a single character or violates domain invariants.</exception>");
        AppendGeneratedAttributes(sb, indent);
        sb.AppendLine($"{indent}public static {spec.TypeName} Parse(global::System.ReadOnlySpan<char> s, global::System.IFormatProvider? provider = null)");
        sb.AppendLine($"{indent}{{");
        sb.AppendLine($"{indent}    if (s.Length != 1)");
        sb.AppendLine($"{indent}    {{");
        sb.AppendLine($"{indent}        throw new global::System.FormatException({spanRawFailMsg});");
        sb.AppendLine($"{indent}    }}");
        sb.AppendLine($"{indent}    var result = Create(s[0]);");
        sb.AppendLine($"{indent}    if (result.IsFailure)");
        sb.AppendLine($"{indent}    {{");
        sb.AppendLine($"{indent}        throw new global::System.FormatException({spanDomainFailMsg});");
        sb.AppendLine($"{indent}    }}");
        sb.AppendLine($"{indent}    return result.Value;");
        sb.AppendLine($"{indent}}}");
        sb.AppendLine();

        sb.AppendLine($"{indent}/// <summary>");
        sb.AppendLine($"{indent}/// Attempts to parse a single-character span into a <c>{spec.TypeName}</c> instance.");
        sb.AppendLine($"{indent}/// </summary>");
        sb.AppendLine($"{indent}/// <param name=\"s\">The single-character span to parse.</param>");
        sb.AppendLine($"{indent}/// <param name=\"provider\">An optional culture-specific format provider.</param>");
        sb.AppendLine($"{indent}/// <param name=\"result\">When this method returns, contains the parsed <c>{spec.TypeName}</c> instance if parsing succeeded; otherwise, the default value.</param>");
        sb.AppendLine($"{indent}/// <returns><see langword=\"true\"/> if <paramref name=\"s\"/> was parsed successfully; otherwise, <see langword=\"false\"/>.</returns>");
        AppendGeneratedAttributes(sb, indent);
        sb.AppendLine($"{indent}public static bool TryParse(global::System.ReadOnlySpan<char> s, global::System.IFormatProvider? provider, out {spec.TypeName} result)");
        sb.AppendLine($"{indent}{{");
        sb.AppendLine($"{indent}    if (s.Length != 1)");
        sb.AppendLine($"{indent}    {{");
        sb.AppendLine($"{indent}        result = default!;");
        sb.AppendLine($"{indent}        return false;");
        sb.AppendLine($"{indent}    }}");
        sb.AppendLine($"{indent}    var res = Create(s[0]);");
        sb.AppendLine($"{indent}    if (res.IsSuccess)");
        sb.AppendLine($"{indent}    {{");
        sb.AppendLine($"{indent}        result = res.Value;");
        sb.AppendLine($"{indent}        return true;");
        sb.AppendLine($"{indent}    }}");
        sb.AppendLine($"{indent}    result = default!;");
        sb.AppendLine($"{indent}    return false;");
        sb.AppendLine($"{indent}}}");
    }

    private static string BuildPrimitiveTryParseExpression(VoGenerationSpec spec, string inputExpr)
    {
        const string effectiveProvider = "provider ?? global::System.Globalization.CultureInfo.InvariantCulture";
        var targetType = spec.UnderlyingTypeFullName;

        return spec.PrimitiveKind switch
        {
            UnderlyingPrimitiveKind.Boolean =>
                $"global::System.Boolean.TryParse({inputExpr}, out global::System.Boolean parsedVal)",
            UnderlyingPrimitiveKind.Guid =>
                $"global::System.Guid.TryParse({inputExpr}, out global::System.Guid parsedVal)",
            UnderlyingPrimitiveKind.SByte or
            UnderlyingPrimitiveKind.Byte or
            UnderlyingPrimitiveKind.Int16 or
            UnderlyingPrimitiveKind.UInt16 or
            UnderlyingPrimitiveKind.Int32 or
            UnderlyingPrimitiveKind.UInt32 or
            UnderlyingPrimitiveKind.Int64 or
            UnderlyingPrimitiveKind.UInt64 =>
                $"{targetType}.TryParse({inputExpr}, global::System.Globalization.NumberStyles.Integer, {effectiveProvider}, out {targetType} parsedVal)",
            UnderlyingPrimitiveKind.Decimal =>
                $"global::System.Decimal.TryParse({inputExpr}, global::System.Globalization.NumberStyles.Number, {effectiveProvider}, out global::System.Decimal parsedVal)",
            UnderlyingPrimitiveKind.Single or
            UnderlyingPrimitiveKind.Double =>
                $"{targetType}.TryParse({inputExpr}, global::System.Globalization.NumberStyles.Float | global::System.Globalization.NumberStyles.AllowThousands, {effectiveProvider}, out {targetType} parsedVal)",
            UnderlyingPrimitiveKind.DateOnly or
            UnderlyingPrimitiveKind.TimeOnly or
            UnderlyingPrimitiveKind.DateTime or
            UnderlyingPrimitiveKind.DateTimeOffset =>
                $"{targetType}.TryParse({inputExpr}, {effectiveProvider}, global::System.Globalization.DateTimeStyles.None, out {targetType} parsedVal)",
            _ =>
                $"{targetType}.TryParse({inputExpr}, {effectiveProvider}, out {targetType}{(spec.UnderlyingIsValueType ? string.Empty : "?")} parsedVal)",
        };
    }

    private static void AppendJsonConverter(StringBuilder sb, VoGenerationSpec spec, string typeIndent, string memberIndent)
    {
        string valueAccess = spec.HasValueMember ? $"value.{spec.ValueMemberName}" : "value.ToString()";

        sb.AppendLine();
        sb.AppendLine($"{typeIndent}/// <summary>");
        sb.AppendLine($"{typeIndent}/// Provides NativeAOT-compatible JSON serialization for <c>{spec.TypeName}</c> without dynamic reflection.");
        sb.AppendLine($"{typeIndent}/// </summary>");
        AppendGeneratedAttributes(sb, typeIndent);
        sb.AppendLine($"{typeIndent}{spec.ConverterAccessibility} sealed class {spec.TypeName}JsonConverter : global::System.Text.Json.Serialization.JsonConverter<{spec.TypeName}>");
        sb.AppendLine($"{typeIndent}{{");

        sb.AppendLine($"{memberIndent}/// <summary>");
        sb.AppendLine($"{memberIndent}/// Reads and validates a <c>{spec.TypeName}</c> value from JSON.");
        sb.AppendLine($"{memberIndent}/// </summary>");
        sb.AppendLine($"{memberIndent}/// <param name=\"reader\">The JSON reader positioned at the token to read.</param>");
        sb.AppendLine($"{memberIndent}/// <param name=\"typeToConvert\">The type to convert.</param>");
        sb.AppendLine($"{memberIndent}/// <param name=\"options\">The serializer options in use.</param>");
        sb.AppendLine($"{memberIndent}/// <returns>The deserialized and validated <c>{spec.TypeName}</c> instance.</returns>");
        sb.AppendLine($"{memberIndent}/// <exception cref=\"global::System.Text.Json.JsonException\">The JSON token has an invalid type or violates domain invariants.</exception>");
        sb.AppendLine($"{memberIndent}public override {spec.TypeName} Read(ref global::System.Text.Json.Utf8JsonReader reader, global::System.Type typeToConvert, global::System.Text.Json.JsonSerializerOptions options)");
        sb.AppendLine($"{memberIndent}{{");
        AppendJsonReadRawValue(sb, spec, memberIndent + "    ");
        sb.AppendLine($"{memberIndent}    var result = {spec.TypeName}.Create(rawValue);");
        sb.AppendLine($"{memberIndent}    if (result.IsFailure)");
        sb.AppendLine($"{memberIndent}    {{");
        sb.AppendLine($"{memberIndent}        throw new global::System.Text.Json.JsonException(result.Error.Description);");
        sb.AppendLine($"{memberIndent}    }}");
        sb.AppendLine($"{memberIndent}    return result.Value;");
        sb.AppendLine($"{memberIndent}}}");
        sb.AppendLine();

        sb.AppendLine($"{memberIndent}/// <summary>");
        sb.AppendLine($"{memberIndent}/// Writes a <c>{spec.TypeName}</c> value as its underlying JSON representation.");
        sb.AppendLine($"{memberIndent}/// </summary>");
        sb.AppendLine($"{memberIndent}/// <param name=\"writer\">The JSON writer to write to.</param>");
        sb.AppendLine($"{memberIndent}/// <param name=\"value\">The <c>{spec.TypeName}</c> value to serialize.</param>");
        sb.AppendLine($"{memberIndent}/// <param name=\"options\">The serializer options in use.</param>");
        if (spec.IsValueType && spec.HasIsInitializedProperty)
        {
            sb.AppendLine($"{memberIndent}/// <exception cref=\"global::System.Text.Json.JsonException\"><paramref name=\"value\"/> is an uninitialized <c>default</c> instance.</exception>");
        }
        sb.AppendLine($"{memberIndent}public override void Write(global::System.Text.Json.Utf8JsonWriter writer, {spec.TypeName} value, global::System.Text.Json.JsonSerializerOptions options)");
        sb.AppendLine($"{memberIndent}{{");
        if (!spec.IsValueType)
        {
            sb.AppendLine($"{memberIndent}    if (value is null)");
            sb.AppendLine($"{memberIndent}    {{");
            sb.AppendLine($"{memberIndent}        writer.WriteNullValue();");
            sb.AppendLine($"{memberIndent}        return;");
            sb.AppendLine($"{memberIndent}    }}");
        }
        else if (spec.HasIsInitializedProperty)
        {
            sb.AppendLine($"{memberIndent}    if (!value.IsInitialized)");
            sb.AppendLine($"{memberIndent}    {{");
            sb.AppendLine($"{memberIndent}        throw new global::System.Text.Json.JsonException(\"Cannot serialize an uninitialized {spec.TypeName} value.\");");
            sb.AppendLine($"{memberIndent}    }}");
        }

        AppendJsonWriteRawValue(sb, spec, valueAccess, memberIndent + "    ");
        sb.AppendLine($"{memberIndent}}}");
        sb.AppendLine($"{typeIndent}}}");
    }

    private static void AppendJsonReadRawValue(StringBuilder sb, VoGenerationSpec spec, string indent)
    {
        switch (spec.PrimitiveKind)
        {
            case UnderlyingPrimitiveKind.String:
                sb.AppendLine($"{indent}if (reader.TokenType == global::System.Text.Json.JsonTokenType.Null)");
                sb.AppendLine($"{indent}{{");
                sb.AppendLine($"{indent}    throw new global::System.Text.Json.JsonException(\"Expected a non-null JSON string for {spec.TypeName}.\");");
                sb.AppendLine($"{indent}}}");
                sb.AppendLine($"{indent}if (reader.TokenType != global::System.Text.Json.JsonTokenType.String)");
                sb.AppendLine($"{indent}{{");
                sb.AppendLine($"{indent}    throw new global::System.Text.Json.JsonException(\"Expected a JSON string token for {spec.TypeName}.\");");
                sb.AppendLine($"{indent}}}");
                sb.AppendLine($"{indent}global::System.String? rawValue = reader.GetString();");
                sb.AppendLine($"{indent}if (rawValue is null)");
                sb.AppendLine($"{indent}{{");
                sb.AppendLine($"{indent}    throw new global::System.Text.Json.JsonException(\"Expected a valid string for {spec.TypeName}.\");");
                sb.AppendLine($"{indent}}}");
                break;

            case UnderlyingPrimitiveKind.Boolean:
                sb.AppendLine($"{indent}if (reader.TokenType != global::System.Text.Json.JsonTokenType.True && reader.TokenType != global::System.Text.Json.JsonTokenType.False)");
                sb.AppendLine($"{indent}{{");
                sb.AppendLine($"{indent}    throw new global::System.Text.Json.JsonException(\"Expected a JSON boolean token for {spec.TypeName}.\");");
                sb.AppendLine($"{indent}}}");
                sb.AppendLine($"{indent}global::System.Boolean rawValue = reader.GetBoolean();");
                break;

            case UnderlyingPrimitiveKind.Char:
                sb.AppendLine($"{indent}if (reader.TokenType != global::System.Text.Json.JsonTokenType.String)");
                sb.AppendLine($"{indent}{{");
                sb.AppendLine($"{indent}    throw new global::System.Text.Json.JsonException(\"Expected a single-character JSON string for {spec.TypeName}.\");");
                sb.AppendLine($"{indent}}}");
                sb.AppendLine($"{indent}global::System.String? rawStr = reader.GetString();");
                sb.AppendLine($"{indent}if (rawStr is null || rawStr.Length != 1)");
                sb.AppendLine($"{indent}{{");
                sb.AppendLine($"{indent}    throw new global::System.Text.Json.JsonException(\"Expected a single-character JSON string for {spec.TypeName}.\");");
                sb.AppendLine($"{indent}}}");
                sb.AppendLine($"{indent}global::System.Char rawValue = rawStr[0];");
                break;

            case UnderlyingPrimitiveKind.SByte:
                AppendNumericJsonRead(sb, spec, "TryGetSByte", "global::System.SByte", indent);
                break;
            case UnderlyingPrimitiveKind.Byte:
                AppendNumericJsonRead(sb, spec, "TryGetByte", "global::System.Byte", indent);
                break;
            case UnderlyingPrimitiveKind.Int16:
                AppendNumericJsonRead(sb, spec, "TryGetInt16", "global::System.Int16", indent);
                break;
            case UnderlyingPrimitiveKind.UInt16:
                AppendNumericJsonRead(sb, spec, "TryGetUInt16", "global::System.UInt16", indent);
                break;
            case UnderlyingPrimitiveKind.Int32:
                AppendNumericJsonRead(sb, spec, "TryGetInt32", "global::System.Int32", indent);
                break;
            case UnderlyingPrimitiveKind.UInt32:
                AppendNumericJsonRead(sb, spec, "TryGetUInt32", "global::System.UInt32", indent);
                break;
            case UnderlyingPrimitiveKind.Int64:
                AppendNumericJsonRead(sb, spec, "TryGetInt64", "global::System.Int64", indent);
                break;
            case UnderlyingPrimitiveKind.UInt64:
                AppendNumericJsonRead(sb, spec, "TryGetUInt64", "global::System.UInt64", indent);
                break;
            case UnderlyingPrimitiveKind.Single:
                AppendNumericJsonRead(sb, spec, "TryGetSingle", "global::System.Single", indent);
                break;
            case UnderlyingPrimitiveKind.Double:
                AppendNumericJsonRead(sb, spec, "TryGetDouble", "global::System.Double", indent);
                break;
            case UnderlyingPrimitiveKind.Decimal:
                AppendNumericJsonRead(sb, spec, "TryGetDecimal", "global::System.Decimal", indent);
                break;

            case UnderlyingPrimitiveKind.Guid:
                sb.AppendLine($"{indent}if (reader.TokenType != global::System.Text.Json.JsonTokenType.String || !reader.TryGetGuid(out global::System.Guid rawValue))");
                sb.AppendLine($"{indent}{{");
                sb.AppendLine($"{indent}    throw new global::System.Text.Json.JsonException(\"Expected a valid JSON GUID string for {spec.TypeName}.\");");
                sb.AppendLine($"{indent}}}");
                break;

            case UnderlyingPrimitiveKind.DateTime:
                sb.AppendLine($"{indent}if (reader.TokenType != global::System.Text.Json.JsonTokenType.String || !reader.TryGetDateTime(out global::System.DateTime rawValue))");
                sb.AppendLine($"{indent}{{");
                sb.AppendLine($"{indent}    throw new global::System.Text.Json.JsonException(\"Expected a valid JSON DateTime string for {spec.TypeName}.\");");
                sb.AppendLine($"{indent}}}");
                break;

            case UnderlyingPrimitiveKind.DateTimeOffset:
                sb.AppendLine($"{indent}if (reader.TokenType != global::System.Text.Json.JsonTokenType.String || !reader.TryGetDateTimeOffset(out global::System.DateTimeOffset rawValue))");
                sb.AppendLine($"{indent}{{");
                sb.AppendLine($"{indent}    throw new global::System.Text.Json.JsonException(\"Expected a valid JSON DateTimeOffset string for {spec.TypeName}.\");");
                sb.AppendLine($"{indent}}}");
                break;

            case UnderlyingPrimitiveKind.DateOnly:
                sb.AppendLine($"{indent}if (reader.TokenType != global::System.Text.Json.JsonTokenType.String)");
                sb.AppendLine($"{indent}{{");
                sb.AppendLine($"{indent}    throw new global::System.Text.Json.JsonException(\"Expected a JSON DateOnly string for {spec.TypeName}.\");");
                sb.AppendLine($"{indent}}}");
                sb.AppendLine($"{indent}global::System.String? rawStr = reader.GetString();");
                sb.AppendLine($"{indent}if (rawStr is null || !global::System.DateOnly.TryParse(rawStr, global::System.Globalization.CultureInfo.InvariantCulture, global::System.Globalization.DateTimeStyles.None, out global::System.DateOnly rawValue))");
                sb.AppendLine($"{indent}{{");
                sb.AppendLine($"{indent}    throw new global::System.Text.Json.JsonException(\"Expected a valid ISO-8601 DateOnly string for {spec.TypeName}.\");");
                sb.AppendLine($"{indent}}}");
                break;

            case UnderlyingPrimitiveKind.TimeOnly:
                sb.AppendLine($"{indent}if (reader.TokenType != global::System.Text.Json.JsonTokenType.String)");
                sb.AppendLine($"{indent}{{");
                sb.AppendLine($"{indent}    throw new global::System.Text.Json.JsonException(\"Expected a JSON TimeOnly string for {spec.TypeName}.\");");
                sb.AppendLine($"{indent}}}");
                sb.AppendLine($"{indent}global::System.String? rawStr = reader.GetString();");
                sb.AppendLine($"{indent}if (rawStr is null || !global::System.TimeOnly.TryParse(rawStr, global::System.Globalization.CultureInfo.InvariantCulture, global::System.Globalization.DateTimeStyles.None, out global::System.TimeOnly rawValue))");
                sb.AppendLine($"{indent}{{");
                sb.AppendLine($"{indent}    throw new global::System.Text.Json.JsonException(\"Expected a valid ISO-8601 TimeOnly string for {spec.TypeName}.\");");
                sb.AppendLine($"{indent}}}");
                break;

            default:
                sb.AppendLine($"{indent}if (reader.TokenType != global::System.Text.Json.JsonTokenType.String)");
                sb.AppendLine($"{indent}{{");
                sb.AppendLine($"{indent}    throw new global::System.Text.Json.JsonException(\"Expected a JSON string token for {spec.TypeName}.\");");
                sb.AppendLine($"{indent}}}");
                sb.AppendLine($"{indent}global::System.String? rawStr = reader.GetString();");
                sb.AppendLine($"{indent}if (rawStr is null || !{spec.UnderlyingTypeFullName}.TryParse(rawStr, global::System.Globalization.CultureInfo.InvariantCulture, out {spec.UnderlyingTypeFullName}{(spec.UnderlyingIsValueType ? string.Empty : "?")} rawValue))");
                sb.AppendLine($"{indent}{{");
                sb.AppendLine($"{indent}    throw new global::System.Text.Json.JsonException(\"Expected a valid {spec.UnderlyingTypeFullName} for {spec.TypeName}.\");");
                sb.AppendLine($"{indent}}}");
                break;
        }
    }

    private static void AppendNumericJsonRead(StringBuilder sb, VoGenerationSpec spec, string readerMethod, string csharpType, string indent)
    {
        sb.AppendLine($"{indent}if (reader.TokenType != global::System.Text.Json.JsonTokenType.Number || !reader.{readerMethod}(out {csharpType} rawValue))");
        sb.AppendLine($"{indent}{{");
        sb.AppendLine($"{indent}    throw new global::System.Text.Json.JsonException(\"Expected a valid JSON number for {spec.TypeName}.\");");
        sb.AppendLine($"{indent}}}");
    }

    private static void AppendJsonWriteRawValue(StringBuilder sb, VoGenerationSpec spec, string valueAccess, string indent)
    {
        switch (spec.PrimitiveKind)
        {
            case UnderlyingPrimitiveKind.String:
            case UnderlyingPrimitiveKind.Guid:
            case UnderlyingPrimitiveKind.DateTime:
            case UnderlyingPrimitiveKind.DateTimeOffset:
                sb.AppendLine($"{indent}writer.WriteStringValue({valueAccess});");
                break;

            case UnderlyingPrimitiveKind.Boolean:
                sb.AppendLine($"{indent}writer.WriteBooleanValue({valueAccess});");
                break;

            case UnderlyingPrimitiveKind.Char:
                sb.AppendLine($"{indent}writer.WriteStringValue({valueAccess}.ToString());");
                break;

            case UnderlyingPrimitiveKind.SByte:
            case UnderlyingPrimitiveKind.Byte:
            case UnderlyingPrimitiveKind.Int16:
            case UnderlyingPrimitiveKind.UInt16:
                sb.AppendLine($"{indent}writer.WriteNumberValue((int){valueAccess});");
                break;

            case UnderlyingPrimitiveKind.Int32:
            case UnderlyingPrimitiveKind.UInt32:
            case UnderlyingPrimitiveKind.Int64:
            case UnderlyingPrimitiveKind.UInt64:
            case UnderlyingPrimitiveKind.Single:
            case UnderlyingPrimitiveKind.Double:
            case UnderlyingPrimitiveKind.Decimal:
                sb.AppendLine($"{indent}writer.WriteNumberValue({valueAccess});");
                break;

            case UnderlyingPrimitiveKind.DateOnly:
            case UnderlyingPrimitiveKind.TimeOnly:
                sb.AppendLine($"{indent}writer.WriteStringValue({valueAccess}.ToString(\"O\", global::System.Globalization.CultureInfo.InvariantCulture));");
                break;

            default:
                if (spec.UnderlyingImplementsFormattable)
                {
                    sb.AppendLine($"{indent}writer.WriteStringValue(((global::System.IFormattable){valueAccess}).ToString(null, global::System.Globalization.CultureInfo.InvariantCulture));");
                }
                else if (spec.UnderlyingIsValueType)
                {
                    sb.AppendLine($"{indent}writer.WriteStringValue({valueAccess}.ToString());");
                }
                else
                {
                    sb.AppendLine($"{indent}writer.WriteStringValue({valueAccess}?.ToString());");
                }

                break;
        }
    }

    private static void AppendDapperTypeHandler(StringBuilder sb, VoGenerationSpec spec, string typeIndent, string memberIndent)
    {
        string valueAccess = spec.HasValueMember ? $"value.{spec.ValueMemberName}" : "value.ToString()";
        string dapperValueParamType = spec.IsValueType ? spec.TypeName : $"{spec.TypeName}?";

        sb.AppendLine();
        sb.AppendLine($"{typeIndent}/// <summary>");
        sb.AppendLine($"{typeIndent}/// Provides Dapper parameter binding and column parsing for <c>{spec.TypeName}</c>.");
        sb.AppendLine($"{typeIndent}/// </summary>");
        AppendGeneratedAttributes(sb, typeIndent);
        sb.AppendLine($"{typeIndent}{spec.ConverterAccessibility} sealed class {spec.TypeName}DapperTypeHandler : global::Dapper.SqlMapper.TypeHandler<{spec.TypeName}>");
        sb.AppendLine($"{typeIndent}{{");
        sb.AppendLine($"{memberIndent}/// <summary>");
        sb.AppendLine($"{memberIndent}/// Assigns the underlying scalar value of a <c>{spec.TypeName}</c> instance to a database parameter.");
        sb.AppendLine($"{memberIndent}/// </summary>");
        sb.AppendLine($"{memberIndent}/// <param name=\"parameter\">The target database parameter.</param>");
        sb.AppendLine($"{memberIndent}/// <param name=\"value\">The <c>{spec.TypeName}</c> value to persist.</param>");
        if (spec.IsValueType && spec.HasIsInitializedProperty)
        {
            sb.AppendLine($"{memberIndent}/// <exception cref=\"global::System.InvalidOperationException\"><paramref name=\"value\"/> is an uninitialized <c>default</c> instance.</exception>");
        }
        sb.AppendLine($"{memberIndent}public override void SetValue(global::System.Data.IDbDataParameter parameter, {dapperValueParamType} value)");
        sb.AppendLine($"{memberIndent}{{");
        if (!spec.IsValueType)
        {
            sb.AppendLine($"{memberIndent}    if (value is null)");
            sb.AppendLine($"{memberIndent}    {{");
            sb.AppendLine($"{memberIndent}        parameter.Value = global::System.DBNull.Value;");
            sb.AppendLine($"{memberIndent}        return;");
            sb.AppendLine($"{memberIndent}    }}");
        }
        else if (spec.HasIsInitializedProperty)
        {
            sb.AppendLine($"{memberIndent}    if (!value.IsInitialized)");
            sb.AppendLine($"{memberIndent}    {{");
            sb.AppendLine($"{memberIndent}        throw new global::System.InvalidOperationException(\"Cannot persist an uninitialized '{spec.TypeName}' struct Value Object.\");");
            sb.AppendLine($"{memberIndent}    }}");
        }

        sb.AppendLine($"{memberIndent}    parameter.Value = {valueAccess};");
        sb.AppendLine($"{memberIndent}}}");
        sb.AppendLine();
        sb.AppendLine($"{memberIndent}/// <summary>");
        sb.AppendLine($"{memberIndent}/// Parses a database scalar value into a validated <c>{spec.TypeName}</c> instance.");
        sb.AppendLine($"{memberIndent}/// </summary>");
        sb.AppendLine($"{memberIndent}/// <param name=\"value\">The raw database value to convert.</param>");
        sb.AppendLine($"{memberIndent}/// <returns>A validated <c>{spec.TypeName}</c> instance.</returns>");
        sb.AppendLine($"{memberIndent}/// <exception cref=\"global::System.FormatException\"><paramref name=\"value\"/> does not match the expected scalar type or violates domain invariants.</exception>");
        sb.AppendLine($"{memberIndent}public override {spec.TypeName} Parse(object value)");
        sb.AppendLine($"{memberIndent}{{");
        sb.AppendLine($"{memberIndent}    if (value is {spec.UnderlyingTypeFullName} raw)");
        sb.AppendLine($"{memberIndent}    {{");
        sb.AppendLine($"{memberIndent}        var res = {spec.TypeName}.Create(raw);");
        sb.AppendLine($"{memberIndent}        if (res.IsSuccess) return res.Value;");
        sb.AppendLine($"{memberIndent}        throw new global::System.FormatException(res.Error.Description);");
        sb.AppendLine($"{memberIndent}    }}");
        sb.AppendLine($"{memberIndent}    throw new global::System.FormatException(\"Expected {spec.UnderlyingTypeFullName} for {spec.TypeName}.\");");
        sb.AppendLine($"{memberIndent}}}");
        sb.AppendLine($"{typeIndent}}}");
    }

    private static void AppendEfCoreValueConverter(StringBuilder sb, VoGenerationSpec spec, string typeIndent, string memberIndent)
    {
        string toProviderExpr = spec.HasValueMember ? $"v.{spec.ValueMemberName}" : "v.ToString()";

        sb.AppendLine();
        sb.AppendLine($"{typeIndent}/// <summary>");
        sb.AppendLine($"{typeIndent}/// Provides an Entity Framework Core value converter for <c>{spec.TypeName}</c>.");
        sb.AppendLine($"{typeIndent}/// </summary>");
        AppendGeneratedAttributes(sb, typeIndent);
        sb.AppendLine($"{typeIndent}{spec.ConverterAccessibility} sealed class {spec.TypeName}ValueConverter : global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<{spec.TypeName}, {spec.UnderlyingTypeFullName}>");
        sb.AppendLine($"{typeIndent}{{");
        sb.AppendLine($"{memberIndent}/// <summary>");
        sb.AppendLine($"{memberIndent}/// Initializes a new instance of the <c>{spec.TypeName}ValueConverter</c> class.");
        sb.AppendLine($"{memberIndent}/// </summary>");
        sb.AppendLine($"{memberIndent}public {spec.TypeName}ValueConverter()");
        sb.AppendLine($"{memberIndent}    : base(");
        sb.AppendLine($"{memberIndent}        v => ConvertModelToProvider(v),");
        sb.AppendLine($"{memberIndent}        v => ConvertModelFromProvider(v))");
        sb.AppendLine($"{memberIndent}{{");
        sb.AppendLine($"{memberIndent}}}");
        sb.AppendLine();
        sb.AppendLine($"{memberIndent}private static {spec.UnderlyingTypeFullName} ConvertModelToProvider({spec.TypeName} v)");
        sb.AppendLine($"{memberIndent}{{");
        if (spec.IsValueType && spec.HasIsInitializedProperty)
        {
            sb.AppendLine($"{memberIndent}    if (!v.IsInitialized)");
            sb.AppendLine($"{memberIndent}    {{");
            sb.AppendLine($"{memberIndent}        throw new global::System.InvalidOperationException(\"Cannot persist an uninitialized '{spec.TypeName}' struct Value Object.\");");
            sb.AppendLine($"{memberIndent}    }}");
        }

        sb.AppendLine($"{memberIndent}    return {toProviderExpr};");
        sb.AppendLine($"{memberIndent}}}");
        sb.AppendLine();
        sb.AppendLine($"{memberIndent}private static {spec.TypeName} ConvertModelFromProvider({spec.UnderlyingTypeFullName} value)");
        sb.AppendLine($"{memberIndent}{{");
        sb.AppendLine($"{memberIndent}    var result = {spec.TypeName}.Create(value);");
        sb.AppendLine($"{memberIndent}    if (result.IsFailure)");
        sb.AppendLine($"{memberIndent}    {{");
        sb.AppendLine($"{memberIndent}        throw new global::System.FormatException(result.Error.Description);");
        sb.AppendLine($"{memberIndent}    }}");
        sb.AppendLine($"{memberIndent}    return result.Value;");
        sb.AppendLine($"{memberIndent}}}");
        sb.AppendLine($"{typeIndent}}}");
    }

    private static void AppendGeneratedAttributes(StringBuilder sb, string indent)
    {
        sb.AppendLine($"{indent}[global::System.CodeDom.Compiler.GeneratedCodeAttribute(\"{GeneratorName}\", \"{GeneratorVersion}\")]");
        sb.AppendLine($"{indent}[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute]");
    }

    private static string GetIndent(int level) => level switch
    {
        0 => string.Empty,
        1 => "    ",
        2 => "        ",
        3 => "            ",
        4 => "                ",
        _ => new string(' ', level * 4),
    };

    private enum UnderlyingPrimitiveKind
    {
        String,
        Boolean,
        Char,
        SByte,
        Byte,
        Int16,
        UInt16,
        Int32,
        UInt32,
        Int64,
        UInt64,
        Single,
        Double,
        Decimal,
        Guid,
        DateOnly,
        TimeOnly,
        DateTime,
        DateTimeOffset,
        Other,
    }

    private readonly struct AssemblyCapabilities : IEquatable<AssemblyCapabilities>
    {
        public AssemblyCapabilities(bool hasJson, bool hasEfCore, bool hasDapper)
        {
            HasJson = hasJson;
            HasEfCore = hasEfCore;
            HasDapper = hasDapper;
        }

        public bool HasJson { get; }

        public bool HasEfCore { get; }

        public bool HasDapper { get; }

        public bool Equals(AssemblyCapabilities other) =>
            HasJson == other.HasJson &&
            HasEfCore == other.HasEfCore &&
            HasDapper == other.HasDapper;

        public override bool Equals(object? obj) =>
            obj is AssemblyCapabilities other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = (hash * 31) + (HasJson ? 1 : 0);
                hash = (hash * 31) + (HasEfCore ? 1 : 0);
                hash = (hash * 31) + (HasDapper ? 1 : 0);
                return hash;
            }
        }
    }

    private readonly struct ContainingTypeSpec : IEquatable<ContainingTypeSpec>
    {
        public ContainingTypeSpec(string name, string declarationHeader)
        {
            Name = name;
            DeclarationHeader = declarationHeader;
        }

        public string Name { get; }

        public string DeclarationHeader { get; }

        public bool Equals(ContainingTypeSpec other) =>
            string.Equals(Name, other.Name, StringComparison.Ordinal) &&
            string.Equals(DeclarationHeader, other.DeclarationHeader, StringComparison.Ordinal);

        public override bool Equals(object? obj) =>
            obj is ContainingTypeSpec other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = (hash * 31) + StringComparer.Ordinal.GetHashCode(Name);
                hash = (hash * 31) + StringComparer.Ordinal.GetHashCode(DeclarationHeader);
                return hash;
            }
        }
    }

    private readonly struct EquatableArray<T> : IEquatable<EquatableArray<T>>
        where T : IEquatable<T>
    {
        public static readonly EquatableArray<T> Empty = new(Array.Empty<T>());

        private readonly T[]? _items;

        public EquatableArray(T[] items)
        {
            _items = items;
        }

        public int Length => _items?.Length ?? 0;

        public T this[int index] => _items![index];

        public bool Equals(EquatableArray<T> other)
        {
            var left = _items ?? Array.Empty<T>();
            var right = other._items ?? Array.Empty<T>();
            if (ReferenceEquals(left, right))
            {
                return true;
            }

            if (left.Length != right.Length)
            {
                return false;
            }

            for (int i = 0; i < left.Length; i++)
            {
                if (!left[i].Equals(right[i]))
                {
                    return false;
                }
            }

            return true;
        }

        public override bool Equals(object? obj) =>
            obj is EquatableArray<T> other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                var items = _items;
                if (items is null || items.Length == 0)
                {
                    return 0;
                }

                int hash = 17;
                for (int i = 0; i < items.Length; i++)
                {
                    hash = (hash * 31) + items[i].GetHashCode();
                }

                return hash;
            }
        }
    }

    private sealed class VoGenerationSpec : IEquatable<VoGenerationSpec>
    {
        public VoGenerationSpec(
            string hintName,
            string namespaceName,
            EquatableArray<ContainingTypeSpec> containingTypes,
            string typeDeclarationKeywords,
            string typeName,
            string converterAccessibility,
            bool isValueType,
            string underlyingTypeFullName,
            bool underlyingIsValueType,
            UnderlyingPrimitiveKind primitiveKind,
            bool underlyingImplementsFormattable,
            bool underlyingHasSpanTryParse,
            bool hasValueMember,
            string valueMemberName,
            bool hasIsInitializedProperty,
            bool hasSpanCreate,
            bool isSensitive,
            bool generateConversionOperators,
            bool generatePersistenceHooks,
            bool hasUserJsonConverterAttribute)
        {
            HintName = hintName;
            NamespaceName = namespaceName;
            ContainingTypes = containingTypes;
            TypeDeclarationKeywords = typeDeclarationKeywords;
            TypeName = typeName;
            ConverterAccessibility = converterAccessibility;
            IsValueType = isValueType;
            UnderlyingTypeFullName = underlyingTypeFullName;
            UnderlyingIsValueType = underlyingIsValueType;
            PrimitiveKind = primitiveKind;
            UnderlyingImplementsFormattable = underlyingImplementsFormattable;
            UnderlyingHasSpanTryParse = underlyingHasSpanTryParse;
            HasValueMember = hasValueMember;
            ValueMemberName = valueMemberName;
            HasIsInitializedProperty = hasIsInitializedProperty;
            HasSpanCreate = hasSpanCreate;
            IsSensitive = isSensitive;
            GenerateConversionOperators = generateConversionOperators;
            GeneratePersistenceHooks = generatePersistenceHooks;
            HasUserJsonConverterAttribute = hasUserJsonConverterAttribute;
        }

        public string HintName { get; }

        public string NamespaceName { get; }

        public EquatableArray<ContainingTypeSpec> ContainingTypes { get; }

        public string TypeDeclarationKeywords { get; }

        public string TypeName { get; }

        public string ConverterAccessibility { get; }

        public bool IsValueType { get; }

        public string UnderlyingTypeFullName { get; }

        public bool UnderlyingIsValueType { get; }

        public UnderlyingPrimitiveKind PrimitiveKind { get; }

        public bool UnderlyingImplementsFormattable { get; }

        public bool UnderlyingHasSpanTryParse { get; }

        public bool HasValueMember { get; }

        public string ValueMemberName { get; }

        public bool HasIsInitializedProperty { get; }

        public bool HasSpanCreate { get; }

        public bool IsSensitive { get; }

        public bool GenerateConversionOperators { get; }

        public bool GeneratePersistenceHooks { get; }

        public bool HasUserJsonConverterAttribute { get; }

        public bool Equals(VoGenerationSpec? other)
        {
            if (other is null)
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return string.Equals(HintName, other.HintName, StringComparison.Ordinal) &&
                   string.Equals(NamespaceName, other.NamespaceName, StringComparison.Ordinal) &&
                   ContainingTypes.Equals(other.ContainingTypes) &&
                   string.Equals(TypeDeclarationKeywords, other.TypeDeclarationKeywords, StringComparison.Ordinal) &&
                   string.Equals(TypeName, other.TypeName, StringComparison.Ordinal) &&
                   string.Equals(ConverterAccessibility, other.ConverterAccessibility, StringComparison.Ordinal) &&
                   IsValueType == other.IsValueType &&
                   string.Equals(UnderlyingTypeFullName, other.UnderlyingTypeFullName, StringComparison.Ordinal) &&
                   UnderlyingIsValueType == other.UnderlyingIsValueType &&
                   PrimitiveKind == other.PrimitiveKind &&
                   UnderlyingImplementsFormattable == other.UnderlyingImplementsFormattable &&
                   UnderlyingHasSpanTryParse == other.UnderlyingHasSpanTryParse &&
                   HasValueMember == other.HasValueMember &&
                   string.Equals(ValueMemberName, other.ValueMemberName, StringComparison.Ordinal) &&
                   HasIsInitializedProperty == other.HasIsInitializedProperty &&
                   HasSpanCreate == other.HasSpanCreate &&
                   IsSensitive == other.IsSensitive &&
                   GenerateConversionOperators == other.GenerateConversionOperators &&
                   GeneratePersistenceHooks == other.GeneratePersistenceHooks &&
                   HasUserJsonConverterAttribute == other.HasUserJsonConverterAttribute;
        }

        public override bool Equals(object? obj) =>
            obj is VoGenerationSpec other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = (hash * 31) + StringComparer.Ordinal.GetHashCode(HintName);
                hash = (hash * 31) + StringComparer.Ordinal.GetHashCode(NamespaceName);
                hash = (hash * 31) + ContainingTypes.GetHashCode();
                hash = (hash * 31) + StringComparer.Ordinal.GetHashCode(TypeDeclarationKeywords);
                hash = (hash * 31) + StringComparer.Ordinal.GetHashCode(TypeName);
                hash = (hash * 31) + StringComparer.Ordinal.GetHashCode(ConverterAccessibility);
                hash = (hash * 31) + (IsValueType ? 1 : 0);
                hash = (hash * 31) + StringComparer.Ordinal.GetHashCode(UnderlyingTypeFullName);
                hash = (hash * 31) + (UnderlyingIsValueType ? 1 : 0);
                hash = (hash * 31) + (int)PrimitiveKind;
                hash = (hash * 31) + (UnderlyingImplementsFormattable ? 1 : 0);
                hash = (hash * 31) + (UnderlyingHasSpanTryParse ? 1 : 0);
                hash = (hash * 31) + (HasValueMember ? 1 : 0);
                hash = (hash * 31) + StringComparer.Ordinal.GetHashCode(ValueMemberName);
                hash = (hash * 31) + (HasIsInitializedProperty ? 1 : 0);
                hash = (hash * 31) + (HasSpanCreate ? 1 : 0);
                hash = (hash * 31) + (IsSensitive ? 1 : 0);
                hash = (hash * 31) + (GenerateConversionOperators ? 1 : 0);
                hash = (hash * 31) + (GeneratePersistenceHooks ? 1 : 0);
                hash = (hash * 31) + (HasUserJsonConverterAttribute ? 1 : 0);
                return hash;
            }
        }
    }
}
