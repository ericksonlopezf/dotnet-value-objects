// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using System.Text;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents a rich or multiline message body for emails, CRM communications, and notifications.
/// </summary>
public sealed record MessageBody : StringValueObject<MessageBody>
{
    private const int MaxChars = 20_000;
    private const int PreAllocationCeiling = 40_000;

    private MessageBody(string value) : base(value, normalizeUnicode: false) { }

    /// <summary>
    /// Creates a new <see cref="MessageBody"/> instance after trimming, normalizing Unicode FormC, and validating.
    /// </summary>
    /// <param name="value">The raw message body text.</param>
    /// <returns>A <see cref="Result{MessageBody}"/> containing the created instance or a validation error.</returns>
    public static Result<MessageBody> Create(string? value)
    {
        if (value is null || string.IsNullOrWhiteSpace(value))
        {
            return Result<MessageBody>.Failure(Error.Validation(
                "MessageBody.Required", "Message body is required."));
        }

        if (value.Length > PreAllocationCeiling)
        {
            return Result<MessageBody>.Failure(Error.Validation(
                "MessageBody.TooLong", "Message body must not exceed 20,000 characters."));
        }

        ReadOnlySpan<char> trimmedSpan = value.AsSpan().Trim();
        if (StringPipeline.ContainsUnpairedSurrogate(trimmedSpan) || ContainsInvalidControlCharacters(trimmedSpan))
        {
            return Result<MessageBody>.Failure(Error.Validation(
                "MessageBody.ControlCharacters", "Message body contains invalid control characters."));
        }

        string trimmed = trimmedSpan.ToString();
        string normalized = trimmed.IsNormalized(NormalizationForm.FormC)
            ? trimmed
            : trimmed.Normalize(NormalizationForm.FormC);

        if (normalized.Length > MaxChars)
        {
            return Result<MessageBody>.Failure(Error.Validation(
                "MessageBody.TooLong", "Message body must not exceed 20,000 characters."));
        }

        return Result<MessageBody>.Success(new MessageBody(normalized));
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
