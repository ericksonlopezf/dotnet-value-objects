// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.ValueObjects.Benchmarks;

/// <summary>
/// Represents a baseline readonly struct implementation of an email address for benchmark comparisons.
/// </summary>
public readonly struct StructEmail : IEquatable<StructEmail>
{
    /// <summary>
    /// Gets the raw string value of the email address.
    /// </summary>
    public string Value { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="StructEmail"/> struct.
    /// </summary>
    /// <param name="value">The raw email address string.</param>
    public StructEmail(string value) => Value = value;

    /// <summary>
    /// Determines whether the specified struct is equal to the current instance.
    /// </summary>
    /// <param name="other">The struct to compare with the current instance.</param>
    /// <returns><see langword="true"/> if the specified struct is equal to the current instance; otherwise, <see langword="false"/>.</returns>
    public bool Equals(StructEmail other) => Value == other.Value;

    /// <summary>
    /// Determines whether the specified object is equal to the current instance.
    /// </summary>
    /// <param name="obj">The object to compare with the current instance.</param>
    /// <returns><see langword="true"/> if the specified object is equal to the current instance; otherwise, <see langword="false"/>.</returns>
    public override bool Equals(object? obj) => obj is StructEmail other && Equals(other);

    /// <summary>
    /// Returns a hash code for the current instance.
    /// </summary>
    /// <returns>A hash code value for the current instance.</returns>
    public override int GetHashCode() => Value?.GetHashCode() ?? 0;

    /// <summary>
    /// Determines whether two struct instances are equal.
    /// </summary>
    /// <param name="left">The first instance to compare.</param>
    /// <param name="right">The second instance to compare.</param>
    /// <returns><see langword="true"/> if the instances are equal; otherwise, <see langword="false"/>.</returns>
    public static bool operator ==(StructEmail left, StructEmail right) => left.Equals(right);

    /// <summary>
    /// Determines whether two struct instances are not equal.
    /// </summary>
    /// <param name="left">The first instance to compare.</param>
    /// <param name="right">The second instance to compare.</param>
    /// <returns><see langword="true"/> if the instances are not equal; otherwise, <see langword="false"/>.</returns>
    public static bool operator !=(StructEmail left, StructEmail right) => !left.Equals(right);
}
