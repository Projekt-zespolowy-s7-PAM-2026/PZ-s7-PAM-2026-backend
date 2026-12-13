using NetTopologySuite.Geometries;
using Railway.Stations.Domain;
using Railway.Stations.Ingestion;
using Railway.Stations.Overpass;

namespace RailwayStations.Tests;

public sealed class StationIngestionTests
{
    [Fact]
    public async Task PassesStationsToRepository()
    {
        var station = new RailwayStation
        {
            OsmType = OsmElementType.Node,
            OsmId = 123,
            Name = "Warszawa Centralna",
            CountryCode = "PL",
            Location = new Point(21.003, 52.228)
            {
                SRID = 4326
            }
        };

        var client = new FakeClient(
            new ParseResult([station], 2));

        var writer = new FakeWriter();

        var ingestion = new StationIngestion(client, writer);

        var report = await ingestion.RunAsync("PL");

        Assert.Equal("PL", client.CountryCode);
        Assert.Single(writer.Stations);
        Assert.Equal(station.Id, writer.Stations.Single().Id);

        Assert.Equal(1, report.Fetched);
        Assert.Equal(2, report.Skipped);
        Assert.Equal(1, report.Written);
    }

    [Fact]
    public async Task HandlesEmptyImport()
    {
        var client = new FakeClient(new ParseResult([], 0));
        var writer = new FakeWriter();

        var ingestion = new StationIngestion(client, writer);

        var report = await ingestion.RunAsync("PL");

        Assert.Equal(0, report.Fetched);
        Assert.Equal(0, report.Skipped);
        Assert.Equal(0, report.Written);
        Assert.Empty(writer.Stations);
    }

    private sealed class FakeClient(
        ParseResult result) : IOverpassClient
    {
        public string? CountryCode { get; private set; }

        public Task<ParseResult> GetStationsAsync(
            string countryCode,
            CancellationToken ct = default)
        {
            CountryCode = countryCode;
            return Task.FromResult(result);
        }
    }

    private sealed class FakeWriter : IStationWriter
    {
        public IReadOnlyCollection<RailwayStation> Stations
            { get; private set; } = [];

        public Task<int> UpsertAsync(
            IReadOnlyCollection<RailwayStation> stations,
            CancellationToken ct = default)
        {
            Stations = stations;
            return Task.FromResult(stations.Count);
        }
    }
}
