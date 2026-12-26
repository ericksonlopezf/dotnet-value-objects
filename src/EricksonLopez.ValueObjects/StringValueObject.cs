// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Provides a base record for value objects whose encapsulated state is a single normalized string.
/// </summary>
/// <remarks>
/// Eliminates boilerplate by inheriting value equality, ordinal comparison semantics, and string representation from <see cref="SingleValueObject{TSelf, TValue}"/>.
/// </remarks>
/// <typeparam name="TSelf">
/// The concrete string value object type deriving from this base.
/// <para>
/// This type parameter is annotated with
/// <see cref="DynamicallyAccessedMemberTypes.All"/> to ensure full
/// Native AOT and trimmer compatibility. Deriving types must be concrete, non-abstract records.
/// </para>
/// </typeparam>
public abstract record StringValueObject<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TSelf> : SingleValueObject<TSelf, string>
    where TSelf : StringValueObject<TSelf>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="StringValueObject{TSelf}"/> class,
    /// explicitly normalizing the string to Unicode FormC to prevent canonicalization vulnerabilities,
    /// rejecting unpaired UTF-16 surrogates, and enforcing a hard 20,000 character maximum limit against Large Object Heap (LOH) exhaustion.
    /// </summary>
    /// <param name="value">The raw string value to encapsulate and normalize.</param>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The string exceeds 20,000 characters or contains unpaired UTF-16 surrogates.</exception>
    protected StringValueObject(string value)
        : this(value, normalizeUnicode: true)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="StringValueObject{TSelf}"/> class with optional Unicode FormC normalization,
    /// rejecting unpaired UTF-16 surrogates and enforcing a hard 20,000 character maximum limit against Large Object Heap (LOH) exhaustion.
    /// </summary>
    /// <param name="value">The string value to encapsulate.</param>
    /// <param name="normalizeUnicode">If <see langword="true"/>, normalizes <paramref name="value"/> to <see cref="NormalizationForm.FormC"/>; if <see langword="false"/>, stores the validated string verbatim.</param>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The string exceeds 20,000 characters or contains unpaired UTF-16 surrogates.</exception>
    protected StringValueObject(string value, bool normalizeUnicode)
        : base(ValidateAndNormalizeBase(value, normalizeUnicode))
    {
    }

    private static string ValidateAndNormalizeBase(string value, bool normalizeUnicode)
    {
        ArgumentNullException.ThrowIfNull(value, nameof(value));

        if (value.Length > 20_000)
        {
            throw new ArgumentException("Value exceeds the maximum allowed length of 20,000 characters to prevent memory exhaustion.", nameof(value));
        }

        if (StringPipeline.ContainsUnpairedSurrogate(value.AsSpan()))
        {
            throw new ArgumentException("Value contains malformed unpaired UTF-16 surrogate code units.", nameof(value));
        }

        if (!normalizeUnicode || value.IsNormalized(NormalizationForm.FormC))
        {
            return value;
        }

        string normalized = value.Normalize(NormalizationForm.FormC);
        if (normalized.Length > 20_000)
        {
            throw new ArgumentException("Normalized value exceeds the maximum allowed length of 20,000 characters.", nameof(value));
        }

        return normalized;
    }
}
