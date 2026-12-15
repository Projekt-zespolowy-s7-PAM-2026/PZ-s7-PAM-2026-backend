using NetTopologySuite.Geometries;

namespace Michi.API.Models
{
    public sealed class Place
    {
        public int Id { get; set; }
        public int TripId { get; set; }
        public int Position { get; set; }
        public required string Name { get; set; }
        public required Point Location { get; set; }
        public required string CountryCode { get; set; }

        public Trip Trip { get; set; } = null!;
    }
}
