using Microsoft.EntityFrameworkCore.Design;

namespace Airports.Data;

public sealed class DesignTimeAirportDbContextFactory
    : IDesignTimeDbContextFactory<AirportDbContext>
{
    public AirportDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("AIRPORTS_DB")
            ?? throw new InvalidOperationException(
                "AIRPORTS_DB environment variable is required.");

        return new AirportDbContext(
            AirportDbContext.Options(connectionString));
    }
}