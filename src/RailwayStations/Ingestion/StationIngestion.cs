using Railway.Stations.Domain;
using Railway.Stations.Overpass;

namespace Railway.Stations.Ingestion;

public interface IStationWriter
{
    Task<int> UpsertAsync(IReadOnlyCollection<RailwayStation> stations, CancellationToken ct = default);
}

public sealed record IngestionReport(int Fetched, int Skipped, int Written);

public sealed class StationIngestion(IOverpassClient overpass, IStationWriter writer)
{
    public async Task<IngestionReport> RunAsync(string countryCode, CancellationToken ct = default)
    {
        var result = await overpass.GetStationsAsync(countryCode, ct);
        var written = await writer.UpsertAsync(result.Stations, ct);
        return new IngestionReport(result.Stations.Count, result.Skipped, written);
    }
}