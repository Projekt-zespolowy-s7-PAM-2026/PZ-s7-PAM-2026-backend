namespace Michi.API.Models;

public sealed class Friendship
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid InviterId { get; set; }
    public Guid InviteeId { get; set; }
    public FriendshipStatus Status { get; set; } = FriendshipStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? RespondedAt { get; set; }

    public User Inviter { get; set; } = null!;
    public User Invitee { get; set; } = null!;
}
