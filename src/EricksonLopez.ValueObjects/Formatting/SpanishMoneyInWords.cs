// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Formatting;

/// <summary>
/// Deterministic formatter converting non-negative monetary amounts up to <c>999,999,999,999.99</c>
/// into formal legal Spanish fiscal literals (e.g., <c>UN MILLON DOSCIENTOS MIL PESOS DOMINICANOS CON 50/100</c>)
/// for checks, e-CF invoices, thermal receipts, and commercial contracts.
/// </summary>
public static class SpanishMoneyInWords
{
    /// <summary>Represents the maximum supported monetary amount (<c>999,999,999,999.99</c>).</summary>
    public const decimal MaxSupportedAmount = 999_999_999_999.99m;

    private static readonly string[] Units =
    [
        "", "UN", "DOS", "TRES", "CUATRO", "CINCO", "SEIS", "SIETE", "OCHO", "NUEVE",
        "DIEZ", "ONCE", "DOCE", "TRECE", "CATORCE", "QUINCE", "DIECISEIS", "DIECISIETE", "DIECIOCHO", "DIECINUEVE",
        "VEINTE", "VEINTIUN", "VEINTIDOS", "VEINTITRES", "VEINTICUATRO", "VEINTICINCO", "VEINTISEIS", "VEINTISIETE", "VEINTIOCHO", "VEINTINUEVE"
    ];

    private static readonly string[] Tens =
    [
        "", "DIEZ", "VEINTE", "TREINTA", "CUARENTA", "CINCUENTA", "SESENTA", "SETENTA", "OCHENTA", "NOVENTA"
    ];

    private static readonly string[] Hundreds =
    [
        "", "CIENTO", "DOSCIENTOS", "TRESCIENTOS", "CUATROCIENTOS", "QUINIENTOS", "SEISCIENTOS", "SETECIENTOS", "OCHOCIENTOS", "NOVECIENTOS"
    ];

    /// <summary>
    /// Formats a validated <see cref="Money"/> value into legal Spanish words using its ISO currency profile.
    /// </summary>
    /// <param name="money">The initialized non-negative monetary value.</param>
    /// <param name="includeSonPrefix">When <see langword="true"/>, prepends <c>SON: </c>.</param>
    /// <returns>A <see cref="Result{String}"/> containing the formatted Spanish literal or an error.</returns>
    public static Result<string> Format(Money money, bool includeSonPrefix = false)
    {
        if (!money.IsInitialized)
        {
            return Result<string>.Failure(Error.Validation(
                "SpanishMoneyInWords.UninitializedMoney", "Cannot format an uninitialized Money value."));
        }

        CurrencyLiteralProfile profile = CurrencyLiteralProfile.ResolveOrDefault(money.Currency.Value);
        return Format(money.Amount, profile, includeSonPrefix);
    }

    /// <summary>
    /// Formats a non-negative <see cref="decimal"/> amount into legal Spanish words using the specified <see cref="CurrencyLiteralProfile"/>.
    /// </summary>
    /// <param name="amount">The non-negative amount (&lt;= <see cref="MaxSupportedAmount"/>).</param>
    /// <param name="profile">The currency label profile (defaults to <see cref="CurrencyLiteralProfile.DOP"/> if uninitialized).</param>
    /// <param name="includeSonPrefix">When <see langword="true"/>, prepends <c>SON: </c>.</param>
    /// <returns>A <see cref="Result{String}"/> containing the formatted Spanish literal or an error.</returns>
    public static Result<string> Format(
        decimal amount,
        CurrencyLiteralProfile profile = default,
        bool includeSonPrefix = false)
    {
        if (amount < 0m)
        {
            return Result<string>.Failure(Error.Validation(
                "SpanishMoneyInWords.NegativeAmount", "Monetary amount cannot be negative for legal Spanish check/invoice literals."));
        }

        decimal rounded = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (rounded > MaxSupportedAmount)
        {
            return Result<string>.Failure(Error.Validation(
                "SpanishMoneyInWords.AmountOutOfRange", "Monetary amount exceeds maximum supported value of 999,999,999,999.99."));
        }

        CurrencyLiteralProfile effectiveProfile = profile.IsInitialized ? profile : CurrencyLiteralProfile.DOP;
        long integerPart = (long)Math.Truncate(rounded);
        int cents = (int)Math.Round((rounded - integerPart) * 100m, 0, MidpointRounding.AwayFromZero);
        if (cents >= 100)
        {
            cents = 0;
            integerPart++;
        }

        string words = integerPart == 0 ? "CERO" : ConvertIntegerToSpanish(integerPart);
        string currencyLabel = integerPart == 1 ? effectiveProfile.SingularLabel : effectiveProfile.PluralLabel;
        string preposition = integerPart >= 1_000_000L && (integerPart % 1_000_000L) == 0L ? " DE " : " ";
        string centsFormatted = cents.ToString("00", CultureInfo.InvariantCulture);

        string body = $"{words}{preposition}{currencyLabel} CON {centsFormatted}/100";
        return Result<string>.Success(includeSonPrefix ? $"SON: {body}" : body);
    }

    private static string ConvertIntegerToSpanish(long number)
    {
        if (number == 0)
        {
            return string.Empty;
        }

        if (number == 100)
        {
            return "CIEN";
        }

        if (number < 30)
        {
            return Units[number];
        }

        if (number < 100)
        {
            long ten = number / 10;
            long rem = number % 10;
            return rem == 0 ? Tens[ten] : $"{Tens[ten]} Y {Units[rem]}";
        }

        if (number < 1_000)
        {
            long hundred = number / 100;
            long rem = number % 100;
            return rem == 0 ? Hundreds[hundred] : $"{Hundreds[hundred]} {ConvertIntegerToSpanish(rem)}";
        }

        if (number < 1_000_000)
        {
            long thousands = number / 1_000;
            long rem = number % 1_000;
            string prefix = thousands == 1 ? "MIL" : $"{ConvertIntegerToSpanish(thousands)} MIL";
            return rem == 0 ? prefix : $"{prefix} {ConvertIntegerToSpanish(rem)}";
        }

        long millions = number / 1_000_000;
        long remMillions = number % 1_000_000;
        string millionPrefix = millions == 1 ? "UN MILLON" : $"{ConvertIntegerToSpanish(millions)} MILLONES";
        return remMillions == 0 ? millionPrefix : $"{millionPrefix} {ConvertIntegerToSpanish(remMillions)}";
    }
}
