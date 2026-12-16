using Michi.API.DTOs.GeoJson;
using Michi.API.Models;

namespace Michi.API.DTOs.Trips;

public sealed record TripStageDto
{
    public int Id { get; init; }
    public int TripId { get; init; }
    public int Order { get; init; }
    public int StartPlaceId { get; init; }
    public int DestinationPlaceId { get; init; }
    public TransportType Transport { get; init; }
    public double DistanceKm { get; init; }
    public GeoJsonLineStringDto? Geometry { get; init; }
}
