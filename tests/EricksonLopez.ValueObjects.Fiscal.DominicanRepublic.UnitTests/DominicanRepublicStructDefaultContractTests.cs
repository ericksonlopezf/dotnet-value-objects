// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;
using EricksonLopez.ValueObjects.UnitTests;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.UnitTests;

public sealed class DominicanRepublicStructDefaultContractTests
{
    [Fact]
    public void AllDominicanRepublicStructs_ShouldSatisfyDefaultNullSafetyContract()
    {
        ValueObjectContractExtensions.AssertAssemblyStructDefaultNullSafety(typeof(NcfType).Assembly);
    }
}
