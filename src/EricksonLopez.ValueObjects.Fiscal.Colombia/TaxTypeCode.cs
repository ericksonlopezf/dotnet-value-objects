// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.Colombia;

/// <summary>
/// Represents an official DIAN Tax Type Code (Tributos DIAN, Anexo Técnico 1.9, Tabla 11 / 13.2.2).
/// </summary>
/// <remarks>
/// <para>Official codes include the statutory DIAN tax and withholding identifiers defined by this catalog (<c>01</c> IVA, <c>02</c> IC, <c>03</c> ICA, <c>04</c> INC, <c>05</c> ReteIVA, <c>06</c> ReteRenta, <c>07</c> ReteICA, <c>20</c> through <c>26</c>, <c>30</c>, <c>34</c>, <c>35</c>, <c>36</c>, and <c>ZZ</c>).</para>
/// </remarks>
[ValueObject]
public readonly record struct TaxTypeCode : IValueObject<TaxTypeCode>, ISpanParsable<TaxTypeCode>, IComparable<TaxTypeCode>, IComparable
{
    private const int MaxRawInputLength = 128;

    /// <summary>Gets tax type 01 (IVA - Impuesto sobre las Ventas).</summary>
    public static TaxTypeCode Iva => new("01", "IVA (Impuesto sobre las Ventas)");

    /// <summary>Gets tax type 02 (IC - Impuesto al Consumo Departamental).</summary>
    public static TaxTypeCode Ic => new("02", "IC (Impuesto al Consumo Departamental)");

    /// <summary>Gets tax type 03 (ICA - Impuesto de Industria y Comercio).</summary>
    public static TaxTypeCode Ica => new("03", "ICA (Impuesto de Industria y Comercio)");

    /// <summary>Gets tax type 04 (INC - Impuesto Nacional al Consumo).</summary>
    public static TaxTypeCode Inc => new("04", "INC (Impuesto Nacional al Consumo)");

    /// <summary>Gets tax type 05 (ReteIVA - Retención sobre el IVA).</summary>
    public static TaxTypeCode ReteIva => new("05", "ReteIVA (Retención sobre el IVA)");

    /// <summary>Gets tax type 06 (ReteRenta - Retención sobre Renta).</summary>
    public static TaxTypeCode ReteRenta => new("06", "ReteRenta (Retención sobre Renta)");

    /// <summary>Gets tax type 07 (ReteICA - Retención sobre el ICA).</summary>
    public static TaxTypeCode ReteIca => new("07", "ReteICA (Retención sobre el ICA)");

    /// <summary>Gets tax type 20 (FtoHorticultura - Cuota de Fomento Hortifrutícola).</summary>
    public static TaxTypeCode FtoHorticultura => new("20", "FtoHorticultura (Cuota de Fomento Hortifrutícola)");

    /// <summary>Gets tax type 21 (Timbre - Impuesto de Timbre).</summary>
    public static TaxTypeCode Timbre => new("21", "Timbre (Impuesto de Timbre)");

    /// <summary>Gets tax type 22 (Bolsas - Impuesto Nacional al Consumo de Bolsa Plástica).</summary>
    public static TaxTypeCode Bolsas => new("22", "Bolsas (Impuesto Nacional al Consumo de Bolsa Plástica)");

    /// <summary>Gets tax type 23 (INCarbono - Impuesto Nacional al Carbono).</summary>
    public static TaxTypeCode InCarbono => new("23", "INCarbono (Impuesto Nacional al Carbono)");

    /// <summary>Gets tax type 24 (INCombustibles - Impuesto Nacional a los Combustibles).</summary>
    public static TaxTypeCode InCombustibles => new("24", "INCombustibles (Impuesto Nacional a los Combustibles)");

    /// <summary>Gets tax type 25 (Sobretasa Combustibles - Sobretasa a los Combustibles).</summary>
    public static TaxTypeCode SobretasaCombustibles => new("25", "Sobretasa Combustibles (Sobretasa a los Combustibles)");

    /// <summary>Gets tax type 26 (Sordicom - Contribución Minoristas Combustibles).</summary>
    public static TaxTypeCode Sordicom => new("26", "Sordicom (Contribución Minoristas Combustibles)");

    /// <summary>Gets tax type 30 (INCDatos - Impuesto Nacional al Consumo de Datos).</summary>
    public static TaxTypeCode IncDatos => new("30", "INCDatos (Impuesto Nacional al Consumo de Datos)");

    /// <summary>Gets tax type 34 (IBUA - Bebidas Ultraprocesadas Azucaradas).</summary>
    public static TaxTypeCode Ibua => new("34", "IBUA (Bebidas Ultraprocesadas Azucaradas)");

    /// <summary>Gets tax type 35 (ICUI - Comestibles Ultraprocesados).</summary>
    public static TaxTypeCode Icui => new("35", "ICUI (Comestibles Ultraprocesados)");

    /// <summary>Gets tax type 36 (ADValorem - Impuesto Ad Valorem Bebidas Alcohólicas).</summary>
    public static TaxTypeCode AdValorem => new("36", "ADValorem (Impuesto Ad Valorem Bebidas Alcohólicas)");

    /// <summary>Gets tax type ZZ (No aplica / Otros tributos).</summary>
    public static TaxTypeCode Zz => new("ZZ", "ZZ (No aplica / Otros tributos)");

    private readonly string _code;
    private readonly string _description;

    private TaxTypeCode(string code, string description)
    {
        _code = code;
        _description = description;
    }

    /// <summary>
    /// Gets the official 2-character DIAN tax code.
    /// </summary>
    public string Code => _code ?? string.Empty;

    /// <summary>
    /// Gets the official tax description.
    /// </summary>
    public string Description => _description ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this <see cref="TaxTypeCode"/> instance was initialized through a factory rather than <c>default(TaxTypeCode)</c>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_code);

    /// <summary>Gets a value indicating whether this tax represents IVA (<c>"01"</c>).</summary>
    public bool IsIva => _code == "01";

    /// <summary>Gets a value indicating whether this tax represents INC (<c>"04"</c>).</summary>
    public bool IsInc => _code == "04";

    /// <summary>Gets a value indicating whether this tax represents ICA (<c>"03"</c>).</summary>
    public bool IsIca => _code == "03";

    /// <summary>Gets a value indicating whether this tax represents IBUA (<c>"34"</c>).</summary>
    public bool IsIbua => _code == "34";

    /// <summary>Gets a value indicating whether this tax represents ICUI (<c>"35"</c>).</summary>
    public bool IsIcui => _code == "35";

    /// <summary>
    /// Creates a validated <see cref="TaxTypeCode"/> from a 2-character DIAN code.
    /// </summary>
    /// <param name="code">The 2-character DIAN tax type code (e.g. <c>"01"</c>, <c>"04"</c>, <c>"34"</c>, <c>"ZZ"</c>).</param>
    /// <returns>A <see cref="Result{TaxTypeCode}"/> containing the validated tax type or a domain validation error.</returns>
    public static Result<TaxTypeCode> Create(string? code) =>
        Create(code.AsSpan());

    /// <summary>
    /// Creates a validated <see cref="TaxTypeCode"/> from a character span.
    /// Accepts bare code (<c>"01"</c>) or canonical formatted string (<c>"01 - IVA (Impuesto sobre las Ventas)"</c>).
    /// </summary>
    /// <param name="input">A character span containing the DIAN tax type code.</param>
    /// <returns>A <see cref="Result{TaxTypeCode}"/> containing the validated tax type or a domain validation error.</returns>
    public static Result<TaxTypeCode> Create(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxRawInputLength)
        {
            return Result<TaxTypeCode>.Failure(Error.Validation(
                "TaxTypeCode.InvalidCode", "The DIAN tax code input exceeds the maximum allowed length."));
        }

        ReadOnlySpan<char> trimmed = input.Trim();
        if (trimmed.IsEmpty)
        {
            return Result<TaxTypeCode>.Failure(Error.Validation(
                "TaxTypeCode.InvalidCode", "The DIAN tax code is required."));
        }

        ReadOnlySpan<char> codeSpan = trimmed;
        ReadOnlySpan<char> descSpan = default;
        int sepIndex = trimmed.IndexOf(" - ");
        if (sepIndex >= 0)
        {
            codeSpan = trimmed[..sepIndex].Trim();
            descSpan = trimmed[(sepIndex + 3)..].Trim();
        }

        if (codeSpan.Length != 2 || !char.IsAsciiLetterOrDigit(codeSpan[0]) || !char.IsAsciiLetterOrDigit(codeSpan[1]))
        {
            return Result<TaxTypeCode>.Failure(Error.Validation(
                "TaxTypeCode.InvalidCode", "The DIAN tax code must contain exactly 2 ASCII alphanumeric characters ([0-9A-Z]{2})."));
        }

        Span<char> upperCode = stackalloc char[2];
        upperCode[0] = char.ToUpperInvariant(codeSpan[0]);
        upperCode[1] = char.ToUpperInvariant(codeSpan[1]);

        if (upperCode is "00")
        {
            return Result<TaxTypeCode>.Failure(Error.Validation(
                "TaxTypeCode.InvalidCode", "The DIAN tax code '00' is not valid."));
        }

        if (sepIndex >= 0 && (descSpan.IsEmpty || ContainsDisallowedDescriptionChar(descSpan)))
        {
            return Result<TaxTypeCode>.Failure(Error.Validation(
                "TaxTypeCode.InvalidDescription", "The DIAN tax description is empty or contains disallowed control characters."));
        }

        TaxTypeCode matched;
        switch (upperCode)
        {
            case "01":
                matched = Iva;
                break;
            case "02":
                matched = Ic;
                break;
            case "03":
                matched = Ica;
                break;
            case "04":
                matched = Inc;
                break;
            case "05":
                matched = ReteIva;
                break;
            case "06":
                matched = ReteRenta;
                break;
            case "07":
                matched = ReteIca;
                break;
            case "20":
                matched = FtoHorticultura;
                break;
            case "21":
                matched = Timbre;
                break;
            case "22":
                matched = Bolsas;
                break;
            case "23":
                matched = InCarbono;
                break;
            case "24":
                matched = InCombustibles;
                break;
            case "25":
                matched = SobretasaCombustibles;
                break;
            case "26":
                matched = Sordicom;
                break;
            case "30":
                matched = IncDatos;
                break;
            case "34":
                matched = Ibua;
                break;
            case "35":
                matched = Icui;
                break;
            case "36":
                matched = AdValorem;
                break;
            case "ZZ":
                matched = Zz;
                break;
            default:
                return Result<TaxTypeCode>.Failure(Error.Validation(
                    "TaxTypeCode.InvalidCode", "The provided code is not a recognized official DIAN tax type code."));
        }

        if (sepIndex >= 0 && !descSpan.Equals(matched.Description.AsSpan(), StringComparison.OrdinalIgnoreCase))
        {
            return Result<TaxTypeCode>.Failure(Error.Validation(
                "TaxTypeCode.InvalidDescription", "The provided description does not match the official DIAN tax description."));
        }

        return Result<TaxTypeCode>.Success(matched);
    }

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
    public bool Equals(TaxTypeCode other) =>
        IsInitialized == other.IsInitialized &&
        string.Equals(_code, other._code, StringComparison.Ordinal);

    /// <inheritdoc/>
    public override int GetHashCode() =>
        IsInitialized ? StringComparer.Ordinal.GetHashCode(_code) : 0;

    /// <inheritdoc/>
    public override string ToString() => IsInitialized ? $"{_code} - {_description}" : string.Empty;

    /// <inheritdoc/>
    public int CompareTo(TaxTypeCode other)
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
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not of type <see cref="TaxTypeCode"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is TaxTypeCode other
            ? CompareTo(other)
            : throw new ArgumentException("Object must be of type TaxTypeCode.", nameof(obj));
    }

    /// <summary>
    /// Determines whether the left <see cref="TaxTypeCode"/> is less than the right <see cref="TaxTypeCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="TaxTypeCode"/> to compare.</param>
    /// <param name="right">The second <see cref="TaxTypeCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(TaxTypeCode left, TaxTypeCode right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left <see cref="TaxTypeCode"/> is less than or equal to the right <see cref="TaxTypeCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="TaxTypeCode"/> to compare.</param>
    /// <param name="right">The second <see cref="TaxTypeCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(TaxTypeCode left, TaxTypeCode right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left <see cref="TaxTypeCode"/> is greater than the right <see cref="TaxTypeCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="TaxTypeCode"/> to compare.</param>
    /// <param name="right">The second <see cref="TaxTypeCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(TaxTypeCode left, TaxTypeCode right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left <see cref="TaxTypeCode"/> is greater than or equal to the right <see cref="TaxTypeCode"/>.
    /// </summary>
    /// <param name="left">The first <see cref="TaxTypeCode"/> to compare.</param>
    /// <param name="right">The second <see cref="TaxTypeCode"/> to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(TaxTypeCode left, TaxTypeCode right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses a string into a validated <see cref="TaxTypeCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="TaxTypeCode"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a recognized DIAN tax type code.</exception>
    public static TaxTypeCode Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Parses a character span into a validated <see cref="TaxTypeCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <returns>A validated <see cref="TaxTypeCode"/> instance.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not a recognized DIAN tax type code.</exception>
    public static TaxTypeCode Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        var res = Create(s);
        return res.IsSuccess ? res.Value : throw new FormatException(res.Error.Description);
    }

    /// <summary>
    /// Attempts to parse a character span into a <see cref="TaxTypeCode"/> instance.
    /// </summary>
    /// <param name="s">The character span to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="TaxTypeCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out TaxTypeCode result)
    {
        var res = Create(s);
        result = res.IsSuccess ? res.Value : default;
        return res.IsSuccess;
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="TaxTypeCode"/> instance.
    /// </summary>
    /// <param name="s">The string representation to parse.</param>
    /// <param name="provider">An optional format provider (unused).</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="TaxTypeCode"/> if parsing succeeded; otherwise, <c>default</c>.</param>
    /// <returns><see langword="true"/> if <paramref name="s"/> was parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out TaxTypeCode result) =>
        TryParse(s.AsSpan(), provider, out result);
}
