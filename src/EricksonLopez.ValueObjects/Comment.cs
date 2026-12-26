// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using System.Text;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents a collaborative comment or remark on tasks, tickets, and domain entities.
/// </summary>
public sealed record Comment : StringValueObject<Comment>
{
    private const int MaxChars = 5000;
    private const int PreAllocationCeiling = 20_000;

    private Comment(string value) : base(value, normalizeUnicode: false) { }

    /// <summary>
    /// Creates a new <see cref="Comment"/> instance after trimming, normalizing Unicode FormC, and validating.
    /// </summary>
    /// <param name="value">The raw comment text.</param>
    /// <returns>A <see cref="Result{Comment}"/> containing the created instance or a validation error.</returns>
    public static Result<Comment> Create(string? value)
    {
        if (value is null || string.IsNullOrWhiteSpace(value))
        {
            return Result<Comment>.Failure(Error.Validation(
                "Comment.Required", "Comment is required."));
        }

        if (value.Length > PreAllocationCeiling)
        {
            return Result<Comment>.Failure(Error.Validation(
                "Comment.TooLong", "Comment must not exceed 5,000 characters."));
        }

        ReadOnlySpan<char> trimmedSpan = value.AsSpan().Trim();
        if (StringPipeline.ContainsUnpairedSurrogate(trimmedSpan) || ContainsInvalidControlCharacters(trimmedSpan))
        {
            return Result<Comment>.Failure(Error.Validation(
                "Comment.ControlCharacters", "Comment contains invalid control characters."));
        }

        string trimmed = trimmedSpan.ToString();
        string normalized = trimmed.IsNormalized(NormalizationForm.FormC)
            ? trimmed
            : trimmed.Normalize(NormalizationForm.FormC);

        if (normalized.Length > MaxChars)
        {
            return Result<Comment>.Failure(Error.Validation(
                "Comment.TooLong", "Comment must not exceed 5,000 characters."));
        }

        return Result<Comment>.Success(new Comment(normalized));
    }

    private static bool ContainsInvalidControlCharacters(ReadOnlySpan<char> span)
    {
        for (int i = 0; i < span.Length; i++)
        {
            char c = span[i];
            if (c <= 0x007F)
            {
                if ((c < 0x0020 && c is not '\r' and not '\n' and not '\t') || c == 0x007F)
                {
                    return true;
                }

                continue;
            }

            if (char.IsControl(c))
            {
                return true;
            }

            UnicodeCategory category = char.GetUnicodeCategory(c);
            if (category is UnicodeCategory.Format or UnicodeCategory.OtherNotAssigned)
            {
                return true;
            }
        }

        return false;
    }
}
