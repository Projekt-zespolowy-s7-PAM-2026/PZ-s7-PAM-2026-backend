namespace Michi.API.DTOs.GeoJson;

public sealed record GeoJsonLineStringDto
{
    public string Type { get; init; } = "LineString";
    public required double[][] Coordinates { get; init; }
}
