// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects.Fiscal.Colombia;
using EricksonLopez.ValueObjects.UnitTests;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Colombia.UnitTests;

public sealed class AuthorizationRangeTests
{
    [Theory]
    [InlineData(1L, 5000L, 5000L)]
    [InlineData(100L, 100L, 1L)]
    [InlineData(1001L, 2000L, 1000L)]
    public void Create_ValidRange_ComputesTotalCountAndProperties(long from, long to, long expectedTotal)
    {
        var result = AuthorizationRange.Create(from, to);

        result.IsSuccess.Should().BeTrue();
        result.Value.From.Should().Be(from);
        result.Value.To.Should().Be(to);
        result.Value.TotalCount.Should().Be(expectedTotal);
        result.Value.ToString().Should().Be($"[{from}..{to}]");
    }

    [Theory]
    [InlineData(0L, 5000L)]
    [InlineData(-1L, 5000L)]
    [InlineData(-100L, 100L)]
    public void Create_InvalidFrom_ReturnsError(long from, long to)
    {
        var result = AuthorizationRange.Create(from, to);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("AuthorizationRange.InvalidFrom");
    }

    [Theory]
    [InlineData(5000L, 1000L)]
    [InlineData(100L, 99L)]
    public void Create_InvalidToLessThanFrom_ReturnsError(long from, long to)
    {
        var result = AuthorizationRange.Create(from, to);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("AuthorizationRange.InvalidTo");
    }

    [Fact]
    public void Contains_DefaultState_EvaluatesCorrectly()
    {
        var range = AuthorizationRange.Create(100, 200).Value;

        range.Contains(100).Should().BeTrue();
        range.Contains(200).Should().BeTrue();
        range.Contains(150).Should().BeTrue();
        range.Contains(99).Should().BeFalse();
        range.Contains(201).Should().BeFalse();
        range.Contains(0).Should().BeFalse();
    }

    [Fact]
    public void AuthorizationRange_DefaultState_Equality()
    {
        var r1 = AuthorizationRange.Create(1, 100).Value;
        var r2 = AuthorizationRange.Create(1, 100).Value;
        var rDiff = AuthorizationRange.Create(1, 200).Value;

        (r1 == r2).Should().BeTrue();
        (r1 != rDiff).Should().BeTrue();
        r1.Equals(r2).Should().BeTrue();
        r1.Equals((object)r2).Should().BeTrue();
        r1.Equals(rDiff).Should().BeFalse();
        r1.GetHashCode().Should().Be(r2.GetHashCode());
    }

    [Fact]
    public void Create_StringAndSpan_SucceedsAndFails()
    {
        var res1 = AuthorizationRange.Create("[1..100]");
        res1.IsSuccess.Should().BeTrue();
        res1.Value.From.Should().Be(1);
        res1.Value.To.Should().Be(100);

        var res2 = AuthorizationRange.Create("1..100");
        res2.IsSuccess.Should().BeTrue();
        res2.Value.From.Should().Be(1);
        res2.Value.To.Should().Be(100);

        AuthorizationRange.Create("").IsFailure.Should().BeTrue();
        AuthorizationRange.Create("   ").IsFailure.Should().BeTrue();
        AuthorizationRange.Create((string?)null).IsFailure.Should().BeTrue();
        AuthorizationRange.Create("invalid").IsFailure.Should().BeTrue();
        AuthorizationRange.Create("abc..def").IsFailure.Should().BeTrue();
    }

    [Fact]
    public void Parse_And_TryParse_SucceedsAndFailsCorrectly()
    {
        var p1 = AuthorizationRange.Parse("[1..100]", System.Globalization.CultureInfo.InvariantCulture);
        p1.From.Should().Be(1);
        p1.To.Should().Be(100);

        var p2 = AuthorizationRange.Parse("[1..100]".AsSpan(), System.Globalization.CultureInfo.InvariantCulture);
        p2.From.Should().Be(1);
        p2.To.Should().Be(100);

        AuthorizationRange.TryParse("[1..100]", null, out var try1).Should().BeTrue();
        try1.From.Should().Be(1);

        AuthorizationRange.TryParse("[1..100]".AsSpan(), null, out var try2).Should().BeTrue();
        try2.From.Should().Be(1);

        Action act1 = () => AuthorizationRange.Parse("invalid", System.Globalization.CultureInfo.InvariantCulture);
        act1.Should().Throw<FormatException>();

        Action act2 = () => AuthorizationRange.Parse("invalid".AsSpan(), System.Globalization.CultureInfo.InvariantCulture);
        act2.Should().Throw<FormatException>();

        AuthorizationRange.TryParse("invalid", null, out var fail1).Should().BeFalse();
        fail1.Should().Be(default(AuthorizationRange));

        AuthorizationRange.TryParse((string?)null, null, out var failNull).Should().BeFalse();
        failNull.Should().Be(default(AuthorizationRange));

        AuthorizationRange.TryParse("invalid".AsSpan(), null, out var fail2).Should().BeFalse();
        fail2.Should().Be(default(AuthorizationRange));
    }

    [Fact]
    public void DefaultState_ToStringAndIsInitialized()
    {
        default(AuthorizationRange).ToString().Should().Be(string.Empty);
        default(AuthorizationRange).IsInitialized.Should().BeFalse();
        AuthorizationRange.Create(1, 100).Value.IsInitialized.Should().BeTrue();
    }
}




