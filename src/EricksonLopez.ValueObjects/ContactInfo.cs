// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents validated corporate or customer contact channels (email, primary/secondary phone, and HTTP/HTTPS website),
/// preventing invalid addresses and dangerous URI schemes (<c>javascript:</c>, <c>data:</c>, <c>file:</c>) from entering domain aggregates.
/// </summary>
[SensitiveData]
[DebuggerDisplay("{ToMaskedString(),nq}")]
public readonly record struct ContactInfo : IValueObject<ContactInfo>, IEquatable<ContactInfo>
{
    /// <summary>Gets an empty initialized <see cref="ContactInfo"/> with no contact channels set.</summary>
    public static ContactInfo Empty => new(null, null, null, null, isInitialized: true);

    /// <summary>Gets the validated email address, if provided.</summary>
    public Email? Email { get; }

    /// <summary>Gets the validated primary phone number, if provided.</summary>
    public PhoneNumber? Phone { get; }

    /// <summary>Gets the validated secondary or mobile phone number, if provided.</summary>
    public PhoneNumber? SecondaryPhone { get; }

    /// <summary>Gets the validated normalized <c>http</c> or <c>https</c> website URL, if provided.</summary>
    public string? Website { get; }

    /// <summary>Gets a value indicating whether this struct was initialized via <see cref="Create"/> or <see cref="Empty"/>.</summary>
    public bool IsInitialized { get; }

    /// <summary>Gets a value indicating whether at least one contact channel is populated.</summary>
    public bool HasAnyContact => Email is not null || Phone is not null || SecondaryPhone is not null || !string.IsNullOrEmpty(Website);

    /// <summary>Gets the preferred primary phone number (<see cref="Phone"/> if present, otherwise <see cref="SecondaryPhone"/>).</summary>
    public PhoneNumber? PrimaryPhone => Phone ?? SecondaryPhone;

    private ContactInfo(
        Email? email,
        PhoneNumber? phone,
        PhoneNumber? secondaryPhone,
        string? website,
        bool isInitialized)
    {
        Email = email;
        Phone = phone;
        SecondaryPhone = secondaryPhone;
        Website = website;
        IsInitialized = isInitialized;
    }

    /// <summary>
    /// Creates a validated <see cref="ContactInfo"/> instance from optional email, primary/secondary phone numbers, and HTTP/HTTPS website.
    /// </summary>
    /// <param name="email">Optional email address.</param>
    /// <param name="phone">Optional primary phone number.</param>
    /// <param name="secondaryPhone">Optional secondary/mobile phone number.</param>
    /// <param name="website">Optional HTTP/HTTPS website URL.</param>
    /// <returns>A <see cref="Result{ContactInfo}"/> containing the validated contact channels or a structured error.</returns>
    public static Result<ContactInfo> Create(
        string? email = null,
        string? phone = null,
        string? secondaryPhone = null,
        string? website = null)
    {
        Email? emailVo = null;
        if (!string.IsNullOrWhiteSpace(email))
        {
            Result<Email> emailResult = EricksonLopez.ValueObjects.Email.Create(email!);
            if (emailResult.IsFailure)
            {
                return Result<ContactInfo>.Failure(emailResult.Error);
            }

            emailVo = emailResult.Value;
        }

        PhoneNumber? phoneVo = null;
        if (!string.IsNullOrWhiteSpace(phone))
        {
            Result<PhoneNumber> phoneResult = PhoneNumber.Create(phone);
            if (phoneResult.IsFailure)
            {
                return Result<ContactInfo>.Failure(Error.Validation(
                    "ContactInfo.InvalidPhone", phoneResult.Error.Description));
            }

            phoneVo = phoneResult.Value;
        }

        PhoneNumber? secondaryVo = null;
        if (!string.IsNullOrWhiteSpace(secondaryPhone))
        {
            Result<PhoneNumber> secResult = PhoneNumber.Create(secondaryPhone);
            if (secResult.IsFailure)
            {
                return Result<ContactInfo>.Failure(Error.Validation(
                    "ContactInfo.InvalidSecondaryPhone", secResult.Error.Description));
            }

            secondaryVo = secResult.Value;
        }

        string? normalizedWebsite = null;
        if (!string.IsNullOrWhiteSpace(website))
        {
            Result<string> webResult = ValidateAndNormalizeWebsite(website!);
            if (webResult.IsFailure)
            {
                return Result<ContactInfo>.Failure(webResult.Error);
            }

            normalizedWebsite = webResult.Value;
        }

        return Result<ContactInfo>.Success(
            new ContactInfo(emailVo, phoneVo, secondaryVo, normalizedWebsite, isInitialized: true));
    }

    /// <summary>
    /// Returns a copy of this <see cref="ContactInfo"/> with a newly validated email address.
    /// </summary>
    /// <param name="email">The new email address (or <see langword="null"/> to clear).</param>
    /// <returns>A <see cref="Result{ContactInfo}"/> with the updated email.</returns>
    public Result<ContactInfo> WithEmail(string? email)
        => Create(email, Phone?.Value, SecondaryPhone?.Value, Website);

    /// <summary>
    /// Returns a copy of this <see cref="ContactInfo"/> with a newly validated primary phone number.
    /// </summary>
    /// <param name="phone">The new primary phone number (or <see langword="null"/> to clear).</param>
    /// <returns>A <see cref="Result{ContactInfo}"/> with the updated phone number.</returns>
    public Result<ContactInfo> WithPhone(string? phone)
        => Create(Email?.Value, phone, SecondaryPhone?.Value, Website);

    /// <summary>
    /// Returns a copy of this <see cref="ContactInfo"/> with a newly validated secondary phone number.
    /// </summary>
    /// <param name="secondaryPhone">The new secondary phone number (or <see langword="null"/> to clear).</param>
    /// <returns>A <see cref="Result{ContactInfo}"/> with the updated secondary phone number.</returns>
    public Result<ContactInfo> WithSecondaryPhone(string? secondaryPhone)
        => Create(Email?.Value, Phone?.Value, secondaryPhone, Website);

    /// <summary>
    /// Returns a copy of this <see cref="ContactInfo"/> with a newly validated website URL.
    /// </summary>
    /// <param name="website">The new HTTP/HTTPS website URL (or <see langword="null"/> to clear).</param>
    /// <returns>A <see cref="Result{ContactInfo}"/> with the updated website URL.</returns>
    public Result<ContactInfo> WithWebsite(string? website)
        => Create(Email?.Value, Phone?.Value, SecondaryPhone?.Value, website);

    /// <summary>
    /// Returns a PII-redacted diagnostic representation of the contact channels per ADR-013.
    /// </summary>
    /// <returns>The masked contact summary, or <see cref="string.Empty"/> if no channels are populated.</returns>
    public string ToMaskedString()
    {
        if (!HasAnyContact)
        {
            return string.Empty;
        }

        string emailPart = Email is { } e ? e.ToMaskedString() : "-";
        string phonePart = PrimaryPhone is { } p ? p.ToMaskedString() : "-";
        return $"{emailPart} | {phonePart} | {Website ?? "-"}";
    }

    /// <inheritdoc />
    public override string ToString() => ToMaskedString();

    private static Result<string> ValidateAndNormalizeWebsite(string rawWebsite)
    {
        if (rawWebsite.Length > 2048)
        {
            return Result<string>.Failure(Error.Validation(
                "ContactInfo.InvalidWebsite", "Website URL must contain at most 2048 characters."));
        }

        if (StringPipeline.ContainsUnpairedSurrogate(rawWebsite.AsSpan()))
        {
            return Result<string>.Failure(Error.Validation(
                "ContactInfo.InvalidWebsite", "Website URL contains invalid Unicode characters."));
        }

        string trimmed = rawWebsite.Trim();
        if (StringPipeline.ContainsControlCharacters(trimmed.AsSpan()) || ContainsWhitespace(trimmed.AsSpan()))
        {
            return Result<string>.Failure(Error.Validation(
                "ContactInfo.InvalidWebsite", "Website URL cannot contain whitespace or control characters."));
        }

        // Distinguish scheme ("scheme:...") vs bare "host.com:8080"
        int colonIndex = trimmed.IndexOf(':');
        bool hasScheme = false;
        if (colonIndex > 0)
        {
            int slashIndex = trimmed.IndexOf('/');
            bool beforeSlash = slashIndex < 0 || colonIndex < slashIndex;
            bool looksLikeHostPort = beforeSlash &&
                                     trimmed.IndexOf('.', 0, colonIndex) > 0 &&
                                     IsPositivePortPrefix(trimmed.AsSpan(colonIndex + 1));
            hasScheme = !looksLikeHostPort;
        }
        else if (colonIndex == 0)
        {
            return Result<string>.Failure(Error.Validation(
                "ContactInfo.InvalidWebsite", "Website URL must be a valid absolute HTTP or HTTPS URI."));
        }

        string candidate = hasScheme ? trimmed : $"https://{trimmed}";
        if (!Uri.TryCreate(candidate, UriKind.Absolute, out Uri? uri) ||
            (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
             !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)) ||
            !string.IsNullOrEmpty(uri.UserInfo) ||
            string.IsNullOrWhiteSpace(uri.Host) ||
            !uri.Host.Contains('.'))
        {
            return Result<string>.Failure(Error.Validation(
                "ContactInfo.InvalidWebsite", "Website URL must be a valid absolute HTTP or HTTPS URI without embedded credentials."));
        }

        return Result<string>.Success(uri.AbsoluteUri);
    }

    private static bool IsPositivePortPrefix(ReadOnlySpan<char> afterColon)
    {
        if (afterColon.IsEmpty || !char.IsAsciiDigit(afterColon[0]))
        {
            return false;
        }

        int i = 0;
        while (i < afterColon.Length && afterColon[i] != '/' && afterColon[i] != '?' && afterColon[i] != '#')
        {
            if (!char.IsAsciiDigit(afterColon[i]))
            {
                return false;
            }

            i++;
        }

        return i is >= 1 and <= 5;
    }

    private static bool ContainsWhitespace(ReadOnlySpan<char> span)
    {
        for (int i = 0; i < span.Length; i++)
        {
            if (char.IsWhiteSpace(span[i]))
            {
                return true;
            }
        }

        return false;
    }
}
