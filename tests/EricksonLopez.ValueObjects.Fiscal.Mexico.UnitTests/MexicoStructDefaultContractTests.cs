// Copyright © Erickson Lopez. MIT License.
using EricksonLopez.ValueObjects.UnitTests;
using Xunit;

namespace EricksonLopez.ValueObjects.Fiscal.Mexico.UnitTests;

public sealed class MexicoStructDefaultContractTests
{
    [Fact]
    public void AllMexicoStructs_ShouldSatisfyDefaultNullSafetyAndValueObjectContracts()
    {
        ValueObjectContractExtensions.AssertAssemblyStructDefaultNullSafety(typeof(Rfc).Assembly);
    }
}
