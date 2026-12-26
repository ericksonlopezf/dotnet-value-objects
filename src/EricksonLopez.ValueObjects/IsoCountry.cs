// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents an immutable ISO 3166-1 country and territory descriptor (complete 249-entry official catalog) enriched with
/// Dominican Republic DGII Formato 609 foreign-payment country codes, ITU-T E.164 calling prefixes, and ISO 4217 currency codes.
/// </summary>
public sealed record IsoCountry : IValueObject<IsoCountry>
{
    private static readonly IsoCountry[] s_catalog = CreateCatalog();
    private static readonly ReadOnlyCollection<IsoCountry> s_readOnlyCatalog = Array.AsReadOnly(s_catalog);
    private static readonly IsoCountry?[] s_byAlpha2Fast = BuildFastAlpha2Table(s_catalog);
    private static readonly FrozenDictionary<string, IsoCountry> s_byAlpha2 = BuildIndex(s_catalog, static c => c.Alpha2);
    private static readonly FrozenDictionary<string, IsoCountry> s_byAlpha3 = BuildIndex(s_catalog, static c => c.Alpha3);
    private static readonly FrozenDictionary<string, IsoCountry> s_byDgii = BuildIndex(s_catalog, static c => c.DgiiCode);
    private static readonly FrozenDictionary<string, IsoCountry> s_byName = BuildNameIndex(s_catalog);

    /// <summary>Gets the strongly-typed <see cref="CountryCode"/> (<see cref="Alpha2"/>).</summary>
    public CountryCode Code { get; }

    /// <summary>Gets the two-letter ISO 3166-1 alpha-2 code (e.g., <c>"DO"</c>).</summary>
    public string Alpha2 { get; }

    /// <summary>Gets the three-letter ISO 3166-1 alpha-3 code (e.g., <c>"DOM"</c>).</summary>
    public string Alpha3 { get; }

    /// <summary>Gets the three-digit ISO 3166-1 numeric code (e.g., <c>"214"</c>).</summary>
    public string NumericCode { get; }

    /// <summary>Gets the three-digit DGII Formato 609 country code used in Dominican Republic tax filings (e.g., <c>"214"</c>).</summary>
    public string DgiiCode { get; }

    /// <summary>Gets the official English country name.</summary>
    public string EnglishName { get; }

    /// <summary>Gets the official Spanish country name.</summary>
    public string SpanishName { get; }

    /// <summary>Gets the ITU-T E.164 international dialing code (e.g., <c>"+1-809"</c>, <c>"+1"</c>, <c>"+34"</c>).</summary>
    public string CallingCode { get; }

    /// <summary>Gets the primary ISO 4217 three-letter currency code (e.g., <c>"DOP"</c>, <c>"USD"</c>).</summary>
    public string CurrencyCode { get; }

    private IsoCountry(
        string alpha2,
        string alpha3,
        string numericCode,
        string dgiiCode,
        string englishName,
        string spanishName,
        string callingCode,
        string currencyCode)
    {
        Code = new CountryCode(alpha2);
        Alpha2 = alpha2;
        Alpha3 = alpha3;
        NumericCode = numericCode;
        DgiiCode = dgiiCode;
        EnglishName = englishName;
        SpanishName = spanishName;
        CallingCode = callingCode;
        CurrencyCode = currencyCode;
    }

    /// <summary>
    /// Gets the read-only catalog of all 249 standard ISO 3166-1 countries and territories with DGII Formato 609 codes.
    /// </summary>
    public static IReadOnlyList<IsoCountry> All => s_readOnlyCatalog;

    /// <summary>Gets the Dominican Republic (<c>DO</c> / <c>DOM</c> / DGII <c>214</c>) catalog entry.</summary>
    public static IsoCountry DominicanRepublic => s_byAlpha2["DO"];

    /// <summary>Gets the United States (<c>US</c> / <c>USA</c> / DGII <c>840</c>) catalog entry.</summary>
    public static IsoCountry UnitedStates => s_byAlpha2["US"];

    /// <summary>Gets the Puerto Rico (<c>PR</c> / <c>PRI</c> / DGII <c>630</c>) catalog entry.</summary>
    public static IsoCountry PuertoRico => s_byAlpha2["PR"];

    /// <summary>Gets the Spain (<c>ES</c> / <c>ESP</c> / DGII <c>724</c>) catalog entry.</summary>
    public static IsoCountry Spain => s_byAlpha2["ES"];

    /// <summary>
    /// Creates or resolves an <see cref="IsoCountry"/> by ISO alpha-2, alpha-3, numeric/DGII 609 code, or localized country name.
    /// </summary>
    /// <param name="codeOrName">The code or name to resolve.</param>
    /// <returns>A <see cref="Result{IsoCountry}"/> containing the matched entry or a NotFound/Validation error.</returns>
    public static Result<IsoCountry> Create(string? codeOrName) => FromCode(codeOrName);

    /// <summary>
    /// Resolves an <see cref="IsoCountry"/> by ISO alpha-2, alpha-3, numeric/DGII 609 code, or localized country name.
    /// </summary>
    /// <param name="codeOrName">The code or name to resolve.</param>
    /// <returns>A <see cref="Result{IsoCountry}"/> containing the matched entry or a NotFound/Validation error.</returns>
    public static Result<IsoCountry> FromCode(string? codeOrName) =>
        codeOrName is null
            ? Result<IsoCountry>.Failure(Error.Validation(
                "IsoCountry.Required",
                "Country code or name is required."))
            : FromCodeSpan(codeOrName.AsSpan());

    internal static Result<IsoCountry> FromCodeSpan(ReadOnlySpan<char> codeOrName)
    {
        if (codeOrName.IsWhiteSpace())
        {
            return Result<IsoCountry>.Failure(Error.Validation(
                "IsoCountry.Required",
                "Country code or name is required."));
        }

        if (codeOrName.Length > 128)
        {
            return Result<IsoCountry>.Failure(Error.Validation(
                "IsoCountry.TooLong",
                "Country code or name exceeds maximum length."));
        }

        ReadOnlySpan<char> key = codeOrName.Trim();
        if (TryGetByAlpha2(key, out var byA2) && byA2 is not null) return Result<IsoCountry>.Success(byA2);
        if (TryGetByAlpha3Span(key, out var byA3) && byA3 is not null) return Result<IsoCountry>.Success(byA3);
        if (TryGetByDgiiCodeSpan(key, out var byDgii) && byDgii is not null) return Result<IsoCountry>.Success(byDgii);
        if (TryGetByNameSpan(key, out var byName) && byName is not null) return Result<IsoCountry>.Success(byName);

        return Result<IsoCountry>.Failure(Error.NotFound(
            "IsoCountry.NotFound",
            "Country was not found in the ISO 3166-1 / DGII 609 catalog."));
    }

    /// <summary>Attempts to find an <see cref="IsoCountry"/> by its ISO 3166-1 alpha-2 code.</summary>
    /// <param name="alpha2">The two-letter ISO 3166-1 alpha-2 code.</param>
    /// <param name="country">When this method returns, contains the matched <see cref="IsoCountry"/> if found; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if a matching country was found; otherwise, <see langword="false"/>.</returns>
    public static bool TryGetByAlpha2(string? alpha2, out IsoCountry? country)
    {
        if (alpha2 is null)
        {
            country = null;
            return false;
        }

        return TryGetByAlpha2(alpha2.AsSpan(), out country);
    }

    /// <summary>Attempts to find an <see cref="IsoCountry"/> by its ISO 3166-1 alpha-3 code.</summary>
    /// <param name="alpha3">The three-letter ISO 3166-1 alpha-3 code.</param>
    /// <param name="country">When this method returns, contains the matched <see cref="IsoCountry"/> if found; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if a matching country was found; otherwise, <see langword="false"/>.</returns>
    public static bool TryGetByAlpha3(string? alpha3, out IsoCountry? country)
    {
        if (alpha3 is null)
        {
            country = null;
            return false;
        }

        return TryGetByAlpha3Span(alpha3.AsSpan(), out country);
    }

    internal static bool TryGetByAlpha3Span(ReadOnlySpan<char> alpha3, out IsoCountry? country)
    {
        ReadOnlySpan<char> trimmed = alpha3.Trim();
        if (trimmed.IsEmpty)
        {
            country = null;
            return false;
        }

        return s_byAlpha3.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(trimmed, out country);
    }

    /// <summary>Attempts to find an <see cref="IsoCountry"/> by its three-digit DGII Formato 609 / ISO numeric code.</summary>
    /// <param name="dgiiCode">The three-digit DGII Formato 609 or ISO 3166-1 numeric code.</param>
    /// <param name="country">When this method returns, contains the matched <see cref="IsoCountry"/> if found; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if a matching country was found; otherwise, <see langword="false"/>.</returns>
    public static bool TryGetByDgiiCode(string? dgiiCode, out IsoCountry? country)
    {
        if (dgiiCode is null)
        {
            country = null;
            return false;
        }

        return TryGetByDgiiCodeSpan(dgiiCode.AsSpan(), out country);
    }

    internal static bool TryGetByDgiiCodeSpan(ReadOnlySpan<char> dgiiCode, out IsoCountry? country)
    {
        ReadOnlySpan<char> trimmed = dgiiCode.Trim();
        if (trimmed.IsEmpty)
        {
            country = null;
            return false;
        }

        var lookup = s_byDgii.GetAlternateLookup<ReadOnlySpan<char>>();
        if (trimmed.Length < 3 &&
            int.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out int num) &&
            num > 0)
        {
            Span<char> padded = stackalloc char[3];
            padded[0] = '0';
            padded[1] = (char)('0' + (num / 10));
            padded[2] = (char)('0' + (num % 10));
            return lookup.TryGetValue(padded, out country);
        }

        return lookup.TryGetValue(trimmed, out country);
    }

    /// <summary>Attempts to find an <see cref="IsoCountry"/> by its English or Spanish name.</summary>
    /// <param name="name">The English or Spanish country name.</param>
    /// <param name="country">When this method returns, contains the matched <see cref="IsoCountry"/> if found; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if a matching country was found; otherwise, <see langword="false"/>.</returns>
    public static bool TryGetByName(string? name, out IsoCountry? country)
    {
        if (name is null)
        {
            country = null;
            return false;
        }

        return TryGetByNameSpan(name.AsSpan(), out country);
    }

    internal static bool TryGetByNameSpan(ReadOnlySpan<char> name, out IsoCountry? country)
    {
        ReadOnlySpan<char> trimmed = name.Trim();
        if (trimmed.IsEmpty)
        {
            country = null;
            return false;
        }

        return s_byName.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(trimmed, out country);
    }

    /// <summary>Attempts to find an <see cref="IsoCountry"/> by its ISO 3166-1 alpha-2 character span with zero heap allocations.</summary>
    /// <param name="alpha2">The character span containing the two-letter ISO 3166-1 alpha-2 code.</param>
    /// <param name="country">When this method returns, contains the matched <see cref="IsoCountry"/> if found; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if a matching country was found; otherwise, <see langword="false"/>.</returns>
    public static bool TryGetByAlpha2(ReadOnlySpan<char> alpha2, out IsoCountry? country)
    {
        ReadOnlySpan<char> trimmed = alpha2.Trim();
        if (trimmed.Length != 2)
        {
            country = null;
            return false;
        }

        int i0 = trimmed[0] is >= 'A' and <= 'Z' ? trimmed[0] - 'A' : (trimmed[0] is >= 'a' and <= 'z' ? trimmed[0] - 'a' : -1);
        int i1 = trimmed[1] is >= 'A' and <= 'Z' ? trimmed[1] - 'A' : (trimmed[1] is >= 'a' and <= 'z' ? trimmed[1] - 'a' : -1);
        if ((i0 | i1) < 0)
        {
            country = null;
            return false;
        }

        country = s_byAlpha2Fast[(i0 * 26) + i1];
        return country is not null;
    }

    private static IsoCountry?[] BuildFastAlpha2Table(IsoCountry[] items)
    {
        var table = new IsoCountry?[26 * 26];
        for (int i = 0; i < items.Length; i++)
        {
            string a2 = items[i].Alpha2;
            table[((a2[0] - 'A') * 26) + (a2[1] - 'A')] = items[i];
        }

        return table;
    }

    private static FrozenDictionary<string, IsoCountry> BuildIndex(IsoCountry[] items, Func<IsoCountry, string> keySelector)
    {
        var dict = new Dictionary<string, IsoCountry>(items.Length, StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < items.Length; i++)
        {
            dict[keySelector(items[i])] = items[i];
        }

        return dict.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
    }

    private static FrozenDictionary<string, IsoCountry> BuildNameIndex(IsoCountry[] items)
    {
        var dict = new Dictionary<string, IsoCountry>(items.Length * 2 + 16, StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < items.Length; i++)
        {
            var item = items[i];
            dict[item.EnglishName] = item;
            dict[item.SpanishName] = item;
        }

        dict["Republica Dominicana"] = dict["Dominican Republic"];
        dict["Estados Unidos de America"] = dict["United States"];
        dict["Estados Unidos de América"] = dict["United States"];
        dict["USA"] = dict["United States"];
        dict["Espana"] = dict["Spain"];
        dict["Mexico"] = dict["México"];
        dict["Panama"] = dict["Panamá"];
        dict["Peru"] = dict["Perú"];
        dict["Haiti"] = dict["Haití"];
        dict["Canada"] = dict["Canadá"];
        dict["Japon"] = dict["Japón"];
        dict["Belgica"] = dict["Bélgica"];
        dict["Paises Bajos"] = dict["Países Bajos"];
        return dict.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
    }

    private static IsoCountry[] CreateCatalog() =>
    [
        new("AD", "AND", "020", "020", "Andorra", "Andorra", "+376", "EUR"),
        new("AE", "ARE", "784", "784", "United Arab Emirates", "Emiratos Árabes Unidos", "+971", "AED"),
        new("AF", "AFG", "004", "004", "Afghanistan", "Afganistán", "+93", "AFN"),
        new("AG", "ATG", "028", "028", "Antigua and Barbuda", "Antigua y Barbuda", "+1-268", "XCD"),
        new("AI", "AIA", "660", "660", "Anguilla", "Anguila", "+1-264", "XCD"),
        new("AL", "ALB", "008", "008", "Albania", "Albania", "+355", "ALL"),
        new("AM", "ARM", "051", "051", "Armenia", "Armenia", "+374", "AMD"),
        new("AO", "AGO", "024", "024", "Angola", "Angola", "+244", "AOA"),
        new("AQ", "ATA", "010", "010", "Antarctica", "Antártida", "+672", "USD"),
        new("AR", "ARG", "032", "032", "Argentina", "Argentina", "+54", "ARS"),
        new("AS", "ASM", "016", "016", "American Samoa", "Samoa Americana", "+1-684", "USD"),
        new("AT", "AUT", "040", "040", "Austria", "Austria", "+43", "EUR"),
        new("AU", "AUS", "036", "036", "Australia", "Australia", "+61", "AUD"),
        new("AW", "ABW", "533", "533", "Aruba", "Aruba", "+297", "AWG"),
        new("AX", "ALA", "248", "248", "Aland Islands", "Islas Åland", "+358", "EUR"),
        new("AZ", "AZE", "031", "031", "Azerbaijan", "Azerbaiyán", "+994", "AZN"),
        new("BA", "BIH", "070", "070", "Bosnia and Herzegovina", "Bosnia y Herzegovina", "+387", "BAM"),
        new("BB", "BRB", "052", "052", "Barbados", "Barbados", "+1-246", "BBD"),
        new("BD", "BGD", "050", "050", "Bangladesh", "Bangladés", "+880", "BDT"),
        new("BE", "BEL", "056", "056", "Belgium", "Bélgica", "+32", "EUR"),
        new("BF", "BFA", "854", "854", "Burkina Faso", "Burkina Faso", "+226", "XOF"),
        new("BG", "BGR", "100", "100", "Bulgaria", "Bulgaria", "+359", "BGN"),
        new("BH", "BHR", "048", "048", "Bahrain", "Baréin", "+973", "BHD"),
        new("BI", "BDI", "108", "108", "Burundi", "Burundi", "+257", "BIF"),
        new("BJ", "BEN", "204", "204", "Benin", "Benín", "+229", "XOF"),
        new("BL", "BLM", "652", "652", "Saint Barthelemy", "San Bartolomé", "+590", "EUR"),
        new("BM", "BMU", "060", "060", "Bermuda", "Bermudas", "+1-441", "BMD"),
        new("BN", "BRN", "096", "096", "Brunei", "Brunéi", "+673", "BND"),
        new("BO", "BOL", "068", "068", "Bolivia", "Bolivia", "+591", "BOB"),
        new("BQ", "BES", "535", "535", "Caribbean Netherlands", "Caribe Neerlandés", "+599", "USD"),
        new("BR", "BRA", "076", "076", "Brazil", "Brasil", "+55", "BRL"),
        new("BS", "BHS", "044", "044", "Bahamas", "Bahamas", "+1-242", "BSD"),
        new("BT", "BTN", "064", "064", "Bhutan", "Bután", "+975", "BTN"),
        new("BV", "BVT", "074", "074", "Bouvet Island", "Isla Bouvet", "+47", "NOK"),
        new("BW", "BWA", "072", "072", "Botswana", "Botsuana", "+267", "BWP"),
        new("BY", "BLR", "112", "112", "Belarus", "Bielorrusia", "+375", "BYN"),
        new("BZ", "BLZ", "084", "084", "Belize", "Belice", "+501", "BZD"),
        new("CA", "CAN", "124", "124", "Canada", "Canadá", "+1", "CAD"),
        new("CC", "CCK", "166", "166", "Cocos (Keeling) Islands", "Islas Cocos", "+61", "AUD"),
        new("CD", "COD", "180", "180", "Democratic Republic of the Congo", "República Democrática del Congo", "+243", "CDF"),
        new("CF", "CAF", "140", "140", "Central African Republic", "República Centroafricana", "+236", "XAF"),
        new("CG", "COG", "178", "178", "Republic of the Congo", "República del Congo", "+242", "XAF"),
        new("CH", "CHE", "756", "756", "Switzerland", "Suiza", "+41", "CHF"),
        new("CI", "CIV", "384", "384", "Ivory Coast", "Costa de Marfil", "+225", "XOF"),
        new("CK", "COK", "184", "184", "Cook Islands", "Islas Cook", "+682", "NZD"),
        new("CL", "CHL", "152", "152", "Chile", "Chile", "+56", "CLP"),
        new("CM", "CMR", "120", "120", "Cameroon", "Camerún", "+237", "XAF"),
        new("CN", "CHN", "156", "156", "China", "China", "+86", "CNY"),
        new("CO", "COL", "170", "170", "Colombia", "Colombia", "+57", "COP"),
        new("CR", "CRI", "188", "188", "Costa Rica", "Costa Rica", "+506", "CRC"),
        new("CU", "CUB", "192", "192", "Cuba", "Cuba", "+53", "CUP"),
        new("CV", "CPV", "132", "132", "Cape Verde", "Cabo Verde", "+238", "CVE"),
        new("CW", "CUW", "531", "531", "Curacao", "Curazao", "+599", "ANG"),
        new("CX", "CXR", "162", "162", "Christmas Island", "Isla de Navidad", "+61", "AUD"),
        new("CY", "CYP", "196", "196", "Cyprus", "Chipre", "+357", "EUR"),
        new("CZ", "CZE", "203", "203", "Czechia", "Chequia", "+420", "CZK"),
        new("DE", "DEU", "276", "276", "Germany", "Alemania", "+49", "EUR"),
        new("DJ", "DJI", "262", "262", "Djibouti", "Yibuti", "+253", "DJF"),
        new("DK", "DNK", "208", "208", "Denmark", "Dinamarca", "+45", "DKK"),
        new("DM", "DMA", "212", "212", "Dominica", "Dominica", "+1-767", "XCD"),
        new("DO", "DOM", "214", "214", "Dominican Republic", "República Dominicana", "+1-809", "DOP"),
        new("DZ", "DZA", "012", "012", "Algeria", "Argelia", "+213", "DZD"),
        new("EC", "ECU", "218", "218", "Ecuador", "Ecuador", "+593", "USD"),
        new("EE", "EST", "233", "233", "Estonia", "Estonia", "+372", "EUR"),
        new("EG", "EGY", "818", "818", "Egypt", "Egipto", "+20", "EGP"),
        new("EH", "ESH", "732", "732", "Western Sahara", "Sahara Occidental", "+212", "MAD"),
        new("ER", "ERI", "232", "232", "Eritrea", "Eritrea", "+291", "ERN"),
        new("ES", "ESP", "724", "724", "Spain", "España", "+34", "EUR"),
        new("ET", "ETH", "231", "231", "Ethiopia", "Etiopía", "+251", "ETB"),
        new("FI", "FIN", "246", "246", "Finland", "Finlandia", "+358", "EUR"),
        new("FJ", "FJI", "242", "242", "Fiji", "Fiyi", "+679", "FJD"),
        new("FK", "FLK", "238", "238", "Falkland Islands", "Islas Malvinas", "+500", "FKP"),
        new("FM", "FSM", "583", "583", "Micronesia", "Micronesia", "+691", "USD"),
        new("FO", "FRO", "234", "234", "Faroe Islands", "Islas Feroe", "+298", "DKK"),
        new("FR", "FRA", "250", "250", "France", "Francia", "+33", "EUR"),
        new("GA", "GAB", "266", "266", "Gabon", "Gabón", "+241", "XAF"),
        new("GB", "GBR", "826", "826", "United Kingdom", "Reino Unido", "+44", "GBP"),
        new("GD", "GRD", "308", "308", "Grenada", "Granada", "+1-473", "XCD"),
        new("GE", "GEO", "268", "268", "Georgia", "Georgia", "+995", "GEL"),
        new("GF", "GUF", "254", "254", "French Guiana", "Guayana Francesa", "+594", "EUR"),
        new("GG", "GGY", "831", "831", "Guernsey", "Guernesey", "+44", "GBP"),
        new("GH", "GHA", "288", "288", "Ghana", "Ghana", "+233", "GHS"),
        new("GI", "GIB", "292", "292", "Gibraltar", "Gibraltar", "+350", "GIP"),
        new("GL", "GRL", "304", "304", "Greenland", "Groenlandia", "+299", "DKK"),
        new("GM", "GMB", "270", "270", "Gambia", "Gambia", "+220", "GMD"),
        new("GN", "GIN", "324", "324", "Guinea", "Guinea", "+224", "GNF"),
        new("GP", "GLP", "312", "312", "Guadeloupe", "Guadalupe", "+590", "EUR"),
        new("GQ", "GNQ", "226", "226", "Equatorial Guinea", "Guinea Ecuatorial", "+240", "XAF"),
        new("GR", "GRC", "300", "300", "Greece", "Grecia", "+30", "EUR"),
        new("GS", "SGS", "239", "239", "South Georgia and the South Sandwich Islands", "Islas Georgias del Sur y Sandwich del Sur", "+500", "GBP"),
        new("GT", "GTM", "320", "320", "Guatemala", "Guatemala", "+502", "GTQ"),
        new("GU", "GUM", "316", "316", "Guam", "Guam", "+1-671", "USD"),
        new("GW", "GNB", "624", "624", "Guinea-Bissau", "Guinea-Bisáu", "+245", "XOF"),
        new("GY", "GUY", "328", "328", "Guyana", "Guyana", "+592", "GYD"),
        new("HK", "HKG", "344", "344", "Hong Kong", "Hong Kong", "+852", "HKD"),
        new("HM", "HMD", "334", "334", "Heard Island and McDonald Islands", "Islas Heard y McDonald", "+672", "AUD"),
        new("HN", "HND", "340", "340", "Honduras", "Honduras", "+504", "HNL"),
        new("HR", "HRV", "191", "191", "Croatia", "Croacia", "+385", "EUR"),
        new("HT", "HTI", "332", "332", "Haiti", "Haití", "+509", "HTG"),
        new("HU", "HUN", "348", "348", "Hungary", "Hungría", "+36", "HUF"),
        new("ID", "IDN", "360", "360", "Indonesia", "Indonesia", "+62", "IDR"),
        new("IE", "IRL", "372", "372", "Ireland", "Irlanda", "+353", "EUR"),
        new("IL", "ISR", "376", "376", "Israel", "Israel", "+972", "ILS"),
        new("IM", "IMN", "833", "833", "Isle of Man", "Isla de Man", "+44", "GBP"),
        new("IN", "IND", "356", "356", "India", "India", "+91", "INR"),
        new("IO", "IOT", "086", "086", "British Indian Ocean Territory", "Territorio Británico del Océano Índico", "+246", "USD"),
        new("IQ", "IRQ", "368", "368", "Iraq", "Irak", "+964", "IQD"),
        new("IR", "IRN", "364", "364", "Iran", "Irán", "+98", "IRR"),
        new("IS", "ISL", "352", "352", "Iceland", "Islandia", "+354", "ISK"),
        new("IT", "ITA", "380", "380", "Italy", "Italia", "+39", "EUR"),
        new("JE", "JEY", "832", "832", "Jersey", "Jersey", "+44", "GBP"),
        new("JM", "JAM", "388", "388", "Jamaica", "Jamaica", "+1-876", "JMD"),
        new("JO", "JOR", "400", "400", "Jordan", "Jordania", "+962", "JOD"),
        new("JP", "JPN", "392", "392", "Japan", "Japón", "+81", "JPY"),
        new("KE", "KEN", "404", "404", "Kenya", "Kenia", "+254", "KES"),
        new("KG", "KGZ", "417", "417", "Kyrgyzstan", "Kirguistán", "+996", "KGS"),
        new("KH", "KHM", "116", "116", "Cambodia", "Camboya", "+855", "KHR"),
        new("KI", "KIR", "296", "296", "Kiribati", "Kiribati", "+686", "AUD"),
        new("KM", "COM", "174", "174", "Comoros", "Comoras", "+269", "KMF"),
        new("KN", "KNA", "659", "659", "Saint Kitts and Nevis", "San Cristóbal y Nieves", "+1-869", "XCD"),
        new("KP", "PRK", "408", "408", "North Korea", "Corea del Norte", "+850", "KPW"),
        new("KR", "KOR", "410", "410", "South Korea", "Corea del Sur", "+82", "KRW"),
        new("KW", "KWT", "414", "414", "Kuwait", "Kuwait", "+965", "KWD"),
        new("KY", "CYM", "136", "136", "Cayman Islands", "Islas Caimán", "+1-345", "KYD"),
        new("KZ", "KAZ", "398", "398", "Kazakhstan", "Kazajistán", "+7", "KZT"),
        new("LA", "LAO", "418", "418", "Laos", "Laos", "+856", "LAK"),
        new("LB", "LBN", "422", "422", "Lebanon", "Líbano", "+961", "LBP"),
        new("LC", "LCA", "662", "662", "Saint Lucia", "Santa Lucía", "+1-758", "XCD"),
        new("LI", "LIE", "438", "438", "Liechtenstein", "Liechtenstein", "+423", "CHF"),
        new("LK", "LKA", "144", "144", "Sri Lanka", "Sri Lanka", "+94", "LKR"),
        new("LR", "LBR", "430", "430", "Liberia", "Liberia", "+231", "LRD"),
        new("LS", "LSO", "426", "426", "Lesotho", "Lesoto", "+266", "LSL"),
        new("LT", "LTU", "440", "440", "Lithuania", "Lituania", "+370", "EUR"),
        new("LU", "LUX", "442", "442", "Luxembourg", "Luxemburgo", "+352", "EUR"),
        new("LV", "LVA", "428", "428", "Latvia", "Letonia", "+371", "EUR"),
        new("LY", "LBY", "434", "434", "Libya", "Libia", "+218", "LYD"),
        new("MA", "MAR", "504", "504", "Morocco", "Marruecos", "+212", "MAD"),
        new("MC", "MCO", "492", "492", "Monaco", "Mónaco", "+377", "EUR"),
        new("MD", "MDA", "498", "498", "Moldova", "Moldavia", "+373", "MDL"),
        new("ME", "MNE", "499", "499", "Montenegro", "Montenegro", "+382", "EUR"),
        new("MF", "MAF", "663", "663", "Saint Martin", "San Martín", "+590", "EUR"),
        new("MG", "MDG", "450", "450", "Madagascar", "Madagascar", "+261", "MGA"),
        new("MH", "MHL", "584", "584", "Marshall Islands", "Islas Marshall", "+692", "USD"),
        new("MK", "MKD", "807", "807", "North Macedonia", "Macedonia del Norte", "+389", "MKD"),
        new("ML", "MLI", "466", "466", "Mali", "Malí", "+223", "XOF"),
        new("MM", "MMR", "104", "104", "Myanmar", "Birmania", "+95", "MMK"),
        new("MN", "MNG", "496", "496", "Mongolia", "Mongolia", "+976", "MNT"),
        new("MO", "MAC", "446", "446", "Macau", "Macao", "+853", "MOP"),
        new("MP", "MNP", "580", "580", "Northern Mariana Islands", "Islas Marianas del Norte", "+1-670", "USD"),
        new("MQ", "MTQ", "474", "474", "Martinique", "Martinica", "+596", "EUR"),
        new("MR", "MRT", "478", "478", "Mauritania", "Mauritania", "+222", "MRU"),
        new("MS", "MSR", "500", "500", "Montserrat", "Montserrat", "+1-664", "XCD"),
        new("MT", "MLT", "470", "470", "Malta", "Malta", "+356", "EUR"),
        new("MU", "MUS", "480", "480", "Mauritius", "Mauricio", "+230", "MUR"),
        new("MV", "MDV", "462", "462", "Maldives", "Maldivas", "+960", "MVR"),
        new("MW", "MWI", "454", "454", "Malawi", "Malaui", "+265", "MWK"),
        new("MX", "MEX", "484", "484", "Mexico", "México", "+52", "MXN"),
        new("MY", "MYS", "458", "458", "Malaysia", "Malasia", "+60", "MYR"),
        new("MZ", "MOZ", "508", "508", "Mozambique", "Mozambique", "+258", "MZN"),
        new("NA", "NAM", "516", "516", "Namibia", "Namibia", "+264", "NAD"),
        new("NC", "NCL", "540", "540", "New Caledonia", "Nueva Caledonia", "+687", "XPF"),
        new("NE", "NER", "562", "562", "Niger", "Níger", "+227", "XOF"),
        new("NF", "NFK", "574", "574", "Norfolk Island", "Isla Norfolk", "+672", "AUD"),
        new("NG", "NGA", "566", "566", "Nigeria", "Nigeria", "+234", "NGN"),
        new("NI", "NIC", "558", "558", "Nicaragua", "Nicaragua", "+505", "NIO"),
        new("NL", "NLD", "528", "528", "Netherlands", "Países Bajos", "+31", "EUR"),
        new("NO", "NOR", "578", "578", "Norway", "Noruega", "+47", "NOK"),
        new("NP", "NPL", "524", "524", "Nepal", "Nepal", "+977", "NPR"),
        new("NR", "NRU", "520", "520", "Nauru", "Nauru", "+674", "AUD"),
        new("NU", "NIU", "570", "570", "Niue", "Niue", "+683", "NZD"),
        new("NZ", "NZL", "554", "554", "New Zealand", "Nueva Zelanda", "+64", "NZD"),
        new("OM", "OMN", "512", "512", "Oman", "Omán", "+968", "OMR"),
        new("PA", "PAN", "591", "591", "Panama", "Panamá", "+507", "PAB"),
        new("PE", "PER", "604", "604", "Peru", "Perú", "+51", "PEN"),
        new("PF", "PYF", "258", "258", "French Polynesia", "Polinesia Francesa", "+689", "XPF"),
        new("PG", "PNG", "598", "598", "Papua New Guinea", "Papúa Nueva Guinea", "+675", "PGK"),
        new("PH", "PHL", "608", "608", "Philippines", "Filipinas", "+63", "PHP"),
        new("PK", "PAK", "586", "586", "Pakistan", "Pakistán", "+92", "PKR"),
        new("PL", "POL", "616", "616", "Poland", "Polonia", "+48", "PLN"),
        new("PM", "SPM", "666", "666", "Saint Pierre and Miquelon", "San Pedro y Miquelón", "+508", "EUR"),
        new("PN", "PCN", "612", "612", "Pitcairn Islands", "Islas Pitcairn", "+64", "NZD"),
        new("PR", "PRI", "630", "630", "Puerto Rico", "Puerto Rico", "+1-787", "USD"),
        new("PS", "PSE", "275", "275", "Palestine", "Palestina", "+970", "ILS"),
        new("PT", "PRT", "620", "620", "Portugal", "Portugal", "+351", "EUR"),
        new("PW", "PLW", "585", "585", "Palau", "Palaos", "+680", "USD"),
        new("PY", "PRY", "600", "600", "Paraguay", "Paraguay", "+595", "PYG"),
        new("QA", "QAT", "634", "634", "Qatar", "Catar", "+974", "QAR"),
        new("RE", "REU", "638", "638", "Reunion", "Reunión", "+262", "EUR"),
        new("RO", "ROU", "642", "642", "Romania", "Rumania", "+40", "RON"),
        new("RS", "SRB", "688", "688", "Serbia", "Serbia", "+381", "RSD"),
        new("RU", "RUS", "643", "643", "Russia", "Rusia", "+7", "RUB"),
        new("RW", "RWA", "646", "646", "Rwanda", "Ruanda", "+250", "RWF"),
        new("SA", "SAU", "682", "682", "Saudi Arabia", "Arabia Saudita", "+966", "SAR"),
        new("SB", "SLB", "090", "090", "Solomon Islands", "Islas Salomón", "+677", "SBD"),
        new("SC", "SYC", "690", "690", "Seychelles", "Seychelles", "+248", "SCR"),
        new("SD", "SDN", "729", "729", "Sudan", "Sudán", "+249", "SDG"),
        new("SE", "SWE", "752", "752", "Sweden", "Suecia", "+46", "SEK"),
        new("SG", "SGP", "702", "702", "Singapore", "Singapur", "+65", "SGD"),
        new("SH", "SHN", "654", "654", "Saint Helena", "Santa Elena", "+290", "SHP"),
        new("SI", "SVN", "705", "705", "Slovenia", "Eslovenia", "+386", "EUR"),
        new("SJ", "SJM", "744", "744", "Svalbard and Jan Mayen", "Svalbard y Jan Mayen", "+47", "NOK"),
        new("SK", "SVK", "703", "703", "Slovakia", "Eslovaquia", "+421", "EUR"),
        new("SL", "SLE", "694", "694", "Sierra Leone", "Sierra Leona", "+232", "SLE"),
        new("SM", "SMR", "674", "674", "San Marino", "San Marino", "+378", "EUR"),
        new("SN", "SEN", "686", "686", "Senegal", "Senegal", "+221", "XOF"),
        new("SO", "SOM", "706", "706", "Somalia", "Somalia", "+252", "SOS"),
        new("SR", "SUR", "740", "740", "Suriname", "Surinam", "+597", "SRD"),
        new("SS", "SSD", "728", "728", "South Sudan", "Sudán del Sur", "+211", "SSP"),
        new("ST", "STP", "678", "678", "Sao Tome and Principe", "Santo Tomé y Príncipe", "+239", "STN"),
        new("SV", "SLV", "222", "222", "El Salvador", "El Salvador", "+503", "USD"),
        new("SX", "SXM", "534", "534", "Sint Maarten", "San Martín (Países Bajos)", "+1-721", "ANG"),
        new("SY", "SYR", "760", "760", "Syria", "Siria", "+963", "SYP"),
        new("SZ", "SWZ", "748", "748", "Eswatini", "Esuatini", "+268", "SZL"),
        new("TC", "TCA", "796", "796", "Turks and Caicos Islands", "Islas Turcas y Caicos", "+1-649", "USD"),
        new("TD", "TCD", "148", "148", "Chad", "Chad", "+235", "XAF"),
        new("TF", "ATF", "260", "260", "French Southern Territories", "Tierras Australes Francesas", "+262", "EUR"),
        new("TG", "TGO", "768", "768", "Togo", "Togo", "+228", "XOF"),
        new("TH", "THA", "764", "764", "Thailand", "Tailandia", "+66", "THB"),
        new("TJ", "TJK", "762", "762", "Tajikistan", "Tayikistán", "+992", "TJS"),
        new("TK", "TKL", "772", "772", "Tokelau", "Tokelau", "+690", "NZD"),
        new("TL", "TLS", "626", "626", "Timor-Leste", "Timor Oriental", "+670", "USD"),
        new("TM", "TKM", "795", "795", "Turkmenistan", "Turkmenistán", "+993", "TMT"),
        new("TN", "TUN", "788", "788", "Tunisia", "Túnez", "+216", "TND"),
        new("TO", "TON", "776", "776", "Tonga", "Tonga", "+676", "TOP"),
        new("TR", "TUR", "792", "792", "Turkey", "Turquía", "+90", "TRY"),
        new("TT", "TTO", "780", "780", "Trinidad and Tobago", "Trinidad y Tobago", "+1-868", "TTD"),
        new("TV", "TUV", "798", "798", "Tuvalu", "Tuvalu", "+688", "AUD"),
        new("TW", "TWN", "158", "158", "Taiwan", "Taiwán", "+886", "TWD"),
        new("TZ", "TZA", "834", "834", "Tanzania", "Tanzania", "+255", "TZS"),
        new("UA", "UKR", "804", "804", "Ukraine", "Ucrania", "+380", "UAH"),
        new("UG", "UGA", "800", "800", "Uganda", "Uganda", "+256", "UGX"),
        new("UM", "UMI", "581", "581", "United States Minor Outlying Islands", "Islas Ultramarinas Menores de Estados Unidos", "+1", "USD"),
        new("US", "USA", "840", "840", "United States", "Estados Unidos", "+1", "USD"),
        new("UY", "URY", "858", "858", "Uruguay", "Uruguay", "+598", "UYU"),
        new("UZ", "UZB", "860", "860", "Uzbekistan", "Uzbekistán", "+998", "UZS"),
        new("VA", "VAT", "336", "336", "Vatican City", "Ciudad del Vaticano", "+379", "EUR"),
        new("VC", "VCT", "670", "670", "Saint Vincent and the Grenadines", "San Vicente y las Granadinas", "+1-784", "XCD"),
        new("VE", "VEN", "862", "862", "Venezuela", "Venezuela", "+58", "VES"),
        new("VG", "VGB", "092", "092", "British Virgin Islands", "Islas Vírgenes Británicas", "+1-284", "USD"),
        new("VI", "VIR", "850", "850", "United States Virgin Islands", "Islas Vírgenes de los Estados Unidos", "+1-340", "USD"),
        new("VN", "VNM", "704", "704", "Vietnam", "Vietnam", "+84", "VND"),
        new("VU", "VUT", "548", "548", "Vanuatu", "Vanuatu", "+678", "VUV"),
        new("WF", "WLF", "876", "876", "Wallis and Futuna", "Wallis y Futuna", "+681", "XPF"),
        new("WS", "WSM", "882", "882", "Samoa", "Samoa", "+685", "WST"),
        new("YE", "YEM", "887", "887", "Yemen", "Yemen", "+967", "YER"),
        new("YT", "MYT", "175", "175", "Mayotte", "Mayotte", "+262", "EUR"),
        new("ZA", "ZAF", "710", "710", "South Africa", "Sudáfrica", "+27", "ZAR"),
        new("ZM", "ZMB", "894", "894", "Zambia", "Zambia", "+260", "ZMW"),
        new("ZW", "ZWE", "716", "716", "Zimbabwe", "Zimbabue", "+263", "ZWG")
    ];
}
