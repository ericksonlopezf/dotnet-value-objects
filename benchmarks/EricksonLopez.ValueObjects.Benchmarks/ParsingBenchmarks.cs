// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.ValueObjects.Benchmarks;

using System.Globalization;
using System.Text;
using BenchmarkDotNet.Attributes;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Fiscal.Argentina;

/// <summary>
/// Benchmarks throughput and allocations of string, span, and UTF-8 parsing across value object types.
/// </summary>
[MemoryDiagnoser]
public class ParsingBenchmarks
{
    private const string RawPercentage = "18.5";
    private const string RawCuit = "20-12345678-6";
    private const string RawCbu = "0110599520000001234569";
    private const string RawMoney = "100.50 USD";
    private const string RawDateRange = "[2026-01-01 .. 2026-12-31]";
    private const string RawTimeRange = "[08:00:00 .. 17:00:00]";
    private const string RawGeoCoordinate = "40.7128, -74.0060";

    private readonly Money _sampleMoney = Money.Create(100.50m, CurrencyCode.USD).Value;
    private readonly char[] _formatBuffer = new char[64];

    private byte[] _utf8Cuit = [];
    private byte[] _utf8Cbu = [];

    /// <summary>
    /// Initializes UTF-8 test payloads for benchmark operations.
    /// </summary>
    [GlobalSetup]
    public void Setup()
    {
        _utf8Cuit = Encoding.UTF8.GetBytes(RawCuit);
        _utf8Cbu = Encoding.UTF8.GetBytes(RawCbu);
    }

    /// <summary>
    /// Parses percentage from a string.
    /// </summary>
    /// <returns>The parsed percentage.</returns>
    [Benchmark]
    public Percentage Parse_Percentage_String() => Percentage.Parse(RawPercentage, CultureInfo.InvariantCulture);

    /// <summary>
    /// Parses percentage from a character span.
    /// </summary>
    /// <returns>The parsed percentage.</returns>
    [Benchmark]
    public Percentage Parse_Percentage_Span() => Percentage.Parse(RawPercentage.AsSpan(), CultureInfo.InvariantCulture);

    /// <summary>
    /// Attempts to parse percentage from a character span.
    /// </summary>
    /// <returns><see langword="true"/> if parsing succeeded; otherwise, <see langword="false"/>.</returns>
    [Benchmark]
    public bool TryParse_Percentage_Span() => Percentage.TryParse(RawPercentage.AsSpan(), CultureInfo.InvariantCulture, out _);

    /// <summary>
    /// Parses CUIT from a string.
    /// </summary>
    /// <returns>The parsed CUIT.</returns>
    [Benchmark]
    public Cuit Parse_Cuit_String() => Cuit.Parse(RawCuit, CultureInfo.InvariantCulture);

    /// <summary>
    /// Parses CUIT from a character span.
    /// </summary>
    /// <returns>The parsed CUIT.</returns>
    [Benchmark]
    public Cuit Parse_Cuit_Span() => Cuit.Parse(RawCuit.AsSpan(), CultureInfo.InvariantCulture);

    /// <summary>
    /// Parses CUIT from a UTF-8 byte span.
    /// </summary>
    /// <returns>The parsed CUIT.</returns>
    [Benchmark]
    public Cuit Parse_Cuit_Utf8() => Cuit.Parse(_utf8Cuit.AsSpan(), CultureInfo.InvariantCulture);

    /// <summary>
    /// Attempts to parse CUIT from a UTF-8 byte span.
    /// </summary>
    /// <returns><see langword="true"/> if parsing succeeded; otherwise, <see langword="false"/>.</returns>
    [Benchmark]
    public bool TryParse_Cuit_Utf8() => Cuit.TryParse(_utf8Cuit.AsSpan(), CultureInfo.InvariantCulture, out _);

    /// <summary>
    /// Parses CBU from a string.
    /// </summary>
    /// <returns>The parsed CBU.</returns>
    [Benchmark]
    public Cbu Parse_Cbu_String() => Cbu.Parse(RawCbu, CultureInfo.InvariantCulture);

    /// <summary>
    /// Parses CBU from a character span.
    /// </summary>
    /// <returns>The parsed CBU.</returns>
    [Benchmark]
    public Cbu Parse_Cbu_Span() => Cbu.Parse(RawCbu.AsSpan(), CultureInfo.InvariantCulture);

    /// <summary>
    /// Parses CBU from a UTF-8 byte span.
    /// </summary>
    /// <returns>The parsed CBU.</returns>
    [Benchmark]
    public Cbu Parse_Cbu_Utf8() => Cbu.Parse(_utf8Cbu.AsSpan(), CultureInfo.InvariantCulture);

    /// <summary>
    /// Parses money from a string.
    /// </summary>
    /// <returns>The parsed money.</returns>
    [Benchmark]
    public Money Parse_Money_String() => Money.Parse(RawMoney, CultureInfo.InvariantCulture);

    /// <summary>
    /// Parses money from a character span.
    /// </summary>
    /// <returns>The parsed money.</returns>
    [Benchmark]
    public Money Parse_Money_Span() => Money.Parse(RawMoney.AsSpan(), CultureInfo.InvariantCulture);

    /// <summary>
    /// Attempts to parse money from a character span.
    /// </summary>
    /// <returns><see langword="true"/> if parsing succeeded; otherwise, <see langword="false"/>.</returns>
    [Benchmark]
    public bool TryParse_Money_Span() => Money.TryParse(RawMoney.AsSpan(), CultureInfo.InvariantCulture, out _);

    /// <summary>
    /// Formats money into a character destination span.
    /// </summary>
    /// <returns><see langword="true"/> if formatting succeeded; otherwise, <see langword="false"/>.</returns>
    [Benchmark]
    public bool TryFormat_Money_Span() => _sampleMoney.TryFormat(_formatBuffer.AsSpan(), out _, default, CultureInfo.InvariantCulture);

    /// <summary>
    /// Parses date range from a string.
    /// </summary>
    /// <returns>The parsed date range.</returns>
    [Benchmark]
    public DateRange Parse_DateRange_String() => DateRange.Parse(RawDateRange, CultureInfo.InvariantCulture);

    /// <summary>
    /// Parses date range from a character span.
    /// </summary>
    /// <returns>The parsed date range.</returns>
    [Benchmark]
    public DateRange Parse_DateRange_Span() => DateRange.Parse(RawDateRange.AsSpan(), CultureInfo.InvariantCulture);

    /// <summary>
    /// Attempts to parse date range from a character span.
    /// </summary>
    /// <returns><see langword="true"/> if parsing succeeded; otherwise, <see langword="false"/>.</returns>
    [Benchmark]
    public bool TryParse_DateRange_Span() => DateRange.TryParse(RawDateRange.AsSpan(), CultureInfo.InvariantCulture, out _);

    /// <summary>
    /// Parses time range from a string.
    /// </summary>
    /// <returns>The parsed time range.</returns>
    [Benchmark]
    public TimeRange Parse_TimeRange_String() => TimeRange.Parse(RawTimeRange, CultureInfo.InvariantCulture);

    /// <summary>
    /// Parses time range from a character span.
    /// </summary>
    /// <returns>The parsed time range.</returns>
    [Benchmark]
    public TimeRange Parse_TimeRange_Span() => TimeRange.Parse(RawTimeRange.AsSpan(), CultureInfo.InvariantCulture);

    /// <summary>
    /// Attempts to parse time range from a character span.
    /// </summary>
    /// <returns><see langword="true"/> if parsing succeeded; otherwise, <see langword="false"/>.</returns>
    [Benchmark]
    public bool TryParse_TimeRange_Span() => TimeRange.TryParse(RawTimeRange.AsSpan(), CultureInfo.InvariantCulture, out _);

    /// <summary>
    /// Parses geographic coordinate from a string.
    /// </summary>
    /// <returns>The parsed geographic coordinate.</returns>
    [Benchmark]
    public GeoCoordinate Parse_GeoCoordinate_String() => GeoCoordinate.Parse(RawGeoCoordinate, CultureInfo.InvariantCulture);

    /// <summary>
    /// Parses geographic coordinate from a character span.
    /// </summary>
    /// <returns>The parsed geographic coordinate.</returns>
    [Benchmark]
    public GeoCoordinate Parse_GeoCoordinate_Span() => GeoCoordinate.Parse(RawGeoCoordinate.AsSpan(), CultureInfo.InvariantCulture);

    /// <summary>
    /// Attempts to parse geographic coordinate from a character span.
    /// </summary>
    /// <returns><see langword="true"/> if parsing succeeded; otherwise, <see langword="false"/>.</returns>
    [Benchmark]
    public bool TryParse_GeoCoordinate_Span() => GeoCoordinate.TryParse(RawGeoCoordinate.AsSpan(), CultureInfo.InvariantCulture, out _);
}


