// Copyright © Erickson Lopez. MIT License.
using System.Diagnostics;
using System.Text.RegularExpressions;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents an international passport identifier, normalized to uppercase.
/// </summary>
/// <remarks>
/// Required, 5-20 uppercase alphanumeric characters.
/// </remarks>
[SensitiveData(mask: "XXXXXXXXX")]
[DebuggerDisplay("{" + nameof(ToString) + "()}")]
public sealed partial record PassportNumber : StringValueObject<PassportNumber>
{
    /// <inheritdoc/>
    protected override bool IsSensitive => true;
    /// <inheritdoc/>
    protected override string Mask => "XXXXXXXXX";

    [GeneratedRegex(@"^[A-Z0-9]{5,20}$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 250)]
    private static partial Regex PassportPattern();

    private PassportNumber(string value) : base(value) { }

    /// <summary>
    /// Creates a new <see cref="PassportNumber"/> instance after validating and normalizing to uppercase.
    /// </summary>
    /// <param name="value">The raw passport number string.</param>
    /// <returns>A <see cref="Result{PassportNumber}"/> containing the created instance or a validation error.</returns>
    public static Result<PassportNumber> Create(string? value)
    {
        return StringPipeline.Required(value, nameof(PassportNumber), 5, 20,
            static n => new PassportNumber(n), StringPipeline.NormalizeTrimUpper,
            PassportPattern(),
            "Passport number must contain between 5 and 20 alphanumeric characters.");
    }
}


