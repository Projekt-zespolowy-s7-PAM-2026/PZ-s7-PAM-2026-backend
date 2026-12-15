using Microsoft.AspNetCore.Identity;

namespace Michi.API.Models
{
    public sealed class User : IdentityUser<int>
    {
        public required string DisplayName { get; set; }
        public string? AvatarUrl { get; set; }
        public AccountStatus Status { get; set; } = AccountStatus.Active;
        public bool IsPublicProfile { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<Trip> Trips { get; } = new List<Trip>();
        public ICollection<Post> Posts { get; } = new List<Post>();
        public ICollection<Comment> Comments { get; } = new List<Comment>();
        public ICollection<Like> Likes { get; } = new List<Like>();
    }

    public enum AccountStatus
    {
        Active,
        Blocked,
        Deleted,
    }
}