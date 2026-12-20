using Michi.API.DTOs.GeoJson;
using Michi.API.Models;

namespace Michi.API.DTOs.Trips;

public sealed record TripStageDto
{
    public Guid Id { get; init; }
    public Guid TripId { get; init; }
    public int Order { get; init; }
    public Guid StartPlaceId { get; init; }
    public Guid DestinationPlaceId { get; init; }
    public TransportType Transport { get; init; }
    public double DistanceKm { get; init; }
    public GeoJsonLineStringDto? Geometry { get; init; }
}
