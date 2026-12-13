using System.Text.Json;
using NetTopologySuite.Geometries;
using Railway.Stations.Domain;

namespace Railway.Stations.Overpass;

public sealed record ParseResult(IReadOnlyList<RailwayStation> Stations, int Skipped);

public sealed class OverpassException(string message, Exception? inner = null) : Exception(message, inner);

public static class OverpassParser
{
    public static ParseResult Parse(string json, string countryCode)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            if (root.TryGetProperty("remark", out var remark) &&
                remark.GetString() is { } text && text.Contains("runtime error", StringComparison.OrdinalIgnoreCase))
                throw new OverpassException($"Overpass returned partial data: {text}");

            if (!root.TryGetProperty("elements", out var elements) || elements.ValueKind != JsonValueKind.Array)
                throw new OverpassException("No 'elements' array in response.");

            var stations = new Dictionary<(OsmElementType, long), RailwayStation>();
            var skipped = 0;

            foreach (var element in elements.EnumerateArray())
            {
                if (TryMap(element, countryCode) is { } station)
                    stations[(station.OsmType, station.OsmId)] = station;
                else
                    skipped++;
            }

            return new ParseResult(stations.Values.ToList(), skipped);
        }
        catch (JsonException ex)
        {
            throw new OverpassException("Invalid JSON from Overpass.", ex);
        }
    }

    private static RailwayStation? TryMap(JsonElement element, string countryCode)
    {
        OsmElementType? type = Text(element, "type") switch
        {
            "node" => OsmElementType.Node,
            "relation" => OsmElementType.Relation,
            _ => null
        };
        if (type is null || !element.TryGetProperty("id", out var id) || !element.TryGetProperty("tags", out var tags))
            return null;

        var name = Text(tags, "name")?.Trim();
        if (string.IsNullOrEmpty(name))
            return null;

        var position = element;
        if (type == OsmElementType.Relation && !element.TryGetProperty("center", out position))
            return null;

        if (!position.TryGetProperty("lat", out var lat) || !position.TryGetProperty("lon", out var lon))
            return null;

        var (x, y) = (lon.GetDouble(), lat.GetDouble());
        if (x is < -180 or > 180 || y is < -90 or > 90)
            return null;

        return new RailwayStation
        {
            OsmType = type.Value,
            OsmId = id.GetInt64(),
            Name = name,
            NameEn = Text(tags, "name:en") ?? Text(tags, "int_name"),
            NamePl = Text(tags, "name:pl"),
            CountryCode = countryCode,
            Location = new Point(x, y) { SRID = 4326 }
        };
    }

    private static string? Text(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}