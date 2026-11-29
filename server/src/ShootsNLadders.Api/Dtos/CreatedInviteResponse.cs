using ShootsNLadders.Core.Services.Outputs;

namespace ShootsNLadders.Api.Dtos;

public sealed record CreatedInviteResponse
{
    public required Guid Id { get; init; }
    public required string Code { get; init; }
    public required DateTime CreatedAt { get; init; }

    public static CreatedInviteResponse From(CreatedInvite invite) => new()
    {
        Id = invite.Id,
        Code = invite.Code,
        CreatedAt = invite.CreatedAt,
    };
}
