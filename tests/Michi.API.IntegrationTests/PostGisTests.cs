using Michi.API.Data;
using Michi.API.Models;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using NetTopologySuite;
using NetTopologySuite.Geometries;

namespace Michi.API.IntegrationTests;

public sealed class PostGisTests(MichiWebApplicationFactory factory)
    : IClassFixture<MichiWebApplicationFactory>
{
    private static readonly GeometryFactory GeometryFactory =
        NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);

    [Fact]
    public async Task SavesAndReadsPointAndLineString()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await dbContext.Database.MigrateAsync();

        var user = new User
        {
            DisplayName = "MichiUser",
            Email = $"michi-{Guid.NewGuid():N}@example.com",
        };
        var trip = new Trip
        {
            User = user,
            Title = "Wypadzik do Legnicy",
            StartDate = new DateOnly(2026, 12, 10),
            EndDate = new DateOnly(2026, 12, 12),
        };
        var start = new Place
        {
            Trip = trip,
            Position = 1,
            Name = "Zamek Piastowski w Legnicy",
            Location = GeometryFactory.CreatePoint(
                new Coordinate(16.16264164930966, 51.21191214526074)
            ),
            CountryCode = "PL",
        };
        var destination = new Place
        {
            Trip = trip,
            Position = 2,
            Name = "Stadion MKS Miedź Legnica im. Orła Białego",
            Location = GeometryFactory.CreatePoint(
                new Coordinate(16.168747286354538, 51.20569997819296)
            ),
            CountryCode = "PL",
        };
        var route = GeometryFactory.CreateLineString(
            [
                new Coordinate(16.16264164930966, 51.21191214526074),
                new Coordinate(16.16550000000000, 51.20880000000000),
                new Coordinate(16.168747286354538, 51.20569997819296),
            ]
        );
        var stage = new TripStage
        {
            Trip = trip,
            Order = 1,
            StartPlace = start,
            DestinationPlace = destination,
            Transport = TransportType.Car,
            DistanceKm = 1.1,
            Geometry = route,
        };

        dbContext.Add(stage);
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        var savedPlace = await dbContext.Places.SingleAsync(place => place.Id == start.Id);
        var savedStage = await dbContext.TripStages.SingleAsync(item => item.Id == stage.Id);

        Assert.Equal(4326, savedPlace.Location.SRID);
        Assert.True(start.Location.EqualsExact(savedPlace.Location));

        Assert.NotNull(savedStage.Geometry);
        Assert.Equal(4326, savedStage.Geometry.SRID);
        Assert.True(route.EqualsExact(savedStage.Geometry));
    }
}