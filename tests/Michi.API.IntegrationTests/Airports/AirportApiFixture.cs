using Airports.Data;
using Airports.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using NetTopologySuite.Geometries;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Michi.API.IntegrationTests.Airports;

public sealed class AirportApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container =
        new PostgreSqlBuilder("postgis/postgis:16-3.4")
            .WithDatabase("airports_api_test")
            .WithUsername("test_user")
            .WithPassword("test_password")
            .Build();

    private WebApplicationFactory<Program> _factory = null!;

    public HttpClient Client { get; private set; } = null!;

    public Guid WarsawAirportId { get; private set; }

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var connectionString = _container.GetConnectionString();

        await using var db = new AirportDbContext(
            AirportDbContext.Options(connectionString));

        await db.Database.MigrateAsync();

        var builder = new NpgsqlDataSourceBuilder(connectionString);

        builder.UseNetTopologySuite();

        await using var dataSource = builder.Build();

        var repository = new AirportRepository(dataSource);

        var warsaw = CreateAirport(
            2637,
            "Warsaw Chopin Airport",
            "WAW",
            "EPWA",
            "Warsaw",
            "PL",
            20.9671,
            52.165699);

        WarsawAirportId = warsaw.Id;

        var airports = new List<Airport>
        {
            warsaw,

            CreateAirport(
                10001,
                "Warsaw Modlin Airport",
                "WMI",
                "EPMO",
                "Nowy Dwor Mazowiecki",
                "PL",
                20.6518,
                52.4511),

            CreateAirport(
                10002,
                "London Heathrow Airport",
                "LHR",
                "EGLL",
                "London",
                "GB",
                -0.4543,
                51.4700),

            CreateAirport(
                10003,
                "Tokyo Haneda Airport",
                "HND",
                "RJTT",
                "Tokyo",
                "JP",
                139.7798,
                35.5494),

            CreateAirport(
                10004,
                "Test Airport Without ICAO",
                "ZZX",
                null,
                "Test City",
                "PL",
                19.0,
                52.0),

            CreateAirport(
                10005,
                "WAW Secondary Test Airport",
                "ZZY",
                null,
                "Test City",
                "PL",
                18.0,
                51.0)
        };

        // Additional synthetic airports for result limit tests.

        for (var i = 0; i < 25; i++)
        {
            airports.Add(CreateAirport(
                20000 + i,
                $"Synthetic Airport {i:D2}",
                $"ZX{(char)('A' + i)}",
                null,
                "Synthetic City",
                "PL",
                20.0,
                50.0));
        }

        await repository.UpsertAsync(airports);

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(webHost =>
            {
                webHost.UseEnvironment("Development");

                webHost.ConfigureAppConfiguration((_, configuration) =>
                {
                    configuration.AddInMemoryCollection(
                        new Dictionary<string, string?>
                        {
                            ["ConnectionStrings:Airports"] =
                                connectionString,

                            ["AIRPORTS_DB"] =
                                connectionString
                        });
                });
            });

        Client = _factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });
    }

    private static Airport CreateAirport(
        long sourceId,
        string name,
        string iata,
        string? icao,
        string city,
        string country,
        double longitude,
        double latitude)
    {
        return new Airport
        {
            OurAirportsId = sourceId,
            Name = name,
            IataCode = iata,
            IcaoCode = icao,
            City = city,
            Country = country,
            Location = new Point(longitude, latitude)
            {
                SRID = 4326
            }
        };
    }

    public async Task DisposeAsync()
    {
        Client?.Dispose();

        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }

        await _container.DisposeAsync();
    }
}
