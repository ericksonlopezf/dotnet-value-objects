// Copyright © Erickson Lopez. MIT License.
using System;
using System.Data;
using AwesomeAssertions;
using EricksonLopez.Result;
using NSubstitute;
using Xunit;

namespace EricksonLopez.ValueObjects.Dapper.IntegrationTests;

public sealed class StringAndCoercionTypeHandlerTests
{
    private sealed record TestGuidVo : SingleValueObject<TestGuidVo, Guid>
    {
        private TestGuidVo(Guid value) : base(value) { }

        public static Result<TestGuidVo> Create(Guid value) =>
            value == Guid.Empty
                ? Result<TestGuidVo>.Failure(Error.Validation("TestGuidVo.Empty", "Guid cannot be empty."))
                : Result<TestGuidVo>.Success(new TestGuidVo(value));
    }

    private sealed record TestTimeOnlyVo : SingleValueObject<TestTimeOnlyVo, TimeOnly>
    {
        private TestTimeOnlyVo(TimeOnly value) : base(value) { }

        public static Result<TestTimeOnlyVo> Create(TimeOnly value) =>
            Result<TestTimeOnlyVo>.Success(new TestTimeOnlyVo(value));
    }

    private sealed record TestDateTimeOffsetVo : SingleValueObject<TestDateTimeOffsetVo, DateTimeOffset>
    {
        private TestDateTimeOffsetVo(DateTimeOffset value) : base(value) { }

        public static Result<TestDateTimeOffsetVo> Create(DateTimeOffset value) =>
            Result<TestDateTimeOffsetVo>.Success(new TestDateTimeOffsetVo(value));
    }

    private sealed record TestLongVo : SingleValueObject<TestLongVo, long>
    {
        private TestLongVo(long value) : base(value) { }

        public static Result<TestLongVo> Create(long value) =>
            Result<TestLongVo>.Success(new TestLongVo(value));
    }

    private sealed record TestDoubleVo : SingleValueObject<TestDoubleVo, double>
    {
        private TestDoubleVo(double value) : base(value) { }

        public static Result<TestDoubleVo> Create(double value) =>
            Result<TestDoubleVo>.Success(new TestDoubleVo(value));
    }

    private sealed class PlainBoxedText(string? text)
    {
        public override string? ToString() => text;
    }

    [Fact]
    public void StringValueObjectTypeHandler_CoversAllBranchesAndRedactsSensitiveData()
    {
        Action actNullFactory = () => _ = new StringValueObjectTypeHandler<PostalCode>(null!);
        actNullFactory.Should().Throw<ArgumentNullException>();

        var postalHandler = new StringValueObjectTypeHandler<PostalCode>(PostalCode.Create);
        var param = Substitute.For<IDbDataParameter>();

        Action actNullParam = () => postalHandler.SetValue(null!, null);
        actNullParam.Should().Throw<ArgumentNullException>();

        postalHandler.SetValue(param, null);
        param.Value.Should().Be(DBNull.Value);

        var postal = PostalCode.Create("10101").Value;
        postalHandler.SetValue(param, postal);
        param.Value.Should().Be("10101");

        postalHandler.Parse(null!).Should().BeNull();
        postalHandler.Parse(DBNull.Value).Should().BeNull();
        postalHandler.Parse("10101")!.Value.Should().Be("10101");
        postalHandler.Parse(10101)!.Value.Should().Be("10101");
        postalHandler.Parse(10101m)!.Value.Should().Be("10101");
        postalHandler.Parse(new PlainBoxedText("10101"))!.Value.Should().Be("10101");

        // Coerce DateOnly, TimeOnly, Guid, DateTimeOffset, DateTime, trailing-zero decimal -> string
        var refHandler = new StringValueObjectTypeHandler<ExternalReference>(ExternalReference.Create);
        refHandler.Parse(new DateOnly(2026, 3, 16))!.Value.Should().Be("2026-03-16");
        refHandler.Parse(new TimeOnly(14, 30, 0))!.Value.Should().Be("14:30:00");
        refHandler.Parse(new TimeOnly(14, 30, 0).Add(TimeSpan.FromTicks(5)))!.Value.Should().Contain("14:30:00.0000005");
        var sampleGuid = Guid.Parse("a3bb189e-8bf9-4888-9912-ace4e6543002");
        refHandler.Parse(sampleGuid)!.Value.Should().Be(sampleGuid.ToString("D"));
        refHandler.Parse(new DateTimeOffset(2026, 3, 16, 12, 0, 0, TimeSpan.Zero))!.Value.Should().Contain("2026-03-16");
        refHandler.Parse(new DateTime(2026, 3, 16, 12, 0, 0, DateTimeKind.Utc))!.Value.Should().Contain("2026-03-16");
        refHandler.Parse(10.0000m)!.Value.Should().Be("10");

        Action actNullBoxed = () => postalHandler.Parse(new PlainBoxedText(null));
        actNullBoxed.Should().Throw<DataException>()
            .WithMessage("Failed to map database value '' to 'PostalCode':*");

        // SensitiveData redaction check on LicenseKey / PasswordHash
        var sensitiveHandler = new StringValueObjectTypeHandler<LicenseKey>(LicenseKey.Create);
        var validKey = LicenseKey.Create("ABCD-1234-EFGH").Value;
        sensitiveHandler.SetValue(param, validKey);
        param.Value.Should().Be("ABCD-1234-EFGH"); // Raw value persisted, NOT mask!

        Action actSensitiveInvalid = () => sensitiveHandler.Parse("SECRET-INVALID-KEY-$$$");
        var ex = actSensitiveInvalid.Should().Throw<DataException>().Which;
        ex.Message.Should().Contain("[REDACTED]");
        ex.Message.Should().NotContain("SECRET-INVALID-KEY-$$$");
    }

    [Fact]
    public void AdoNetCoercions_DateOnly_TimeOnly_Guid_DateTimeOffset_Decimal_Int_Long_CoverAllBranches()
    {
        // BusinessDate (DateOnly)
        var bdHandler = new StructValueObjectTypeHandler<BusinessDate, DateOnly>(
            BusinessDate.Create,
            static d => d.Value,
            static d => d.IsInitialized);

        var expectedDate = new DateOnly(2026, 3, 16);
        bdHandler.Parse(expectedDate).Value.Should().Be(expectedDate);
        bdHandler.Parse("2026-03-16").Value.Should().Be(expectedDate);
        bdHandler.Parse("03/16/2026").Value.Should().Be(expectedDate);
        bdHandler.Parse("2026-03-16T15:30:00Z").Value.Should().Be(expectedDate);
        bdHandler.Parse(new DateTime(2026, 3, 16, 10, 0, 0, DateTimeKind.Utc)).Value.Should().Be(expectedDate);
        bdHandler.Parse(new DateTimeOffset(2026, 3, 16, 10, 0, 0, TimeSpan.Zero)).Value.Should().Be(expectedDate);

        Action actBadDateStr = () => bdHandler.Parse("not-a-date");
        actBadDateStr.Should().Throw<DataException>();

        Action actBadDateType = () => bdHandler.Parse(12345);
        actBadDateType.Should().Throw<DataException>();

        var param = Substitute.For<IDbDataParameter>();
        Action actUninitBd = () => bdHandler.SetValue(param, default);
        actUninitBd.Should().Throw<InvalidOperationException>();

        // TimeOnly
        var timeHandler = new SingleValueObjectTypeHandler<TestTimeOnlyVo, TimeOnly>(TestTimeOnlyVo.Create);
        timeHandler.Parse("14:45:30")!.Value.Should().Be(new TimeOnly(14, 45, 30));
        timeHandler.Parse(new TimeSpan(9, 15, 0))!.Value.Should().Be(new TimeOnly(9, 15, 0));
        timeHandler.Parse(new DateTime(2026, 3, 16, 18, 20, 0, DateTimeKind.Utc))!.Value.Should().Be(new TimeOnly(18, 20, 0));

        Action actBadTime = () => timeHandler.Parse(999);
        actBadTime.Should().Throw<DataException>();

        // Guid
        var guidHandler = new SingleValueObjectTypeHandler<TestGuidVo, Guid>(TestGuidVo.Create);
        var g = Guid.NewGuid();
        guidHandler.Parse(g.ToString())!.Value.Should().Be(g);
        guidHandler.Parse(g.ToByteArray())!.Value.Should().Be(g);

        Action actEmptyGuid = () => guidHandler.Parse(Guid.Empty.ToString());
        actEmptyGuid.Should().Throw<DataException>();

        Action actBadGuidBytes = () => guidHandler.Parse(new byte[] { 1, 2, 3 });
        actBadGuidBytes.Should().Throw<DataException>();

        // DateTimeOffset
        var dtoHandler = new SingleValueObjectTypeHandler<TestDateTimeOffsetVo, DateTimeOffset>(TestDateTimeOffsetVo.Create);
        var dto = new DateTimeOffset(2026, 3, 16, 12, 30, 0, TimeSpan.Zero);
        dtoHandler.Parse("2026-03-16T12:30:00.0000000+00:00")!.Value.Should().Be(dto);
        dtoHandler.Parse(new DateTime(2026, 3, 16, 12, 30, 0, DateTimeKind.Unspecified))!.Value.Should().Be(dto);
        dtoHandler.Parse(new DateTime(2026, 3, 16, 12, 30, 0, DateTimeKind.Utc))!.Value.Should().Be(dto);

        Action actBadDto = () => dtoHandler.Parse(42);
        actBadDto.Should().Throw<DataException>();

        // Decimal from double/float, Long from int, Double fallback, Int overflow
        var pctHandler = new StructValueObjectTypeHandler<Percentage, decimal>(Percentage.Create, static p => p.Value);
        pctHandler.Parse(18.5d).Value.Should().Be(18.5m);
        pctHandler.Parse(12.25f).Value.Should().Be(12.25m);

        Action actUninitPct = () => pctHandler.SetValue(param, default);
        actUninitPct.Should().Throw<InvalidOperationException>();
        pctHandler.SetValue(param, Percentage.Zero);
        param.Value.Should().Be(0m);

        var longHandler = new SingleValueObjectTypeHandler<TestLongVo, long>(TestLongVo.Create);
        longHandler.Parse(42)!.Value.Should().Be(42L);

        var doubleHandler = new SingleValueObjectTypeHandler<TestDoubleVo, double>(TestDoubleVo.Create);
        doubleHandler.Parse("3.5")!.Value.Should().Be(3.5d);

        var qtyHandler = new StructValueObjectTypeHandler<Quantity, int>(Quantity.Create, static q => q.Value);
        Action actOverflowInt = () => qtyHandler.Parse(long.MaxValue);
        actOverflowInt.Should().Throw<DataException>();

        Action actNullToStringNonString = () => qtyHandler.Parse(new PlainBoxedText(null));
        actNullToStringNonString.Should().Throw<DataException>()
            .WithMessage("Failed to map database value '' to 'Quantity':*");

        // SensitiveData coercion exception redaction
        var emailIntHandler = new SingleValueObjectTypeHandler<TestSensitiveIntVo, int>(TestSensitiveIntVo.Create);
        Action actSensitiveCoerceFail = () => emailIntHandler.Parse("SECRET_NOT_AN_INT");
        var sensitiveEx = actSensitiveCoerceFail.Should().Throw<DataException>().Which;
        sensitiveEx.Message.Should().Contain("[REDACTED]");
        sensitiveEx.Message.Should().NotContain("SECRET_NOT_AN_INT");
    }

    [SensitiveData]
    private sealed record TestSensitiveIntVo : SingleValueObject<TestSensitiveIntVo, int>
    {
        private TestSensitiveIntVo(int value) : base(value) { }

        public static Result<TestSensitiveIntVo> Create(int value) =>
            Result<TestSensitiveIntVo>.Success(new TestSensitiveIntVo(value));
    }
}
