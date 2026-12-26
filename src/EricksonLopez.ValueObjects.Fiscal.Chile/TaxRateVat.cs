// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects.Fiscal.Chile;

/// <summary>
/// Represents a Chilean statutory VAT Rate (Tasa de Impuesto al Valor Agregado - IVA)
/// under Decreto Ley N° 825 de 1974 (Ley sobre Impuesto a las Ventas y Servicios).
/// </summary>
/// <remarks>
/// <para>Statutory legal rates:
/// <list type="bullet">
///   <item><term>19%</term><description>Standard General VAT Rate (Art. 14 DL 825) (Tasa General de IVA)</description></item>
///   <item><term>0%</term><description>Exempt or Non-Taxable Operations (Operaciones Exentas o No Gravadas)</description></item>
/// </list>
/// </para>
/// </remarks>
[ValueObject]
public readonly record struct TaxRateVat : IValueObject<TaxRateVat>, ISpanParsable<TaxRateVat>, IComparable<TaxRateVat>, IComparable
{
    private const int MaxInputLength = 64;

    /// <summary>Gets the 19% general VAT rate in Chile.</summary>
    public static TaxRateVat General19 => new(19m, "19% - General VAT Rate");

    /// <summary>Gets the 0% exempt VAT rate in Chile.</summary>
    public static TaxRateVat Exempt0 => new(0m, "0% - Exento / No Gravado");

    private readonly decimal _percentage;
    private readonly string _description;

    private TaxRateVat(decimal percentage, string description)
    {
        _percentage = percentage;
        _description = description;
    }

    /// <summary>
    /// Gets the numeric percentage (19m or 0m).
    /// </summary>
    public decimal Percentage => _percentage;

    /// <summary>
    /// Gets the fractional rate (0.19m or 0.00m).
    /// </summary>
    public decimal Fraction => _percentage / 100m;

    /// <summary>
    /// Gets the official description.
    /// </summary>
    public string Description => _description ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this <see cref="TaxRateVat"/> instance was initialized through a factory rather than <c>default(TaxRateVat)</c>.
    /// </summary>
    public bool IsInitialized => _description is not null;

    /// <summary>
    /// Creates a validated <see cref="TaxRateVat"/> from a percentage rate (must be 19 or 0).
    /// </summary>
    /// <param name="percentage">The statutory VAT percentage (19 for general rate or 0 for exempt).</param>
    /// <returns>A <see cref="Result{TaxRateVat}"/> containing the matched statutory rate or a domain validation error.</returns>
    public static Result<TaxRateVat> Create(decimal percentage)
    {
        return percentage switch
        {
            19m => Result<TaxRateVat>.Success(General19),
            0m => Result<TaxRateVat>.Success(Exempt0),
            _ => Result<TaxRateVat>.Failure(Error.Validation(
                "TaxRateVat.InvalidRate",
                $"The VAT rate '{percentage.ToString(CultureInfo.InvariantCulture)}%' is invalid in Chile (only 19% general or 0% exempt is allowed)."))
        };
    }

    /// <summary>
    /// Creates a validated <see cref="TaxRateVat"/> from a text span.
    /// </summary>
    /// <param name="input">A character span containing the percentage value, optionally suffixed with <c>%</c>.</param>
    /// <returns>A <see cref="Result{TaxRateVat}"/> containing the matched statutory rate or a domain validation error.</returns>
    public static Result<TaxRateVat> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxInputLength)
        {
            return Result<TaxRateVat>.Failure(Error.Validation(
                "TaxRateVat.InvalidFormat", "The VAT rate format exceeds the maximum allowed length."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.EndsWith("%", StringComparison.Ordinal))
        {
            trimmed = trimmed[..^1].TrimEnd();
        }

        if (trimmed.IsEmpty || !char.IsAsciiDigit(trimmed[0]) || !char.IsAsciiDigit(trimmed[^1]) ||
            !decimal.TryParse(trimmed, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal percentage))
        {
            return Result<TaxRateVat>.Failure(Error.Validation(
                "TaxRateVat.InvalidFormat", "The VAT rate must be a valid decimal number."));
        }

        return Create(percentage);
    }

    /// <summary>
    /// Creates a validated <see cref="TaxRateVat"/> from a nullable string.
    /// </summary>
    /// <param name="input">A string containing the percentage value, optionally suffixed with <c>%</c>.</param>
    /// <returns>A <see cref="Result{TaxRateVat}"/> containing the matched statutory rate or a domain validation error.</returns>
    public static Result<TaxRateVat> Create(string? input) =>
        input is null
            ? Result<TaxRateVat>.Failure(Error.Validation("TaxRateVat.InvalidFormat", "The VAT rate must be a valid decimal number."))
            : Create(input.AsSpan());

    /// <summary>
    /// Calculates the VAT tax amount for the specified monetary base amount using commercial rounding.
    /// </summary>
    /// <param name="amount">The net base <see cref="Money"/> amount.</param>
    /// <returns>A new <see cref="Money"/> instance representing the calculated VAT tax.</returns>
    /// <exception cref="DomainException">This <see cref="TaxRateVat"/> or <paramref name="amount"/> is uninitialized.</exception>
    public Money CalculateTax(Money amount)
    {
        if (!IsInitialized)
        {
            throw new DomainException("Cannot calculate tax using an uninitialized TaxRateVat.");
        }

        if (!amount.IsInitialized)
        {
            throw new DomainException("Cannot calculate tax on an uninitialized Money value.");
        }

        return amount.CalculateTax(_percentage);
    }

    /// <inheritdoc/>
    public bool Equals(TaxRateVat other) => IsInitialized == other.IsInitialized && _percentage == other._percentage;

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(IsInitialized, _percentage);

    /// <inheritdoc/>
    public override string ToString() => IsInitialized ? $"{_percentage.ToString(CultureInfo.InvariantCulture)}%" : string.Empty;

    /// <inheritdoc/>
    public int CompareTo(TaxRateVat other)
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
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="TaxRateVat"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is TaxRateVat other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(TaxRateVat)}.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="TaxRateVat"/> is less than the right <see cref="TaxRateVat"/>.
    /// </summary>
    /// <param name="left">The first <see cref="TaxRateVat"/> to compare.</param>
    /// <param name="right">The second <see cref="TaxRateVat"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(TaxRateVat left, TaxRateVat right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="TaxRateVat"/> is less than or equal to the right <see cref="TaxRateVat"/>.
    /// </summary>
    /// <param name="left">The first <see cref="TaxRateVat"/> to compare.</param>
    /// <param name="right">The second <see cref="TaxRateVat"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(TaxRateVat left, TaxRateVat right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="TaxRateVat"/> is greater than the right <see cref="TaxRateVat"/>.
    /// </summary>
    /// <param name="left">The first <see cref="TaxRateVat"/> to compare.</param>
    /// <param name="right">The second <see cref="TaxRateVat"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(TaxRateVat left, TaxRateVat right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="TaxRateVat"/> is greater than or equal to the right <see cref="TaxRateVat"/>.
    /// </summary>
    /// <param name="left">The first <see cref="TaxRateVat"/> to compare.</param>
    /// <param name="right">The second <see cref="TaxRateVat"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(TaxRateVat left, TaxRateVat right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="TaxRateVat"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="TaxRateVat"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a recognized Chilean statutory VAT rate.</exception>
    public static TaxRateVat Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return TryParse(s.AsSpan(), provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid TaxRateVat: '{s}'." : "Invalid TaxRateVat.");
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="TaxRateVat"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="TaxRateVat"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a recognized Chilean statutory VAT rate.</exception>
    public static TaxRateVat Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var res)
            ? res
            : throw new FormatException(s.Length <= 32 ? $"Invalid TaxRateVat: '{s.ToString()}'." : "Invalid TaxRateVat.");

    /// <summary>
    /// Attempts to parse a character span into a <see cref="TaxRateVat"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="TaxRateVat"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out TaxRateVat result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="TaxRateVat"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="TaxRateVat"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out TaxRateVat result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }
}
