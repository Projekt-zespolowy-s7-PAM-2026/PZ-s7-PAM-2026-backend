namespace Michi.API.Models;

public sealed class Post
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid UserId { get; set; }
    public Guid? TripId { get; set; }
    public required string Content { get; set; }
    public Visibility Visibility { get; set; } = Visibility.Private;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;
    public Trip? Trip { get; set; }
    public ICollection<Comment> Comments { get; } = new List<Comment>();
    public ICollection<Like> Likes { get; } = new List<Like>();
    public ICollection<Photo> Photos { get; } = new List<Photo>();
}
