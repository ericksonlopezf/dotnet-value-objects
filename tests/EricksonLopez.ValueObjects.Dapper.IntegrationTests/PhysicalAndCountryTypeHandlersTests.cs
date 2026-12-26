// Copyright © Erickson Lopez. MIT License.
using System;
using System.Data;
using AwesomeAssertions;
using EricksonLopez.Result;
using NSubstitute;
using Xunit;

namespace EricksonLopez.ValueObjects.Dapper.IntegrationTests;

public sealed class PhysicalAndCountryTypeHandlersTests
{
    private sealed class NullToStringObject
    {
        public override string? ToString() => null;
    }

    [Fact]
    public void CountryCodeTypeHandler_CoversAllBranches()
    {
        var handler = new CountryCodeTypeHandler();
        var param = Substitute.For<IDbDataParameter>();

        Action actNullParam = () => handler.SetValue(null!, CountryCode.DO);
        actNullParam.Should().Throw<ArgumentNullException>();

        Action actUninitialized = () => handler.SetValue(param, default);
        actUninitialized.Should().Throw<InvalidOperationException>()
            .WithMessage("*uninitialized 'CountryCode'*");

        handler.SetValue(param, CountryCode.DO);
        param.Value.Should().Be("DO");

        Action actParseNull = () => handler.Parse(null!);
        actParseNull.Should().Throw<DataException>()
            .WithMessage("Cannot parse null database value into CountryCode.");

        Action actParseDbNull = () => handler.Parse(DBNull.Value);
        actParseDbNull.Should().Throw<DataException>()
            .WithMessage("Cannot parse null database value into CountryCode.");

        Action actParseNullToString = () => handler.Parse(new NullToStringObject());
        actParseNullToString.Should().Throw<DataException>()
            .WithMessage("Failed to parse CountryCode from '':*");

        Action actParseInvalid = () => handler.Parse("NOT_A_COUNTRY");
        actParseInvalid.Should().Throw<DataException>()
            .WithMessage("*Failed to parse CountryCode*");

        handler.Parse("DO").Should().Be(CountryCode.DO);
        handler.Parse("DOM").Should().Be(CountryCode.DO);
        handler.Parse(214).Should().Be(CountryCode.DO);
    }

    [Theory]
    [InlineData(WeightUnit.Milligram, "0.00005 mg")]
    [InlineData(WeightUnit.Gram, "0.00005 g")]
    [InlineData(WeightUnit.Kilogram, "0.00005 kg")]
    [InlineData(WeightUnit.MetricTon, "0.00005 t")]
    [InlineData(WeightUnit.Ounce, "0.00005 oz")]
    [InlineData(WeightUnit.Pound, "0.00005 lb")]
    public void MassWeightTypeHandler_SmallFractionalValuesAcrossAllUnits_RoundTripsWithoutScientificTruncation(
        WeightUnit unit,
        string expectedFormatted)
    {
        var handler = new MassWeightTypeHandler();
        var param = Substitute.For<IDbDataParameter>();
        var weight = MassWeight.Create(0.00005m, unit).Value;

        handler.SetValue(param, weight);
        param.Value.Should().Be(expectedFormatted);

        var roundTripped = handler.Parse(param.Value!);
        roundTripped.Should().Be(weight);
        roundTripped.Value.Should().Be(0.00005m);
        roundTripped.Unit.Should().Be(unit);
    }

    [Fact]
    public void MassWeightTypeHandler_EdgeCasesAndCoercions_CoversAllBranches()
    {
        var handler = new MassWeightTypeHandler();
        var param = Substitute.For<IDbDataParameter>();

        Action actNullParam = () => handler.SetValue(null!, MassWeight.Zero);
        actNullParam.Should().Throw<ArgumentNullException>();

        Action actUninit = () => handler.SetValue(param, default);
        actUninit.Should().Throw<InvalidOperationException>()
            .WithMessage("*uninitialized 'MassWeight'*");

        Action actNull = () => handler.Parse(null!);
        actNull.Should().Throw<DataException>();

        Action actDbNull = () => handler.Parse(DBNull.Value);
        actDbNull.Should().Throw<DataException>();

        // Numeric coercions (decimal, double, float, int, long, overflow)
        handler.Parse(12.5m).Should().Be(MassWeight.FromKilograms(12.5m).Value);
        handler.Parse(0.00005d).Should().Be(MassWeight.FromKilograms(0.00005m).Value);
        handler.Parse(0.25f).Should().Be(MassWeight.FromKilograms(0.25m).Value);
        handler.Parse(10).Should().Be(MassWeight.FromKilograms(10m).Value);
        handler.Parse(20L).Should().Be(MassWeight.FromKilograms(20m).Value);
        handler.Parse((short)3).Should().Be(MassWeight.FromKilograms(3m).Value);
        handler.Parse((ushort)4).Should().Be(MassWeight.FromKilograms(4m).Value);
        handler.Parse((byte)5).Should().Be(MassWeight.FromKilograms(5m).Value);
        handler.Parse((sbyte)6).Should().Be(MassWeight.FromKilograms(6m).Value);
        handler.Parse(7u).Should().Be(MassWeight.FromKilograms(7m).Value);
        handler.Parse(8UL).Should().Be(MassWeight.FromKilograms(8m).Value);

        Action actNegDecimal = () => handler.Parse(-1.5m);
        actNegDecimal.Should().Throw<DataException>();

        Action actOverflowDouble = () => handler.Parse(double.MaxValue);
        actOverflowDouble.Should().Throw<DataException>();

        // Scientific string representations & errors
        handler.Parse("5E-05").Should().Be(MassWeight.FromKilograms(0.00005m).Value);
        handler.Parse("5E-05 g").Should().Be(MassWeight.Create(0.00005m, WeightUnit.Gram).Value);

        Action actNegSci = () => handler.Parse("-5E-05");
        actNegSci.Should().Throw<DataException>();

        Action actBadUnitSci = () => handler.Parse("5E-05 lightyears");
        actBadUnitSci.Should().Throw<DataException>();

        Action actNonNumSpace = () => handler.Parse("abc kg");
        actNonNumSpace.Should().Throw<DataException>();

        Action actEmpty = () => handler.Parse("   ");
        actEmpty.Should().Throw<DataException>()
            .WithMessage("Failed to parse MassWeight from '   '.");

        Action actNullStrObj = () => handler.Parse(new NullToStringObject());
        actNullStrObj.Should().Throw<DataException>()
            .WithMessage("Failed to parse MassWeight from ''.");

        // Exact exception messages & negative numeric coercions distinguish numeric branch (L53) from string fallback (L68)
        string expectedNegativeMsg = MassWeight.FromKilograms(-1m).Error.Description;
        foreach (object negNum in new object[] { (sbyte)-1, (short)-1, -1, -1L, -1.0f, -1.0d })
        {
            Action actNegNum = () => handler.Parse(negNum);
            actNegNum.Should().Throw<DataException>().WithMessage(expectedNegativeMsg);
        }

        Action actNullExact = () => handler.Parse(null!);
        actNullExact.Should().Throw<DataException>().WithMessage("Cannot parse null database value into MassWeight.");

        Action actOverflowExact = () => handler.Parse(double.MaxValue);
        actOverflowExact.Should().Throw<DataException>().WithMessage("Failed to convert numeric database value to MassWeight:*");

        Action actNaN = () => handler.Parse(double.NaN);
        actNaN.Should().Throw<DataException>().WithMessage("Failed to convert numeric database value to MassWeight:*");

        Action actFloatNaN = () => handler.Parse(float.NaN);
        actFloatNaN.Should().Throw<DataException>().WithMessage("Failed to convert numeric database value to MassWeight:*");
    }

    [Theory]
    [InlineData(DimensionUnit.Millimeter, "mm")]
    [InlineData(DimensionUnit.Centimeter, "cm")]
    [InlineData(DimensionUnit.Meter, "m")]
    [InlineData(DimensionUnit.Inch, "in")]
    [InlineData(DimensionUnit.Foot, "ft")]
    public void PhysicalDimensionsTypeHandler_AllUnitsAndSmallFractionalValues_RoundTripAccurately(
        DimensionUnit unit,
        string shortUnitAlias)
    {
        var handler = new PhysicalDimensionsTypeHandler();
        var param = Substitute.For<IDbDataParameter>();
        var weight = MassWeight.Create(0.0000005m, WeightUnit.Kilogram).Value;
        var dims = PhysicalDimensions.Create(0.00005m, 0.00025m, 0.00075m, unit, weight).Value;

        handler.SetValue(param, dims);
        string stored = (string)param.Value!;
        stored.Should().NotContain("E-");

        handler.Parse(stored).Should().Be(dims);
        handler.Parse($"0.00005|0.00025|0.00075|{shortUnitAlias}|0.0000005 kg").Should().Be(dims);
    }

    [Fact]
    public void PhysicalDimensionsTypeHandler_EdgeCasesAndCorruptPayloads_CoversAllBranches()
    {
        var handler = new PhysicalDimensionsTypeHandler();
        var param = Substitute.For<IDbDataParameter>();

        Action actNullParam = () => handler.SetValue(null!, default);
        actNullParam.Should().Throw<ArgumentNullException>();

        Action actUninit = () => handler.SetValue(param, default);
        actUninit.Should().Throw<InvalidOperationException>()
            .WithMessage("*uninitialized 'PhysicalDimensions'*");

        // Without gross weight
        var noWeight = PhysicalDimensions.Create(10m, 20m, 30m, DimensionUnit.Centimeter).Value;
        handler.SetValue(param, noWeight);
        param.Value.Should().Be("10|20|30|Centimeter|");
        handler.Parse(param.Value!).Should().Be(noWeight);
        handler.Parse("10|20|30|cm").Should().Be(noWeight);

        Action actNull = () => handler.Parse(null!);
        actNull.Should().Throw<DataException>().WithMessage("Cannot parse null database value into PhysicalDimensions.");

        Action actDbNull = () => handler.Parse(DBNull.Value);
        actDbNull.Should().Throw<DataException>().WithMessage("Cannot parse null database value into PhysicalDimensions.");

        Action actNullToString = () => handler.Parse(new NullToStringObject());
        actNullToString.Should().Throw<DataException>().WithMessage("*''*");

        Action actTooFewParts = () => handler.Parse("10|20|30");
        actTooFewParts.Should().Throw<DataException>();

        Action actTooManyParts = () => handler.Parse("10|20|30|cm|1 kg|GARBAGE");
        actTooManyParts.Should().Throw<DataException>();

        Action actBadL = () => handler.Parse("bad|20|30|cm");
        actBadL.Should().Throw<DataException>();

        Action actBadW = () => handler.Parse("10|bad|30|cm");
        actBadW.Should().Throw<DataException>();

        Action actBadH = () => handler.Parse("10|20|bad|cm");
        actBadH.Should().Throw<DataException>();

        Action actBadUnit = () => handler.Parse("10|20|30|999");
        actBadUnit.Should().Throw<DataException>();

        Action actBadWeight = () => handler.Parse("10|20|30|cm|not_a_weight");
        actBadWeight.Should().Throw<DataException>();

        Action actDomainFailure = () => handler.Parse("-10|20|30|cm");
        actDomainFailure.Should().Throw<DataException>();
    }

    [Fact]
    public void MassWeightAndPhysicalDimensions_ExactErrorMessagesAndNegativeNumericBranches_KillSurvivingMutants()
    {
        var weightHandler = new MassWeightTypeHandler();
        string expectedNegativeError = MassWeight.FromKilograms(-1m).Error.Description;

        Action nullWeight = () => weightHandler.Parse(null!);
        nullWeight.Should().Throw<DataException>()
            .WithMessage("Cannot parse null database value into MassWeight.");

        Action overflowWeight = () => weightHandler.Parse(double.MaxValue);
        overflowWeight.Should().Throw<DataException>()
            .WithMessage("Failed to convert numeric database value to MassWeight:*");

        Action nullStrWeight = () => weightHandler.Parse(new NullToStringObject());
        nullStrWeight.Should().Throw<DataException>()
            .WithMessage("Failed to parse MassWeight from ''.");

        // Negative values across every signed numeric type take the direct numeric branch (producing domain message),
        // NOT the string TryParseLossless fallback ("Failed to parse MassWeight from '-1'.").
        object[] negativeSignedValues = [(sbyte)-1, (short)-1, -1, -1L, -1.0f, -1.0d];
        foreach (object neg in negativeSignedValues)
        {
            Action actNeg = () => weightHandler.Parse(neg);
            actNeg.Should().Throw<DataException>()
                .WithMessage(expectedNegativeError);
        }

        var dimHandler = new PhysicalDimensionsTypeHandler();
        Action nullDim = () => dimHandler.Parse(null!);
        nullDim.Should().Throw<DataException>()
            .WithMessage("Cannot parse null database value into PhysicalDimensions.");

        Action nullStrDim = () => dimHandler.Parse(new NullToStringObject());
        nullStrDim.Should().Throw<DataException>()
            .WithMessage("Invalid PhysicalDimensions database representation ''.");
    }
}
