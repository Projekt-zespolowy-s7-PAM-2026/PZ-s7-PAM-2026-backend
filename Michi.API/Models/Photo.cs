namespace Michi.API.Models;

public sealed class Photo
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TripId { get; set; }
    public Guid? TripStageId { get; set; }
    public Guid? PostId { get; set; }
    public required string Url { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Trip Trip { get; set; } = null!;
    public TripStage? TripStage { get; set; }
    public Post? Post { get; set; }
}
