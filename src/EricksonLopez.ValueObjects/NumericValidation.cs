// Copyright © Erickson Lopez. MIT License.
namespace EricksonLopez.ValueObjects;

/// <summary>
/// Provides validation and canonicalization routines for numeric value objects.
/// </summary>
internal static class NumericValidation
{
    /// <summary>
    /// Determines whether the specified decimal value has at most the permitted decimal scale.
    /// Evaluates effective mathematical scale, accounting for trailing representation zeros.
    /// </summary>
    /// <param name="value">The decimal value to evaluate.</param>
    /// <param name="maxScale">The maximum allowable number of decimal places.</param>
    /// <returns><see langword="true"/> if the scale of <paramref name="value"/> is less than or equal to <paramref name="maxScale"/>; otherwise, <see langword="false"/>.</returns>
    public static bool IsScaleAtMost(decimal value, int maxScale)
    {
        if (value.Scale <= maxScale)
        {
            return true;
        }

        return decimal.Round(value, maxScale) == value;
    }

    /// <summary>
    /// Computes the minimum decimal scale (<c>0</c>..<paramref name="maxScale"/>) required to represent <paramref name="value"/> without fractional loss, stripping trailing zeros.
    /// </summary>
    /// <param name="value">The decimal value to inspect.</param>
    /// <param name="maxScale">The maximum scale bound to evaluate (defaults to 6).</param>
    /// <returns>An integer between <c>0</c> and <paramref name="maxScale"/>.</returns>
    public static int GetEffectiveScale(decimal value, int maxScale = 6)
    {
        if (value == 0m || maxScale <= 0)
        {
            return 0;
        }

        int rawScale = value.Scale;
        if (rawScale == 0)
        {
            return 0;
        }

        int limit = rawScale < maxScale ? rawScale : maxScale;

        for (int scale = 0; scale < limit; scale++)
        {
            if (decimal.Round(value, scale) == value)
            {
                return scale;
            }
        }

        return limit;
    }

    /// <summary>
    /// Canonicalizes decimal zero so negative zero (<c>-0.00m</c>) never retains a negative sign bit or divergent scale.
    /// </summary>
    /// <param name="value">The decimal value to normalize.</param>
    /// <returns><c>0m</c> when <paramref name="value"/> equals zero; otherwise, <paramref name="value"/>.</returns>
    public static decimal NormalizeZero(decimal value) => value == 0m ? 0m : value;
}
