// Copyright © Erickson Lopez. MIT License.
namespace EricksonLopez.ValueObjects.Benchmarks;

/// <summary>
/// Represents a baseline reference-type class implementation of an email address for benchmark comparisons.
/// </summary>
public sealed class ClassEmail
{
    /// <summary>
    /// Gets the raw string value of the email address.
    /// </summary>
    public string Value { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="ClassEmail"/> class.
    /// </summary>
    /// <param name="value">The raw email address string.</param>
    public ClassEmail(string value) => Value = value;

    /// <summary>
    /// Determines whether the specified object is equal to the current instance.
    /// </summary>
    /// <param name="obj">The object to compare with the current instance.</param>
    /// <returns><see langword="true"/> if the specified object is equal to the current instance; otherwise, <see langword="false"/>.</returns>
    public override bool Equals(object? obj) => obj is ClassEmail other && Value == other.Value;

    /// <summary>
    /// Returns a hash code for the current instance.
    /// </summary>
    /// <returns>A hash code value for the current instance.</returns>
    public override int GetHashCode() => Value.GetHashCode();
}
