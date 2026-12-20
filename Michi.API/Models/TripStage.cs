using NetTopologySuite.Geometries;

namespace Michi.API.Models;

public sealed class TripStage
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TripId { get; set; }
    public int Order { get; set; }
    public Guid StartPlaceId { get; set; }
    public Guid DestinationPlaceId { get; set; }
    public TransportType Transport { get; set; }
    public double DistanceKm { get; set; }
    public LineString? Geometry { get; set; }

    public Trip Trip { get; set; } = null!;
    public Place StartPlace { get; set; } = null!;
    public Place DestinationPlace { get; set; } = null!;
    public ICollection<Photo> Photos { get; } = new List<Photo>();
}
