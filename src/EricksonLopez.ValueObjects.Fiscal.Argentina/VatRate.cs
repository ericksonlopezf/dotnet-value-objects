// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.Argentina;

/// <summary>
/// Represents a statutory Argentine VAT Rate (Alícuota de IVA)
/// under the Value Added Tax Law (Ley de Impuesto al Valor Agregado N° 23.349, Art. 28).
/// </summary>
/// <remarks>
/// <para>Legal rates:
/// <list type="bullet">
///   <item><term>0%</term><description>Exempt / Not subject (Exento / No alcanzado)</description></item>
///   <item><term>2.5%</term><description>Differential rate for capital goods (Alícuota diferencial bienes de capital)</description></item>
///   <item><term>5%</term><description>Special reduced rate (Alícuota reducida especial)</description></item>
///   <item><term>10.5%</term><description>Reduced rate (foodstuffs, artwork, capital goods) (Alícuota reducida)</description></item>
///   <item><term>21%</term><description>Standard general rate (Alícuota general)</description></item>
///   <item><term>27%</term><description>Increased rate (utilities, telecommunications, energy) (Alícuota incrementada)</description></item>
/// </list>
/// </para>
/// </remarks>
[ValueObject]
public readonly record struct VatRate : IValueObject<VatRate>, ISpanParsable<VatRate>, IComparable<VatRate>, IComparable
{
    private const int MaxInputLength = 64;

    /// <summary>Gets the 0% exempt VAT rate.</summary>
    public static VatRate Zero => new(0m, "0% - Exento / No Gravado");

    /// <summary>Gets the 2.5% differential VAT rate.</summary>
    public static VatRate Rate2Point5 => new(2.5m, "2.5% - Diferencial");

    /// <summary>Gets the 5% special reduced VAT rate.</summary>
    public static VatRate Rate5 => new(5m, "5% - Reducida especial");

    /// <summary>Gets the 10.5% reduced VAT rate.</summary>
    public static VatRate Rate10Point5 => new(10.5m, "10.5% - Reducida");

    /// <summary>Gets the 21% standard general VAT rate.</summary>
    public static VatRate Rate21 => new(21m, "21% - General");

    /// <summary>Gets the 27% increased VAT rate for utilities.</summary>
    public static VatRate Rate27 => new(27m, "27% - Incrementada");

    private readonly decimal _percentage;
    private readonly string _description;

    private VatRate(decimal percentage, string description)
    {
        _percentage = percentage;
        _description = description;
    }

    /// <summary>
    /// Gets the decimal percentage value (e.g. 21m).
    /// </summary>
    public decimal Percentage => _percentage;

    /// <summary>
    /// Gets the fractional rate for direct calculation (e.g. 0.21m).
    /// </summary>
    public decimal Fraction => _percentage / 100m;

    /// <summary>
    /// Gets the official rate description.
    /// </summary>
    public string Description => _description ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this <see cref="VatRate"/> instance was initialized through a factory rather than <c>default(VatRate)</c>.
    /// </summary>
    public bool IsInitialized => _description is not null;

    /// <summary>
    /// Creates a validated <see cref="VatRate"/> from a numeric percentage.
    /// </summary>
    /// <param name="percentage">The statutory VAT percentage (0, 2.5, 5, 10.5, 21, or 27).</param>
    /// <returns>A <see cref="Result{VatRate}"/> containing the matched statutory rate or a validation error.</returns>
    public static Result<VatRate> Create(decimal percentage)
    {
        return percentage switch
        {
            0m => Result<VatRate>.Success(Zero),
            2.5m => Result<VatRate>.Success(Rate2Point5),
            5m => Result<VatRate>.Success(Rate5),
            10.5m => Result<VatRate>.Success(Rate10Point5),
            21m => Result<VatRate>.Success(Rate21),
            27m => Result<VatRate>.Success(Rate27),
            _ => Result<VatRate>.Failure(Error.Validation(
                "VatRate.InvalidRate", $"The VAT rate '{percentage.ToString(CultureInfo.InvariantCulture)}%' is not a valid statutory rate in Argentina."))
        };
    }

    /// <summary>
    /// Creates a validated <see cref="VatRate"/> from a text span.
    /// </summary>
    /// <param name="input">A character span containing the percentage value, optionally suffixed with a single <c>%</c>.</param>
    /// <returns>A <see cref="Result{VatRate}"/> containing the matched statutory rate or a validation error.</returns>
    public static Result<VatRate> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxInputLength)
        {
            return Result<VatRate>.Failure(Error.Validation(
                "VatRate.InvalidFormat", "The VAT rate format exceeds the maximum allowed length."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.EndsWith("%", StringComparison.Ordinal))
        {
            trimmed = trimmed[..^1].TrimEnd();
        }

        if (trimmed.IsEmpty || !char.IsAsciiDigit(trimmed[0]) || !char.IsAsciiDigit(trimmed[^1]) ||
            !decimal.TryParse(trimmed, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal percentage))
        {
            return Result<VatRate>.Failure(Error.Validation(
                "VatRate.InvalidFormat", "The VAT rate format must be an unsigned invariant decimal percentage."));
        }

        return Create(percentage);
    }

    /// <summary>
    /// Creates a validated <see cref="VatRate"/> from a nullable string.
    /// </summary>
    /// <param name="input">A string containing the percentage value, optionally suffixed with <c>%</c>.</param>
    /// <returns>A <see cref="Result{VatRate}"/> containing the matched statutory rate or a validation error.</returns>
    public static Result<VatRate> Create(string? input) =>
        input is null
            ? Result<VatRate>.Failure(Error.Validation("VatRate.InvalidFormat", "The VAT rate format must be numeric."))
            : Create(input.AsSpan());

    /// <summary>
    /// Calculates the VAT tax amount for the specified monetary base amount using commercial rounding.
    /// </summary>
    /// <param name="amount">The net base <see cref="Money"/> amount.</param>
    /// <returns>A new <see cref="Money"/> instance representing the calculated VAT tax.</returns>
    /// <exception cref="DomainException">This <see cref="VatRate"/> or <paramref name="amount"/> is uninitialized.</exception>
    public Money CalculateTax(Money amount)
    {
        if (!IsInitialized)
        {
            throw new DomainException("Cannot calculate tax using an uninitialized VatRate.");
        }

        if (!amount.IsInitialized)
        {
            throw new DomainException("Cannot calculate tax on an uninitialized Money value.");
        }

        return amount.CalculateTax(_percentage);
    }

    /// <summary>
    /// Returns a new monetary amount equal to the specified base amount plus the calculated VAT tax.
    /// </summary>
    /// <param name="amount">The net base <see cref="Money"/> amount.</param>
    /// <returns>A new <see cref="Money"/> instance representing the gross amount including VAT.</returns>
    /// <exception cref="DomainException">This <see cref="VatRate"/> or <paramref name="amount"/> is uninitialized.</exception>
    public Money WithTax(Money amount)
    {
        if (!IsInitialized)
        {
            throw new DomainException("Cannot calculate gross amount using an uninitialized VatRate.");
        }

        if (!amount.IsInitialized)
        {
            throw new DomainException("Cannot calculate gross amount on an uninitialized Money value.");
        }

        return amount.WithTax(_percentage);
    }

    /// <inheritdoc/>
    public bool Equals(VatRate other) => IsInitialized == other.IsInitialized && _percentage == other._percentage;

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(IsInitialized, _percentage);

    /// <inheritdoc/>
    public override string ToString() => IsInitialized ? $"{_percentage.ToString(CultureInfo.InvariantCulture)}%" : string.Empty;

    /// <inheritdoc/>
    public int CompareTo(VatRate other)
    {
        if (!IsInitialized)
        {
            return other.IsInitialized ? -1 : 0;
        }

        if (!other.IsInitialized)
        {
            return 1;
        }

        return _percentage.CompareTo(other._percentage);
    }

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="VatRate"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is VatRate other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(VatRate)}.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="VatRate"/> is less than the right <see cref="VatRate"/>.
    /// </summary>
    /// <param name="left">The first <see cref="VatRate"/> to compare.</param>
    /// <param name="right">The second <see cref="VatRate"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(VatRate left, VatRate right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="VatRate"/> is less than or equal to the right <see cref="VatRate"/>.
    /// </summary>
    /// <param name="left">The first <see cref="VatRate"/> to compare.</param>
    /// <param name="right">The second <see cref="VatRate"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(VatRate left, VatRate right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="VatRate"/> is greater than the right <see cref="VatRate"/>.
    /// </summary>
    /// <param name="left">The first <see cref="VatRate"/> to compare.</param>
    /// <param name="right">The second <see cref="VatRate"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(VatRate left, VatRate right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="VatRate"/> is greater than or equal to the right <see cref="VatRate"/>.
    /// </summary>
    /// <param name="left">The first <see cref="VatRate"/> to compare.</param>
    /// <param name="right">The second <see cref="VatRate"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(VatRate left, VatRate right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="VatRate"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="VatRate"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is <see langword="null"/> or is not a statutory Argentine VAT rate.</exception>
    public static VatRate Parse(string s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res)
            ? res
            : throw new FormatException(s is not null && s.Length <= 32 ? $"Invalid VatRate: '{s}'." : "Invalid VatRate.");

    /// <summary>
    /// Parses a character span into a validated <see cref="VatRate"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="VatRate"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a statutory Argentine VAT rate.</exception>
    public static VatRate Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid VatRate: '{s.ToString()}'." : "Invalid VatRate.");

    /// <summary>
    /// Attempts to parse a character span into a <see cref="VatRate"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="VatRate"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out VatRate result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="VatRate"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="VatRate"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out VatRate result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }
}
