using NetTopologySuite.Geometries;

namespace Airports.Domain;

public sealed class Airport
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required long OurAirportsId { get; init; }

    public required string Name { get; set; }

    public required string IataCode { get; set; }

    public string? IcaoCode { get; set; }

    public required string City { get; set; }

    public required string Country { get; set; }

    public required Point Location { get; set; }
}