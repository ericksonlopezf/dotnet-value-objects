// Copyright © Erickson Lopez. MIT License.
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace EricksonLopez.ValueObjects.EntityFrameworkCore;

/// <summary>
/// Provides deterministic structural value equality, hash-code computation, and zero-allocation snapshotting
/// for immutable domain Value Objects tracked by Entity Framework Core.
/// </summary>
/// <typeparam name="T">The immutable Value Object type.</typeparam>
public sealed class ValueObjectValueComparer<
    [DynamicallyAccessedMembers(
        DynamicallyAccessedMemberTypes.PublicMethods |
        DynamicallyAccessedMemberTypes.NonPublicMethods |
        DynamicallyAccessedMemberTypes.PublicProperties)] T> : ValueComparer<T>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ValueObjectValueComparer{T}"/> class.
    /// </summary>
    public ValueObjectValueComparer()
        : base(
            (left, right) => AreEqual(left, right),
            value => ComputeHashCode(value),
            value => value)
    {
    }

    private static bool AreEqual(T? left, T? right) =>
        EqualityComparer<T>.Default.Equals(left!, right!);

    private static int ComputeHashCode(T? value) =>
        value is null ? 0 : EqualityComparer<T>.Default.GetHashCode(value);
}
