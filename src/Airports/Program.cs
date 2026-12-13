using Airports.Data;
using Airports.Ingestion;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Airports;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("AIRPORTS_DB");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Console.Error.WriteLine(
                "AIRPORTS_DB environment variable is required.");

            return 1;
        }

        if (args.Length != 1 || !File.Exists(args[0]))
        {
            Console.Error.WriteLine(
                "Usage: Airports <path-to-airports.csv>");

            return 1;
        }

        using var cancellation = new CancellationTokenSource();

        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cancellation.Cancel();
        };

        await using var db = new AirportDbContext(
            AirportDbContext.Options(connectionString));

        await db.Database.MigrateAsync(cancellation.Token);

        var builder =
            new NpgsqlDataSourceBuilder(connectionString);

        builder.UseNetTopologySuite();

        await using var dataSource = builder.Build();

        var repository = new AirportRepository(dataSource);
        var ingestion = new AirportIngestion(repository);

        Console.WriteLine("Starting airport import...");

        var report = await ingestion.RunAsync(
            args[0],
            cancellation.Token);

        Console.WriteLine($"Accepted: {report.Accepted}");
        Console.WriteLine($"Skipped: {report.Skipped}");
        Console.WriteLine($"Written: {report.Written}");

        Console.WriteLine("Airport import completed.");

        return 0;
    }
}