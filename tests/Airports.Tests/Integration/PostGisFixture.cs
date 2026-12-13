using Airports.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Airports.Tests.Integration;

public sealed class PostGisFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container =
        new PostgreSqlBuilder("postgis/postgis:16-3.4")
            .WithDatabase("airports_test")
            .WithUsername("test_user")
            .WithPassword("test_password")
            .Build();

    public NpgsqlDataSource DataSource { get; private set; }
        = null!;

    public AirportDbContext CreateDbContext()
    {
        return new AirportDbContext(
            AirportDbContext.Options(
                _container.GetConnectionString()));
    }

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var builder = new NpgsqlDataSourceBuilder(
            _container.GetConnectionString());

        builder.UseNetTopologySuite();

        DataSource = builder.Build();

        await using var db = CreateDbContext();

        await db.Database.MigrateAsync();
    }

    public async Task ResetAsync()
    {
        await using var connection =
            await DataSource.OpenConnectionAsync();

        await using var command = new NpgsqlCommand(
            "TRUNCATE TABLE airports;",
            connection);

        await command.ExecuteNonQueryAsync();
    }

    public async Task DisposeAsync()
    {
        if (DataSource is not null)
        {
            await DataSource.DisposeAsync();
        }

        await _container.DisposeAsync();
    }
}