using Michi.API.DTOs.Places;
using Michi.API.Models;

namespace Michi.API.DTOs.Trips;

public sealed record TripDto
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public required string Title { get; init; }
    public string? Description { get; init; }
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
    public Visibility Visibility { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
    public IReadOnlyList<PlaceDto> Places { get; init; } = [];
    public IReadOnlyList<TripStageDto> Stages { get; init; } = [];
}
