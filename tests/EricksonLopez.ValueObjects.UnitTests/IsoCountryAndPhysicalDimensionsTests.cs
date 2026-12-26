// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using AwesomeAssertions;
using EricksonLopez.ValueObjects;
using Xunit;

namespace EricksonLopez.ValueObjects.UnitTests;

public sealed class IsoCountryAndPhysicalDimensionsTests
{
    [Theory]
    [InlineData("DO", "DO", "DOM", "214")]
    [InlineData("dom", "DO", "DOM", "214")]
    [InlineData("214", "DO", "DOM", "214")]
    [InlineData("República Dominicana", "DO", "DOM", "214")]
    [InlineData("US", "US", "USA", "840")]
    [InlineData("840", "US", "USA", "840")]
    [InlineData("ES", "ES", "ESP", "724")]
    [InlineData("PR", "PR", "PRI", "630")]
    public void CountryCode_Create_NormalizesIsoAndDgii609Codes(
        string raw,
        string expectedAlpha2,
        string expectedAlpha3,
        string expectedDgii)
    {
        var result = CountryCode.Create(raw);
        result.IsSuccess.Should().BeTrue();
        result.Value.IsInitialized.Should().BeTrue();
        result.Value.Alpha2.Should().Be(expectedAlpha2);
        result.Value.Alpha3.Should().Be(expectedAlpha3);
        result.Value.DgiiCode.Should().Be(expectedDgii);

        var iso = result.Value.ToIsoCountry();
        iso.Should().NotBeNull();
        iso!.DgiiCode.Should().Be(expectedDgii);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("999")]
    [InlineData("ZZZ")]
    [InlineData("1")]
    public void CountryCode_Create_InvalidValues_ReturnsFailure(string? raw)
    {
        CountryCode.Create(raw).IsFailure.Should().BeTrue();
    }

    [Fact]
    public void IsoCountry_Catalog_ContainsDominicanRepublicAndMajorPartners()
    {
        IsoCountry.All.Count.Should().BeGreaterThanOrEqualTo(55);
        IsoCountry.DominicanRepublic.CurrencyCode.Should().Be("DOP");
        IsoCountry.DominicanRepublic.DgiiCode.Should().Be("214");
        IsoCountry.FromCode("170").Value.Alpha2.Should().Be("CO");
        (CountryCode.CO < CountryCode.DO).Should().BeTrue();
        (CountryCode.US > CountryCode.DO).Should().BeTrue();
    }

    [Fact]
    public void IsoCountry_SpanAlternateLookups_CoverAllBranches()
    {
        IsoCountry.FromCodeSpan(ReadOnlySpan<char>.Empty).Error.Code.Should().Be("IsoCountry.Required");
        IsoCountry.FromCodeSpan("   ".AsSpan()).Error.Code.Should().Be("IsoCountry.Required");
        IsoCountry.FromCodeSpan(new string('A', 129).AsSpan()).Error.Code.Should().Be("IsoCountry.TooLong");
        IsoCountry.FromCodeSpan(" do ".AsSpan()).Value.Should().BeSameAs(IsoCountry.DominicanRepublic);
        IsoCountry.FromCodeSpan(" dom ".AsSpan()).Value.Should().BeSameAs(IsoCountry.DominicanRepublic);
        IsoCountry.FromCodeSpan(" 214 ".AsSpan()).Value.Should().BeSameAs(IsoCountry.DominicanRepublic);
        IsoCountry.FromCodeSpan(" 4 ".AsSpan()).Value.Alpha2.Should().Be("AF");
        IsoCountry.FromCodeSpan(" 32 ".AsSpan()).Value.Alpha2.Should().Be("AR");
        IsoCountry.FromCodeSpan(" Dominican Republic ".AsSpan()).Value.Should().BeSameAs(IsoCountry.DominicanRepublic);
        IsoCountry.FromCodeSpan("NoSuchCountry".AsSpan()).Error.Code.Should().Be("IsoCountry.NotFound");

        IsoCountry.TryGetByAlpha3Span("   ".AsSpan(), out var emptyA3).Should().BeFalse();
        emptyA3.Should().BeNull();
        IsoCountry.TryGetByAlpha3Span(" usa ".AsSpan(), out var usaA3).Should().BeTrue();
        usaA3.Should().BeSameAs(IsoCountry.UnitedStates);

        IsoCountry.TryGetByDgiiCodeSpan("   ".AsSpan(), out var emptyDgii).Should().BeFalse();
        emptyDgii.Should().BeNull();
        IsoCountry.TryGetByDgiiCodeSpan("0".AsSpan(), out _).Should().BeFalse();
        IsoCountry.TryGetByDgiiCodeSpan("01".AsSpan(), out _).Should().BeFalse();
        IsoCountry.TryGetByDgiiCodeSpan("4".AsSpan(), out var afgDgii).Should().BeTrue();
        afgDgii!.Alpha2.Should().Be("AF");
        IsoCountry.TryGetByDgiiCodeSpan("214".AsSpan(), out var domDgii).Should().BeTrue();
        domDgii.Should().BeSameAs(IsoCountry.DominicanRepublic);

        IsoCountry.TryGetByNameSpan("   ".AsSpan(), out var emptyName).Should().BeFalse();
        emptyName.Should().BeNull();
        IsoCountry.TryGetByNameSpan(" Republica Dominicana ".AsSpan(), out var domName).Should().BeTrue();
        domName.Should().BeSameAs(IsoCountry.DominicanRepublic);

        Country.CreateNormalized(" do ".AsSpan()).Value.Value.Should().Be("DO");
        Country.CreateNormalized(" zz ".AsSpan()).Value.Value.Should().Be("ZZ");
        Country.CreateNormalized(" dom ".AsSpan()).Value.Value.Should().Be("DO");
        Country.CreateNormalized(" 214 ".AsSpan()).Value.Value.Should().Be("DO");
        Country.CreateNormalized(" Dominican Republic ".AsSpan()).Value.Value.Should().Be("DO");
        Country.CreateNormalized("UnknownAlias".AsSpan()).IsFailure.Should().BeTrue();

        CountryCode.Create(" dom ".AsSpan()).Value.Should().Be(CountryCode.DO);
        CountryCode.Create(" 214 ".AsSpan()).Value.Should().Be(CountryCode.DO);
        CountryCode.Create(" Dominican Republic ".AsSpan()).Value.Should().Be(CountryCode.DO);
        CountryCode.Create("UnknownAlias".AsSpan()).IsFailure.Should().BeTrue();
    }

    [Fact]
    public void MassWeight_Conversions_Arithmetic_And_Comparison_WorkAccurately()
    {
        var twoKg = MassWeight.FromKilograms(2m).Value;
        var fiveHundredGrams = MassWeight.FromGrams(500m).Value;

        (twoKg > fiveHundredGrams).Should().BeTrue();
        (fiveHundredGrams < twoKg).Should().BeTrue();

        var sum = twoKg.Add(fiveHundredGrams);
        sum.IsSuccess.Should().BeTrue();
        sum.Value.Value.Should().Be(2.5m);
        sum.Value.Unit.Should().Be(WeightUnit.Kilogram);

        var parsedLb = MassWeight.Parse("10 lb", CultureInfo.InvariantCulture);
        parsedLb.Unit.Should().Be(WeightUnit.Pound);
        parsedLb.ToKilograms().Should().BeApproximately(4.535924m, 0.00001m);

        MassWeight.Create(-1m, WeightUnit.Kilogram).IsFailure.Should().BeTrue();
    }

    [Fact]
    public void PhysicalDimensions_VolumetricAndChargeableWeight_CalculatesAccurately()
    {
        var lightWeight = MassWeight.FromKilograms(3m).Value;
        var boxResult = PhysicalDimensions.Create(50m, 40m, 30m, DimensionUnit.Centimeter, lightWeight);

        boxResult.IsSuccess.Should().BeTrue();
        var box = boxResult.Value;
        box.VolumeCm3.Should().Be(60_000m);
        box.VolumeM3.Should().Be(0.06m);

        // 60,000 cm3 / 5000 = 12 kg volumetric > 3 kg gross
        var volumetric = box.CalculateVolumetricWeight(5000m);
        volumetric.IsSuccess.Should().BeTrue();
        volumetric.Value.ToKilograms().Should().Be(12m);

        var chargeable = box.CalculateChargeableWeight(5000m);
        chargeable.IsSuccess.Should().BeTrue();
        chargeable.Value.ToKilograms().Should().Be(12m);

        var inMeters = box.ConvertTo(DimensionUnit.Meter);
        inMeters.Length.Should().Be(0.5m);
        inMeters.Width.Should().Be(0.4m);
        inMeters.Height.Should().Be(0.3m);
        inMeters.VolumeCm3.Should().Be(60_000m);
    }
}
