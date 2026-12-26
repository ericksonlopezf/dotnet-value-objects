// Copyright © Erickson Lopez. MIT License.
using EricksonLopez.ValueObjects.UnitTests;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Peru.UnitTests;

public sealed class PeruStructDefaultContractTests
{
    [Fact]
    public void AllPeruStructs_ShouldSatisfyDefaultNullSafetyAndValueObjectContracts()
    {
        ValueObjectContractExtensions.AssertAssemblyStructDefaultNullSafety(typeof(Ruc).Assembly);
    }
}
