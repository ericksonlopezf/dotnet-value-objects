// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Text.RegularExpressions;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents a software license key formatted as grouped uppercase alphanumeric segments separated by hyphens.
/// </summary>
[SensitiveData(mask: "XXXX-XXXX-XXXX")]
[DebuggerDisplay("{ToMaskedString(),nq}")]
public sealed partial record LicenseKey : StringValueObject<LicenseKey>
{
    [GeneratedRegex(@"^[A-Z0-9]{4,8}(-[A-Z0-9]{4,8}){1,8}$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 250)]
    private static partial Regex LicenseKeyPattern();

    /// <inheritdoc/>
    protected override bool IsSensitive => true;

    /// <inheritdoc/>
    protected override string Mask => Masked();

    private LicenseKey(string value) : base(value, normalizeUnicode: false) { }

    /// <summary>
    /// Creates a new <see cref="LicenseKey"/> instance after validating format and normalizing to uppercase.
    /// </summary>
    /// <param name="value">The raw license key string.</param>
    /// <returns>A <see cref="Result{LicenseKey}"/> containing the created instance or a validation error.</returns>
    public static Result<LicenseKey> Create(string? value)
    {
        return StringPipeline.Required(value, nameof(LicenseKey), 9, 80,
            static n => new LicenseKey(n),
            static raw => raw.Trim().ToUpperInvariant(),
            LicenseKeyPattern(),
            "License key must use grouped uppercase letters and digits separated by hyphens.");
    }

    /// <inheritdoc/>
    protected override bool ValueEquals(string left, string right) =>
        StringPipeline.FixedTimeEquals(left, right);

    /// <summary>
    /// Compares the current instance with another <see cref="LicenseKey"/> using branchless constant-time ordinal ordering.
    /// </summary>
    /// <param name="other">The other license key instance to compare against.</param>
    /// <returns>A value indicating the relative order of the license keys being compared.</returns>
    public override int CompareTo(LicenseKey? other)
    {
        if (other is null) return 1;
        if (ReferenceEquals(this, other)) return 0;
        return StringPipeline.FixedTimeCompareTo(Value, other.Value);
    }

    /// <inheritdoc/>
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);

    /// <summary>
    /// Returns a masked version of the license key redacting at least half of the key characters without revealing complete 2-segment keys.
    /// </summary>
    /// <returns>The masked license key string.</returns>
    public string Masked()
    {
        int firstDash = Value.IndexOf('-');
        int lastDash = Value.LastIndexOf('-');
        if (firstDash == lastDash && firstDash > 0)
        {
            int visiblePrefix = firstDash >= 4 ? 2 : 1;
            string maskedFirst = string.Concat(Value.AsSpan(0, visiblePrefix), new string('*', firstDash - visiblePrefix).AsSpan());
            string maskedSecond = new('*', Value.Length - firstDash - 1);
            return $"{maskedFirst}-{maskedSecond}";
        }

        return string.Concat("XXXX-XXXX-", Value.AsSpan(lastDash + 1));
    }

    /// <summary>
    /// Returns a masked version of the license key for diagnostic logging per ADR-013.
    /// </summary>
    /// <returns>The masked license key string.</returns>
    public string ToMaskedString() => Masked();
}
