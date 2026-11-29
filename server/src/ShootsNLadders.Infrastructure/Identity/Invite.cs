namespace ShootsNLadders.Infrastructure.Identity;

public sealed class Invite
{
    public Guid Id { get; set; }
    public required byte[] CodeHash { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UsedAt { get; set; }
    public Guid? UsedByUserId { get; set; }
}
