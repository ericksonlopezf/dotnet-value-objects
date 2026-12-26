// Copyright © Erickson Lopez. MIT License.
namespace EricksonLopez.ValueObjects.Attributes;

using System;
using System.ComponentModel;

/// <summary>
/// Backward-compatible binary alias for <see cref="EricksonLopez.ValueObjects.RegulatoryRuleAttribute"/>.
/// Prefer <see cref="EricksonLopez.ValueObjects.RegulatoryRuleAttribute"/> in new code.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
[AttributeUsage(AttributeTargets.Struct | AttributeTargets.Class, Inherited = false, AllowMultiple = true)]
public sealed class RegulatoryRuleAttribute : EricksonLopez.ValueObjects.RegulatoryRuleAttribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RegulatoryRuleAttribute"/> class.
    /// </summary>
    /// <param name="ruleId">The formal identifier of the regulatory rule.</param>
    public RegulatoryRuleAttribute(string ruleId) : base(ruleId)
    {
    }
}
