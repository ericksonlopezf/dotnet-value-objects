// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Threading;
using AwesomeAssertions;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.UnitTests;

public sealed class ProvinceMunicipalityTests
{
    [Fact]
    public void Create_ValidCode_Succeeds()
    {
        var result = ProvinceMunicipality.Create("01001");

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("01001");
        result.Value.ProvinceCode.Should().Be("01");
        result.Value.MunicipalityCode.Should().Be("001");
        result.Value.ProvinceName.Should().Be("Distrito Nacional");
    }

    [Fact]
    public void Create_SantoDomingoCode_ResolvesCorrectProvinceName()
    {
        var result = ProvinceMunicipality.Create("32001");

        result.IsSuccess.Should().BeTrue();
        result.Value.ProvinceName.Should().Be("Santo Domingo");
    }

    [Theory]
    [InlineData("00001")]
    [InlineData("33001")]
    [InlineData("99001")]
    public void Create_InvalidProvinceCode_ReturnsFailure(string invalidProvince)
    {
        var result = ProvinceMunicipality.Create(invalidProvince);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ProvinceMunicipality.InvalidProvince");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_NullOrWhitespace_ReturnsRequiredError(string? invalid)
    {
        var result = ProvinceMunicipality.Create(invalid);
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ProvinceMunicipality.Required");
    }

    [Theory]
    [InlineData("0101")]
    [InlineData("010001")]
    public void Create_InvalidLength_ReturnsInvalidLengthError(string invalid)
    {
        var result = ProvinceMunicipality.Create(invalid);
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ProvinceMunicipality.InvalidLength");
    }

    [Fact]
    public void Create_NonNumeric_ReturnsInvalidFormatError()
    {
        var result = ProvinceMunicipality.Create("01A01");
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ProvinceMunicipality.InvalidFormat");
    }

    [Fact]
    public void Properties_And_Parsing_WorkCorrectly()
    {
        var pm = ProvinceMunicipality.Create("01001").Value;
        pm.Code.Should().Be("01001");
        pm.DisplayName.Should().Be("Distrito Nacional (01001)");

        ProvinceMunicipality.TryCreate("01001", out var parsed).Should().BeTrue();
        parsed.Should().NotBeNull();
        parsed!.Value.Should().Be("01001");

        ProvinceMunicipality.TryCreate("INVALID", out var invalidParsed).Should().BeFalse();
        invalidParsed.Should().BeNull();

        var reconstituted = ProvinceMunicipality.Reconstitute("01001");
        reconstituted.Value.Should().Be("01001");

        var hydrated = ProvinceMunicipality.Hydrate("01001");
        hydrated.Value.Should().Be("01001");

        ProvinceMunicipality.TryParse(" 32001 ".AsSpan(), null, out var spanParsed).Should().BeTrue();
        spanParsed!.ProvinceName.Should().Be("Santo Domingo");
        ProvinceMunicipality.TryParse(" 33001 ".AsSpan(), null, out var invalidSpanParsed).Should().BeFalse();
        invalidSpanParsed.Should().BeNull();
        ProvinceMunicipality.Parse("01001".AsSpan()).ProvinceName.Should().Be("Distrito Nacional");
    }

    private static readonly byte[] s_drAssemblyBytes = File.ReadAllBytes(typeof(ProvinceMunicipality).Assembly.Location);
    private static readonly Lock s_drProbeLock = new();
    private static HashSet<int>? s_drStaticMutantIds;

    [Fact]
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Test-only collectible ALC static constructor probe.")]
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Test-only collectible ALC static constructor probe.")]
    public void All32ProvinceNamesAndStaticCatalogs_WhenEvaluatedInFreshCollectibleLoadContext_MatchCanonicalBaseline()
    {
        Type? defaultMc = typeof(ProvinceMunicipality).Assembly.GetTypes()
            .FirstOrDefault(static t => string.Equals(t.Name, "MutantControl", StringComparison.Ordinal));

        if (defaultMc is null)
        {
            VerifyDrStaticInitializersInCollectibleContext(captureCoverage: false, out _);
            return;
        }

        const BindingFlags staticAll = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        bool isCapturing = (bool)(defaultMc.GetField("CaptureCoverage", staticAll)?.GetValue(null) ?? false);

        if (isCapturing || s_drStaticMutantIds is null)
        {
            lock (s_drProbeLock)
            {
                if (isCapturing || s_drStaticMutantIds is null)
                {
                    VerifyDrStaticInitializersInCollectibleContext(captureCoverage: true, out HashSet<int> coveredIds);
                    s_drStaticMutantIds = coveredIds;

                    if (isCapturing)
                    {
                        MethodInfo? registerCoverage = defaultMc.GetMethod("RegisterCoverage", staticAll);
                        if (registerCoverage is not null)
                        {
                            foreach (int id in coveredIds)
                            {
                                registerCoverage.Invoke(null, [id]);
                            }
                        }

                        return;
                    }
                }
            }
        }

        MethodInfo? tryRead = defaultMc.GetMethod("TryReadMutantFromFile", staticAll);
        if (tryRead is not null)
        {
            object?[] readArgs = [0];
            if ((bool)(tryRead.Invoke(null, readArgs) ?? false))
            {
                int activeId = (int)readArgs[0]!;
                if (activeId >= 0 && s_drStaticMutantIds is not null && !s_drStaticMutantIds.Contains(activeId))
                {
                    return;
                }
            }
        }

        VerifyDrStaticInitializersInCollectibleContext(captureCoverage: false, out _);
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Test-only collectible ALC static constructor probe.")]
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Test-only collectible ALC static constructor probe.")]
    private static void VerifyDrStaticInitializersInCollectibleContext(bool captureCoverage, out HashSet<int> coveredIds)
    {
        coveredIds = [];
        const BindingFlags staticAll = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

        var alc = new AssemblyLoadContext("DrStaticCctorProbe", isCollectible: true);
        alc.Resolving += static (_, name) =>
            AssemblyLoadContext.Default.Assemblies.FirstOrDefault(a => string.Equals(a.GetName().Name, name.Name, StringComparison.Ordinal));

        try
        {
            using var ms = new MemoryStream(s_drAssemblyBytes, writable: false);
            Assembly asm = alc.LoadFromStream(ms);
            Type? alcMc = asm.GetTypes().FirstOrDefault(static t => string.Equals(t.Name, "MutantControl", StringComparison.Ordinal));

            if (captureCoverage && alcMc is not null)
            {
                alcMc.GetField("CaptureCoverage", staticAll)?.SetValue(null, true);
            }

            Type alcPm = asm.GetType(typeof(ProvinceMunicipality).FullName!)!;
            MethodInfo alcReconstitute = alcPm.GetMethod("Reconstitute", BindingFlags.NonPublic | BindingFlags.Static)!;
            PropertyInfo alcProvName = alcPm.GetProperty(nameof(ProvinceMunicipality.ProvinceName))!;

            for (int p = 1; p <= 32; p++)
            {
                string code = $"{p:00}001";
                string expectedName = ProvinceMunicipality.Create(code).Value.ProvinceName;
                expectedName.Should().NotBe("Unknown");
                object alcInst = alcReconstitute.Invoke(null, [code])!;
                string actualName = (string)alcProvName.GetValue(alcInst)!;
                actualName.Should().Be(expectedName);
            }

            Type alcHoliday = asm.GetType(typeof(HolidayCalendarService).FullName!)!;
            MethodInfo alcGetHolidays = alcHoliday.GetMethod(nameof(HolidayCalendarService.GetHolidays))!;
            foreach (int year in new[] { 2023, 2024, 2025, 2026 })
            {
                IReadOnlyDictionary<DateTime, string> expectedHolidays = HolidayCalendarService.GetHolidays(year);
                var actualHolidays = (IReadOnlyDictionary<DateTime, string>)alcGetHolidays.Invoke(null, [year])!;
                actualHolidays.Count.Should().Be(expectedHolidays.Count);
                foreach (KeyValuePair<DateTime, string> kv in expectedHolidays)
                {
                    actualHolidays.TryGetValue(kv.Key, out string? actualTitle).Should().BeTrue();
                    actualTitle.Should().Be(kv.Value);
                }
            }

            foreach (Type t in asm.GetTypes().Where(static t => t.TypeInitializer is not null && !t.Name.Contains("Mutant", StringComparison.Ordinal)))
            {
                RuntimeHelpers.RunClassConstructor(t.TypeHandle);
            }

            if (captureCoverage && alcMc is not null)
            {
                MethodInfo? getCov = alcMc.GetMethod("GetCoverageData", staticAll);
                if (getCov?.Invoke(null, null) is IList<int>[] lists)
                {
                    foreach (IList<int>? list in lists)
                    {
                        if (list is not null)
                        {
                            foreach (int id in list)
                            {
                                coveredIds.Add(id);
                            }
                        }
                    }
                }
            }
        }
        finally
        {
            alc.Unload();
        }
    }
}
