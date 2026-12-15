namespace Michi.API.Models
{
    public sealed class Trip
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public required string Title { get; set; }
        public string? Description { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public Visibility Visibility { get; set; } = Visibility.Private;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public User User { get; set; } = null!;
        public ICollection<Place> Places { get; } = new List<Place>();
        public ICollection<TripStage> Stages { get; } = new List<TripStage>();
        public ICollection<Post> Posts { get; } = new List<Post>();
        public ICollection<Photo> Photos { get; } = new List<Photo>();
    }

    public enum Visibility
    {
        Private,
        Friends,
        Public,
    }
}
