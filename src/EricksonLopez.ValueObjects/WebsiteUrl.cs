// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents an absolute HTTP or HTTPS website URL devoid of embedded userinfo credentials.
/// </summary>
public sealed record WebsiteUrl : StringValueObject<WebsiteUrl>
{
    /// <summary>
    /// Gets the host component of the URL.
    /// </summary>
    public string Host { get; }

    private WebsiteUrl(string value, string host) : base(value)
    {
        Host = host;
    }

    /// <summary>
    /// Creates a validated <see cref="WebsiteUrl"/> instance from an absolute HTTP or HTTPS URL string.
    /// </summary>
    /// <param name="value">The raw website URL string.</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the validated website URL, or a validation failure.</returns>
    public static Result<WebsiteUrl> Create(string? value)
    {
        Result<string> normalized = StringPipeline.RequiredString(
            value,
            nameof(WebsiteUrl),
            8,
            2048,
            static raw => raw.Trim());

        if (normalized.IsFailure)
        {
            return Result<WebsiteUrl>.Failure(normalized.Error);
        }

        string candidate = normalized.Value;
        if (ContainsEmbeddedWhitespace(candidate.AsSpan()))
        {
            return Result<WebsiteUrl>.Failure(Error.Validation(
                "WebsiteUrl.InvalidFormat",
                "Website URL must be an absolute HTTP or HTTPS URL."));
        }

        if (LooksLikeBareHostWithPort(candidate.AsSpan()))
        {
            candidate = $"https://{candidate}";
        }

        if (!Uri.TryCreate(candidate, UriKind.Absolute, out Uri? uri) ||
            (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
             !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)) ||
            string.IsNullOrWhiteSpace(uri.Host))
        {
            return Result<WebsiteUrl>.Failure(Error.Validation(
                "WebsiteUrl.InvalidFormat",
                "Website URL must be an absolute HTTP or HTTPS URL."));
        }

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            return Result<WebsiteUrl>.Failure(Error.Validation(
                "WebsiteUrl.InvalidFormat",
                "Website URL cannot contain embedded credentials."));
        }

        return Result<WebsiteUrl>.Success(new WebsiteUrl(uri.AbsoluteUri, uri.Host));
    }

    private static bool ContainsEmbeddedWhitespace(ReadOnlySpan<char> span)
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

    private static bool LooksLikeBareHostWithPort(ReadOnlySpan<char> span)
    {
        if (span.IsEmpty || span[0] == '/' || span.IndexOf("://".AsSpan(), StringComparison.Ordinal) >= 0)
        {
            return false;
        }

        int colonIndex = span.IndexOf(':');
        if (colonIndex <= 0)
        {
            return false;
        }

        int slashIndex = span.IndexOf('/');
        if (slashIndex >= 0 && colonIndex > slashIndex)
        {
            return false;
        }

        ReadOnlySpan<char> hostPart = span[..colonIndex];
        if (!hostPart.Contains('.'))
        {
            return false;
        }

        ReadOnlySpan<char> afterColon = span[(colonIndex + 1)..];
        if (afterColon.IsEmpty || !char.IsAsciiDigit(afterColon[0]))
        {
            return false;
        }

        int portLen = 0;
        while (portLen < afterColon.Length && afterColon[portLen] is not ('/' or '?' or '#'))
        {
            if (!char.IsAsciiDigit(afterColon[portLen]))
            {
                return false;
            }

            portLen++;
        }

        return portLen is >= 1 and <= 5;
    }
}
