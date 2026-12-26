// Copyright © Erickson Lopez. MIT License.
namespace EricksonLopez.ValueObjects.Benchmarks;

/// <summary>
/// Represents a baseline readonly record struct implementation of an email address for benchmark comparisons.
/// </summary>
/// <param name="Value">The raw email address string.</param>
public readonly record struct RecordStructEmail(string Value);
