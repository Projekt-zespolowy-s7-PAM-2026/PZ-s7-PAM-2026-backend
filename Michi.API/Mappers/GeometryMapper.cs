using Michi.API.DTOs.GeoJson;
using NetTopologySuite.Geometries;

namespace Michi.API.Mappers;

public static class GeometryMapper
{
    public static GeoJsonPointDto ToGeoJson(Point point) =>
        new() { Coordinates = [point.X, point.Y] };

    public static GeoJsonLineStringDto ToGeoJson(LineString line) =>
        new() { Coordinates = [.. line.Coordinates.Select(c => new[] { c.X, c.Y })] };
}
