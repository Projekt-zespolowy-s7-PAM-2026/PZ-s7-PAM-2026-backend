namespace Michi.API.Models
{
    public sealed class Photo
    {
        public int Id { get; set; }
        public int TripId { get; set; }
        public int? TripStageId { get; set; }
        public int? PostId { get; set; }
        public required string Url { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Trip Trip { get; set; } = null!;
        public TripStage? TripStage { get; set; }
        public Post? Post { get; set; }
    }
}
