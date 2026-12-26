// Copyright © Erickson Lopez. MIT License.
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents a job title, job role, or organizational position, normalized by collapsing excessive whitespace.
/// </summary>
/// <remarks>
/// Required, 2-120 characters, containing valid letters, digits, spaces, and punctuation.
/// </remarks>
public sealed record PositionTitle : StringValueObject<PositionTitle>
{
    private PositionTitle(string value) : base(value) { }

    /// <summary>
    /// Creates a new <see cref="PositionTitle"/> instance after validating and collapsing whitespace.
    /// </summary>
    /// <param name="value">The raw position or job title string.</param>
    /// <returns>A <see cref="Result{PositionTitle}"/> containing the created instance or a validation error.</returns>
    public static Result<PositionTitle> Create(string? value)
    {
        return StringPipeline.Required(value, nameof(PositionTitle), 2, 120,
            static n => new PositionTitle(n), StringPipeline.NormalizeBusinessName,
            StringPipeline.BusinessNamePattern,
            "Position title must contain valid letters, digits, spaces, and punctuation.");
    }
}


