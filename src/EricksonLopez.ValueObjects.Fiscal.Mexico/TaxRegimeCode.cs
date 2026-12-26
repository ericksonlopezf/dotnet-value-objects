// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.Mexico;

/// <summary>
/// Represents an official SAT Tax Regime Code (<c>c_RegimenFiscal</c>, Anexo 20 CFDI 4.0).
/// </summary>
/// <remarks>
/// <para>Includes all 19 active statutory tax regimes (<c>601</c> through <c>626</c>) defined by SAT, as well as valid 3-digit codes for forward catalog compatibility.</para>
/// </remarks>
[RegulatoryRule("CAT.VAL.002")]
[ValueObject]
public readonly record struct TaxRegimeCode : IValueObject<TaxRegimeCode>, ISpanParsable<TaxRegimeCode>, IComparable<TaxRegimeCode>, IComparable
{
    private const int MaxRawInputLength = 128;

    /// <summary>Gets tax regime 601 (General de Ley Personas Morales).</summary>
    public static TaxRegimeCode GeneralLegalEntities => new("601", "General de Ley Personas Morales", false, true);

    /// <summary>Gets tax regime 603 (Personas Morales con Fines no Lucrativos).</summary>
    public static TaxRegimeCode NonProfitLegalEntities => new("603", "Personas Morales con Fines no Lucrativos", false, true);

    /// <summary>Gets tax regime 605 (Sueldos y Salarios).</summary>
    public static TaxRegimeCode WagesAndSalaries => new("605", "Sueldos y Salarios", true, false);

    /// <summary>Gets tax regime 606 (Arrendamiento).</summary>
    public static TaxRegimeCode Leasing => new("606", "Arrendamiento", true, false);

    /// <summary>Gets tax regime 607 (Régimen de Enajenación o Adquisición de Bienes).</summary>
    public static TaxRegimeCode DisposalOrAcquisitionOfGoods => new("607", "Régimen de Enajenación o Adquisición de Bienes", true, false);

    /// <summary>Gets tax regime 608 (Demás ingresos).</summary>
    public static TaxRegimeCode OtherIncomes => new("608", "Demás ingresos", true, false);

    /// <summary>Gets tax regime 610 (Residentes en el Extranjero sin Establecimiento Permanente en México).</summary>
    public static TaxRegimeCode ForeignResidents => new("610", "Residentes en el Extranjero sin Establecimiento Permanente en México", true, true);

    /// <summary>Gets tax regime 611 (Ingresos por Dividendos (socios y accionistas)).</summary>
    public static TaxRegimeCode DividendIncomes => new("611", "Ingresos por Dividendos (socios y accionistas)", true, false);

    /// <summary>Gets tax regime 612 (Personas Físicas con Actividades Empresariales y Profesionales).</summary>
    public static TaxRegimeCode BusinessActivities => new("612", "Personas Físicas con Actividades Empresariales y Profesionales", true, false);

    /// <summary>Gets tax regime 614 (Ingresos por intereses).</summary>
    public static TaxRegimeCode InterestIncomes => new("614", "Ingresos por intereses", true, false);

    /// <summary>Gets tax regime 615 (Régimen de los ingresos por obtención de premios).</summary>
    public static TaxRegimeCode PrizeIncomes => new("615", "Régimen de los ingresos por obtención de premios", true, false);

    /// <summary>Gets tax regime 616 (Sin obligaciones fiscales).</summary>
    public static TaxRegimeCode WithoutTaxObligations => new("616", "Sin obligaciones fiscales", true, false);

    /// <summary>Gets tax regime 620 (Sociedades Cooperativas de Producción que optan por diferir sus ingresos).</summary>
    public static TaxRegimeCode ProductionCooperatives => new("620", "Sociedades Cooperativas de Producción que optan por diferir sus ingresos", false, true);

    /// <summary>Gets tax regime 621 (Incorporación Fiscal).</summary>
    public static TaxRegimeCode FiscalIncorporation => new("621", "Incorporación Fiscal", true, false);

    /// <summary>Gets tax regime 622 (Actividades Agrícolas, Ganaderas, Silvícolas y Pesqueras).</summary>
    public static TaxRegimeCode AgriculturalActivities => new("622", "Actividades Agrícolas, Ganaderas, Silvícolas y Pesqueras", false, true);

    /// <summary>Gets tax regime 623 (Opcional para Grupos de Sociedades).</summary>
    public static TaxRegimeCode OptionalCorporateGroups => new("623", "Opcional para Grupos de Sociedades", false, true);

    /// <summary>Gets tax regime 624 (Coordinados).</summary>
    public static TaxRegimeCode Coordinated => new("624", "Coordinados", false, true);

    /// <summary>Gets tax regime 625 (Régimen de las Actividades Empresariales con ingresos a través de Plataformas Tecnológicas).</summary>
    public static TaxRegimeCode TechnologicalPlatforms => new("625", "Régimen de las Actividades Empresariales con ingresos a través de Plataformas Tecnológicas", true, false);

    /// <summary>Gets tax regime 626 (Régimen Simplificado de Confianza - RESICO).</summary>
    public static TaxRegimeCode SimplifiedTrustRegime => new("626", "Régimen Simplificado de Confianza", true, true);

    private readonly string _code;
    private readonly string _description;
    private readonly bool _appliesToPhysical;
    private readonly bool _appliesToMoral;

    private TaxRegimeCode(string code, string description, bool appliesToPhysical, bool appliesToMoral)
    {
        _code = code;
        _description = description;
        _appliesToPhysical = appliesToPhysical;
        _appliesToMoral = appliesToMoral;
    }

    /// <summary>
    /// Gets the 3-digit SAT regime code.
    /// </summary>
    public string Code => _code ?? string.Empty;

    /// <summary>
    /// Gets the official description.
    /// </summary>
    public string Description => _description ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this <see cref="TaxRegimeCode"/> instance was initialized through a factory rather than <c>default(TaxRegimeCode)</c>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_code);

    /// <summary>Gets a value indicating whether this regime applies to physical persons (Personas Físicas).</summary>
    public bool AppliesToPhysical => _appliesToPhysical;

    /// <summary>Gets a value indicating whether this regime applies to legal entities (Personas Morales).</summary>
    public bool AppliesToMoral => _appliesToMoral;

    /// <summary>
    /// Creates a validated <see cref="TaxRegimeCode"/> from a 3-digit code.
    /// </summary>
    /// <param name="code">The 3-digit SAT tax regime code (e.g. <c>601</c>, <c>626</c>).</param>
    /// <returns>A <see cref="Result{TaxRegimeCode}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<TaxRegimeCode> Create(string? code) =>
        Create(code.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="TaxRegimeCode"/> from a character span.
    /// Accepts bare code (<c>"601"</c>) or canonical formatted string (<c>"601 - General de Ley Personas Morales"</c>).
    /// </summary>
    /// <param name="input">A character span containing the 3-digit SAT tax regime code.</param>
    /// <returns>A <see cref="Result{TaxRegimeCode}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<TaxRegimeCode> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxRawInputLength)
        {
            return Result<TaxRegimeCode>.Failure(Error.Validation(
                "TaxRegimeCode.InvalidLength", "The tax regime input exceeds the maximum allowed length."));
        }

        int sepIndex = input.IndexOf(" - ");
        ReadOnlySpan<char> codeSpan;
        ReadOnlySpan<char> descSpan = default;
        if (sepIndex >= 0)
        {
            codeSpan = input[..sepIndex].Trim();
            descSpan = input[(sepIndex + 3)..].Trim();
        }
        else
        {
            codeSpan = input.Trim();
        }

        if (codeSpan.Length != 3)
        {
            return Result<TaxRegimeCode>.Failure(Error.Validation(
                "TaxRegimeCode.InvalidLength", "The tax regime code must contain exactly 3 characters."));
        }

        foreach (char c in codeSpan)
        {
            if (!char.IsAsciiDigit(c))
            {
                return Result<TaxRegimeCode>.Failure(Error.Validation(
                    "TaxRegimeCode.InvalidCharacters", "The tax regime code must only contain ASCII numeric digits."));
            }
        }

        if (codeSpan is "000")
        {
            return Result<TaxRegimeCode>.Failure(Error.Validation(
                "TaxRegimeCode.InvalidCode", "The tax regime code '000' is not valid in SAT c_RegimenFiscal."));
        }

        if (sepIndex >= 0)
        {
            if (descSpan.IsEmpty || ContainsDisallowedDescriptionChar(descSpan))
            {
                return Result<TaxRegimeCode>.Failure(Error.Validation(
                    "TaxRegimeCode.InvalidDescription", "The tax regime description is empty or contains disallowed control characters."));
            }
        }

        TaxRegimeCode matched;
        bool isKnown = true;
        switch (codeSpan)
        {
            case "601":
                matched = GeneralLegalEntities;
                break;
            case "603":
                matched = NonProfitLegalEntities;
                break;
            case "605":
                matched = WagesAndSalaries;
                break;
            case "606":
                matched = Leasing;
                break;
            case "607":
                matched = DisposalOrAcquisitionOfGoods;
                break;
            case "608":
                matched = OtherIncomes;
                break;
            case "610":
                matched = ForeignResidents;
                break;
            case "611":
                matched = DividendIncomes;
                break;
            case "612":
                matched = BusinessActivities;
                break;
            case "614":
                matched = InterestIncomes;
                break;
            case "615":
                matched = PrizeIncomes;
                break;
            case "616":
                matched = WithoutTaxObligations;
                break;
            case "620":
                matched = ProductionCooperatives;
                break;
            case "621":
                matched = FiscalIncorporation;
                break;
            case "622":
                matched = AgriculturalActivities;
                break;
            case "623":
                matched = OptionalCorporateGroups;
                break;
            case "624":
                matched = Coordinated;
                break;
            case "625":
                matched = TechnologicalPlatforms;
                break;
            case "626":
                matched = SimplifiedTrustRegime;
                break;
            default:
                isKnown = false;
                string dynamicDesc = sepIndex >= 0 ? descSpan.ToString() : "Tax Regime (Dynamic Catalog)";
                matched = new TaxRegimeCode(codeSpan.ToString(), dynamicDesc, false, false);
                break;
        }

        if (isKnown && sepIndex >= 0 && !IsMatchingDescription(matched, descSpan))
        {
            return Result<TaxRegimeCode>.Failure(Error.Validation(
                "TaxRegimeCode.InvalidDescription", "The provided description does not match the official SAT tax regime description."));
        }

        return Result<TaxRegimeCode>.Success(matched);
    }

    private static bool IsMatchingDescription(TaxRegimeCode matched, ReadOnlySpan<char> descSpan) =>
        descSpan.Equals(matched.Description.AsSpan(), StringComparison.OrdinalIgnoreCase) ||
        (matched._code == "605" && descSpan.Equals("Sueldos y Salarios e Ingresos Asimilados a Salarios".AsSpan(), StringComparison.OrdinalIgnoreCase));

    private static bool ContainsDisallowedDescriptionChar(ReadOnlySpan<char> span)
    {
        foreach (char c in span)
        {
            if (char.IsControl(c) || char.IsSurrogate(c))
            {
                return true;
            }
        }

        return false;
    }

    /// <inheritdoc/>
    public bool Equals(TaxRegimeCode other) =>
        IsInitialized == other.IsInitialized &&
        string.Equals(_code, other._code, StringComparison.Ordinal);

    /// <inheritdoc/>
    public override int GetHashCode() =>
        IsInitialized ? StringComparer.Ordinal.GetHashCode(_code) : 0;

    /// <inheritdoc/>
    public override string ToString() => IsInitialized ? $"{_code} - {_description}" : string.Empty;

    /// <inheritdoc/>
    public int CompareTo(TaxRegimeCode other)
    {
        if (!IsInitialized)
        {
            return other.IsInitialized ? -1 : 0;
        }

        if (!other.IsInitialized)
        {
            return 1;
        }

        return string.Compare(_code, other._code, StringComparison.Ordinal);
    }

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not of type <see cref="TaxRegimeCode"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is TaxRegimeCode other
            ? CompareTo(other)
            : throw new ArgumentException("Object must be of type TaxRegimeCode.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="TaxRegimeCode"/> is less than the right <see cref="TaxRegimeCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="TaxRegimeCode"/> to compare.</param>
    /// <param name="right">The second <see cref="TaxRegimeCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(TaxRegimeCode left, TaxRegimeCode right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="TaxRegimeCode"/> is less than or equal to the right <see cref="TaxRegimeCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="TaxRegimeCode"/> to compare.</param>
    /// <param name="right">The second <see cref="TaxRegimeCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(TaxRegimeCode left, TaxRegimeCode right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="TaxRegimeCode"/> is greater than the right <see cref="TaxRegimeCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="TaxRegimeCode"/> to compare.</param>
    /// <param name="right">The second <see cref="TaxRegimeCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(TaxRegimeCode left, TaxRegimeCode right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="TaxRegimeCode"/> is greater than or equal to the right <see cref="TaxRegimeCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="TaxRegimeCode"/> to compare.</param>
    /// <param name="right">The second <see cref="TaxRegimeCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(TaxRegimeCode left, TaxRegimeCode right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="TaxRegimeCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="TaxRegimeCode"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 3-digit SAT tax regime code.</exception>
    public static TaxRegimeCode Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="TaxRegimeCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="TaxRegimeCode"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a valid 3-digit SAT tax regime code.</exception>
    public static TaxRegimeCode Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        var res = Create(s);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into a <see cref="TaxRegimeCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="TaxRegimeCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out TaxRegimeCode result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="TaxRegimeCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="TaxRegimeCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out TaxRegimeCode result) =>
        TryParse(s.AsSpan(), provider, out result);
}
