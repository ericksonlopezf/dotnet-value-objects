// Copyright © Erickson Lopez. MIT License.
namespace EricksonLopez.ValueObjects.Benchmarks;

using BenchmarkDotNet.Attributes;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Dapper;

/// <summary>
/// Benchmarks the overhead of Dapper TypeHandler mapping and instantiation.
/// </summary>
[MemoryDiagnoser]
public class DapperTypeHandlerBenchmarks
{
    private readonly SingleValueObjectTypeHandler<TenantCode, string> _handler =
        new(TenantCode.Create);

    private readonly TenantCode _tenantCode = TenantCode.Create("tenant-001").Value;
    private const string RawTenantCode = "tenant-001";

    /// <summary>
    /// Parses a valid raw tenant code string using the Dapper type handler.
    /// </summary>
    /// <returns>The parsed tenant code instance.</returns>
    [Benchmark]
    public TenantCode? Parse_TenantCode_ValidObject() => _handler.Parse(RawTenantCode);

    /// <summary>
    /// Parses a null value using the Dapper type handler.
    /// </summary>
    /// <returns>The parsed null value.</returns>
    [Benchmark]
    public TenantCode? Parse_TenantCode_Null() => _handler.Parse(null!);
}
