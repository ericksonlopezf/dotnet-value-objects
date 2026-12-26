// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;
using EricksonLopez.ValueObjects.UnitTests;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.UnitTests;

public sealed class NcfExpirationDateTests
{
    [Fact]
    public void FromAuthorizationYear_DefaultState_SetsDecember31stOfFollowingYear()
    {
        var expiration = NcfExpirationDate.FromAuthorizationYear(2025);

        expiration.Value.Should().Be(new DateOnly(2026, 12, 31));
    }

    [Fact]
    public void IsExpired_DefaultState_EvaluatesAccurately()
    {
        var expiration = NcfExpirationDate.FromAuthorizationYear(2025); // Exp: 2026-12-31

        expiration.IsExpired(new DateOnly(2026, 12, 30)).Should().BeFalse();
        expiration.IsExpired(new DateOnly(2026, 12, 31)).Should().BeFalse();
        expiration.IsExpired(new DateOnly(2027, 1, 1)).Should().BeTrue();
    }


    [Fact]
    public void Create_ValidDate_Succeeds()
    {
        var date = new DateOnly(2026, 12, 31);
        var result = NcfExpirationDate.Create(date);
        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be(date);
        result.Value.ToString().Should().Be("2026-12-31");
    }

    [Fact]
    public void Create_MinOrMaxDate_ReturnsOutOfRangeError()
    {
        NcfExpirationDate.Create(DateOnly.MinValue).Error.Code.Should().Be("NcfExpirationDate.OutOfRange");
        NcfExpirationDate.Create(DateOnly.MaxValue).Error.Code.Should().Be("NcfExpirationDate.OutOfRange");
    }

    [Fact]
    public void NcfExpirationDate_ComparisonsAndOperators_Exhaustive()
    {
        var a = NcfExpirationDate.Create(new DateOnly(2025, 12, 31)).Value;
        var aCopy = NcfExpirationDate.Create(new DateOnly(2025, 12, 31)).Value;
        var b = NcfExpirationDate.Create(new DateOnly(2026, 12, 31)).Value;

        a.ShouldSatisfyEqualityContract(aCopy, b, (x, y) => x == y, (x, y) => x != y);
        a.ShouldSatisfyComparisonContract(aCopy, b,
            (x, y) => x < y,
            (x, y) => x <= y,
            (x, y) => x > y,
            (x, y) => x >= y);

        a.CompareTo((object)aCopy).Should().Be(0);

        Action invalidObj = () => a.CompareTo("not-an-expirationdate");
        invalidObj.Should().Throw<ArgumentException>()
            .WithMessage("*Object is not an NcfExpirationDate*");
    }

    [Fact]
    public void Create_StringAndSpan_Succeeds()
    {
        var res = NcfExpirationDate.Create("2026-12-31");
        res.IsSuccess.Should().BeTrue();
        res.Value.Value.Should().Be(new DateOnly(2026, 12, 31));

        NcfExpirationDate.Create("").IsFailure.Should().BeTrue();
        NcfExpirationDate.Create("   ").IsFailure.Should().BeTrue();
        NcfExpirationDate.Create((string?)null).IsFailure.Should().BeTrue();
        NcfExpirationDate.Create("invalid-date").IsFailure.Should().BeTrue();
    }

    [Fact]
    public void Parse_And_TryParse_SucceedsAndFailsCorrectly()
    {
        var parsed1 = NcfExpirationDate.Parse("2026-12-31", System.Globalization.CultureInfo.InvariantCulture);
        parsed1.Value.Should().Be(new DateOnly(2026, 12, 31));

        var parsed2 = NcfExpirationDate.Parse("2026-12-31".AsSpan(), System.Globalization.CultureInfo.InvariantCulture);
        parsed2.Value.Should().Be(new DateOnly(2026, 12, 31));

        NcfExpirationDate.TryParse("2026-12-31", null, out var try1).Should().BeTrue();
        try1.Value.Should().Be(new DateOnly(2026, 12, 31));

        NcfExpirationDate.TryParse("2026-12-31".AsSpan(), null, out var try2).Should().BeTrue();
        try2.Value.Should().Be(new DateOnly(2026, 12, 31));

        Action act1 = () => NcfExpirationDate.Parse("invalid", System.Globalization.CultureInfo.InvariantCulture);
        act1.Should().Throw<FormatException>();

        Action act2 = () => NcfExpirationDate.Parse("invalid".AsSpan(), System.Globalization.CultureInfo.InvariantCulture);
        act2.Should().Throw<FormatException>();

        NcfExpirationDate.TryParse("invalid", null, out var fail1).Should().BeFalse();
        fail1.Should().Be(default(NcfExpirationDate));

        NcfExpirationDate.TryParse((string?)null, null, out var failNull).Should().BeFalse();
        failNull.Should().Be(default(NcfExpirationDate));

        NcfExpirationDate.TryParse("invalid".AsSpan(), null, out var fail2).Should().BeFalse();
        fail2.Should().Be(default(NcfExpirationDate));
    }

    [Fact]
    public void DefaultState_ToStringAndIsInitialized()
    {
        default(NcfExpirationDate).ToString().Should().Be(string.Empty);
        default(NcfExpirationDate).IsInitialized.Should().BeFalse();
        NcfExpirationDate.FromAuthorizationYear(2025).IsInitialized.Should().BeTrue();
    }
}





