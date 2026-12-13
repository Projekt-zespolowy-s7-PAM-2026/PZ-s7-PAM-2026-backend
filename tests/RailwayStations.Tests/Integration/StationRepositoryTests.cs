using NetTopologySuite.Geometries;
using Railway.Stations.Data;
using Railway.Stations.Domain;

namespace RailwayStations.Tests.Integration;

[Trait("Category", "Integration")]
public sealed class StationRepositoryTests(
    PostgreSqlFixture fixture)
    : IClassFixture<PostgreSqlFixture>, IAsyncLifetime
{
    private StationRepository Repository =>
        new(fixture.DataSource);

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private static RailwayStation Station(
        long osmId = 100,
        string name = "Warszawa Centralna",
        double longitude = 21.003,
        double latitude = 52.228,
        OsmElementType type = OsmElementType.Node)
        => new()
        {
            OsmType = type,
            OsmId = osmId,
            Name = name,
            CountryCode = "PL",
            Location = new Point(longitude, latitude)
            {
                SRID = 4326
            }
        };

    private async Task<long> CountAsync()
    {
        await using var command = fixture.DataSource.CreateCommand(
            "SELECT COUNT(*) FROM railway_stations;");

        return (long)(await command.ExecuteScalarAsync())!;
    }

    [Fact]
    public async Task InsertsNewStation()
    {
        var station = Station();

        var affected = await Repository.UpsertAsync([station]);

        Assert.Equal(1, affected);
        Assert.Equal(1L, await CountAsync());
    }

    [Fact]
    public async Task UpdatesExistingStationAndPreservesId()
    {
        var original = Station();

        await Repository.UpsertAsync([original]);

        var updated = Station(
            name: "Warszawa Centralna Updated");

        var affected = await Repository.UpsertAsync([updated]);

        var results = await Repository.SearchByNameAsync("Updated");
        var result = Assert.Single(results);

        Assert.Equal(1, affected);
        Assert.Equal(1L, await CountAsync());
        Assert.Equal(original.Id, result.Id);
        Assert.Equal(updated.Name, result.Name);
    }

    [Fact]
    public async Task SkipsUnchangedStation()
    {
        await Repository.UpsertAsync([Station()]);

        var affected = await Repository.UpsertAsync([Station()]);

        Assert.Equal(0, affected);
        Assert.Equal(1L, await CountAsync());
    }

    [Fact]
    public async Task AllowsSameOsmIdForDifferentElementTypes()
    {
        await Repository.UpsertAsync([
            Station(type: OsmElementType.Node),
            Station(type: OsmElementType.Relation)
        ]);

        Assert.Equal(2L, await CountAsync());
    }

    [Fact]
    public async Task PreservesCoordinatesAndSrid()
    {
        await Repository.UpsertAsync([Station()]);

        var result = Assert.Single(
            await Repository.SearchByNameAsync("Warszawa"));

        Assert.Equal(4326, result.Location.SRID);
        Assert.Equal(21.003, result.Location.X, 6);
        Assert.Equal(52.228, result.Location.Y, 6);
    }

    [Theory]
    [InlineData("Warszawa Centralna")]
    [InlineData("Warszawa")]
    [InlineData("warszawa")]
    [InlineData("Centralna")]
    public async Task SearchesStationByName(string query)
    {
        await Repository.UpsertAsync([Station()]);

        var result = Assert.Single(
            await Repository.SearchByNameAsync(query));

        Assert.Equal("Warszawa Centralna", result.Name);
    }

    [Fact]
    public async Task SearchesTranslatedNames()
    {
        var station = Station(name: "Berlin Hauptbahnhof");

        station.NameEn = "Berlin Central Station";
        station.NamePl = "Berlin Dworzec Glowny";

        await Repository.UpsertAsync([station]);

        Assert.Single(
            await Repository.SearchByNameAsync("Central Station"));

        Assert.Single(
            await Repository.SearchByNameAsync("Dworzec Glowny"));
    }

    [Fact]
    public async Task ReturnsEmptyResultsForBlankQuery()
    {
        await Repository.UpsertAsync([Station()]);

        Assert.Empty(
            await Repository.SearchByNameAsync(" "));
    }

    [Fact]
    public async Task FindsOnlyStationsWithinRadius()
    {
        await Repository.UpsertAsync([
            Station(100, "Warszawa Centralna"),
            Station(101, "Krakow Glowny", 19.945, 50.068)
        ]);

        var center = new Point(21.0122, 52.2297)
        {
            SRID = 4326
        };

        var results = await Repository.FindWithinRadiusAsync(
            center, 5000);

        var result = Assert.Single(results);

        Assert.Equal("Warszawa Centralna", result.Name);
    }

    [Fact]
    public async Task RespectsSearchLimit()
    {
        await Repository.UpsertAsync([
            Station(100, "Warszawa Centralna"),
            Station(101, "Warszawa Zachodnia"),
            Station(102, "Warszawa Wschodnia")
        ]);

        var results = await Repository.SearchByNameAsync(
            "Warszawa", limit: 2);

        Assert.Equal(2, results.Count);
    }

    [Fact]
    public async Task EscapesWildcardCharacters()
    {
        await Repository.UpsertAsync([Station()]);

        var results = await Repository.SearchByNameAsync("%");

        Assert.Empty(results);
    }

    [Fact]
    public async Task SupportsEmptyBatch()
    {
        var affected = await Repository.UpsertAsync([]);

        Assert.Equal(0, affected);
        Assert.Equal(0L, await CountAsync());
    }
}
