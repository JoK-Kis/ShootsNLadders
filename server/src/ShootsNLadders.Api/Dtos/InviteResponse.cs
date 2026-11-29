using ShootsNLadders.Core.Services.Outputs;

namespace ShootsNLadders.Api.Dtos;

public sealed record InviteResponse
{
    public required Guid Id { get; init; }
    public required DateTime CreatedAt { get; init; }
    public DateTime? UsedAt { get; init; }
    public string? UsedBy { get; init; }

    public static InviteResponse From(InviteSummary invite) => new()
    {
        Id = invite.Id,
        CreatedAt = invite.CreatedAt,
        UsedAt = invite.UsedAt,
        UsedBy = invite.UsedByUserName,
    };
}
