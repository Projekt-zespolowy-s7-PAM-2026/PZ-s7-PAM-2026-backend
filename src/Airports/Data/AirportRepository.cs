using Airports.Domain;
using Npgsql;
using NpgsqlTypes;

namespace Airports.Data;

public sealed class AirportRepository(
    NpgsqlDataSource dataSource)
{
    public async Task<int> UpsertAsync(
        IReadOnlyCollection<Airport> airports,
        CancellationToken ct = default)
    {
        if (airports.Count == 0)
        {
            return 0;
        }

        await using var connection =
            await dataSource.OpenConnectionAsync(ct);

        await using var transaction =
            await connection.BeginTransactionAsync(ct);

        var sql = SqlScripts.Load("upsert");
        var affected = 0;

        foreach (var chunk in airports.Chunk(1000))
        {
            await using var batch =
                new NpgsqlBatch(connection, transaction);

            foreach (var airport in chunk)
            {
                var command = new NpgsqlBatchCommand(sql);

                command.Parameters.AddWithValue(
                    "id", airport.Id);

                command.Parameters.AddWithValue(
                    "sourceId", airport.OurAirportsId);

                command.Parameters.AddWithValue(
                    "name", airport.Name);

                command.Parameters.AddWithValue(
                    "iata", airport.IataCode);

                command.Parameters.AddWithValue(
                    "icao",
                    NpgsqlDbType.Varchar,
                    (object?)airport.IcaoCode ?? DBNull.Value);

                command.Parameters.AddWithValue(
                    "city", airport.City);

                command.Parameters.AddWithValue(
                    "country", airport.Country);

                command.Parameters.AddWithValue(
                    "longitude", airport.Location.X);

                command.Parameters.AddWithValue(
                    "latitude", airport.Location.Y);

                batch.BatchCommands.Add(command);
            }

            affected += await batch.ExecuteNonQueryAsync(ct);
        }

        await transaction.CommitAsync(ct);

        return affected;
    }
}