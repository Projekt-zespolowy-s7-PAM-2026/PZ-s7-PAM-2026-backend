using Airports.Data;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Airports.Extensions;

public static class AirportServiceExtensions
{
    public static IServiceCollection AddAirports(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<NpgsqlDataSource>(_ =>
        {
            var connectionString =
                configuration.GetConnectionString("Airports")
                ?? configuration["AIRPORTS_DB"];

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Airport database connection is not configured.");
            }

            var builder = new NpgsqlDataSourceBuilder(
                connectionString);

            builder.UseNetTopologySuite();

            return builder.Build();
        });

        services.AddScoped<AirportSearchRepository>();

        return services;
    }
}
