using Airports.Data;
using Airports.OurAirports;

namespace Airports.Ingestion;

public sealed record AirportIngestionReport(
    int Accepted,
    int Skipped,
    int Written);

public sealed class AirportIngestion(
    AirportRepository repository)
{
    public async Task<AirportIngestionReport> RunAsync(
        string csvPath,
        CancellationToken ct = default)
    {
        using var reader = File.OpenText(csvPath);

        var result = AirportCsvParser.Parse(reader);

        var duplicateCodes = result.Airports
            .GroupBy(a => a.IataCode)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToArray();

        if (duplicateCodes.Length > 0)
        {
            throw new InvalidDataException(
                $"Duplicate IATA codes: " +
                string.Join(", ", duplicateCodes));
        }

        var written = await repository.UpsertAsync(
            result.Airports,
            ct);

        return new AirportIngestionReport(
            result.Airports.Count,
            result.Skipped,
            written);
    }
}