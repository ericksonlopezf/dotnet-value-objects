// Copyright © Erickson Lopez. MIT License.
using EricksonLopez.ValueObjects.UnitTests;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Chile.UnitTests;

public sealed class ChileStructDefaultContractTests
{
    [Fact]
    public void AllChileStructs_ShouldSatisfyDefaultNullSafetyAndValueObjectContracts()
    {
        ValueObjectContractExtensions.AssertAssemblyStructDefaultNullSafety(typeof(Rut).Assembly);
    }
}
