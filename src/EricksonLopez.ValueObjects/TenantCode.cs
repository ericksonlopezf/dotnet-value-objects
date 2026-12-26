// Copyright © Erickson Lopez. MIT License.
using System.Text.RegularExpressions;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents a DNS-friendly tenant identifier in a multi-tenant system, normalized to lowercase.
/// </summary>
/// <remarks>
/// Accepts 3-64 lowercase ASCII letters, digits, and hyphens, starting and ending with a letter or digit.
/// </remarks>
public sealed partial record TenantCode : StringValueObject<TenantCode>
{
    [GeneratedRegex(@"^[a-z0-9][a-z0-9-]{1,62}[a-z0-9]$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 250)]
    private static partial Regex TenantCodePattern();

    /// <summary>Gets a value indicating whether this tenant code fits within a single 63-octet RFC 1035 DNS subdomain label.</summary>
    public bool IsValidDnsSubdomain => Value.Length <= 63;

    private TenantCode(string value) : base(value) { }

    /// <summary>
    /// Creates a new <see cref="TenantCode"/> instance after validating DNS format and normalizing to lowercase.
    /// </summary>
    /// <param name="value">The raw tenant code string.</param>
    /// <returns>A <see cref="Result{TenantCode}"/> containing the created instance or a validation error.</returns>
    public static Result<TenantCode> Create(string? value)
    {
        return StringPipeline.Required(value, nameof(TenantCode), 3, 64,
            static n => new TenantCode(n),
            static raw => raw.Trim().ToLowerInvariant(),
            TenantCodePattern(),
            "Tenant code must be DNS-friendly lowercase text using letters, digits, and hyphens.");
    }
}


