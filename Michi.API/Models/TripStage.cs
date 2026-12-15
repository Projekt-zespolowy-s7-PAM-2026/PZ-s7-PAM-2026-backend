using NetTopologySuite.Geometries;
namespace Michi.API.Models
{
    public sealed class TripStage
    {
        public int Id { get; set; }
        public int TripId { get; set; }
        public int Order { get; set; }
        public int StartPlaceId { get; set; }
        public int DestinationPlaceId { get; set; }
        public TransportType Transport { get; set; }
        public double DistanceKm { get; set; }
        public LineString? Geometry { get; set; }

        public Trip Trip { get; set; } = null!;
        public Place StartPlace { get; set; } = null!;
        public Place DestinationPlace { get; set; } = null!;
        public ICollection<Photo> Photos { get; } = new List<Photo>();
    }

    public enum TransportType
    {
        Car,
        Plane,
        Train,
    }
}
