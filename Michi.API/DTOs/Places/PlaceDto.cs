using Michi.API.DTOs.GeoJson;

namespace Michi.API.DTOs.Places;

public sealed record PlaceDto
{
    public Guid Id { get; init; }
    public Guid TripId { get; init; }
    public int Position { get; init; }
    public required string Name { get; init; }
    public required string CountryCode { get; init; }
    public required GeoJsonPointDto Location { get; init; }
}
