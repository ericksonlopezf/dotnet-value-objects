// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents a generic text description Value Object for entities across bounded contexts,
/// suitable for product descriptions, task descriptions, and summaries.
/// </summary>
/// <remarks>
/// <para>Validation rules: required, 1–1000 characters, whitespace collapsed, and no control characters.</para>
/// </remarks>
public sealed record Description : StringValueObject<Description>
{
    private Description(string value) : base(value) { }

    /// <summary>
    /// Creates a new <see cref="Description"/> instance after validating and collapsing whitespace.
    /// </summary>
    /// <param name="value">The raw description string.</param>
    /// <returns>A <see cref="Result{Description}"/> containing the created instance or a validation error.</returns>
    public static Result<Description> Create(string? value)
    {
        return StringPipeline.Required(value, nameof(Description), 1, 1000,
            static n => new Description(n),
            StringPipeline.CollapseWhitespace);
    }
}





