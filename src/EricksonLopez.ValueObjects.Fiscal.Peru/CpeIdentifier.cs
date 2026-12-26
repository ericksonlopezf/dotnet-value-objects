// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.Peru;

/// <summary>
/// Represents a Peruvian Electronic Payment Receipt Unique Natural Key (Identificador de CPE SUNAT),
/// composed of Document Type, 4-character ASCII Alphanumeric Series, and 1 to 8-digit Correlative Number.
/// </summary>
/// <remarks>
/// <para>Canonical format: <c>{DocumentTypeCode}-{Series}-{Number:D8}</c> (e.g. <c>01-F001-00000001</c>).</para>
/// </remarks>
[RegulatoryRule("DOC.SEQ.003")]
[ValueObject]
public readonly record struct CpeIdentifier : IValueObject<CpeIdentifier>, ISpanParsable<CpeIdentifier>, IComparable<CpeIdentifier>, IComparable
{
    private const int MaxInputLength = 64;
    private const int MinCorrelative = 1;
    private const int MaxCorrelative = 99_999_999;

    /// <summary>Gets the electronic receipt type code.</summary>
    public CpeTypeCode Type { get; }

    private readonly string _series;

    /// <summary>Gets the 4-character electronic series (e.g. "F001").</summary>
    public string Series => _series ?? string.Empty;

    /// <summary>Gets the 1 to 8-digit correlative receipt number.</summary>
    public int Number { get; }

    /// <summary>
    /// Gets a value indicating whether this <see cref="CpeIdentifier"/> instance was initialized through a factory rather than <c>default(CpeIdentifier)</c>.
    /// </summary>
    public bool IsInitialized => Type.IsInitialized && !string.IsNullOrEmpty(_series) && Number > 0;

    private CpeIdentifier(CpeTypeCode type, string series, int number)
    {
        Type = type;
        _series = series;
        Number = number;
    }

    /// <summary>
    /// Creates a validated <see cref="CpeIdentifier"/> from its strongly-typed components.
    /// </summary>
    /// <param name="type">The initialized CPE document type code.</param>
    /// <param name="series">The 4-character ASCII alphanumeric electronic series coherent with <paramref name="type"/>.</param>
    /// <param name="number">The correlative sequential number (1 to 99,999,999).</param>
    /// <returns>A <see cref="Result{CpeIdentifier}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<CpeIdentifier> Create(CpeTypeCode type, string? series, int number)
    {
        if (!type.IsInitialized)
        {
            return Result<CpeIdentifier>.Failure(Error.Validation(
                "CpeIdentifier.InvalidType", "The CPE document type must be initialized."));
        }

        if (series is null)
        {
            return Result<CpeIdentifier>.Failure(Error.Validation(
                "CpeIdentifier.RequiredSeries", "The CPE series is required."));
        }

        if (series.Length > MaxInputLength)
        {
            return Result<CpeIdentifier>.Failure(Error.Validation(
                "CpeIdentifier.InvalidSeriesLength", "The CPE electronic series must contain exactly 4 alphanumeric characters."));
        }

        return CreateCore(type, series.AsSpan(), number);
    }

    private static Result<CpeIdentifier> CreateCore(CpeTypeCode type, ReadOnlySpan<char> seriesSpan, int number)
    {
        ReadOnlySpan<char> trimmedSeries = seriesSpan.Trim();
        if (trimmedSeries.IsEmpty)
        {
            return Result<CpeIdentifier>.Failure(Error.Validation(
                "CpeIdentifier.RequiredSeries", "The CPE series is required."));
        }

        if (trimmedSeries.Length != 4)
        {
            return Result<CpeIdentifier>.Failure(Error.Validation(
                "CpeIdentifier.InvalidSeriesLength", "The CPE electronic series must contain exactly 4 alphanumeric characters."));
        }

        Span<char> normalizedSeries = stackalloc char[4];
        for (int i = 0; i < 4; i++)
        {
            char c = trimmedSeries[i];
            if (c is >= 'a' and <= 'z')
            {
                normalizedSeries[i] = (char)(c - 32);
            }
            else if (char.IsAsciiLetterUpper(c) || char.IsAsciiDigit(c))
            {
                normalizedSeries[i] = c;
            }
            else
            {
                return Result<CpeIdentifier>.Failure(Error.Validation(
                    "CpeIdentifier.InvalidSeriesCharacters",
                    "The CPE electronic series must contain only ASCII alphanumeric characters."));
            }
        }

        if (!IsValidSeriesPrefix(type.Code, normalizedSeries[0]))
        {
            return Result<CpeIdentifier>.Failure(Error.Validation(
                "CpeIdentifier.InvalidSeriesPrefix",
                $"The series prefix '{normalizedSeries[0]}' is not valid for SUNAT CPE document type '{type.Code}'."));
        }

        if (number is < MinCorrelative or > MaxCorrelative)
        {
            return Result<CpeIdentifier>.Failure(Error.Validation(
                "CpeIdentifier.NumberOutOfRange",
                $"The CPE correlative number must be between 1 and 99999999. Received: {number.ToString(CultureInfo.InvariantCulture)}."));
        }

        return Result<CpeIdentifier>.Success(new CpeIdentifier(type, new string(normalizedSeries), number));
    }

    private static bool IsValidSeriesPrefix(string typeCode, char prefix) =>
        typeCode switch
        {
            "01" => prefix is 'F' or 'E',
            "03" => prefix is 'B' or 'E',
            "04" => prefix is 'L' or 'E',
            "07" or "08" => prefix is 'F' or 'B' or 'E' or 'L' or 'S',
            "09" or "71" => prefix is 'T' or 'E',
            "14" => prefix is 'S' or 'E',
            "20" => prefix is 'R' or 'E',
            "31" or "72" => prefix is 'V' or 'E',
            "40" or "41" => prefix is 'P' or 'E',
            "87" or "88" => prefix is 'S' or 'F' or 'B' or 'E',
            _ => char.IsAsciiLetterUpper(prefix)
        };

    /// <summary>
    /// Creates a validated <see cref="CpeIdentifier"/> from a formatted string (e.g. <c>"01-F001-00000001"</c> or <c>"01-F001-1"</c>).
    /// </summary>
    /// <param name="input">The formatted character span.</param>
    /// <returns>A <see cref="Result{CpeIdentifier}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<CpeIdentifier> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxInputLength)
        {
            return Result<CpeIdentifier>.Failure(Error.Validation(
                "CpeIdentifier.InvalidFormat", "The CPE identifier input exceeds the maximum allowed length."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        int firstHyphen = trimmed.IndexOf('-');
        if (firstHyphen <= 0)
        {
            return Result<CpeIdentifier>.Failure(Error.Validation(
                "CpeIdentifier.InvalidFormat", "The CPE format must be {Type}-{Series}-{Correlative} (e.g. 01-F001-00000001)."));
        }

        ReadOnlySpan<char> typeSpan = trimmed[..firstHyphen];
        if (typeSpan.Length != 2 || !char.IsAsciiDigit(typeSpan[0]) || !char.IsAsciiDigit(typeSpan[1]))
        {
            var fallbackTypeResult = CpeTypeCode.Create(typeSpan);
            if (fallbackTypeResult.IsFailure)
            {
                return Result<CpeIdentifier>.Failure(fallbackTypeResult.Error);
            }

            return Result<CpeIdentifier>.Failure(Error.Validation(
                "CpeIdentifier.InvalidFormat", "The CPE type segment must be a 2-digit SUNAT Catálogo 01 code."));
        }

        var typeResult = CpeTypeCode.Create(typeSpan);
        if (typeResult.IsFailure)
        {
            return Result<CpeIdentifier>.Failure(typeResult.Error);
        }

        ReadOnlySpan<char> remainder = trimmed[(firstHyphen + 1)..];
        int secondHyphen = remainder.IndexOf('-');
        if (secondHyphen == -1)
        {
            return Result<CpeIdentifier>.Failure(Error.Validation(
                "CpeIdentifier.InvalidFormat", "The CPE format must be {Type}-{Series}-{Correlative} (e.g. 01-F001-00000001)."));
        }

        ReadOnlySpan<char> seriesSpan = remainder[..secondHyphen];
        ReadOnlySpan<char> numberSpan = remainder[(secondHyphen + 1)..];

        if (numberSpan.IndexOf('-') >= 0)
        {
            return Result<CpeIdentifier>.Failure(Error.Validation(
                "CpeIdentifier.InvalidNumber", "The CPE correlative number must be an integer."));
        }

        if (numberSpan.IsEmpty)
        {
            return Result<CpeIdentifier>.Failure(Error.Validation(
                "CpeIdentifier.InvalidNumber", "The CPE correlative number must be an integer."));
        }

        foreach (char c in numberSpan)
        {
            if (!char.IsAsciiDigit(c))
            {
                return Result<CpeIdentifier>.Failure(Error.Validation(
                    "CpeIdentifier.InvalidNumber", "The CPE correlative number must contain only ASCII numeric digits."));
            }
        }

        if (!int.TryParse(numberSpan, NumberStyles.None, CultureInfo.InvariantCulture, out int number))
        {
            return Result<CpeIdentifier>.Failure(Error.Validation(
                "CpeIdentifier.NumberOutOfRange", "The CPE correlative number must be between 1 and 99999999."));
        }

        return CreateCore(typeResult.Value, seriesSpan, number);
    }

    /// <summary>
    /// Creates a validated <see cref="CpeIdentifier"/> from a nullable string.
    /// </summary>
    /// <param name="input">The formatted string (e.g. <c>"01-F001-00000001"</c>).</param>
    /// <returns>A <see cref="Result{CpeIdentifier}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<CpeIdentifier> Create(string? input) =>
        input is null
            ? Result<CpeIdentifier>.Failure(Error.Validation("CpeIdentifier.InvalidFormat", "The CPE format must be {Type}-{Series}-{Correlative} (e.g. 01-F001-00000001)."))
            : Create(input.AsSpan());

    /// <summary>
    /// Gets the CPE identifier formatted in canonical SUNAT format: <c>{Tipo}-{Serie}-{Correlativo:D8}</c>.
    /// </summary>
    public string Canonical => IsInitialized
        ? $"{Type.Code}-{Series}-{Number.ToString("D8", CultureInfo.InvariantCulture)}"
        : string.Empty;

    /// <inheritdoc/>
    public bool Equals(CpeIdentifier other) =>
        IsInitialized == other.IsInitialized &&
        Type.Equals(other.Type) &&
        string.Equals(Series, other.Series, StringComparison.Ordinal) &&
        Number == other.Number;

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(IsInitialized, Type, Series, Number);

    /// <inheritdoc/>
    public override string ToString() => Canonical;

    /// <inheritdoc/>
    public int CompareTo(CpeIdentifier other)
    {
        if (!IsInitialized)
        {
            return other.IsInitialized ? -1 : 0;
        }

        if (!other.IsInitialized)
        {
            return 1;
        }

        int typeComp = Type.CompareTo(other.Type);
        if (typeComp != 0)
        {
            return typeComp;
        }

        int seriesComp = string.Compare(Series, other.Series, StringComparison.Ordinal);
        if (seriesComp != 0)
        {
            return seriesComp;
        }

        return Number.CompareTo(other.Number);
    }

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="CpeIdentifier"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is CpeIdentifier other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(CpeIdentifier)}.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="CpeIdentifier"/> is less than the right <see cref="CpeIdentifier"/>.
    /// </summary>
    /// <param name="left">The first <see cref="CpeIdentifier"/> to compare.</param>
    /// <param name="right">The second <see cref="CpeIdentifier"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(CpeIdentifier left, CpeIdentifier right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="CpeIdentifier"/> is less than or equal to the right <see cref="CpeIdentifier"/>.
    /// </summary>
    /// <param name="left">The first <see cref="CpeIdentifier"/> to compare.</param>
    /// <param name="right">The second <see cref="CpeIdentifier"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(CpeIdentifier left, CpeIdentifier right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="CpeIdentifier"/> is greater than the right <see cref="CpeIdentifier"/>.
    /// </summary>
    /// <param name="left">The first <see cref="CpeIdentifier"/> to compare.</param>
    /// <param name="right">The second <see cref="CpeIdentifier"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(CpeIdentifier left, CpeIdentifier right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="CpeIdentifier"/> is greater than or equal to the right <see cref="CpeIdentifier"/>.
    /// </summary>
    /// <param name="left">The first <see cref="CpeIdentifier"/> to compare.</param>
    /// <param name="right">The second <see cref="CpeIdentifier"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(CpeIdentifier left, CpeIdentifier right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="CpeIdentifier"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="CpeIdentifier"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> does not follow the <c>{Type}-{Series}-{Correlative}</c> format or violates domain invariants.</exception>
    public static CpeIdentifier Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return TryParse(s.AsSpan(), provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid CpeIdentifier: '{s}'." : "Invalid CpeIdentifier.");
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="CpeIdentifier"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="CpeIdentifier"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> does not follow the <c>{Type}-{Series}-{Correlative}</c> format or violates domain invariants.</exception>
    public static CpeIdentifier Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid CpeIdentifier: '{s.ToString()}'." : "Invalid CpeIdentifier.");

    /// <summary>
    /// Attempts to parse a character span into a <see cref="CpeIdentifier"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="CpeIdentifier"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out CpeIdentifier result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="CpeIdentifier"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="CpeIdentifier"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out CpeIdentifier result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }
}
