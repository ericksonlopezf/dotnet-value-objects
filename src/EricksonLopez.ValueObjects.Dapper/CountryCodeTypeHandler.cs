// Copyright © Erickson Lopez. MIT License.
using System;
using System.Data;
using System.Globalization;
using Dapper;

namespace EricksonLopez.ValueObjects.Dapper;

/// <summary>
/// Maps <see cref="CountryCode"/> values to and from their two-letter ISO 3166-1 alpha-2 string representations in Dapper.
/// </summary>
public sealed class CountryCodeTypeHandler : SqlMapper.TypeHandler<CountryCode>
{
    /// <summary>
    /// Assigns the ISO 3166-1 alpha-2 code of a <see cref="CountryCode"/> to a database parameter.
    /// </summary>
    /// <param name="parameter">The target database parameter.</param>
    /// <param name="value">The <see cref="CountryCode"/> value to persist.</param>
    /// <exception cref="ArgumentNullException"><paramref name="parameter"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="value"/> is an uninitialized <c>default</c> instance.</exception>
    public override void SetValue(IDbDataParameter parameter, CountryCode value)
    {
        ArgumentNullException.ThrowIfNull(parameter);

        if (!value.IsInitialized)
        {
            throw new InvalidOperationException("Cannot persist an uninitialized 'CountryCode' (default) struct value.");
        }

        parameter.Value = value.Value;
    }

    /// <summary>
    /// Parses a database value into a validated <see cref="CountryCode"/> instance.
    /// </summary>
    /// <param name="value">The raw database column value.</param>
    /// <returns>A validated <see cref="CountryCode"/> instance.</returns>
    /// <exception cref="DataException"><paramref name="value"/> is <see langword="null"/>, <see cref="DBNull"/>, or not a valid <see cref="CountryCode"/>.</exception>
    public override CountryCode Parse(object value)
    {
        if (value is null or DBNull)
        {
            throw new DataException("Cannot parse null database value into CountryCode.");
        }

        string raw = Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
        var res = CountryCode.Create(raw);
        return res.IsSuccess
            ? res.Value
            : throw new DataException($"Failed to parse CountryCode from '{raw}': {res.Error.Description}");
    }
}
