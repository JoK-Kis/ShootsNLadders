namespace ShootsNLadders.Core.Services.Outputs;

public sealed record InviteSummary(Guid Id, DateTime CreatedAt, DateTime? UsedAt, string? UsedByUserName);
