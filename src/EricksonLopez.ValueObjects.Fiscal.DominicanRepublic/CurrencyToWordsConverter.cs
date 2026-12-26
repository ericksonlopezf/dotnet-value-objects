// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Provides currency-to-words decomposition (amount-to-words)
/// in Spanish (DOP - Dominican Pesos) and English (USD - US Dollars).
/// </summary>
public static class CurrencyToWordsConverter
{
    /// <summary>
    /// Converts a numeric monetary amount into formal written words for checks and fiscal documents.
    /// </summary>
    /// <param name="amount">The numeric amount to spell out.</param>
    /// <param name="language">Spanish (default) or English.</param>
    /// <param name="bankFormatWithAsterisks">Whether to wrap the text in <c>*** {TEXT} ***</c> for bank check vouchers.</param>
    /// <returns>The formatted amount in words.</returns>
    public static string Convert(
        decimal amount,
        CurrencyLanguage language = CurrencyLanguage.Spanish,
        bool bankFormatWithAsterisks = true)
    {
        decimal absAmount = Math.Abs(amount);
        long integerPart = (long)Math.Floor(absAmount);
        int cents = (int)Math.Round((absAmount - integerPart) * 100m, 0, MidpointRounding.AwayFromZero);
        if (cents >= 100)
        {
            cents = 0;
            integerPart++;
        }

        bool isNegative = amount < 0m && (integerPart > 0L || cents > 0);
        string result;
        if (language == CurrencyLanguage.English)
        {
            string prefix = isNegative ? "MINUS " : string.Empty;
            string words = NumberToWordsEnglish(integerPart);
            string currency = integerPart == 1L ? "US DOLLAR" : "US DOLLARS";
            result = string.Create(CultureInfo.InvariantCulture, $"{prefix}{words} {currency} AND {cents:00}/100");
        }
        else
        {
            string prefix = isNegative ? "MENOS " : string.Empty;
            string words = NumberToWordsSpanish(integerPart);
            string currency = integerPart == 1L
                ? "PESO"
                : (integerPart >= 1_000_000L && integerPart % 1_000_000L == 0L ? "DE PESOS" : "PESOS");
            result = string.Create(CultureInfo.InvariantCulture, $"{prefix}{words} {currency} CON {cents:00}/100 CENTAVOS");
        }

        if (bankFormatWithAsterisks)
        {
            result = $"*** {result.Trim()} ***";
        }

        return result;
    }

    private static string NumberToWordsSpanish(long number)
    {
        if (number == 0L)
        {
            return "CERO";
        }

        if (number >= 1_000_000_000_000L)
        {
            long trillions = number / 1_000_000_000_000L;
            long remainder = number % 1_000_000_000_000L;
            string bStr = trillions == 1L ? "UN BILLON" : NumberToWordsSpanish(trillions) + " BILLONES";
            return remainder == 0L ? bStr : bStr + " " + NumberToWordsSpanish(remainder);
        }

        if (number >= 1_000_000L)
        {
            long millions = number / 1_000_000L;
            long remainder = number % 1_000_000L;
            string mStr = millions == 1L ? "UN MILLON" : NumberToWordsSpanish(millions) + " MILLONES";
            return remainder == 0L ? mStr : mStr + " " + NumberToWordsSpanish(remainder);
        }

        if (number >= 1_000L)
        {
            long thousands = number / 1_000L;
            long remainder = number % 1_000L;
            string kStr = thousands == 1L ? "MIL" : NumberToWordsSpanish(thousands) + " MIL";
            return remainder == 0L ? kStr : kStr + " " + NumberToWordsSpanish(remainder);
        }

        if (number >= 100L)
        {
            if (number == 100L)
            {
                return "CIEN";
            }

            long hundreds = number / 100L;
            long remainder = number % 100L;
            string[] hundredNames = ["", "CIENTO", "DOSCIENTOS", "TRESCIENTOS", "CUATROCIENTOS", "QUINIENTOS", "SEISCIENTOS", "SETECIENTOS", "OCHOCIENTOS", "NOVECIENTOS"];
            return hundredNames[hundreds] + (remainder > 0L ? " " + NumberToWordsSpanish(remainder) : string.Empty);
        }

        if (number >= 20L)
        {
            string[] tens = ["", "", "VEINTE", "TREINTA", "CUARENTA", "CINCUENTA", "SESENTA", "SETENTA", "OCHENTA", "NOVENTA"];
            long d = number / 10L;
            long u = number % 10L;
            if (d == 2L && u > 0L)
            {
                string[] twentyNames = ["", "VEINTIUN", "VEINTIDOS", "VEINTITRES", "VEINTICUATRO", "VEINTICINCO", "VEINTISEIS", "VEINTISIETE", "VEINTIOCHO", "VEINTINUEVE"];
                return twentyNames[u];
            }

            return tens[d] + (u > 0L ? " Y " + NumberToWordsSpanish(u) : string.Empty);
        }

        if (number >= 10L)
        {
            string[] teens = ["DIEZ", "ONCE", "DOCE", "TRECE", "CATORCE", "QUINCE", "DIECISEIS", "DIECISIETE", "DIECIOCHO", "DIECINUEVE"];
            return teens[number - 10L];
        }

        string[] ones = ["", "UN", "DOS", "TRES", "CUATRO", "CINCO", "SEIS", "SIETE", "OCHO", "NUEVE"];
        return ones[number];
    }

    private static string NumberToWordsEnglish(long number)
    {
        if (number == 0L)
        {
            return "ZERO";
        }

        if (number >= 1_000_000_000_000L)
        {
            long tr = number / 1_000_000_000_000L;
            long r = number % 1_000_000_000_000L;
            return NumberToWordsEnglish(tr) + " TRILLION" + (r > 0L ? " " + NumberToWordsEnglish(r) : string.Empty);
        }

        if (number >= 1_000_000_000L)
        {
            long b = number / 1_000_000_000L;
            long r = number % 1_000_000_000L;
            return NumberToWordsEnglish(b) + " BILLION" + (r > 0L ? " " + NumberToWordsEnglish(r) : string.Empty);
        }

        if (number >= 1_000_000L)
        {
            long m = number / 1_000_000L;
            long r = number % 1_000_000L;
            return NumberToWordsEnglish(m) + " MILLION" + (r > 0L ? " " + NumberToWordsEnglish(r) : string.Empty);
        }

        if (number >= 1_000L)
        {
            long k = number / 1_000L;
            long r = number % 1_000L;
            return NumberToWordsEnglish(k) + " THOUSAND" + (r > 0L ? " " + NumberToWordsEnglish(r) : string.Empty);
        }

        if (number >= 100L)
        {
            long h = number / 100L;
            long r = number % 100L;
            return NumberToWordsEnglish(h) + " HUNDRED" + (r > 0L ? " AND " + NumberToWordsEnglish(r) : string.Empty);
        }

        if (number >= 20L)
        {
            string[] tens = ["", "", "TWENTY", "THIRTY", "FORTY", "FIFTY", "SIXTY", "SEVENTY", "EIGHTY", "NINETY"];
            long t = number / 10L;
            long u = number % 10L;
            return tens[t] + (u > 0L ? "-" + NumberToWordsEnglish(u) : string.Empty);
        }

        if (number >= 10L)
        {
            string[] teens = ["TEN", "ELEVEN", "TWELVE", "THIRTEEN", "FOURTEEN", "FIFTEEN", "SIXTEEN", "SEVENTEEN", "EIGHTEEN", "NINETEEN"];
            return teens[number - 10L];
        }

        string[] ones = ["", "ONE", "TWO", "THREE", "FOUR", "FIVE", "SIX", "SEVEN", "EIGHT", "NINE"];
        return ones[number];
    }
}
