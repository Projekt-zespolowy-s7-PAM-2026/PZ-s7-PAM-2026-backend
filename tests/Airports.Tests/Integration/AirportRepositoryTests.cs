using Airports.Data;
using Airports.Domain;
using Airports.Ingestion;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using Npgsql;

namespace Airports.Tests.Integration;

[Collection("Airports PostGIS")]
public sealed class AirportRepositoryTests(
    PostGisFixture fixture) : IAsyncLifetime
{
    private AirportRepository Repository =>
        new(fixture.DataSource);

    public Task InitializeAsync()
    {
        return fixture.ResetAsync();
    }

    public Task DisposeAsync()
    {
        return Task.CompletedTask;
    }

    private static Airport CreateAirport(
        long sourceId = 2637,
        string iata = "WAW",
        string? icao = "EPWA",
        string name = "Warsaw Chopin Airport",
        double longitude = 20.9671,
        double latitude = 52.165699)
    {
        return new Airport
        {
            OurAirportsId = sourceId,
            Name = name,
            IataCode = iata,
            IcaoCode = icao,
            City = "Warsaw",
            Country = "PL",
            Location = new Point(longitude, latitude)
            {
                SRID = 4326
            }
        };
    }

    [Fact]
    public async Task Migrations_ShouldCreateDatabaseSchema()
    {
        await using var db = fixture.CreateDbContext();

        var migrations =
            await db.Database.GetAppliedMigrationsAsync();

        Assert.Equal(2, migrations.Count());

        Assert.Empty(await db.Airports.ToListAsync());
    }

    [Fact]
    public async Task Upsert_ShouldInsertAirport()
    {
        var airport = CreateAirport();

        var written = await Repository.UpsertAsync([airport]);

        await using var db = fixture.CreateDbContext();

        var saved = await db.Airports.SingleAsync();

        Assert.Equal(1, written);
        Assert.Equal(airport.Id, saved.Id);
        Assert.Equal("WAW", saved.IataCode);
        Assert.Equal("EPWA", saved.IcaoCode);
        Assert.Equal(2637L, saved.OurAirportsId);
    }

    [Fact]
    public async Task Upsert_ShouldInsertMultipleAirports()
    {
        var airports = new[]
        {
            CreateAirport(),
            CreateAirport(2, "KRK", "EPKK"),
            CreateAirport(3, "GDN", "EPGD")
        };

        var written = await Repository.UpsertAsync(airports);

        await using var db = fixture.CreateDbContext();

        Assert.Equal(3, written);
        Assert.Equal(3, await db.Airports.CountAsync());
    }

    [Fact]
    public async Task Upsert_ShouldUpdateExistingAirport()
    {
        await Repository.UpsertAsync([CreateAirport()]);

        var updated = CreateAirport(
            name: "Updated Airport Name");

        var written = await Repository.UpsertAsync([updated]);

        await using var db = fixture.CreateDbContext();

        var saved = await db.Airports.SingleAsync();

        Assert.Equal(1, written);
        Assert.Equal("Updated Airport Name", saved.Name);
    }

    [Fact]
    public async Task Upsert_ShouldPreserveOriginalUuid()
    {
        var original = CreateAirport();

        await Repository.UpsertAsync([original]);

        var updated = CreateAirport(
            name: "Updated Airport");

        Assert.NotEqual(original.Id, updated.Id);

        await Repository.UpsertAsync([updated]);

        await using var db = fixture.CreateDbContext();

        var saved = await db.Airports.SingleAsync();

        Assert.Equal(original.Id, saved.Id);
    }

    [Fact]
    public async Task Upsert_ShouldBeIdempotent()
    {
        var first = await Repository.UpsertAsync(
            [CreateAirport()]);

        var second = await Repository.UpsertAsync(
            [CreateAirport()]);

        await using var db = fixture.CreateDbContext();

        Assert.Equal(1, first);
        Assert.Equal(0, second);
        Assert.Equal(1, await db.Airports.CountAsync());
    }

    [Fact]
    public async Task Upsert_ShouldAcceptNullIcao()
    {
        await Repository.UpsertAsync(
            [CreateAirport(icao: null)]);

        await using var db = fixture.CreateDbContext();

        var saved = await db.Airports.SingleAsync();

        Assert.Null(saved.IcaoCode);
    }

    [Fact]
    public async Task Upsert_ShouldRejectDuplicateIata()
    {
        await Repository.UpsertAsync([CreateAirport()]);

        var duplicate = CreateAirport(sourceId: 9999);

        var exception =
            await Assert.ThrowsAsync<PostgresException>(
                () => Repository.UpsertAsync([duplicate]));

        Assert.Equal(
            PostgresErrorCodes.UniqueViolation,
            exception.SqlState);
    }

    [Fact]
    public async Task Upsert_ShouldRejectInvalidIata()
    {
        var airport = CreateAirport(iata: "123");

        var exception =
            await Assert.ThrowsAsync<PostgresException>(
                () => Repository.UpsertAsync([airport]));

        Assert.Equal(
            PostgresErrorCodes.CheckViolation,
            exception.SqlState);
    }

    [Fact]
    public async Task Upsert_ShouldRejectInvalidIcao()
    {
        var airport = CreateAirport(icao: "1234");

        var exception =
            await Assert.ThrowsAsync<PostgresException>(
                () => Repository.UpsertAsync([airport]));

        Assert.Equal(
            PostgresErrorCodes.CheckViolation,
            exception.SqlState);
    }

    [Fact]
    public async Task Upsert_ShouldRejectInvalidSourceId()
    {
        var airport = CreateAirport(sourceId: 0);

        var exception =
            await Assert.ThrowsAsync<PostgresException>(
                () => Repository.UpsertAsync([airport]));

        Assert.Equal(
            PostgresErrorCodes.CheckViolation,
            exception.SqlState);
    }

    [Fact]
    public async Task Upsert_ShouldPreserveSpatialCoordinates()
    {
        await Repository.UpsertAsync([CreateAirport()]);

        await using var db = fixture.CreateDbContext();

        var saved = await db.Airports.SingleAsync();

        Assert.Equal(4326, saved.Location.SRID);
        Assert.Equal(20.9671, saved.Location.X, 6);
        Assert.Equal(52.165699, saved.Location.Y, 6);
    }

    [Fact]
    public async Task Database_ShouldContainGistIndex()
    {
        await using var connection =
            await fixture.DataSource.OpenConnectionAsync();

        const string sql = """
            SELECT EXISTS (
                SELECT 1
                FROM pg_indexes
                WHERE schemaname = 'public'
                  AND tablename = 'airports'
                  AND indexname = 'ix_airports_location'
                  AND indexdef ILIKE '%USING gist%'
            );
            """;

        await using var command =
            new NpgsqlCommand(sql, connection);

        var result = await command.ExecuteScalarAsync();

        Assert.Equal(true, result);
    }

    [Fact]
    public async Task Database_ShouldFindNearestAirport()
    {
        await Repository.UpsertAsync(
        [
            CreateAirport(),

            CreateAirport(
                sourceId: 2,
                iata: "KRK",
                icao: "EPKK",
                longitude: 19.7848,
                latitude: 50.0777),

            CreateAirport(
                sourceId: 3,
                iata: "GDN",
                icao: "EPGD",
                longitude: 18.4662,
                latitude: 54.3776)
        ]);

        await using var connection =
            await fixture.DataSource.OpenConnectionAsync();

        const string sql = """
            SELECT "IataCode"
            FROM airports
            ORDER BY "Location" <->
                ST_SetSRID(
                    ST_MakePoint(21.0122, 52.2297),
                    4326
                )::geography
            LIMIT 1;
            """;

        await using var command =
            new NpgsqlCommand(sql, connection);

        var result = await command.ExecuteScalarAsync();

        Assert.Equal("WAW", result);
    }

    [Fact]
    public async Task Upsert_ShouldRollbackTransactionOnError()
    {
        var airports = new[]
        {
            CreateAirport(),
            CreateAirport(sourceId: 2, iata: "WAW")
        };

        await Assert.ThrowsAsync<PostgresException>(
            () => Repository.UpsertAsync(airports));

        await using var db = fixture.CreateDbContext();

        Assert.Equal(0, await db.Airports.CountAsync());
    }

    [Fact]
    public async Task Ingestion_ShouldImportCsvIntoDatabase()
    {
        var path = Path.GetTempFileName();

        try
        {
            const string csv = """
                id,type,name,latitude_deg,longitude_deg,iso_country,municipality,scheduled_service,icao_code,iata_code
                2637,large_airport,Warsaw Chopin Airport,52.165699,20.9671,PL,Warsaw,yes,EPWA,WAW
                2,heliport,Test Heliport,52,21,PL,Warsaw,no,XXXX,XXX
                """;

            await File.WriteAllTextAsync(path, csv);

            var ingestion = new AirportIngestion(Repository);

            var report = await ingestion.RunAsync(path);

            await using var db = fixture.CreateDbContext();

            Assert.Equal(1, report.Accepted);
            Assert.Equal(1, report.Skipped);
            Assert.Equal(1, report.Written);

            var saved = await db.Airports.SingleAsync();

            Assert.Equal("WAW", saved.IataCode);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task Upsert_ShouldAcceptEmptyCollection()
    {
        var written = await Repository.UpsertAsync([]);

        Assert.Equal(0, written);
    }
}