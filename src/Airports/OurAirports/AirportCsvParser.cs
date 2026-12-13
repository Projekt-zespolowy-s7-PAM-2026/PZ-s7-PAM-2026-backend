using System.Globalization;
using Airports.Domain;
using CsvHelper;
using NetTopologySuite.Geometries;

namespace Airports.OurAirports;

public sealed record AirportParseResult(
    IReadOnlyList<Airport> Airports,
    int Skipped);

public static class AirportCsvParser
{
    private static readonly HashSet<string> AllowedTypes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "large_airport",
            "medium_airport",
            "small_airport"
        };

    public static AirportParseResult Parse(TextReader reader)
    {
        using var csv = new CsvReader(
            reader,
            CultureInfo.InvariantCulture,
            leaveOpen: true);

        var airports = new Dictionary<long, Airport>();
        var skipped = 0;

        if (!csv.Read())
        {
            return new AirportParseResult([], 0);
        }

        csv.ReadHeader();

        while (csv.Read())
        {
            var type = csv.GetField<string>("type");

            var scheduledService =
                csv.GetField<string>("scheduled_service");

            var iataCode = NormalizeCode(
                csv.GetField<string>("iata_code"), 3);

            if (type is null ||
                !AllowedTypes.Contains(type) ||
                !string.Equals(
                    scheduledService,
                    "yes",
                    StringComparison.OrdinalIgnoreCase) ||
                iataCode is null)
            {
                skipped++;
                continue;
            }

            var name = csv.GetField<string>("name")?.Trim();

            var country = csv.GetField<string>("iso_country")
                ?.Trim()
                .ToUpperInvariant();

            if (!csv.TryGetField<long>("id", out var id) ||
                id <= 0 ||
                string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(country) ||
                country.Length != 2 ||
                !csv.TryGetField<double>(
                    "latitude_deg", out var latitude) ||
                !csv.TryGetField<double>(
                    "longitude_deg", out var longitude) ||
                !double.IsFinite(latitude) ||
                !double.IsFinite(longitude) ||
                latitude is < -90 or > 90 ||
                longitude is < -180 or > 180)
            {
                skipped++;
                continue;
            }

            var airport = new Airport
            {
                OurAirportsId = id,
                Name = name,
                IataCode = iataCode,

                IcaoCode = NormalizeCode(
                    csv.GetField<string>("icao_code"), 4),

                City = csv.GetField<string>("municipality")
                    ?.Trim() ?? string.Empty,

                Country = country,

                Location = new Point(longitude, latitude)
                {
                    SRID = 4326
                }
            };

            if (airports.ContainsKey(id))
            {
                skipped++;
            }

            airports[id] = airport;
        }

        return new AirportParseResult(
            airports.Values.ToArray(),
            skipped);
    }

    private static string? NormalizeCode(
        string? value,
        int length)
    {
        value = value?.Trim().ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(value) ||
            value.Length != length ||
            !value.All(c => c is >= 'A' and <= 'Z'))
        {
            return null;
        }

        return value;
    }
}