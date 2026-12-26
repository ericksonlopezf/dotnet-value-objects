// Copyright © Erickson Lopez. MIT License.
using System.Diagnostics.CodeAnalysis;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Defines the supported output languages for currency amount-to-words decomposition.
/// </summary>
[SuppressMessage("Design", "CA1008:Enums should have zero value", Justification = "Uses standard Windows LCID codes for Spanish (1034) and English (1033).")]
public enum CurrencyLanguage
{
    /// <summary>
    /// Spanish (Dominican Pesos - DOP), LCID 1034.
    /// </summary>
    Spanish = 1034,

    /// <summary>
    /// English (US Dollars - USD), LCID 1033.
    /// </summary>
    English = 1033
}
