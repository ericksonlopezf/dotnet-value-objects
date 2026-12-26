// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Globalization;
using BenchmarkDotNet.Attributes;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Benchmarks;

/// <summary>
/// Benchmarks allocation and throughput characteristics of classes, records, structs, and domain primitives.
/// </summary>
[MemoryDiagnoser]
public class ValueObjectBenchmarks
{
    private const string RawEmail = "benchmark.user@example.com";
    private readonly ClassEmail _classEmail1 = new(RawEmail);
    private readonly ClassEmail _classEmail2 = new(RawEmail);
    private readonly RecordClassEmail _recClassEmail1 = new(RawEmail);
    private readonly RecordClassEmail _recClassEmail2 = new(RawEmail);
    private readonly StructEmail _structEmail1 = new(RawEmail);
    private readonly StructEmail _structEmail2 = new(RawEmail);
    private readonly RecordStructEmail _recStructEmail1 = new(RawEmail);
    private readonly RecordStructEmail _recStructEmail2 = new(RawEmail);

    private readonly Money _money1 = Money.Create(100.50m, CurrencyCode.USD).Value;
    private readonly Money _money2 = Money.Create(50.25m, CurrencyCode.USD).Value;
    private readonly Percentage _percentage = Percentage.Create(18.5m).Value;
    private readonly BusinessDate _businessDate = BusinessDate.Create(new DateOnly(2026, 8, 16)).Value;

    private readonly Dictionary<ClassEmail, int> _classDict = [];
    private readonly Dictionary<RecordClassEmail, int> _recClassDict = [];
    private readonly Dictionary<StructEmail, int> _structDict = [];
    private readonly Dictionary<RecordStructEmail, int> _recStructDict = [];

    /// <summary>
    /// Initializes dictionary collections with test value objects for lookup benchmarks.
    /// </summary>
    [GlobalSetup]
    public void Setup()
    {
        _classDict[_classEmail1] = 1;
        _recClassDict[_recClassEmail1] = 1;
        _structDict[_structEmail1] = 1;
        _recStructDict[_recStructEmail1] = 1;
    }

    /// <summary>
    /// Creates a class instance for benchmark comparison.
    /// </summary>
    /// <returns>The created class instance.</returns>
    [Benchmark]
    public ClassEmail Create_Class() => new(RawEmail);

    /// <summary>
    /// Creates a record class instance for benchmark comparison.
    /// </summary>
    /// <returns>The created record class instance.</returns>
    [Benchmark]
    public RecordClassEmail Create_RecordClass() => new(RawEmail);

    /// <summary>
    /// Creates a struct instance for benchmark comparison.
    /// </summary>
    /// <returns>The created struct instance.</returns>
    [Benchmark]
    public StructEmail Create_Struct() => new(RawEmail);

    /// <summary>
    /// Creates a record struct instance for benchmark comparison.
    /// </summary>
    /// <returns>The created record struct instance.</returns>
    [Benchmark]
    public RecordStructEmail Create_RecordStruct() => new(RawEmail);

    /// <summary>
    /// Creates a domain email instance.
    /// </summary>
    /// <returns>The result containing the created email or an error.</returns>
    [Benchmark]
    public Result<Email> Domain_Create_Email() => Email.Create(RawEmail);

    /// <summary>
    /// Creates a domain money instance.
    /// </summary>
    /// <returns>The result containing the created money or an error.</returns>
    [Benchmark]
    public Result<Money> Domain_Create_Money() => Money.Create(100.50m, CurrencyCode.USD);

    /// <summary>
    /// Creates a domain percentage instance.
    /// </summary>
    /// <returns>The result containing the created percentage or an error.</returns>
    [Benchmark]
    public Result<Percentage> Domain_Create_Percentage() => Percentage.Create(18.5m);

    /// <summary>
    /// Evaluates equality comparison on class instances.
    /// </summary>
    /// <returns><see langword="true"/> if instances are equal; otherwise, <see langword="false"/>.</returns>
    [Benchmark]
    public bool Equals_Class() => _classEmail1.Equals(_classEmail2);

    /// <summary>
    /// Evaluates equality comparison on record class instances.
    /// </summary>
    /// <returns><see langword="true"/> if instances are equal; otherwise, <see langword="false"/>.</returns>
    [Benchmark]
    public bool Equals_RecordClass() => _recClassEmail1.Equals(_recClassEmail2);

    /// <summary>
    /// Evaluates equality comparison on struct instances.
    /// </summary>
    /// <returns><see langword="true"/> if instances are equal; otherwise, <see langword="false"/>.</returns>
    [Benchmark]
    public bool Equals_Struct() => _structEmail1.Equals(_structEmail2);

    /// <summary>
    /// Evaluates equality comparison on record struct instances.
    /// </summary>
    /// <returns><see langword="true"/> if instances are equal; otherwise, <see langword="false"/>.</returns>
    [Benchmark]
    public bool Equals_RecordStruct() => _recStructEmail1.Equals(_recStructEmail2);

    /// <summary>
    /// Evaluates equality operator comparison on domain money instances.
    /// </summary>
    /// <returns><see langword="true"/> if instances are equal; otherwise, <see langword="false"/>.</returns>
    [Benchmark]
    public bool Domain_Equals_Money() => _money1 == _money2;

    /// <summary>
    /// Calculates hash code on class instance.
    /// </summary>
    /// <returns>The computed hash code.</returns>
    [Benchmark]
    public int HashCode_Class() => _classEmail1.GetHashCode();

    /// <summary>
    /// Calculates hash code on record class instance.
    /// </summary>
    /// <returns>The computed hash code.</returns>
    [Benchmark]
    public int HashCode_RecordClass() => _recClassEmail1.GetHashCode();

    /// <summary>
    /// Calculates hash code on struct instance.
    /// </summary>
    /// <returns>The computed hash code.</returns>
    [Benchmark]
    public int HashCode_Struct() => _structEmail1.GetHashCode();

    /// <summary>
    /// Calculates hash code on record struct instance.
    /// </summary>
    /// <returns>The computed hash code.</returns>
    [Benchmark]
    public int HashCode_RecordStruct() => _recStructEmail1.GetHashCode();

    /// <summary>
    /// Performs dictionary lookup with record class key.
    /// </summary>
    /// <returns>The retrieved value from the dictionary.</returns>
    [Benchmark]
    public int DictionaryLookup_RecordClass() => _recClassDict[_recClassEmail1];

    /// <summary>
    /// Performs dictionary lookup with record struct key.
    /// </summary>
    /// <returns>The retrieved value from the dictionary.</returns>
    [Benchmark]
    public int DictionaryLookup_RecordStruct() => _recStructDict[_recStructEmail1];

    /// <summary>
    /// Performs domain money addition arithmetic.
    /// </summary>
    /// <returns>The result containing sum or an error.</returns>
    [Benchmark]
    public Result<Money> Domain_Money_Add() => _money1.Add(_money2);

    /// <summary>
    /// Performs proportional money allocation across ratios.
    /// </summary>
    /// <returns>The allocated money array.</returns>
    [Benchmark]
    public Money[] Domain_Money_Allocate() => _money1.Allocate(1, 2, 3);

    /// <summary>
    /// Applies percentage calculation to domain money.
    /// </summary>
    /// <returns>The calculated tax money amount.</returns>
    [Benchmark]
    public Money Domain_Money_ApplyTax() => _money1.ApplyPercentage(_percentage);

    /// <summary>
    /// Parses business date from formatted date string.
    /// </summary>
    /// <returns>The parsed business date.</returns>
    [Benchmark]
    public BusinessDate Domain_Parse_BusinessDate() => BusinessDate.Parse("2026-08-16", CultureInfo.InvariantCulture);
}

