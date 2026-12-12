using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Text.Json;

using Npgsql;

namespace Michi.API.Routing;

public sealed record RouteRequest(GeoPoint Start, GeoPoint End, string? Mode);
public sealed record DrivingRouteRequest(IReadOnlyList<GeoPoint> Waypoints);

public sealed record RouteResponse(
    string Type,
    IReadOnlyList<double[]> Coordinates,
    double DistanceKm);

public static class RouteEndpoints
{
    public static IEndpointRouteBuilder MapRouteEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var routes = endpoints.MapGroup("/api/routes");

        routes.MapPost("/straight", async (
            RouteRequest request,
            NpgsqlDataSource dataSource,
            CancellationToken cancellationToken) =>
        {
            if (!IsValid(request.Start) || !IsValid(request.End))
                return Results.BadRequest("Nieprawidłowe współrzędne.");

            if (!string.Equals(request.Mode, "Train", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(request.Mode, "Other", StringComparison.OrdinalIgnoreCase))
            {
                return Results.BadRequest("Mode musi mieć wartość Train albo Other.");
            }

            const string sql = """
        SELECT
            ST_AsGeoJSON(line),
            ST_Length(line::geography) / 1000.0
        FROM (
            SELECT ST_MakeLine(
                ST_SetSRID(ST_MakePoint($1, $2), 4326),
                ST_SetSRID(ST_MakePoint($3, $4), 4326)
            ) AS line
        ) AS generated;
        """;

            await using var command = dataSource.CreateCommand(sql);
            command.Parameters.AddWithValue(request.Start.Longitude);
            command.Parameters.AddWithValue(request.Start.Latitude);
            command.Parameters.AddWithValue(request.End.Longitude);
            command.Parameters.AddWithValue(request.End.Latitude);

            await using var reader =
                await command.ExecuteReaderAsync(cancellationToken);

            if (!await reader.ReadAsync(cancellationToken))
                return Results.Problem("PostGIS nie zwrócił geometrii.");

            using var geoJson = JsonDocument.Parse(reader.GetString(0));

            var coordinates = geoJson.RootElement
                .GetProperty("coordinates")
                .EnumerateArray()
                .Select(point => point.EnumerateArray()
                    .Select(value => value.GetDouble())
                    .ToArray())
                .ToArray();

            var distanceKm = reader.GetDouble(1);

            return Results.Ok(new RouteResponse(
                "LineString",
                coordinates,
                distanceKm));
        });

        routes.MapPost("/flight", (RouteRequest request) =>
        {
            if (!IsValid(request.Start) || !IsValid(request.End))
                return Results.BadRequest("Nieprawidłowe współrzędne.");

            var points = Geodesy.Interpolate(request.Start, request.End);

            return Results.Ok(CreateResponse(
                points,
                Geodesy.DistanceKm(request.Start, request.End)));
        });

        routes.MapPost("/driving", async (
            DrivingRouteRequest request,
            IHttpClientFactory clients,
            IConfiguration configuration,
            CancellationToken cancellationToken) =>
        {
            if (request.Waypoints is null ||
                request.Waypoints.Count < 2 ||
                request.Waypoints.Count > 25 ||
                request.Waypoints.Any(point => !IsValid(point)))
            {
                return Results.BadRequest(
                    "Podaj od 2 do 25 poprawnych punktów trasy.");
            }

            var token = configuration["Mapbox:AccessToken"];
            if (string.IsNullOrWhiteSpace(token))
            {
                return Results.Problem(
                    "Brak konfiguracji Mapbox:AccessToken.",
                    statusCode: StatusCodes.Status503ServiceUnavailable);
            }

            var coordinates = string.Join(
                ";",
                request.Waypoints.Select(point =>
                    $"{point.Longitude.ToString(CultureInfo.InvariantCulture)}," +
                    point.Latitude.ToString(CultureInfo.InvariantCulture)));

            var url =
                "https://api.mapbox.com/directions/v5/mapbox/driving/" +
                $"{coordinates}?geometries=geojson&overview=full" +
                $"&access_token={Uri.EscapeDataString(token)}";

            try
            {
                var client = clients.CreateClient();
                using var response = await client.GetAsync(url, cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    return Results.Problem(
                        "Mapbox nie zwrócił poprawnej trasy.",
                        statusCode: StatusCodes.Status502BadGateway);
                }

                var result = await response.Content
                    .ReadFromJsonAsync<MapboxDirectionsResponse>(
                        cancellationToken: cancellationToken);

                var route = result?.Routes?.FirstOrDefault();
                if (route?.Geometry?.Coordinates is not { Count: >= 2 } points)
                {
                    return Results.Problem(
                        "Mapbox nie zwrócił geometrii trasy.",
                        statusCode: StatusCodes.Status502BadGateway);
                }

                return Results.Ok(new RouteResponse(
                    "LineString",
                    points.Select(point => new[] { point[0], point[1] }).ToArray(),
                    route.Distance / 1000.0));
            }
            catch (HttpRequestException)
            {
                return Results.Problem(
                    "Nie udało się połączyć z Mapboxem.",
                    statusCode: StatusCodes.Status502BadGateway);
            }
        });

        return endpoints;
    }

    private static bool IsValid(GeoPoint point) =>
        double.IsFinite(point.Longitude) &&
        double.IsFinite(point.Latitude) &&
        point.Longitude is >= -180 and <= 180 &&
        point.Latitude is >= -90 and <= 90;

    private static RouteResponse CreateResponse(
        IEnumerable<GeoPoint> points,
        double distanceKm) =>
        new(
            "LineString",
            points.Select(point =>
                new[] { point.Longitude, point.Latitude }).ToArray(),
            distanceKm);

    private sealed record MapboxDirectionsResponse(
        [property: JsonPropertyName("routes")]
        List<MapboxRoute>? Routes);

    private sealed record MapboxRoute(
        [property: JsonPropertyName("distance")]
        double Distance,
        [property: JsonPropertyName("geometry")]
        MapboxGeometry? Geometry);

    private sealed record MapboxGeometry(
        [property: JsonPropertyName("coordinates")]
        List<double[]>? Coordinates);
}