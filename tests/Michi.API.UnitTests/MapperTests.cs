using Michi.API.Mappers;
using Michi.API.Models;
using NetTopologySuite;
using NetTopologySuite.Geometries;

namespace Michi.API.UnitTests;

public sealed class MapperTests
{
    private static readonly GeometryFactory GeometryFactory =
        NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);

    [Fact]
    public void PlaceMapperMapsPointAsLongitudeLatitude()
    {
        var trip = CreateLegnicaTrip();
        var place = trip.Places.First();

        var result = place.ToDto();

        Assert.Equal(place.Id, result.Id);
        Assert.Equal(trip.Id, result.TripId);
        Assert.Equal("Point", result.Location.Type);
        Assert.Equal(16.16264164930966, result.Location.Coordinates[0]);
        Assert.Equal(51.21191214526074, result.Location.Coordinates[1]);
        Assert.Equal("Zamek Piastowski w Legnicy", result.Name);
        Assert.Equal("PL", result.CountryCode);
    }

    [Fact]
    public void TripStageMapperMapsLineStringCoordinatesInOrder()
    {
        var stage = CreateLegnicaTrip().Stages.Single();

        var result = stage.ToDto();

        Assert.NotNull(result.Geometry);
        Assert.Equal("LineString", result.Geometry.Type);
        Assert.Equal(3, result.Geometry.Coordinates.Length);
        Assert.Equal([16.16264164930966, 51.21191214526074], result.Geometry.Coordinates[0]);
        Assert.Equal([16.1655, 51.2088], result.Geometry.Coordinates[1]);
        Assert.Equal([16.168747286354538, 51.20569997819296], result.Geometry.Coordinates[2]);
        Assert.Equal(TransportType.Car, result.Transport);
        Assert.Equal(1.1, result.DistanceKm);
    }

    [Fact]
    public void TripStageMapperWithoutGeometryMapsToNull()
    {
        var stage = CreateLegnicaTrip().Stages.Single();
        stage.Geometry = null;

        var result = stage.ToDto();

        Assert.Null(result.Geometry);
    }

    [Fact]
    public void TripMapperMapsNestedPlacesAndStages()
    {
        var trip = CreateLegnicaTrip();

        var result = trip.ToDto();

        Assert.Equal(trip.Id, result.Id);
        Assert.Equal("Wypadzik do Legnicy", result.Title);
        Assert.Null(result.Description);
        Assert.Equal(new DateOnly(2026, 12, 10), result.StartDate);
        Assert.Equal(new DateOnly(2026, 12, 12), result.EndDate);
        Assert.Equal(Visibility.Private, result.Visibility);

        Assert.Equal(2, result.Places.Count);
        Assert.Equal(trip.Places.First().Id, result.Places[0].Id);
        Assert.Equal("Stadion MKS Miedź Legnica im. Orła Białego", result.Places[1].Name);
        Assert.Equal(16.168747286354538, result.Places[1].Location.Coordinates[0]);
        Assert.Equal(51.20569997819296, result.Places[1].Location.Coordinates[1]);

        Assert.Single(result.Stages);
        Assert.Equal(trip.Stages.Single().StartPlaceId, result.Stages[0].StartPlaceId);
        Assert.Equal(trip.Stages.Single().DestinationPlaceId, result.Stages[0].DestinationPlaceId);
        Assert.Equal(3, result.Stages[0].Geometry!.Coordinates.Length);
    }

    [Fact]
    public void TripMapperWithEmptyCollectionsReturnsEmptyLists()
    {
        var trip = new Trip
        {
            Id = Guid.CreateVersion7(),
            Title = "Pusty wyjazd",
            StartDate = new DateOnly(2026, 12, 15),
            EndDate = new DateOnly(2026, 12, 16),
        };

        var result = trip.ToDto();

        Assert.Empty(result.Places);
        Assert.Empty(result.Stages);
    }

    private static Trip CreateLegnicaTrip()
    {
        var tripId = Guid.CreateVersion7();
        var startId = Guid.CreateVersion7();
        var destinationId = Guid.CreateVersion7();

        var trip = new Trip
        {
            Id = tripId,
            Title = "Wypadzik do Legnicy",
            StartDate = new DateOnly(2026, 12, 10),
            EndDate = new DateOnly(2026, 12, 12),
        };
        var start = new Place
        {
            Id = startId,
            TripId = tripId,
            Position = 1,
            Name = "Zamek Piastowski w Legnicy",
            Location = GeometryFactory.CreatePoint(
                new Coordinate(16.16264164930966, 51.21191214526074)
            ),
            CountryCode = "PL",
        };
        var destination = new Place
        {
            Id = destinationId,
            TripId = tripId,
            Position = 2,
            Name = "Stadion MKS Miedź Legnica im. Orła Białego",
            Location = GeometryFactory.CreatePoint(
                new Coordinate(16.168747286354538, 51.20569997819296)
            ),
            CountryCode = "PL",
        };
        var stage = new TripStage
        {
            Id = Guid.CreateVersion7(),
            TripId = tripId,
            Order = 1,
            StartPlaceId = startId,
            DestinationPlaceId = destinationId,
            Transport = TransportType.Car,
            DistanceKm = 1.1,
            Geometry = GeometryFactory.CreateLineString([
                new Coordinate(16.16264164930966, 51.21191214526074),
                new Coordinate(16.1655, 51.2088),
                new Coordinate(16.168747286354538, 51.20569997819296),
            ]),
        };

        trip.Places.Add(start);
        trip.Places.Add(destination);
        trip.Stages.Add(stage);

        return trip;
    }
}
