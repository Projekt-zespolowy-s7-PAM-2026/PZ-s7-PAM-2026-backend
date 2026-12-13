using Airports.Contracts;
using Airports.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Airports.Extensions;

public static class AirportEndpointExtensions
{
    public static IEndpointRouteBuilder MapAirportEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints
            .MapGroup("/api/airports")
            .WithTags("Airports");

        group.MapGet("/search", SearchAsync)
            .WithName("SearchAirports")
            .WithSummary("Search airports by IATA, ICAO, city or name")
            .Produces<IReadOnlyList<AirportSearchResponse>>(
                StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        return endpoints;
    }

    private static async Task<IResult> SearchAsync(
        string? q,
        AirportSearchRepository repository,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(q))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid search query",
                detail: "The query parameter 'q' is required.");
        }

        var query = q.Trim();

        if (query.Length > 100)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid search query",
                detail: "The query cannot exceed 100 characters.");
        }

        var results = await repository.SearchAsync(
            query,
            20,
            cancellationToken);

        return Results.Ok(results);
    }
}
