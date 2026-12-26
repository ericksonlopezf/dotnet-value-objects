// Copyright © Erickson Lopez. MIT License.
using EricksonLopez.ValueObjects.UnitTests;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Colombia.UnitTests;

public sealed class ColombiaStructDefaultContractTests
{
    [Fact]
    public void AllColombiaStructs_ShouldSatisfyDefaultNullSafetyAndValueObjectContracts()
    {
        ValueObjectContractExtensions.AssertAssemblyStructDefaultNullSafety(typeof(Nit).Assembly);
    }
}
