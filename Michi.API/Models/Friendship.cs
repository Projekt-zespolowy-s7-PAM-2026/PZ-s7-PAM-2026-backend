namespace Michi.API.Models
{
    public sealed class Friendship
    {
        public int Id { get; set; }
        public int InviterId { get; set; }
        public int InviteeId { get; set; }
        public FriendshipStatus Status { get; set; } = FriendshipStatus.Pending;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? RespondedAt { get; set; }

        public User Inviter { get; set; } = null!;
        public User Invitee { get; set; } = null!;
    }
    public enum FriendshipStatus
    {
        Pending,
        Accepted,
        Rejected,
        Blocked,
    }
}