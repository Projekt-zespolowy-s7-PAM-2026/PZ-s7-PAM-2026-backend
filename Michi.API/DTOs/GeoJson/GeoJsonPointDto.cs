namespace Michi.API.DTOs.GeoJson;

public sealed record GeoJsonPointDto
{
    public string Type { get; init; } = "Point";
    public required double[] Coordinates { get; init; }
}
