// Copyright © Erickson Lopez. MIT License.
using EricksonLopez.ValueObjects.UnitTests;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Argentina.UnitTests;

public sealed class ArgentinaStructDefaultContractTests
{
    [Fact]
    public void AllArgentinaStructs_ShouldSatisfyDefaultNullSafetyAndValueObjectContracts()
    {
        ValueObjectContractExtensions.AssertAssemblyStructDefaultNullSafety(typeof(Cuit).Assembly);
    }
}
