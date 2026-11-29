namespace ShootsNLadders.Core.Services.Outputs;

public sealed record CreatedInvite(Guid Id, string Code, DateTime CreatedAt);
