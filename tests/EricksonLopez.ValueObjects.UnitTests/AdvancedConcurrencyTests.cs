// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Serialization.Json;
using Xunit;

namespace EricksonLopez.ValueObjects.UnitTests;

/// <summary>
/// Empirical Concurrency and Thread-Safety Stress Test Suite for EricksonLopez.ValueObjects.
/// Evaluates thread-safety under 1, 2, 4, 8, 16, 32, and 64+ concurrent threads,
/// audits shared mutable state absence, memory visibility, static caches, and collection hashing.
/// </summary>
public sealed class AdvancedConcurrencyTests
{
    private static readonly int[] ThreadCounts = [1, 2, 4, 8, 16, 32, 64];

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(32)]
    [InlineData(64)]
    public void Money_ConcurrentCreationAndOperations_RemainThreadSafeAndDeterministic(int threadCount)
    {
        const int iterationsPerThread = 500;
        var exceptions = new ConcurrentBag<Exception>();
        var results = new ConcurrentBag<Money>();

        var options = new ParallelOptions { MaxDegreeOfParallelism = threadCount };
        Parallel.For(0, threadCount * iterationsPerThread, options, i =>
        {
            try
            {
                decimal amount = (i % 1000) + 0.50m;
                var moneyA = Money.Create(amount, CurrencyCode.USD).Value;
                var moneyB = Money.Create(amount, CurrencyCode.USD).Value;

                // Arithmetic & allocation operations
                var sum = moneyA + moneyB;
                var diff = sum - moneyA;
                var allocated = sum.Allocate([1, 1]);

                // Thread-safety verification
                if (diff != moneyA)
                {
                    throw new InvalidOperationException($"State corruption detected: diff {diff} != moneyA {moneyA}");
                }
                if (allocated.Sum(m => m.Amount) != sum.Amount)
                {
                    throw new InvalidOperationException($"Allocation sum mismatch: {allocated.Sum(m => m.Amount)} != {sum.Amount}");
                }

                results.Add(diff);
            }
            catch (Exception ex)
            {
                exceptions.Add(ex);
            }
        });

        exceptions.Should().BeEmpty("no thread should observe race conditions or data corruption");
        results.Count.Should().Be(threadCount * iterationsPerThread);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(32)]
    [InlineData(64)]
    public void ValueObject_CollectionEquality_BehaviorAcrossCollections(int threadCount)
    {
        // Audit behavior across HashSet, Dictionary, ImmutableHashSet, and FrozenSet
        var baseVOSet = new[]
        {
            Money.Create(100.00m, CurrencyCode.USD).Value,
            Money.Create(200.00m, CurrencyCode.USD).Value,
            Money.Create(100.00m, CurrencyCode.EUR).Value,
            Money.Zero(CurrencyCode.USD),
            Money.Create(-50.00m, CurrencyCode.USD).Value
        };

        var hashSet = new HashSet<Money>(baseVOSet);
        var dictionary = baseVOSet.ToDictionary(m => m, m => m.ToString());
        var immutableSet = baseVOSet.ToImmutableHashSet();
        var frozenSet = baseVOSet.ToFrozenSet();

        var exceptions = new ConcurrentBag<Exception>();
        var options = new ParallelOptions { MaxDegreeOfParallelism = threadCount };

        Parallel.For(0, threadCount * 200, options, i =>
        {
            try
            {
                var queryVO = baseVOSet[i % baseVOSet.Length];
                var missingVO = Money.Create(99999.99m, CurrencyCode.JPY).Value;

                // HashSet checks
                hashSet.Contains(queryVO).Should().BeTrue();
                hashSet.Contains(missingVO).Should().BeFalse();

                // Dictionary checks
                dictionary.TryGetValue(queryVO, out var dictVal).Should().BeTrue();
                dictVal.Should().Be(queryVO.ToString());
                dictionary.ContainsKey(missingVO).Should().BeFalse();

                // ImmutableHashSet checks
                immutableSet.Contains(queryVO).Should().BeTrue();
                immutableSet.Contains(missingVO).Should().BeFalse();

                // FrozenSet checks
                frozenSet.Contains(queryVO).Should().BeTrue();
                frozenSet.Contains(missingVO).Should().BeFalse();
            }
            catch (Exception ex)
            {
                exceptions.Add(ex);
            }
        });

        exceptions.Should().BeEmpty("concurrent reads across all collection types must be strictly safe");
    }

    [Fact]
    public void ValueObjectJsonConverterFactory_ConcurrentResolutionAndSerialization_ThreadSafe()
    {
        const int threadCount = 64;
        const int operationsPerThread = 50;
        var exceptions = new ConcurrentBag<Exception>();

        var factory = new ValueObjectJsonConverterFactory();
        var serializerOptions = new JsonSerializerOptions();
        serializerOptions.Converters.Add(factory);

        var parallelOptions = new ParallelOptions { MaxDegreeOfParallelism = threadCount };

        Parallel.For(0, threadCount * operationsPerThread, parallelOptions, i =>
        {
            try
            {
                // Concurrently ask for converters of different types
                var converter1 = factory.CreateConverter(typeof(Money), serializerOptions);
                var converter2 = factory.CreateConverter(typeof(CurrencyCode), serializerOptions);
                var converter3 = factory.CreateConverter(typeof(Range<int>), serializerOptions);
                var converter4 = factory.CreateConverter(typeof(Country), serializerOptions);
                var converter5 = factory.CreateConverter(typeof(Percentage), serializerOptions);

                converter1.Should().NotBeNull();
                converter2.Should().NotBeNull();
                converter3.Should().NotBeNull();
                converter4.Should().NotBeNull();
                converter5.Should().NotBeNull();

                // Concurrently serialize and deserialize
                var originalMoney = Money.Create(1234.56m, CurrencyCode.USD).Value;
                string json = JsonSerializer.Serialize(originalMoney, serializerOptions);
                var deserialized = JsonSerializer.Deserialize<Money>(json, serializerOptions);
                deserialized.Should().Be(originalMoney);
            }
            catch (Exception ex)
            {
                exceptions.Add(ex);
            }
        });

        exceptions.Should().BeEmpty("ValueObjectJsonConverterFactory must be 100% thread-safe under 64 concurrent threads");
    }

    [Fact]
    public void StringValueObjects_ConcurrentValidationAndHashing_ThreadSafe()
    {
        const int threadCount = 64;
        const int ops = 100;
        var exceptions = new ConcurrentBag<Exception>();

        Parallel.For(0, threadCount * ops, new ParallelOptions { MaxDegreeOfParallelism = threadCount }, i =>
        {
            try
            {
                string emailStr = $"user_{i % 50}@example.com";
                var email1 = Email.Create(emailStr).Value;
                var email2 = Email.Create(emailStr).Value;

                (email1 == email2).Should().BeTrue();
                email1.GetHashCode().Should().Be(email2.GetHashCode());

                var set = new HashSet<Email> { email1 };
                set.Contains(email2).Should().BeTrue();
            }
            catch (Exception ex)
            {
                exceptions.Add(ex);
            }
        });

        exceptions.Should().BeEmpty();
    }
}
