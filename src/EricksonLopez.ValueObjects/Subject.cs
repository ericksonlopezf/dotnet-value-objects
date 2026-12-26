// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents a single-line subject, title, or topic for messages, tickets, and notifications.
/// Rejects embedded CR/LF/NEL/LS/PS line breaks to prevent SMTP/HTTP header injection.
/// </summary>
public sealed record Subject : StringValueObject<Subject>
{
    private Subject(string value) : base(value) { }

    /// <summary>
    /// Creates a new <see cref="Subject"/> instance after rejecting line-break injection characters and collapsing horizontal whitespace.
    /// </summary>
    /// <param name="value">The raw subject line string.</param>
    /// <returns>A <see cref="Result{Subject}"/> containing the created instance or a validation error.</returns>
    public static Result<Subject> Create(string? value)
    {
        if (value is not null && ContainsLineBreak(value.AsSpan()))
        {
            return Result<Subject>.Failure(Error.Validation(
                "Subject.ControlCharacters",
                "Subject must be a single line and cannot contain carriage return or newline characters."));
        }

        return StringPipeline.Required(value, nameof(Subject), 1, 250,
            static n => new Subject(n), StringPipeline.CollapseWhitespace);
    }

    private static bool ContainsLineBreak(ReadOnlySpan<char> span)
    {
        for (int i = 0; i < span.Length; i++)
        {
            if (span[i] is '\r' or '\n' or '\u0085' or '\u2028' or '\u2029')
            {
                return true;
            }
        }

        return false;
    }
}
