using NetTopologySuite.Geometries;

namespace Railway.Stations.Domain;

public enum OsmElementType : short
{
    Node = 1,
    Relation = 3
}

public sealed class RailwayStation
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required OsmElementType OsmType { get; init; }
    public required long OsmId { get; init; }
    public required string Name { get; set; }
    public string? NameEn { get; set; }
    public string? NamePl { get; set; }
    public required string CountryCode { get; set; }
    public required Point Location { get; set; }
}