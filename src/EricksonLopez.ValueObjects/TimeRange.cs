// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents an immutable time-of-day interval supporting standard and overnight intervals.
/// </summary>
public readonly record struct TimeRange : IValueObject<TimeRange>, IComparable<TimeRange>, IComparable, IParsable<TimeRange>, ISpanParsable<TimeRange>
{
    private TimeRange(TimeOnly start, TimeOnly end, bool crossesMidnight)
    {
        Start = start;
        End = end;
        CrossesMidnight = crossesMidnight;
    }

    /// <summary>
    /// Gets the starting time of the interval.
    /// </summary>
    public TimeOnly Start { get; }

    /// <summary>
    /// Gets the ending time of the interval.
    /// </summary>
    public TimeOnly End { get; }

    /// <summary>
    /// Gets a value indicating whether this range spans across midnight.
    /// </summary>
    public bool CrossesMidnight { get; }

    /// <summary>
    /// Gets the total elapsed duration of the time range.
    /// </summary>
    public TimeSpan Duration
    {
        get
        {
            TimeSpan start = Start.ToTimeSpan();
            TimeSpan end = End.ToTimeSpan();
            return CrossesMidnight ? TimeSpan.FromDays(1) - start + end : end - start;
        }
    }

    /// <summary>
    /// Gets a value indicating whether this time range is degenerate (i.e. <see cref="Start"/> equals <see cref="End"/> and does not span across midnight).
    /// </summary>
    public bool IsEmpty => Start == End && !CrossesMidnight;

    /// <summary>
    /// Gets a value indicating whether this instance has been explicitly initialized and does not represent the default struct state.
    /// </summary>
    public bool IsInitialized => !IsEmpty;

    /// <summary>
    /// Creates a validated <see cref="TimeRange"/> instance with specified start and end times.
    /// </summary>
    /// <param name="start">The starting time of the interval.</param>
    /// <param name="end">The ending time of the interval.</param>
    /// <param name="allowOvernight">A value indicating whether overnight intervals (where start is after end) are permitted.</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the validated time range, or a validation failure.</returns>
    public static Result<TimeRange> Create(TimeOnly start, TimeOnly end, bool allowOvernight = false)
    {
        if (start < end)
        {
            return Result<TimeRange>.Success(new TimeRange(start, end, crossesMidnight: false));
        }

        if (start > end)
        {
            if (!allowOvernight)
            {
                return Result<TimeRange>.Failure(Error.Validation(
                    "TimeRange.StartAfterEnd",
                    "Time range start must be before end unless overnight ranges are allowed."));
            }

            return Result<TimeRange>.Success(new TimeRange(start, end, crossesMidnight: true));
        }

        return Result<TimeRange>.Failure(Error.Validation(
            "TimeRange.Empty",
            "Time range start and end cannot be the same."));
    }

    /// <summary>
    /// Determines whether the specified time falls within this range.
    /// </summary>
    /// <param name="time">The time to evaluate.</param>
    /// <returns><see langword="true"/> if the time falls within the range; otherwise, <see langword="false"/>.</returns>
    public bool Contains(TimeOnly time)
    {
        if (!IsInitialized)
        {
            return false;
        }

        return CrossesMidnight
            ? time >= Start || time < End
            : time >= Start && time < End;
    }

    /// <summary>
    /// Determines whether this time range overlaps with another time range.
    /// </summary>
    /// <param name="other">The other time range to check for overlap.</param>
    /// <returns><see langword="true"/> if the ranges overlap; otherwise, <see langword="false"/>.</returns>
    public bool Overlaps(TimeRange other)
    {
        if (!IsInitialized || !other.IsInitialized)
        {
            return false;
        }

        if (CrossesMidnight && other.CrossesMidnight)
        {
            return true;
        }

        if (CrossesMidnight)
        {
            return other.End > Start || other.Start < End;
        }

        if (other.CrossesMidnight)
        {
            return End > other.Start || Start < other.End;
        }

        return Start < other.End && other.Start < End;
    }

    /// <summary>
    /// Compares this time range with another time range.
    /// </summary>
    /// <remarks>
    /// Comparison is first by <see cref="Start"/>; when start times are equal, comparison falls back to <see cref="End"/>.
    /// </remarks>
    /// <param name="other">The other time range to compare against.</param>
    /// <returns>A value indicating the relative order of the time ranges being compared.</returns>
    public int CompareTo(TimeRange other)
    {
        if (!IsInitialized)
        {
            return other.IsInitialized ? -1 : 0;
        }

        if (!other.IsInitialized)
        {
            return 1;
        }

        int startComparison = Start.CompareTo(other.Start);
        if (startComparison != 0)
        {
            return startComparison;
        }

        int midnightComparison = CrossesMidnight.CompareTo(other.CrossesMidnight);
        return midnightComparison != 0 ? midnightComparison : End.CompareTo(other.End);
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not of type <see cref="TimeRange"/>.</exception>
    public int CompareTo(object? obj) =>
        obj is null
            ? 1
            : obj is TimeRange other
                ? CompareTo(other)
                : throw new ArgumentException("Object is not a TimeRange", nameof(obj));

    /// <summary>
    /// Determines whether the left time range is earlier than the right time range.
    /// </summary>
    /// <param name="left">The first time range to compare.</param>
    /// <param name="right">The second time range to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is earlier than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(TimeRange left, TimeRange right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left time range is earlier than or equal to the right time range.
    /// </summary>
    /// <param name="left">The first time range to compare.</param>
    /// <param name="right">The second time range to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is earlier than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(TimeRange left, TimeRange right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left time range is later than the right time range.
    /// </summary>
    /// <param name="left">The first time range to compare.</param>
    /// <param name="right">The second time range to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is later than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(TimeRange left, TimeRange right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left time range is later than or equal to the right time range.
    /// </summary>
    /// <param name="left">The first time range to compare.</param>
    /// <param name="right">The second time range to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is later than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(TimeRange left, TimeRange right) => left.CompareTo(right) >= 0;

    /// <inheritdoc/>
    public override string ToString() =>
        IsInitialized ? $"[{Start:HH:mm:ss} .. {End:HH:mm:ss}]" : string.Empty;

    /// <summary>
    /// Parses a string into a <see cref="TimeRange"/>.
    /// </summary>
    /// <param name="s">The string to parse (e.g. <c>"[08:00:00 .. 17:00:00]"</c> or <c>"22:00:00..06:00:00"</c>).</param>
    /// <param name="provider">An optional format provider.</param>
    /// <returns>The parsed <see cref="TimeRange"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not in a valid format.</exception>
    public static TimeRange Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return TryParse(s.AsSpan(), provider, out var res) ? res : throw new FormatException($"Invalid TimeRange: '{s}'.");
    }

    /// <summary>
    /// Parses a span of characters into a <see cref="TimeRange"/>.
    /// </summary>
    /// <param name="s">The span of characters to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <returns>The parsed <see cref="TimeRange"/>.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not in a valid format.</exception>
    public static TimeRange Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res) ? res : throw new FormatException($"Invalid TimeRange: '{s.ToString()}'.");

    /// <summary>
    /// Attempts to parse a string into a <see cref="TimeRange"/>.
    /// </summary>
    /// <param name="s">The string to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <param name="result">When this method returns, contains the parsed range if successful; otherwise, default.</param>
    /// <returns><see langword="true"/> if parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out TimeRange result) =>
        TryParse(s.AsSpan(), provider, out result);

    /// <summary>
    /// Attempts to parse a span of characters into a <see cref="TimeRange"/>.
    /// </summary>
    /// <param name="s">The span of characters to parse.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <param name="result">When this method returns, contains the parsed range if successful; otherwise, default.</param>
    /// <returns><see langword="true"/> if parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out TimeRange result)
    {
        ReadOnlySpan<char> trimmed = s.Trim();
        if (trimmed.Length >= 2 && trimmed[0] == '[' && trimmed[^1] == ']')
        {
            trimmed = trimmed[1..^1].Trim();
        }

        int separatorIndex = trimmed.IndexOf("..", StringComparison.Ordinal);
        int separatorLen = 2;
        if (separatorIndex < 0)
        {
            separatorIndex = trimmed.IndexOf('/');
            separatorLen = 1;
        }

        if (separatorIndex < 0)
        {
            result = default;
            return false;
        }

        ReadOnlySpan<char> startSpan = trimmed[..separatorIndex].Trim();
        ReadOnlySpan<char> endSpan = trimmed[(separatorIndex + separatorLen)..].Trim();

        IFormatProvider effectiveProvider = provider ?? CultureInfo.InvariantCulture;
        bool useFastInvariant = ReferenceEquals(effectiveProvider, CultureInfo.InvariantCulture);

        if (!(useFastInvariant && TryParseInvariantFast(startSpan, out var start)) &&
            !TimeOnly.TryParse(startSpan, effectiveProvider, DateTimeStyles.None, out start))
        {
            result = default;
            return false;
        }

        if (!(useFastInvariant && TryParseInvariantFast(endSpan, out var end)) &&
            !TimeOnly.TryParse(endSpan, effectiveProvider, DateTimeStyles.None, out end))
        {
            result = default;
            return false;
        }

        if (start == end)
        {
            result = default;
            return false;
        }

        result = new TimeRange(start, end, crossesMidnight: start > end);
        return true;
    }

    internal static bool TryParseInvariantFast(ReadOnlySpan<char> span, out TimeOnly time)
    {
        if (span.Length == 8 && span[2] == ':' && span[5] == ':')
        {
            uint h0 = (uint)(span[0] - '0');
            uint h1 = (uint)(span[1] - '0');
            uint m0 = (uint)(span[3] - '0');
            uint m1 = (uint)(span[4] - '0');
            uint s0 = (uint)(span[6] - '0');
            uint s1 = (uint)(span[7] - '0');
            if (h0 <= 9 && h1 <= 9 && m0 <= 9 && m1 <= 9 && s0 <= 9 && s1 <= 9)
            {
                uint hour = (h0 * 10) + h1;
                uint minute = (m0 * 10) + m1;
                uint second = (s0 * 10) + s1;
                if (hour < 24 && minute < 60 && second < 60)
                {
                    time = new TimeOnly((int)hour, (int)minute, (int)second);
                    return true;
                }
            }
        }

        time = default;
        return false;
    }
}

