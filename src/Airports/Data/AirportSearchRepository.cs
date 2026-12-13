using Airports.Contracts;
using Npgsql;

namespace Airports.Data;

public sealed class AirportSearchRepository(
    NpgsqlDataSource dataSource)
{
    public async Task<IReadOnlyList<AirportSearchResponse>> SearchAsync(
        string query,
        int limit = 20,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);

        limit = Math.Clamp(limit, 1, 100);

        await using var connection =
            await dataSource.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(
            SqlScripts.Load("search"),
            connection);

        command.Parameters.AddWithValue("query", query.Trim());
        command.Parameters.AddWithValue("limit", limit);

        await using var reader =
            await command.ExecuteReaderAsync(cancellationToken);

        var results = new List<AirportSearchResponse>();

        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new AirportSearchResponse(
                reader.GetGuid(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5),
                reader.GetDouble(6),
                reader.GetDouble(7)
            ));
        }

        return results;
    }
}
