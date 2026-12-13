using Microsoft.EntityFrameworkCore;
using Npgsql;
using Railway.Stations.Data;
using Railway.Stations.Ingestion;
using Railway.Stations.Overpass;

var connectionString = Environment.GetEnvironmentVariable("RAILWAY_DB");
if (args.Length == 0 || connectionString is null)
{
    Console.Error.WriteLine("Usage: ALL | <country codes>; RAILWAY_DB variable is required.");
    return 2;
}

await using (var db = new RailwayDbContext(RailwayDbContext.Options(connectionString)))
    await db.Database.MigrateAsync();

var builder = new NpgsqlDataSourceBuilder(connectionString);
builder.UseNetTopologySuite();
await using var dataSource = builder.Build();

using var http = OverpassClientFactory.CreateHttpClient();
var client = new OverpassClient(http);
var ingestion = new StationIngestion(client, new StationRepository(dataSource));

IReadOnlyList<string> countries = args is ["ALL"] ? await client.GetCountryCodesAsync() : args;
var failed = new List<string>();

for (var i = 0; i < countries.Count; i++)
{
    var code = countries[i].ToUpperInvariant();
    try
    {
        var report = await ingestion.RunAsync(code);
        Console.WriteLine($"[{i + 1}/{countries.Count}] {code}: fetched {report.Fetched}, skipped {report.Skipped}, written {report.Written}");
    }
    catch (Exception ex)
    {
        failed.Add(code);
        Console.WriteLine($"[{i + 1}/{countries.Count}] {code}: FAILED - {ex.Message}");
    }

    await Task.Delay(TimeSpan.FromSeconds(5));
}

if (failed.Count > 0)
    Console.WriteLine($"Retry failed with: -- {string.Join(' ', failed)}");
return failed.Count == 0 ? 0 : 1;