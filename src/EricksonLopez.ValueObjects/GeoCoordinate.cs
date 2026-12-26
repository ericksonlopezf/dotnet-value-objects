// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents immutable geographic coordinates on the WGS 84 ellipsoid.
/// </summary>
public readonly record struct GeoCoordinate : IValueObject<GeoCoordinate>, IFormattable, IParsable<GeoCoordinate>, ISpanParsable<GeoCoordinate>
{
    private const double EarthRadiusKilometers = 6371.0;

    /// <summary>Gets the latitude component in decimal degrees (-90.0 to 90.0).</summary>
    public double Latitude { get; }

    /// <summary>Gets the longitude component in decimal degrees (-180.0 to 180.0).</summary>
    public double Longitude { get; }

    private readonly bool _isInitialized;

    /// <summary>
    /// Gets a value indicating whether this <see cref="GeoCoordinate"/> instance was initialized through a factory rather than <c>default(GeoCoordinate)</c>.
    /// </summary>
    public bool IsInitialized => _isInitialized;

    /// <summary>
    /// Initializes a new instance of <see cref="GeoCoordinate"/> with the specified latitude and longitude.
    /// </summary>
    private GeoCoordinate(double latitude, double longitude)
    {
        if (double.IsNaN(latitude) || double.IsInfinity(latitude) || latitude is < -90.0 or > 90.0)
        {
            throw new ArgumentOutOfRangeException(nameof(latitude), "Latitude must be between -90.0 and 90.0 degrees.");
        }

        if (double.IsNaN(longitude) || double.IsInfinity(longitude) || longitude is < -180.0 or > 180.0)
        {
            throw new ArgumentOutOfRangeException(nameof(longitude), "Longitude must be between -180.0 and 180.0 degrees.");
        }

        Latitude = latitude == 0.0 ? 0.0 : latitude;
        Longitude = longitude == 0.0 ? 0.0 : longitude;
        _isInitialized = true;
    }

    /// <summary>
    /// Creates a validated <see cref="GeoCoordinate"/> instance.
    /// </summary>
    /// <param name="latitude">Latitude in decimal degrees (-90 to 90).</param>
    /// <param name="longitude">Longitude in decimal degrees (-180 to 180).</param>
    /// <returns>A <see cref="Result{GeoCoordinate}"/> containing the validated coordinate or a validation error.</returns>
    public static Result<GeoCoordinate> Create(double latitude, double longitude)
    {
        if (double.IsNaN(latitude) || double.IsInfinity(latitude) || latitude is < -90.0 or > 90.0)
        {
            return Result<GeoCoordinate>.Failure(Error.Validation(
                "GeoCoordinate.InvalidLatitude", $"Latitude must be between -90.0 and 90.0 degrees. Given: {latitude}."));
        }

        if (double.IsNaN(longitude) || double.IsInfinity(longitude) || longitude is < -180.0 or > 180.0)
        {
            return Result<GeoCoordinate>.Failure(Error.Validation(
                "GeoCoordinate.InvalidLongitude", $"Longitude must be between -180.0 and 180.0 degrees. Given: {longitude}."));
        }

        return Result<GeoCoordinate>.Success(new GeoCoordinate(latitude, longitude));
    }

    /// <summary>
    /// Calculates the great-circle distance to another coordinate using the Haversine formula in kilometers.
    /// </summary>
    /// <param name="target">The target coordinate.</param>
    /// <returns>The distance in kilometers.</returns>
    public double DistanceToKilometers(GeoCoordinate target)
    {
        double dLat = DegreesToRadians(target.Latitude - Latitude);
        double dLon = DegreesToRadians(target.Longitude - Longitude);

        double a = Math.Sin(dLat / 2.0) * Math.Sin(dLat / 2.0) +
                   Math.Cos(DegreesToRadians(Latitude)) * Math.Cos(DegreesToRadians(target.Latitude)) *
                   Math.Sin(dLon / 2.0) * Math.Sin(dLon / 2.0);

        double clampedA = Math.Min(1.0, Math.Max(0.0, a));
        double c = 2.0 * Math.Atan2(Math.Sqrt(clampedA), Math.Sqrt(1.0 - clampedA));
        return EarthRadiusKilometers * c;
    }

    /// <summary>
    /// Calculates the great-circle distance to another coordinate in meters.
    /// </summary>
    /// <param name="target">The destination coordinate.</param>
    /// <returns>The calculated geodesic distance in meters.</returns>
    public double DistanceToMeters(GeoCoordinate target) => DistanceToKilometers(target) * 1000.0;

    private static double DegreesToRadians(double degrees) => degrees * (Math.PI / 180.0);

    /// <inheritdoc/>
    public override string ToString() => ToString("F6", CultureInfo.InvariantCulture);

    /// <summary>
    /// Formats the coordinate using the specified numeric format string (defaults to <c>"F6"</c>; use <c>"G17"</c> or <c>"R"</c> for lossless serialization).
    /// </summary>
    /// <param name="format">The numeric format specifier applied to both latitude and longitude.</param>
    /// <param name="formatProvider">The format provider, or <see cref="CultureInfo.InvariantCulture"/> when <see langword="null"/>.</param>
    /// <returns>The formatted coordinate string, or <see cref="string.Empty"/> when uninitialized (<c>default(GeoCoordinate)</c>).</returns>
    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        if (!_isInitialized)
        {
            return string.Empty;
        }

        string effectiveFormat = string.IsNullOrEmpty(format) ? "F6" : format!;
        IFormatProvider effectiveProvider = formatProvider ?? CultureInfo.InvariantCulture;
        return $"{Latitude.ToString(effectiveFormat, effectiveProvider)}, {Longitude.ToString(effectiveFormat, effectiveProvider)}";
    }

    /// <summary>
    /// Parses a string into a <see cref="GeoCoordinate"/>.
    /// </summary>
    /// <param name="s">The string to parse in "latitude, longitude" format.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <returns>The parsed <see cref="GeoCoordinate"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not in a valid coordinate format.</exception>
    public static GeoCoordinate Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        if (TryParse(s.AsSpan(), provider, out var result))
        {
            return result;
        }

        throw new FormatException($"String '{s}' was not recognized as a valid GeoCoordinate.");
    }

    /// <summary>
    /// Attempts to parse a string into a <see cref="GeoCoordinate"/>.
    /// </summary>
    /// <param name="s">The string to parse in "latitude, longitude" format.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <param name="result">When this method returns, contains the parsed coordinate if successful; otherwise, default.</param>
    /// <returns><see langword="true"/> if parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? s, IFormatProvider? provider, out GeoCoordinate result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>
    /// Parses a span of characters into a <see cref="GeoCoordinate"/>.
    /// </summary>
    /// <param name="s">The span of characters to parse in "latitude, longitude" format.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <returns>The parsed <see cref="GeoCoordinate"/>.</returns>
    /// <exception cref="FormatException"><paramref name="s"/> is not in a valid coordinate format.</exception>
    public static GeoCoordinate Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        if (TryParse(s, provider, out var result))
        {
            return result;
        }

        throw new FormatException($"Span '{s.ToString()}' was not recognized as a valid GeoCoordinate.");
    }

    /// <summary>
    /// Attempts to parse a span of characters into a <see cref="GeoCoordinate"/>.
    /// </summary>
    /// <param name="s">The span of characters to parse in "latitude, longitude" format.</param>
    /// <param name="provider">An optional format provider.</param>
    /// <param name="result">When this method returns, contains the parsed coordinate if successful; otherwise, default.</param>
    /// <returns><see langword="true"/> if parsed successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out GeoCoordinate result)
    {
        // 1. Try semicolon delimiter first (standard for cultures with decimal comma, e.g. "40,7128; -74,0060")
        int semicolonIndex = s.IndexOf(';');
        if (semicolonIndex >= 0)
        {
            ReadOnlySpan<char> latSpan = s[..semicolonIndex].Trim();
            ReadOnlySpan<char> lonSpan = s[(semicolonIndex + 1)..].Trim();
            if (TryParsePair(latSpan, lonSpan, provider, out result))
            {
                return true;
            }
        }

        // 2. Try comma delimiter (e.g. "40.7128, -74.0060" or with invariant/explicit delimiter)
        int firstComma = s.IndexOf(',');
        if (firstComma >= 0)
        {
            int nextComma = s[(firstComma + 1)..].IndexOf(',');
            if (nextComma < 0)
            {
                // Exactly one comma: clear delimiter between lat and lon
                ReadOnlySpan<char> latSpan = s[..firstComma].Trim();
                ReadOnlySpan<char> lonSpan = s[(firstComma + 1)..].Trim();
                if (TryParsePair(latSpan, lonSpan, provider, out result))
                {
                    return true;
                }
            }
            else
            {
                // Multiple commas: could be e.g. "40,7128, -74,0060" where ", " is the coordinate separator
                int commaSpaceIndex = s.IndexOf(", ");
                if (commaSpaceIndex >= 0)
                {
                    ReadOnlySpan<char> latSpan = s[..commaSpaceIndex].Trim();
                    ReadOnlySpan<char> lonSpan = s[(commaSpaceIndex + 2)..].Trim();
                    if (TryParsePair(latSpan, lonSpan, provider, out result))
                    {
                        return true;
                    }
                }
            }
        }

        result = default;
        return false;
    }

    private static bool TryParsePair(ReadOnlySpan<char> latSpan, ReadOnlySpan<char> lonSpan, IFormatProvider? provider, out GeoCoordinate result)
    {
        IFormatProvider effProvider = provider ?? CultureInfo.InvariantCulture;
        if (double.TryParse(latSpan, NumberStyles.Float, effProvider, out double lat) &&
            double.TryParse(lonSpan, NumberStyles.Float, effProvider, out double lon))
        {
            var createResult = Create(lat, lon);
            if (createResult.IsSuccess)
            {
                result = createResult.Value;
                return true;
            }
        }

        if (provider is not null && provider != CultureInfo.InvariantCulture)
        {
            if (double.TryParse(latSpan, NumberStyles.Float, CultureInfo.InvariantCulture, out double invLat) &&
                double.TryParse(lonSpan, NumberStyles.Float, CultureInfo.InvariantCulture, out double invLon))
            {
                var createResult = Create(invLat, invLon);
                if (createResult.IsSuccess)
                {
                    result = createResult.Value;
                    return true;
                }
            }
        }

        result = default;
        return false;
    }
}
