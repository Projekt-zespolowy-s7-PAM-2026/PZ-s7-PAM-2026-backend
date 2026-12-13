using Microsoft.EntityFrameworkCore;
using Npgsql;
using Railway.Stations.Data;
using Testcontainers.PostgreSql;

namespace RailwayStations.Tests.Integration;

public sealed class PostgreSqlFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container =
        new PostgreSqlBuilder()
            .WithImage("postgis/postgis:16-3.4")
            .WithDatabase("railway_tests")
            .WithUsername("railway_test")
            .WithPassword("railway_test_password")
            .Build();

    public NpgsqlDataSource DataSource { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var connectionString = _container.GetConnectionString();

        await using var db = new RailwayDbContext(
            RailwayDbContext.Options(connectionString));

        await db.Database.MigrateAsync();

        var builder = new NpgsqlDataSourceBuilder(connectionString);
        builder.UseNetTopologySuite();

        DataSource = builder.Build();
    }

    public async Task ResetAsync()
    {
        await using var command = DataSource.CreateCommand(
            "TRUNCATE TABLE railway_stations;");

        await command.ExecuteNonQueryAsync();
    }

    public async Task DisposeAsync()
    {
        if (DataSource is not null)
            await DataSource.DisposeAsync();

        await _container.DisposeAsync();
    }
}
