using NetTopologySuite.Geometries;
using Npgsql;
using Railway.Stations.Domain;
using Railway.Stations.Ingestion;

namespace Railway.Stations.Data;

public sealed class StationRepository(NpgsqlDataSource dataSource) : IStationWriter
{
    public async Task<int> UpsertAsync(IReadOnlyCollection<RailwayStation> stations, CancellationToken ct = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        var sql = SqlScripts.Load("upsert");
        var affected = 0;

        foreach (var batch in stations.Chunk(1000))
        {
            await using var command = new NpgsqlCommand(sql, connection, transaction);
            Add(command, batch.Select(s => s.Id).ToArray());
            Add(command, batch.Select(s => (short)s.OsmType).ToArray());
            Add(command, batch.Select(s => s.OsmId).ToArray());
            Add(command, batch.Select(s => s.Name).ToArray());
            Add(command, batch.Select(s => s.CountryCode).ToArray());
            Add(command, batch.Select(s => s.Location.X).ToArray());
            Add(command, batch.Select(s => s.Location.Y).ToArray());
            Add(command, batch.Select(s => s.NameEn).ToArray());
            Add(command, batch.Select(s => s.NamePl).ToArray());
            affected += await command.ExecuteNonQueryAsync(ct);
        }

        await transaction.CommitAsync(ct);
        return affected;
    }

    public Task<IReadOnlyList<RailwayStation>> SearchByNameAsync(string term, int limit = 20, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(term))
            return Task.FromResult<IReadOnlyList<RailwayStation>>([]);

        var escaped = LikePattern.Escape(term.Trim());
        return QueryAsync("search_by_name", ct, command =>
        {
            Add(command, $"%{escaped}%");
            Add(command, $"{escaped}%");
            Add(command, Math.Clamp(limit, 1, 100));
        });
    }

    public Task<IReadOnlyList<RailwayStation>> FindWithinRadiusAsync(
        Point center, double radiusMeters, int limit = 100, CancellationToken ct = default) =>
        QueryAsync("search_within_radius", ct, command =>
        {
            Add(command, center.X);
            Add(command, center.Y);
            Add(command, radiusMeters);
            Add(command, Math.Clamp(limit, 1, 1000));
        });

    private async Task<IReadOnlyList<RailwayStation>> QueryAsync(
        string script, CancellationToken ct, Action<NpgsqlCommand> bind)
    {
        await using var command = dataSource.CreateCommand(SqlScripts.Load(script));
        bind(command);
        await using var reader = await command.ExecuteReaderAsync(ct);

        var result = new List<RailwayStation>();
        while (await reader.ReadAsync(ct))
        {
            result.Add(new RailwayStation
            {
                Id = reader.GetGuid(0),
                OsmType = (OsmElementType)reader.GetInt16(1),
                OsmId = reader.GetInt64(2),
                Name = reader.GetString(3),
                CountryCode = reader.GetString(4),
                Location = reader.GetFieldValue<Point>(5),
                NameEn = reader.IsDBNull(6) ? null : reader.GetString(6),
                NamePl = reader.IsDBNull(7) ? null : reader.GetString(7)
            });
        }
        return result;
    }

    private static void Add<T>(NpgsqlCommand command, T value) =>
        command.Parameters.Add(new NpgsqlParameter<T> { TypedValue = value });
}