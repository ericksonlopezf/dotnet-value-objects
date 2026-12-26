// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Computes Dominican Republic statutory holidays and business days (Ley 139-97),
/// including statutory shifts to Monday (and the Art. 2 Labor Day Sunday-to-Monday rule) and Meeus/Jones/Butcher Easter dates.
/// </summary>
[RegulatoryRule("DO.MT.LEY139_97")]
public static class HolidayCalendarService
{
    private static readonly ConcurrentDictionary<int, ReadOnlyDictionary<DateTime, string>> YearlyCache = new();

    internal static void ClearCache() => YearlyCache.Clear();

    /// <summary>
    /// Calculates Easter Sunday for a given Gregorian year using the Meeus/Jones/Butcher algorithm.
    /// </summary>
    /// <param name="year">The Gregorian calendar year (1583–9999).</param>
    /// <returns>A <see cref="DateTime"/> representing Easter Sunday of the specified year.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="year"/> is outside the Gregorian range 1583 to 9999.</exception>
    public static DateTime CalculateEaster(int year)
    {
        if (year is < 1583 or > 9999)
        {
            throw new ArgumentOutOfRangeException(nameof(year), "Gregorian Easter calculation requires a year between 1583 and 9999.");
        }

        int a = year % 19;
        int b = year / 100;
        int c = year % 100;
        int d = b / 4;
        int e = b % 4;
        int f = (b + 8) / 25;
        int g = (b - f + 1) / 3;
        int h = (19 * a + b - d - g + 15) % 30;
        int i = c / 4;
        int k = c % 4;
        int l = (32 + 2 * e + 2 * i - h - k) % 7;
        int m = (a + 11 * h + 22 * l) / 451;
        int month = (h + l - 7 * m + 114) / 31;
        int day = ((h + l - 7 * m + 114) % 31) + 1;

        return new DateTime(year, month, day);
    }

    /// <summary>
    /// Shifts a general movable statutory holiday according to Dominican Republic Ley 139-97 Art. 1:
    /// <list type="bullet">
    /// <item><description>Tuesday or Wednesday: shifts to the preceding Monday.</description></item>
    /// <item><description>Thursday or Friday: shifts to the following Monday.</description></item>
    /// <item><description>Monday, Saturday, or Sunday: no shift (except Labor Day May 1 on Sunday — see <see cref="ApplyLaborDayShift"/>).</description></item>
    /// </list>
    /// </summary>
    /// <param name="holidayDate">The original calendar date of the movable holiday.</param>
    /// <returns>The effective observed holiday date after applying Ley 139-97 general rules.</returns>
    public static DateTime ApplyLey13997Shift(DateTime holidayDate) =>
        holidayDate.DayOfWeek switch
        {
            DayOfWeek.Tuesday => holidayDate.AddDays(-1),
            DayOfWeek.Wednesday => holidayDate.AddDays(-2),
            DayOfWeek.Thursday => holidayDate.AddDays(4),
            DayOfWeek.Friday => holidayDate.AddDays(3),
            _ => holidayDate
        };

    /// <summary>
    /// Shifts International Labor Day (May 1) according to Ley 139-97 Art. 2, under which a Sunday May 1
    /// also shifts to the following Monday (May 2).
    /// </summary>
    /// <param name="mayFirst">May 1 of the target year.</param>
    /// <returns>The observed Labor Day holiday date.</returns>
    public static DateTime ApplyLaborDayShift(DateTime mayFirst) =>
        mayFirst.DayOfWeek == DayOfWeek.Sunday
            ? mayFirst.AddDays(1)
            : ApplyLey13997Shift(mayFirst);

    /// <summary>
    /// Retrieves all 12 Dominican Republic statutory holidays for a given year (cached per year).
    /// </summary>
    /// <param name="year">The Gregorian calendar year.</param>
    /// <returns>An immutable read-only dictionary mapping each observed holiday date to its official Spanish name.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="year"/> is outside the Gregorian range 1583 to 9999.</exception>
    public static IReadOnlyDictionary<DateTime, string> GetHolidays(int year)
    {
        if (year is < 1583 or > 9999)
        {
            throw new ArgumentOutOfRangeException(nameof(year), "Year must be between 1583 and 9999.");
        }

        return YearlyCache.GetOrAdd(year, static y => BuildYearlyHolidays(y));
    }

    private static ReadOnlyDictionary<DateTime, string> BuildYearlyHolidays(int year)
    {
        var holidays = new Dictionary<DateTime, string>(12);

        void Add(DateTime date, string name)
        {
            holidays.TryAdd(date.Date, name);
        }

        // 6 Fixed Non-Movable Holidays
        Add(new DateTime(year, 1, 1), "Año Nuevo");
        Add(new DateTime(year, 1, 21), "Día de Nuestra Señora de la Altagracia");
        Add(new DateTime(year, 2, 27), "Día de la Independencia");
        Add(new DateTime(year, 8, 16), "Día de la Restauración");
        Add(new DateTime(year, 9, 24), "Día de las Mercedes");
        Add(new DateTime(year, 12, 25), "Navidad");

        // 4 Movable Holidays governed by Ley 139-97
        Add(ApplyLey13997Shift(new DateTime(year, 1, 6)), "Día de los Santos Reyes");
        Add(ApplyLey13997Shift(new DateTime(year, 1, 26)), "Día de Duarte");
        Add(ApplyLaborDayShift(new DateTime(year, 5, 1)), "Día del Trabajo");
        Add(ApplyLey13997Shift(new DateTime(year, 11, 6)), "Día de la Constitución");

        // Ecclesiastical movable holidays based on Easter
        DateTime easter = CalculateEaster(year);
        Add(easter.AddDays(-2), "Viernes Santo");
        Add(easter.AddDays(60), "Corpus Christi");

        return new ReadOnlyDictionary<DateTime, string>(holidays);
    }

    /// <summary>
    /// Checks whether a given calendar date is a Dominican Republic statutory holiday.
    /// </summary>
    /// <param name="date">The calendar date to check.</param>
    /// <returns><see langword="true"/> if the date is an observed statutory holiday; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The year of <paramref name="date"/> is outside the Gregorian range 1583 to 9999.</exception>
    public static bool IsHoliday(DateTime date) => IsHoliday(date, out _);

    /// <summary>
    /// Checks whether a given calendar date is a Dominican Republic statutory holiday and outputs its official name.
    /// </summary>
    /// <param name="date">The calendar date to check.</param>
    /// <param name="holidayName">When this method returns, contains the official holiday name if <paramref name="date"/> is a holiday, or <see langword="null"/> otherwise.</param>
    /// <returns><see langword="true"/> if the date is an observed statutory holiday; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The year of <paramref name="date"/> is outside the Gregorian range 1583 to 9999.</exception>
    public static bool IsHoliday(DateTime date, out string? holidayName)
    {
        var holidays = GetHolidays(date.Year);
        return holidays.TryGetValue(date.Date, out holidayName);
    }

    /// <summary>
    /// Determines whether a given date is a business day (not a Saturday, Sunday, or statutory holiday).
    /// </summary>
    /// <param name="date">The calendar date to evaluate.</param>
    /// <returns><see langword="true"/> if the date is a valid business day; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="date"/> falls on a weekday whose year is outside the Gregorian range 1583 to 9999.</exception>
    public static bool IsBusinessDay(DateTime date)
    {
        if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            return false;
        }

        return !IsHoliday(date);
    }

    /// <summary>
    /// Advances from the given date to the next valid business day.
    /// If the given date is already a business day, advances to the next business day.
    /// </summary>
    /// <param name="date">The starting calendar date.</param>
    /// <returns>The next calendar date that is a valid business day.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Advancing from <paramref name="date"/> produces a year outside the Gregorian range 1583 to 9999 or exceeds <see cref="DateTime.MaxValue"/>.</exception>
    public static DateTime GetNextBusinessDay(DateTime date)
    {
        DateTime current = date.Date.AddDays(1);
        while (!IsBusinessDay(current))
        {
            current = current.AddDays(1);
        }

        return current;
    }
}
